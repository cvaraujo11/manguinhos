"""Roda na VM (Python do sistema): finaliza as peças da sede com o Blender de /content/blender, Cycles na GPU.

python3 /content/finalizar_vm_sede.py /content/ajustes_sede.json [peça ...]
Itens de ajustes: {"tipo":"trellis", "entrada", "altura", "giro", "faces", "alvo":[L,A,P], ...} ou {"tipo":"procedural", "res":2048}.
Saída: /content/saida_sede/{modelos,previas,tempos.json}.
"""
import json
import subprocess
import sys
import time
from pathlib import Path

BLENDER = '/content/blender/blender'
RAIZ = Path('/content/saida_sede')
MODELOS, PREVIAS, TMP = RAIZ / 'modelos', RAIZ / 'previas', RAIZ / 'tmp'
for p in (MODELOS, PREVIAS, TMP):
    p.mkdir(parents=True, exist_ok=True)


def executar(ajustes, so=None):
    arq = RAIZ / 'tempos.json'
    tempos = json.loads(arq.read_text()) if arq.exists() else {}
    for nome, a in ajustes.items():
        if so and nome not in so:
            continue
        inicio = time.time()
        if a['tipo'] == 'trellis':
            cmd = [BLENDER, '-b', '--python-exit-code', '1', '--python', '/content/finalizar_blender_sede.py', '--',
                   a['entrada'], nome, '--altura', str(a['altura']), '--giro', str(a['giro']), '--faces', str(a['faces']),
                   '--cortar-base', str(a.get('cortar_base', 0)), '--saida', str(MODELOS), '--previas', str(PREVIAS),
                   '--brutos', str(TMP), '--previas-gpu']
            if a.get('alvo'):
                cmd += ['--alvo', *map(str, a['alvo'])]
            if a.get('alargar_base'):
                cmd += ['--alargar-base', str(a['alargar_base'])]
            if a.get('cor_uniforme'):
                cmd += ['--cor-uniforme', a['cor_uniforme']]
        else:
            cmd = [BLENDER, '-b', '--python-exit-code', '1', '--python', '/content/moveis_sede_blender.py', '--', nome,
                   '--config', '/content/moveis_sede.json', '--texturas', '/content/texturas', '--saida', str(MODELOS),
                   '--previas', str(PREVIAS), '--res', str(a.get('res', 1024)), '--amostras', str(a.get('amostras', 48)), '--gpu']
        with (TMP / f'{nome}.log').open('w') as f:
            r = subprocess.run(cmd, stdout=f, stderr=subprocess.STDOUT)
        tempos[nome] = {'segundos': round(time.time() - inicio, 1), 'codigo': r.returncode}
        arq.write_text(json.dumps(tempos, indent=2))
        print('FINALIZADO_VM', nome, tempos[nome], flush=True)
    (RAIZ / 'finalizar_ok').write_text(str(time.time()))


if __name__ == '__main__':
    executar(json.loads(Path(sys.argv[1]).read_text()), sys.argv[2:] or None)
