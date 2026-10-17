"""Fila inicial: espera o preparador, cria arte, gera candidatas e nove procedurais."""
from pathlib import Path
import subprocess
import time

inicio=time.time()
while not Path('/content/laboratorio_preparacao.json').exists():
    assert time.time()-inicio<1200, 'Preparação excedeu 20 minutos; conferir log'
    time.sleep(3)
for cmd in [
    ['/usr/local/bin/python','/content/preparar_arte_grafica.py'],
    ['/content/ia3d-env/bin/python','-u','/content/gerar_imagens_grafica.py'],
    ['/usr/local/bin/python','-u','/content/finalizar_grafica_vm.py',
     'balcao_atendimento','impressora_multifuncional','guilhotina_papel',
     'encadernadora_espiral','plastificadora','estante_resmas','maquininha_cartao',
     'cartaz_precos','samambaia_vaso'],
]:
    subprocess.run(cmd,check=True)
print('PROCEDURAIS_OK',flush=True)
