"""Envia scripts desta pasta para a sessão ia3d-sede e roda um deles em segundo plano, com log em /content/<nome>.log.

python3 ferramentas/ia3d/lancar_colab_sede.py gerar_imagens_sede.py [--python sistema|ambiente] [--extra arquivo ...] [--args arg ...]
Dependências conhecidas são enviadas junto; --extra acrescenta outras (nome relativo a esta pasta ou caminho absoluto).
"""
from pathlib import Path
import subprocess
import sys

PASTA = Path(__file__).resolve().parent
SESSAO = 'ia3d-sede'
DEPENDENCIAS = {
    'gerar_imagens_sede.py': ['pecas.json', 'gerar_imagens.py', 'moveis_sede.json'],
    'gerar_extras_sede.py': ['pecas.json', 'gerar_imagens.py', 'extras_sede.json'],
    'lote_3d.py': ['gerar_3d.py'],
    'repetir_3d.py': ['gerar_3d.py'],
}


def enviar(arquivo):
    origem = Path(arquivo) if Path(arquivo).is_absolute() else PASTA / arquivo
    subprocess.run(['colab', 'upload', '-s', SESSAO, str(origem), '/content/' + origem.name], check=True)


if __name__ == '__main__':
    argumentos = sys.argv[1:]
    nome = Path(argumentos.pop(0)).name
    python = '/content/ia3d-env/bin/python'
    extras = []
    resto = []
    while argumentos:
        a = argumentos.pop(0)
        if a == '--python':
            python = {'sistema': '/usr/local/bin/python', 'ambiente': python}[argumentos.pop(0)]
        elif a == '--extra':
            extras.append(argumentos.pop(0))
        elif a == '--args':
            resto, argumentos = argumentos, []
    for arquivo in [*DEPENDENCIAS.get(nome, []), *extras, nome]:
        enviar(arquivo)
    codigo = (f"import subprocess\np=subprocess.Popen({[python, '-u', '/content/' + nome, *resto]!r},"
              f"stdout=open('/content/{Path(nome).stem}.log','w'),stderr=subprocess.STDOUT,start_new_session=True)\nprint('JOB_PID',p.pid)\n")
    subprocess.run(['colab', 'exec', '-s', SESSAO, '--timeout', '30'], input=codigo, text=True, check=True)
