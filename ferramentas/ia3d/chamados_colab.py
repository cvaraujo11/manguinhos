"""Controle da sessão exclusiva ia3d-argon-lab, sempre com OAuth2 e timeout.

enviar ARQUIVOS...; rodar SCRIPT [--sistema] [--blender] [--args ...]; log SCRIPT;
vigiar --saldo-inicial SALDO (encerra a própria sessão se o gasto atingir 6 CU nesta retomada).
"""
import argparse
import datetime
import json
from pathlib import Path
import re
import subprocess
import tempfile
import time

PASTA = Path(__file__).resolve().parent
PREFIXO = ['colab', '--auth=oauth2']
SESSAO = 'ia3d-argon-lab'


def colab(args, codigo=None, timeout=90):
    p = subprocess.run([*PREFIXO, *args], input=codigo, text=True, capture_output=True, timeout=timeout)
    if p.returncode:
        erro = re.sub(r'https://\S*\?\S*', '[URL de sessão omitida]', p.stdout + '\n' + p.stderr)
        raise RuntimeError(erro[-1800:])
    return p.stdout


def enviar(arquivos):
    for arquivo in arquivos:
        p = Path(arquivo)
        if not p.is_absolute():
            p = PASTA / p
        print(colab(['upload', '-s', SESSAO, str(p), '/content/' + p.name]), flush=True)


def rodar(nome, sistema=False, args=(), blender=False):
    python = '/usr/local/bin/python' if sistema else '/content/ia3d-env/bin/python'
    cmd = ([python, '-u', '/content/' + Path(nome).name, *args] if not blender else
           ['/content/blender/blender', '-b', '--python-exit-code', '1', '--python', '/content/' + Path(nome).name, '--', *args])
    log = '/content/' + Path(nome).stem + '.log'
    codigo = (
        f"import subprocess\n"
        f"p=subprocess.Popen({cmd!r}, stdout=open({log!r}, 'w'), stderr=subprocess.STDOUT, start_new_session=True)\n"
        f"print('JOB_PID', p.pid)\n"
    )
    print(colab(['exec', '-s', SESSAO, '--timeout', '30'], codigo))


def vigiar(saldo_inicial):
    arq = PASTA / 'entradas/chamados_lab/consumo.json'
    arq.parent.mkdir(parents=True, exist_ok=True)
    historico = json.loads(arq.read_text()) if arq.exists() else []
    while True:
        try:
            texto = colab(['usage'], timeout=40)
            saldo = float(re.search(r'Current balance:\s*([\d.]+)', texto)[1])
            gasto = saldo_inicial - saldo
            item = {
                'utc': datetime.datetime.now(datetime.timezone.utc).isoformat(),
                'saldo_CU': saldo,
                'gasto_CU': round(gasto, 4),
            }
            historico.append(item)
            arq.write_text(json.dumps(historico, indent=2))
            print(json.dumps(item), flush=True)
            if gasto >= 6:
                print(colab(['stop', '-s', SESSAO]), flush=True)
                break
            if 'Active assignments: 0' in texto:
                break
        except Exception as erro:
            print(type(erro).__name__, str(erro), flush=True)
        time.sleep(60)


if __name__ == '__main__':
    p = argparse.ArgumentParser()
    sub = p.add_subparsers(dest='acao', required=True)
    e = sub.add_parser('enviar')
    e.add_argument('arquivos', nargs='+')
    r = sub.add_parser('rodar')
    r.add_argument('script')
    r.add_argument('--sistema', action='store_true')
    r.add_argument('--blender', action='store_true')
    r.add_argument('--args', nargs=argparse.REMAINDER, default=[])
    l = sub.add_parser('log')
    l.add_argument('script')
    v = sub.add_parser('vigiar')
    v.add_argument('--saldo-inicial', type=float, required=True)
    a = p.parse_args()
    if a.acao == 'enviar':
        enviar(a.arquivos)
    elif a.acao == 'rodar':
        rodar(a.script, a.sistema, a.args, a.blender)
    elif a.acao == 'log':
        caminho = '/content/' + Path(a.script).stem + '.log'
        with tempfile.TemporaryDirectory() as tmp:
            destino = Path(tmp) / 'log.txt'
            colab(['download', '-s', SESSAO, caminho, str(destino)])
            print(destino.read_text()[-7000:])
    else:
        vigiar(a.saldo_inicial)
