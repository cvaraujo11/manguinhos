"""Roda na VM do Colab (Python do sistema): finaliza o lote com o Blender de /content/blender, Cycles na GPU.

python3 /content/finalizar_vm.py /content/ajustes_quarto.json
Cada item de ajustes: {"tipo":"objeto"|"quadro"|"poster"|"bandeira", ...}. Tempos em /content/saida_quarto/tempos.json.
Saída: /content/saida_quarto/modelos (GLB) e /content/saida_quarto/previas (PNG + dados.json).
"""
import json
import subprocess
import sys
import time
from pathlib import Path

BLENDER = '/content/blender/blender'
RAIZ = Path('/content/saida_quarto')
MODELOS, PREVIAS, TMP = RAIZ / 'modelos', RAIZ / 'previas', RAIZ / 'tmp'
for p in (MODELOS, PREVIAS, TMP):
    p.mkdir(parents=True, exist_ok=True)


def executar(ajustes):
    tempos = json.loads((RAIZ / 'tempos.json').read_text()) if (RAIZ / 'tempos.json').exists() else {}
    for nome, a in ajustes.items():
        inicio = time.time()
        if a['tipo'] == 'objeto':
            cmd = [BLENDER, '-b', '--python-exit-code', '1', '--python', '/content/finalizar_blender.py', '--',
                   a['entrada'], nome, '--altura', str(a['altura']), '--giro', str(a['giro']), '--faces', str(a['faces']),
                   '--cortar-base', str(a.get('cortar_base', 0)), '--saida', str(MODELOS), '--previas', str(PREVIAS),
                   '--brutos', str(TMP), '--previas-gpu']
            if a.get('escala_eixo'):
                cmd += ['--escala-eixo', a['escala_eixo']]
            if a.get('altura_final'):
                cmd += ['--altura-final', str(a['altura_final'])]
            if a.get('antenas_roteador'):
                cmd += ['--antenas-roteador', str(a['antenas_roteador'])]
            if a.get('cor_uniforme'):
                cmd += ['--cor-uniforme', a['cor_uniforme']]
        elif a['tipo'] == 'procedural_ventilador':
            cmd = [BLENDER, '-b', '--python-exit-code', '1', '--python', '/content/ventilador_procedural.py', '--',
                   '--saida', str(MODELOS), '--previas', str(PREVIAS), '--previas-gpu']
        else:
            cmd = [BLENDER, '-b', '--python-exit-code', '1', '--python', '/content/pecas_parede_blender.py', '--',
                   nome, a['imagem'], '--tipo', a['tipo'], '--largura', str(a['largura']), '--altura', str(a['altura']),
                   '--saida', str(MODELOS), '--previas', str(PREVIAS), '--previas-gpu', '--textura', str(a.get('textura', 2048))]
            if a.get('jpeg'):
                cmd.append('--jpeg')
            if a.get('moldura'):
                cmd += ['--moldura', str(a['moldura'])]
        with (TMP / f'{nome}.log').open('w') as f:
            r = subprocess.run(cmd, stdout=f, stderr=subprocess.STDOUT)
        tempos[nome] = {'segundos': round(time.time() - inicio, 1), 'codigo': r.returncode}
        (RAIZ / 'tempos.json').write_text(json.dumps(tempos, indent=2))
        print('FINALIZADO_VM', nome, tempos[nome], flush=True)
    (RAIZ / 'finalizar_ok').write_text(str(time.time()))


if __name__ == '__main__':
    executar(json.loads(Path(sys.argv[1]).read_text()))
