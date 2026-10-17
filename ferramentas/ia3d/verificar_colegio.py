"""Valida os dez GLB com hierarquia, UV, normais e contratos específicos.
A aprovação técnica é independente da avaliação visual em colegio.json.
"""
import json,io
from pathlib import Path
import numpy as np
from PIL import Image
import verificar_prontidao as v
P=Path(__file__).resolve().parent;REPO=P.parents[1]

def verificar(nome,c):
    arq=REPO/'game/assets/modelos/ia'/c['pasta']/f'{nome}.glb'
    doc,buf,pasta=v.ler_glb(arq);tri,pts,_,usados=v.percorrer(doc,buf,v.nos_raiz(doc))
    assert np.isfinite(pts).all() and 0<tri<=c['limite_triangulos'],tri
    mn,mx=pts.min(0),pts.max(0);dim=mx-mn
    assert np.allclose(dim,c['alvo_m_LxAxP'],atol=1e-5),dim
    if c['origem']=='base':orig=[(mn[0]+mx[0])/2,mn[1],(mn[2]+mx[2])/2]
    else:orig=[(mn[0]+mx[0])/2,(mn[1]+mx[1])/2,mn[2]]
    assert np.max(np.abs(orig))<1e-5,(mn,mx,orig)
    for no in doc['nodes']:assert np.allclose(v.escala_no(no),1,atol=1e-6),'Escala de nó diferente de 1'
    degenerados=0;normais_frente=0
    for m in doc['meshes']:
        for pr in m['primitives']:
            a=pr['attributes'];assert pr.get('mode',4)==4 and 'NORMAL'in a and 'TEXCOORD_0'in a
            pos=v.ler_accessor(doc,buf,a['POSITION']);nor=v.ler_accessor(doc,buf,a['NORMAL']);uv=v.ler_accessor(doc,buf,a['TEXCOORD_0'])
            assert np.isfinite(nor).all() and np.isfinite(uv).all()
            assert np.allclose(np.linalg.norm(nor,axis=1),1,atol=.002),'Normais não unitárias'
            inds=v.ler_accessor(doc,buf,pr['indices']).reshape(-1);assert inds.min()>=0 and inds.max()<len(pos)
            t=pos[inds.reshape(-1,3)];cross=np.cross(t[:,1]-t[:,0],t[:,2]-t[:,0]);areas=np.linalg.norm(cross,axis=1)
            degenerados+=int((areas<1e-12).sum());normais_frente+=int((nor[:,2]>.8).sum())
            mat=doc['materials'][pr['material']];pbr=mat['pbrMetallicRoughness'];assert pbr.get('metallicFactor',1)==0 and 'baseColorTexture'in pbr
    assert degenerados==0,degenerados
    if c['origem']=='parede' or c['pasta']=='quarto':assert normais_frente>0,'Sem face voltada para +Z'
    tamanhos,erros=v.checar_texturas(doc,buf,pasta);assert tamanhos and not erros
    for t in tamanhos:assert max(t)<=c['textura_px'],t
    for im in doc['images']:assert 'bufferView'in im,'Textura não embutida'
    assert not doc.get('animations') and not doc.get('cameras')
    if c.get('substitui'):
        od,ob,_=v.ler_glb(arq.with_name(c['substitui']+'.glb'));_,op,*_=v.percorrer(od,ob,v.nos_raiz(od))
        antigo=(op.max(0)-op.min(0)).round(6).tolist()
    else:antigo=None
    return dict(ok=True,triangulos=tri,medidas_LxAxP_m=dim.round(6).tolist(),alvo_LxAxP_m=c['alvo_m_LxAxP'],minimo_gltf=mn.round(7).tolist(),maximo_gltf=mx.round(7).tolist(),origem=c['origem'],texturas_px=tamanhos,metallic=0,escala_nos=1,triangulos_degenerados=degenerados,medidas_antigo_m=antigo)

def main():
    cfg=json.loads((P/'colegio.json').read_text());res={};falhas={}
    for n,c in cfg['pecas'].items():
        try:res[n]=verificar(n,c);print(n,res[n]['triangulos'],res[n]['medidas_LxAxP_m'],'OK')
        except Exception as e:falhas[n]=str(e) or type(e).__name__;print(n,'REPROVADO',falhas[n])
    dest=P/'previas/colegio/verificacao.json';dest.parent.mkdir(parents=True,exist_ok=True);dest.write_text(json.dumps({'pecas':res,'falhas':falhas,'aprovadas':len(res)},indent=2,ensure_ascii=False))
    return int(bool(falhas) or len(res)!=10)

if __name__=='__main__':raise SystemExit(main())
