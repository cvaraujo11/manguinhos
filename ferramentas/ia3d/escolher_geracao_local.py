"""Escolhe uma das duas reconstruções preservadas no pacote bruto, sem usar GPU.

python3 ferramentas/ia3d/escolher_geracao_local.py gabinete_bege 1 'Motivo visual'
"""
from pathlib import Path
import json
import shutil
import sys

PASTA=Path(__file__).resolve().parent

if __name__=='__main__':
    nome=sys.argv[1];tentativa=int(sys.argv[2]);motivo=sys.argv[3]
    assert tentativa in [0,1]
    bruto=Path('/tmp/ia3d-bruto/rodada/ia3d')/nome
    geracao=bruto/f'geracao_{tentativa}.json'
    registro=json.loads(geracao.read_text())
    manifesto=PASTA/'entradas/prompts.json'
    escolhas=json.loads(manifesto.read_text())
    escolhas[nome]=registro['entrada']
    escolhas[nome]['motivo_escolha']=motivo
    manifesto.write_text(json.dumps(escolhas,indent=2,ensure_ascii=False))
    shutil.copyfile(bruto/Path(registro['entrada']['arquivo']).name,PASTA/f'entradas/{nome}.png')
    shutil.copyfile(geracao,PASTA/f'previas/{nome}_geracao.json')
    caminho=PASTA/'ajustes_finais.json'
    ajustes=json.loads(caminho.read_text());ajustes[nome]['tentativa']=tentativa
    caminho.write_text(json.dumps(ajustes,indent=2,ensure_ascii=False))
    print('GERACAO_ESCOLHIDA',nome,tentativa)
