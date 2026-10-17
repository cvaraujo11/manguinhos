"""Roda na VM do Colab (Python do sistema): constroi/finaliza os 9 moveis com o Blender de /content/blender (Cycles GPU)
e monta as comparacoes com o Kenney.

python3 /content/finalizar_moveis_vm.py [--so-comparar] [peca ...]
Entradas: /content/moveis_quarto.json, /content/texturas_moveis/*.png, /content/kenney/*.glb, TRELLIS em /content/ia3d/<peca>/original_<n>.glb
Saida: /content/saida_moveis/{modelos,previas,tempos.json}
"""
import json
import subprocess
import sys
import time
from pathlib import Path

BLENDER = '/content/blender/blender'
RAIZ = Path('/content/saida_moveis')
MODELOS, PREVIAS, TMP = RAIZ / 'modelos', RAIZ / 'previas', RAIZ / 'tmp'
for p in (MODELOS, PREVIAS, TMP):
    p.mkdir(parents=True, exist_ok=True)
CFG = json.loads(Path('/content/moveis_quarto.json').read_text())


def rodar(nome, etapa, cmd):
    inicio = time.time()
    with (TMP / f'{nome}_{etapa}.log').open('w') as f:
        r = subprocess.run(cmd, stdout=f, stderr=subprocess.STDOUT)
    t = json.loads((RAIZ / 'tempos.json').read_text()) if (RAIZ / 'tempos.json').exists() else {}
    t[f'{nome}_{etapa}'] = {'segundos': round(time.time() - inicio, 1), 'codigo': r.returncode}
    (RAIZ / 'tempos.json').write_text(json.dumps(t, indent=2))
    print('FINALIZADO_VM', nome, etapa, t[f'{nome}_{etapa}'], flush=True)
    return r.returncode


def executar(pecas, so_comparar=False):
    for nome in pecas:
        c = CFG[nome]
        alvo = ','.join(str(x) for x in c['alvo_largura_altura_profundidade_m'])
        escala = ','.join(str(x) for x in c['kenney_escala_no_tscn_godot'])
        kenney = f"/content/kenney/{c['substitui']}"
        if c['metodo'].startswith('procedural'):
            if not so_comparar:
                rodar(nome, 'construir', [BLENDER, '-b', '--python-exit-code', '1', '--python', '/content/moveis_blender.py', '--',
                      nome, '--texturas', '/content/texturas_moveis', '--saida', str(MODELOS), '--previas', str(PREVIAS), '--alvo', alvo, '--previas-gpu'])
            novos = [MODELOS / f'{nome}.glb']
        else:
            a = c['trellis']
            h = c['alvo_largura_altura_profundidade_m'][1]
            cmd = [BLENDER, '-b', '--python-exit-code', '1', '--python', '/content/finalizar_blender.py', '--',
                   a['entrada'], nome, '--altura', str(h), '--giro', str(a.get('giro', 0)), '--faces', str(a.get('faces', 9000)),
                   '--alvo-lap', alvo, '--textura-px', str(a.get('textura_px', 2048)), '--saida', str(MODELOS), '--previas', str(PREVIAS),
                   '--brutos', str(TMP), '--previas-gpu']
            if a.get('cortar_base'):
                cmd += ['--cortar-base', str(a['cortar_base'])]
            if not so_comparar:
                rodar(nome, 'finalizar', cmd)
            novos = [MODELOS / f'{nome}.glb', MODELOS / f'{nome}_estilizada.glb']
        for novo in novos:
            sufixo = '_estilizada' if novo.stem.endswith('_estilizada') else ''
            rodar(nome + sufixo, 'comparar', [BLENDER, '-b', '--python-exit-code', '1', '--python', '/content/comparar_kenney.py', '--',
                  kenney, str(novo), str(PREVIAS / f'{nome}{sufixo}_comparacao'), '--escala', escala, '--previas-gpu'])
    (RAIZ / 'finalizar_moveis_ok').write_text(str(time.time()))


if __name__ == '__main__':
    args = [a for a in sys.argv[1:] if not a.startswith('--')]
    executar(args or [k for k in CFG if not k.startswith('_')], '--so-comparar' in sys.argv)
