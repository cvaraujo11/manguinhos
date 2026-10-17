"""Prepara o venv existente e Blender 5.2.2 em paralelo, com tempos reais."""
from concurrent.futures import ThreadPoolExecutor
import json
from pathlib import Path
import subprocess
import tarfile
import time
import urllib.request
import sys
import requests
import hashlib


def ambiente():
    inicio = time.time()
    subprocess.run(['/usr/local/bin/python', '-u', '/content/preparar_colab.py'], check=True)
    return time.time() - inicio


def blender():
    inicio = time.time()
    subprocess.run(['apt-get', 'install', '-y', 'libxi6', 'libxrender1', 'libxkbcommon0', 'libsm6',
                    'libxxf86vm1', 'libxfixes3', 'libgl1', 'libegl1', 'xz-utils'], check=True)
    destino = Path('/content/blender')
    if not (destino / 'blender').exists():
        arquivo = '/content/blender-5.2.2.tar.xz'
        if not Path(arquivo).exists():
            url = 'https://download.blender.org/release/Blender5.2/blender-5.2.2-linux-x64.tar.xz'
            with requests.get(url, headers={'User-Agent': 'Mozilla/5.0'}, stream=True, timeout=90) as r:
                r.raise_for_status()
                with open(arquivo, 'wb') as f:
                    for bloco in r.iter_content(1024*1024): f.write(bloco)
        assert hashlib.sha256(Path(arquivo).read_bytes()).hexdigest() == '84098912789dc450e95697c4184fb8a90acbe5111c2ba4aede3fecb57806a168'
        with tarfile.open(arquivo) as tar:
            tar.extractall('/content', filter='data')
        Path('/content/blender-5.2.2-linux-x64').rename(destino)
        Path(arquivo).unlink()
    subprocess.run([str(destino / 'blender'), '--version'], check=True)
    return time.time() - inicio


if __name__ == '__main__':
    inicio = time.time()
    if '--so-blender' in sys.argv:
        dados = {'blender_s': blender(), 'total_s': time.time()-inicio}
    else:
        with ThreadPoolExecutor(max_workers=2) as pool:
            a, b = pool.submit(ambiente), pool.submit(blender)
            dados = {'ambiente_s': a.result(), 'blender_s': b.result(), 'total_s': time.time() - inicio}
    Path('/content/laboratorio_preparacao.json').write_text(json.dumps(dados, indent=2))
    print('LABORATORIO_PREPARADO', dados, flush=True)
