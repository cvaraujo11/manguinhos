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
    normais=0
    for no in doc['nodes']:
        if 'mesh' not in no or no.get('name','').endswith(('-colonly','-convcolonly')):continue
        for prim in doc['meshes'][no['mesh']]['primitives']:
            at=prim['attributes']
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
    medida=vp.medir(p,9999,1024)
    assert medida['status']=='ok',(nome,medida)
    return dict(id=nome,status='ok',normais_unitarias=normais,texturas_1024=len(tamanhos),triangulos=medida['triangulos'],
                pbr_explicito=True,alfa_mask=nome=='rua_arvore_calcada',aprovacao_tecnica='pendente',aprovacao_visual='pendente')


if __name__=='__main__':
    for nome in IDS:
        print(json.dumps(conferir(nome),ensure_ascii=False))
    print('CONTRATO_C_OK: 7 GLBs; normais, UVs, PBR, escala, origem, texturas e alfa. Aprovações pendentes.')
