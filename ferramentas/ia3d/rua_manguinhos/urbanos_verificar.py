"""Verificações adicionais C: normais, UVs, PBR explícito e alfa da copa."""
import json
from pathlib import Path
import sys
import numpy as np

REPO=Path(__file__).resolve().parents[3]
sys.path.insert(0,str(REPO/'ferramentas/ia3d'))
import verificar_prontidao as vp

IDS=['rua_arvore_calcada','rua_vaso_espada','rua_conteiner_lixo','rua_conjunto_bar','rua_engradados','rua_touceira_mato','rua_touceira_mato_b']


def conferir(nome):
    p=REPO/f'game/assets/modelos/ia/rua_manguinhos/{nome}.glb'
    doc,buf,pasta=vp.ler_glb(p)
    assert all(np.allclose(vp.escala_no(doc['nodes'][n]),1) for n in vp.nos_raiz(doc)), 'Escala raiz'
    normais=0;degenerados=0;tri_visuais=0;pontos=[];copa=[];madeira=[]
    matrizes={}
    def visitar(indice,pai):
        mundo=pai@vp.matriz(doc['nodes'][indice]);matrizes[indice]=mundo
        for filho in doc['nodes'][indice].get('children',[]):visitar(filho,mundo)
    for raiz in vp.nos_raiz(doc):visitar(raiz,np.eye(4))
    for indice,no in enumerate(doc['nodes']):
        if 'mesh' not in no or no.get('name','').endswith(('-colonly','-convcolonly')):continue
        for prim in doc['meshes'][no['mesh']]['primitives']:
            at=prim['attributes']
            pos=vp.ler_accessor(doc,buf,at['POSITION']).astype(float)
            pos=(np.c_[pos,np.ones(len(pos))]@matrizes[indice].T)[:,:3];pontos.append(pos)
            ids=vp.ler_accessor(doc,buf,prim['indices']).ravel() if 'indices' in prim else np.arange(len(pos))
            assert prim.get('mode',4)==4
            t=pos[ids.reshape(-1,3)];tri_visuais+=len(t)
            degenerados+=int((np.linalg.norm(np.cross(t[:,1]-t[:,0],t[:,2]-t[:,0]),axis=1)<=1e-9).sum())
            material=doc['materials'][prim['material']]['name']
            if 'alpha_scissor' in material:copa.append(pos)
            if 'Casca_oiti' in material:madeira.append(pos)
            assert 'NORMAL' in at and 'TEXCOORD_0' in at,(nome,'Normal ou UV ausente')
            n=vp.ler_accessor(doc,buf,at['NORMAL'])
            assert np.isfinite(n).all() and np.allclose(np.linalg.norm(n,axis=1),1,atol=.002),(nome,'Normais inválidas')
            uv=vp.ler_accessor(doc,buf,at['TEXCOORD_0'])
            assert np.isfinite(uv).all(),(nome,'UV inválido')
            normais+=len(n)
    for mat in doc.get('materials',[]):
        pbr=mat['pbrMetallicRoughness']
        assert 'metallicFactor' in pbr and 'roughnessFactor' in pbr,(nome,'PBR implícito')
        assert pbr['metallicFactor']==0 and 0<pbr['roughnessFactor']<=1
    tamanhos,erros=vp.checar_texturas(doc,buf,pasta)
    assert not erros and tamanhos and all(t==[1024,1024] for t in tamanhos),(nome,tamanhos,erros)
    if nome=='rua_arvore_calcada':
        folhas=next(m for m in doc['materials'] if 'alpha_scissor' in m['name'])
        assert folhas['alphaMode']=='MASK' and folhas['alphaCutoff']==.5 and folhas['doubleSided']
        assert sum('colonly' in n.get('name','') for n in doc['nodes'])==2
        v=np.concatenate(pontos);dim=v.max(axis=0)-v.min(axis=0)
        assert np.allclose(dim,[4.8,5.6,4.8],atol=.001),(nome,'Envelope',dim)
        assert np.concatenate(copa)[:,1].min()>=2.3,(nome,'Copa baixa')
        v=np.concatenate(madeira);faixa=v[(v[:,1]>.30)&(v[:,1]<2.3)]
        assert np.linalg.norm(faixa[:,[0,2]],axis=1).max()<.31,(nome,'Galhos invadem passagem')
    if nome in ('rua_engradados','rua_conjunto_bar'):
        assert degenerados==0,(nome,'Triângulos degenerados',degenerados)
    if nome=='rua_engradados':
        assert tri_visuais+12<=5000,(nome,tri_visuais)
        garrafa=next(m for m in doc['materials'] if 'ambar' in m['name'])
        assert garrafa.get('alphaMode','OPAQUE')=='OPAQUE'
        assert 'KHR_materials_transmission' not in garrafa.get('extensions',{})
        assert garrafa['pbrMetallicRoughness']['roughnessFactor']>=.6
    medida=vp.medir(p,9999,1024)
    assert medida['status']=='ok',(nome,medida)
    return dict(id=nome,status='ok',normais_unitarias=normais,texturas_1024=len(tamanhos),triangulos=medida['triangulos'],triangulos_visuais=tri_visuais,triangulos_degenerados=degenerados,
                pbr_explicito=True,alfa_mask=nome=='rua_arvore_calcada',aprovacao_tecnica='pendente',aprovacao_visual='pendente')


if __name__=='__main__':
    for nome in IDS:
        print(json.dumps(conferir(nome),ensure_ascii=False))
    print('CONTRATO_C_OK: 7 GLBs; normais, UVs, PBR, escala, origem, texturas e alfa. Aprovações pendentes.')
