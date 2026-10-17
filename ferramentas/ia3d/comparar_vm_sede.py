"""Roda na VM (Python do sistema): gera a comparação lado a lado com o Kenney de cada peça de /content/saida_sede/modelos.

python3 /content/comparar_vm_sede.py [peça ...]
Kenney em /content/kenney/<nome>.glb; escalas de moveis_sede.json; saída em /content/saida_sede/comparacoes.
"""
import json
import subprocess
import sys
from pathlib import Path

RAIZ = Path('/content/saida_sede')
SAIDA = RAIZ / 'comparacoes'
SAIDA.mkdir(parents=True, exist_ok=True)
PECAS = json.loads(Path('/content/moveis_sede.json').read_text())['pecas']

if __name__ == '__main__':
    so = sys.argv[1:]
    for nome, p in PECAS.items():
        novo = RAIZ / 'modelos' / f'{nome}.glb'
        if (so and nome not in so) or not novo.exists():
            continue
        kenney = f"/content/kenney/{p['substitui']}"
        cmd = ['/content/blender/blender', '-b', '--python-exit-code', '1', '--python', '/content/comparar_sede.py', '--', nome, kenney,
               str(p['escala_colocar']), str(novo), str(SAIDA / f'{nome}_comparacao'), '--gpu']
        r = subprocess.run(cmd, capture_output=True, text=True)
        print('COMPARADO', nome, r.returncode, flush=True)
        if r.returncode:
            print(r.stdout[-800:], r.stderr[-400:], flush=True)
    (SAIDA / 'ok').write_text('1')
