"""Fila de candidatas: preparação, geração FLUX; nenhuma escolha automática."""
from pathlib import Path
import subprocess,time
inicio=time.time()
while not Path('/content/colegio_preparacao.json').exists():
    assert time.time()-inicio<1200,'Preparação excedeu 20 minutos'
    time.sleep(3)
subprocess.run(['/content/ia3d-env/bin/python','-u','/content/gerar_imagens_colegio.py'],check=True)
print('CANDIDATAS_COLEGIO_OK',flush=True)
