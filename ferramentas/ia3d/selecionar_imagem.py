"""Registra a escolha visual, baixa o PNG e envia as escolhas ao Colab.

python3 ferramentas/ia3d/selecionar_imagem.py mochila 17102426 'Motivo visual'
"""
import json
from pathlib import Path
import subprocess
import sys

PASTA=Path(__file__).resolve().parent


def executar(nome,seed,motivo,extras=None):
    pecas=json.loads((PASTA/'pecas.json').read_text())
    assert nome in pecas
    entradas=PASTA/'entradas'
    entradas.mkdir(exist_ok=True)
    remoto=f'/content/ia3d/{nome}/candidata_{seed}.png'
    local=entradas/f'{nome}.png'
    subprocess.run(['colab','download','-s','ia3d-sol',remoto,str(local)],check=True)
    manifesto=entradas/'prompts.json'
    registros=json.loads(manifesto.read_text()) if manifesto.exists() else {}
    registros[nome]={
        'prompt':pecas[nome]['prompt'],'seed':seed,
        'modelo':'black-forest-labs/FLUX.1-schnell',
        'fonte_pesos':'Niansuh/FLUX.1-schnell',
        'revisao_fonte':'e69accbbbb51bd4722bc6ec9a3a2fa620e7ce7e5',
        'quantizacao_transformador':'NF4 bitsandbytes',
        'passos':4,'guidance_scale':0.0,'resolucao':[768,768],
        'arquivo':remoto,'arquivo_local':f'ferramentas/ia3d/entradas/{nome}.png',
        'motivo_escolha':motivo}
    if extras:
        adicional=json.loads(Path(extras).read_text())[nome]
        assert adicional['seed']==seed
        registros[nome].update(adicional)
        registros[nome]['motivo_escolha']=motivo
    manifesto.write_text(json.dumps(registros,indent=2,ensure_ascii=False))
    subprocess.run(['colab','upload','-s','ia3d-sol',str(manifesto),'/content/ia3d/escolhas.json'],check=True)
    print('ESCOLHIDA',nome,seed)


if __name__=='__main__':
    executar(sys.argv[1],int(sys.argv[2]),sys.argv[3],sys.argv[4] if len(sys.argv)>4 else None)
