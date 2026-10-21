"""Audita os GLBs exportados, sem depender de Blender ou da cena de integração.

~/ia3d-env/bin/python ferramentas/ia3d/rua_manguinhos/arq_auditar_glb.py
Confere contrato dimensional, tangentes/normais, UV do atlas, ORM e colisões.
Não representa aprovação visual ou técnica do orquestrador.
"""
import io
import json
from pathlib import Path
import sys
import numpy as np
from PIL import Image

sys.path.insert(0,str(Path(__file__).resolve().parents[1]))
from verificar_prontidao import ler_glb,percorrer,nos_raiz,ler_accessor,bytes_imagem,escala_no

REPO=Path(__file__).resolve().parents[3]
PASTA=REPO/'game/assets/modelos/ia/rua_manguinhos'
ALVOS={
 'rua_pavimento_trecho':(8,.15,9.6),'rua_pavimento_trecho_b':(8,.15,9.6),
 'rua_casa_a':(6,6.3,7),'rua_casa_c_comercio':(7,6.5,7),'rua_casa_b':(5,3.6,7),
 'rua_muro_modulo':(2,1.9,.2),'rua_muro_modulo_b':(2,1.9,.2),'rua_muro_modulo_c':(2,1.9,.2),'rua_muro_modulo_d':(2,1.9,.2),'rua_muro_pilar':(.3,2.05,.3),'rua_muro_pilar_b':(.3,2.05,.3),
 'rua_portao_social':(1,2.1,.12),'rua_portao_garagem':(3,2.2,.12),'rua_poste':(.9,9.5,1.8),
 'rua_caixa_dagua':(1.5,1.12,1.5),'rua_laje_ferros':None,'rua_laje_varal':None,'rua_laje_antena':None}
SEM_COLISAO={'rua_caixa_dagua','rua_laje_ferros','rua_laje_varal','rua_laje_antena'}


def sobreposicao_uv(uv,tri,res=768):
    """Rasteriza interiores; arestas compartilhadas não contam duas vezes."""
    dono=np.zeros((res,res),np.uint8);sobrepostos=0;cobertos=0
    for t in tri:
        p=uv[t]*res
        lo=np.maximum(0,np.floor(p.min(axis=0)).astype(int));hi=np.minimum(res-1,np.ceil(p.max(axis=0)).astype(int))
        if np.any(lo>hi):continue
        xx,yy=np.meshgrid(np.arange(lo[0],hi[0]+1)+.5,np.arange(lo[1],hi[1]+1)+.5)
        a,b,c=p;d=(b[1]-c[1])*(a[0]-c[0])+(c[0]-b[0])*(a[1]-c[1])
        if abs(d)<1e-8:continue
        u=((b[1]-c[1])*(xx-c[0])+(c[0]-b[0])*(yy-c[1]))/d
        v=((c[1]-a[1])*(xx-c[0])+(a[0]-c[0])*(yy-c[1]))/d
        dentro=(u>1e-5)&(v>1e-5)&(u+v<1-1e-5)
        trecho=dono[lo[1]:hi[1]+1,lo[0]:hi[0]+1]
        sobrepostos+=int(np.count_nonzero(dentro&(trecho>0)));cobertos+=int(dentro.sum());trecho[dentro]=1
    return sobrepostos,cobertos


def auditar(nome):
    caminho=PASTA/(nome+'.glb');doc,buf,pasta=ler_glb(caminho)
    tri,pts,cols,usados=percorrer(doc,buf,nos_raiz(doc));lo=pts.min(axis=0);hi=pts.max(axis=0)
    assert tri<10000, f'{tri} triângulos'
    centro=np.array(((lo[0]+hi[0])/2,lo[1],(lo[2]+hi[2])/2))
    assert np.linalg.norm(centro)<.001, f'origem {centro}'
    alvo=ALVOS[nome]
    if alvo:assert np.max(np.abs((hi-lo)-alvo))<.025, f'medidas {hi-lo}, alvo {alvo}'
    for idx in nos_raiz(doc):assert np.allclose(escala_no(doc['nodes'][idx]),1), 'escala raiz'
    if nome not in SEM_COLISAO:assert cols, 'sem colisão'
    orm_invalido=False
    for mat in doc['materials']:
        pbr=mat['pbrMetallicRoughness']
        assert pbr['metallicFactor']==0, 'metalicidade ausente ou diferente de zero'
        assert 'roughnessFactor' in pbr, 'rugosidade não explícita'
        assert all(t in pbr for t in ('baseColorTexture','metallicRoughnessTexture')), 'PBR incompleto'
        assert 'normalTexture' in mat and 'occlusionTexture' in mat, 'normal/AO ausente'
        for t in (pbr['baseColorTexture'],pbr['metallicRoughnessTexture'],mat['normalTexture'],mat['occlusionTexture']):
            assert t.get('texCoord',0)==0, f'UV fora do canal zero: {t}'
        image_idx=doc['textures'][pbr['metallicRoughnessTexture']['index']]['source']
        orm=np.array(Image.open(io.BytesIO(bytes_imagem(doc,buf,pasta,doc['images'][image_idx]))))
        orm_invalido|=np.max(orm[:,:,2])!=0
        assert np.ptp(orm[:,:,1])>3, 'rugosidade sem variação'
    n_uv=0;sobrepostos=0;cobertos=0;primitivas_metricas=0
    malhas_col={n['mesh'] for n in doc['nodes'] if 'mesh' in n and n.get('name','').endswith('-colonly')}
    for mi,mesh in enumerate(doc['meshes']):
        if mi in malhas_col:continue
        for p in mesh['primitives']:
            a=p['attributes'];assert 'NORMAL' in a and 'TANGENT' in a, 'normal/tangente ausente'
            norm=ler_accessor(doc,buf,a['NORMAL'])
            assert np.isfinite(norm).all() and np.max(np.abs(np.linalg.norm(norm,axis=1)-1))<.005, 'normal inválida'
            uv=ler_accessor(doc,buf,a['TEXCOORD_0']);assert np.isfinite(uv).all(), 'UV inválida'
            indices=ler_accessor(doc,buf,p['indices']).reshape(-1,3)
            mat=doc['materials'][p['material']]
            if mat.get('extras',{}).get('uv_metrica'):
                assert 'COLOR_0' in a, 'desgaste em vértices ausente'
                cor=ler_accessor(doc,buf,a['COLOR_0']);assert np.isfinite(cor).all(), 'cor de vértice inválida'
                assert np.ptp(cor[:,:3])>0, 'máscara de desgaste uniforme'
                pos=ler_accessor(doc,buf,a['POSITION']);periodo=mat['extras']['periodo_m']
                # Cada triângulo deve preservar a métrica da projeção planar, sem esticar o tile.
                for t in indices:
                    v=pos[t];n=norm[t].mean(0);eixo=int(np.argmax(np.abs(n)))
                    dif_uv=np.diff(uv[t],axis=0)*periodo
                    # Chanfros de 45° podem escolher qualquer uma das projeções empatadas.
                    assert any(np.allclose(np.abs(dif_uv),np.abs(np.diff(v[:,eixos],axis=0)),atol=3e-5) for eixos in ([2,1],[0,1],[0,2])), 'UV métrica fora de escala'
                primitivas_metricas+=1
            else:
                assert uv.min()>-.0001 and uv.max()<1.0001, 'atlas fora de 0–1'
                s,c=sobreposicao_uv(uv,indices);sobrepostos+=s;cobertos+=c
            n_uv+=len(uv)
    assert sobrepostos==0, f'atlas com {sobrepostos} amostras sobrepostas'
    assert not orm_invalido, 'canal metálico do ORM deve ser zero; demais verificações passaram'
    return dict(id=nome,medidas_lap_m=(hi-lo).round(5).tolist(),triangulos=tri,uv_vertices=n_uv,
                uv_sobreposicao_amostras=sobrepostos,uv_amostras_cobertas=cobertos,primitivas_metricas=primitivas_metricas,colisoes=len(cols),status='verificado')


def main():
    saida=[];erros=[]
    for nome in ALVOS:
        try:
            item=auditar(nome);saida.append(item)
            print(f"OK {nome}: {item['medidas_lap_m']}, {item['triangulos']} tri; atlas sem sobreposição; UV métrica intencional quando declarada; PBR e origem válidos")
        except Exception as e:
            print('ERRO',nome,str(e));erros.append(dict(id=nome,erro=str(e)))
    resultado=dict(assets=saida,erros=erros,aprovacao_tecnica='pendente',aprovacao_visual='pendente')
    if '--json' in sys.argv:Path(sys.argv[sys.argv.index('--json')+1]).write_text(json.dumps(resultado,indent=2,ensure_ascii=False)+'\n')
    print(f'{len(saida)}/{len(ALVOS)} verificações passaram; {len(erros)} erro(s).')
    return bool(erros)


if __name__=='__main__':sys.exit(main())
