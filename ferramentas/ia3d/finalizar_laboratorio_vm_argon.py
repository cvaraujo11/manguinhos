"""Executa na VM do Colab a preparação do Blender, arte em Pillow, bake/renders do quadro branco e empacotamento."""
import hashlib
import json
from pathlib import Path
import shutil
import subprocess
import sys
import tarfile
import time

RAIZ = Path('/content/saida_argon')


def executar():
    inicio_total = time.time()
    RAIZ.mkdir(parents=True, exist_ok=True)
    (RAIZ / 'logs').mkdir(exist_ok=True)
    (RAIZ / 'entradas').mkdir(exist_ok=True)
    tempos = {}

    # 1. Instalar Blender 5.2.2 LTS se ainda não estiver instalado
    t0 = time.time()
    if not Path('/content/blender/blender').exists():
        subprocess.run([sys.executable, '-u', '/content/preparar_laboratorio_vm.py', '--so-blender'], check=True)
    tempos['preparar_blender_s'] = round(time.time() - t0, 2)

    # 2. Gerar a arte do quadro branco em Pillow na VM
    t0 = time.time()
    subprocess.run([sys.executable, '-u', '/content/preparar_arte_laboratorio_argon.py', '--so-quadro'], check=True)
    tempos['arte_pillow_s'] = round(time.time() - t0, 2)
    shutil.copy2('/content/texturas_laboratorio/quadro.png', RAIZ / 'entradas/quadro.png')

    # 3. Rodar Blender 5.2.2 LTS (Cycles OptiX): geometria, UV otimizado, bake, prévias e vista de 4m
    t0 = time.time()
    cmd = [
        '/content/blender/blender', '-b', '--python-exit-code', '1',
        '--python', '/content/laboratorio_blender_argon.py', '--', 'quadro_branco',
        '--saida', str(RAIZ / 'modelos'),
        '--previas', str(RAIZ / 'previas'),
        '--antigo', '/content/quadro_branco_antigo.glb',
    ]
    log_arq = RAIZ / 'logs/quadro_branco.log'
    with log_arq.open('w') as f:
        p = subprocess.run(cmd, stdout=f, stderr=subprocess.STDOUT, timeout=900)
    tempos['blender_bake_render_s'] = round(time.time() - t0, 2)
    tempos['blender_returncode'] = p.returncode
    if p.returncode != 0:
        print(log_arq.read_text()[-4000:], flush=True)
        raise RuntimeError(f'Blender falhou com código {p.returncode}')

    # 4. Coletar informações do ambiente na VM
    ambiente = {
        'blender_binario_sha256': hashlib.sha256(Path('/content/blender/blender').read_bytes()).hexdigest(),
        'gpu': subprocess.run(
            ['nvidia-smi', '--query-gpu=name,memory.total,driver_version', '--format=csv,noheader'],
            capture_output=True, text=True, check=True
        ).stdout.strip(),
        'blender': subprocess.run(
            ['/content/blender/blender', '--version'],
            capture_output=True, text=True, check=True
        ).stdout.splitlines()[0],
        'python': sys.version.split()[0],
    }
    tempos['total_vm_s'] = round(time.time() - inicio_total, 2)
    (RAIZ / 'tempos_argon.json').write_text(json.dumps({'tempos': tempos, 'ambiente': ambiente}, indent=2, ensure_ascii=False))

    # 5. Empacotar tudo em /content/quadro_argon_entrega.tar.gz
    pacote = Path('/content/quadro_argon_entrega.tar.gz')
    with tarfile.open(pacote, 'w:gz') as tar:
        tar.add(RAIZ, arcname='saida_argon')
    print('FINALIZACAO_ARGON_OK', json.dumps(tempos), 'BYTES', pacote.stat().st_size, flush=True)


if __name__ == '__main__':
    executar()
