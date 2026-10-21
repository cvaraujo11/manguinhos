"""Compara o contrato integrado e registra a economia geométrica final de B."""
import json
from pathlib import Path
import numpy as np
from arq_rodada3 import estado
from arq_auditar_glb import ler_glb,ler_accessor,PASTA
BASE=Path.home()/'rua_poc/relatorios'
ALTERADOS={'rua_casa_a','rua_casa_b','rua_casa_c_comercio','rua_muro_modulo','rua_muro_modulo_b','rua_muro_pilar','rua_pavimento_trecho','rua_pavimento_trecho_b'}
NOVOS={'rua_muro_modulo_c':'rua_muro_modulo','rua_muro_modulo_d':'rua_muro_modulo','rua_muro_pilar_b':'rua_muro_pilar'}


def visuais(caminho):
    d,b,_=ler_glb(caminho);cols={n['mesh'] for n in d['nodes'] if 'mesh' in n and n.get('name','').endswith(('-colonly','-convcolonly'))}
    return sum(len(ler_accessor(d,b,p['indices']))//3 for i,m in enumerate(d['meshes']) if i not in cols for p in m['primitives'])


def conferir():
    base=json.loads((BASE/'B_final_base.json').read_text());saida=[]
    for nome,antigo in base.items():
        novo=estado(nome)
        assert np.allclose(antigo['limites'],novo['limites'],atol=2e-6,rtol=0),(nome,'limites')
        assert antigo['colisoes']==json.loads(json.dumps(novo['colisoes'])),(nome,'colisões')
        assert antigo['raizes']==novo['raizes'],(nome,'raiz')
        if nome not in ALTERADOS:assert antigo['sha256']==novo['sha256'],(nome,'fora do escopo')
        saida.append(dict(id=nome,contrato_preservado=True,sha256=novo['sha256'],triangulos_visuais=visuais(PASTA/(nome+'.glb'))))
    for nome,origem in NOVOS.items():
        novo=estado(nome);antigo=base[origem]
        assert np.allclose(antigo['limites'],novo['limites'],atol=2e-6,rtol=0),(nome,'limites')
        assert antigo['colisoes']==json.loads(json.dumps(novo['colisoes'])),(nome,'colisões')
        assert antigo['raizes']==novo['raizes'],(nome,'raiz')
        saida.append(dict(id=nome,contrato_preservado=True,sha256=novo['sha256'],triangulos_visuais=visuais(PASTA/(nome+'.glb'))))
    deltas=[]
    for nome in ('rua_muro_modulo','rua_muro_modulo_b','rua_muro_modulo_c','rua_muro_modulo_d'):
        antes=visuais(BASE/'B_final_base_glbs'/('rua_muro_modulo_b.glb' if nome.endswith('_b') else 'rua_muro_modulo.glb'))
        depois=visuais(PASTA/(nome+'.glb'));assert depois<=800,(nome,depois)
        deltas.append(dict(id=nome,antes=antes,depois=depois,economia=antes-depois,reducao_percentual=round((antes-depois)*100/antes,2)))
        print('DELTA_MURO',nome,antes,'->',depois,'tri visuais;',deltas[-1]['reducao_percentual'],'%')
    resultado=dict(contratos=saida,deltas_muros=deltas,glbs_anteriores_preservados=len(base),novos=len(NOVOS),glbs_inalterados=len(base)-len(ALTERADOS))
    (BASE/'B_final_contrato.json').write_text(json.dumps(resultado,indent=2,ensure_ascii=False)+'\n')
    print('CONTRATOS_OK',len(base),'existentes +',len(NOVOS),'novos;',len(base)-len(ALTERADOS),'GLBs intactos em SHA-256')


if __name__=='__main__':conferir()
