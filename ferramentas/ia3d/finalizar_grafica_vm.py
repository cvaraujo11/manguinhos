"""Finaliza as peças escolhidas na VM e preserva logs por peça (falha não é sucesso)."""
import json
from pathlib import Path
import subprocess
import sys
import time

RAIZ = Path('/content/saida_grafica')


def finalizar(nomes):
    cfg = json.loads(Path('/content/grafica.json').read_text())['pecas']
    RAIZ.mkdir(exist_ok=True)
    (RAIZ/'logs').mkdir(exist_ok=True)
    arq = RAIZ/'tempos.json'
    tempos = json.loads(arq.read_text()) if arq.exists() else {}
    for nome in nomes or cfg.keys():
        c = cfg[nome]
        cmd = ['/content/blender/blender', '-b', '--python-exit-code', '1', '--python',
               '/content/grafica_blender.py', '--', nome]
        if c.get('entrada_trellis'):
            cmd += ['--entrada', c['entrada_trellis'], '--giro', str(c.get('giro_blender', 0))]
        inicio = time.time()
        with (RAIZ/'logs'/f'{nome}.log').open('w') as f:
            p = subprocess.run(cmd, stdout=f, stderr=subprocess.STDOUT, timeout=900)
        # Outra finalização pode ter concluído enquanto esta peça era assada.
        tempos = json.loads(arq.read_text()) if arq.exists() else {}
        tempos[nome] = {'segundos': round(time.time()-inicio, 2), 'codigo': p.returncode}
        arq.write_text(json.dumps(tempos, indent=2))
        print('PECA_FINALIZADA', nome, tempos[nome], flush=True)
    assert all(tempos[n]['codigo'] == 0 for n in nomes or cfg.keys()), 'Alguma peça falhou: leia os logs'
    print('FINALIZACAO_OK', flush=True)


if __name__ == '__main__':
    nomes = sys.argv[1:]
    for flag, marcador in [('--aguardar-3d','lote_3d_ok'), ('--aguardar-repeticoes','repeticoes_ok')]:
        if flag in nomes:
            nomes.remove(flag)
            inicio = time.time()
            while not Path('/content/ia3d',marcador).exists():
                assert time.time()-inicio < 1800, 'O lote TRELLIS não terminou em 30 minutos'
                time.sleep(3)
    finalizar(nomes)
