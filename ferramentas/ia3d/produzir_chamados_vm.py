"""Fila inicial na VM: espera o preparador, gera imagens FLUX, prepara arte Pillow e finaliza as 6 peças procedurais."""
from pathlib import Path
import subprocess
import time

inicio = time.time()
while not Path('/content/laboratorio_preparacao.json').exists():
    assert time.time() - inicio < 1200, 'Preparação excedeu 20 minutos; conferir log'
    time.sleep(3)

for cmd in [
    ['/content/ia3d-env/bin/python', '-u', '/content/gerar_imagens_chamados.py'],
    ['/usr/local/bin/python', '-u', '/content/preparar_arte_chamados.py', '17107002'],
    [
        '/usr/local/bin/python', '-u', '/content/finalizar_chamados_vm.py',
        'ponto_acesso_teto', 'projetor_teto', 'tela_projecao',
        'caixa_ferramentas', 'caixa_cabo_rede', 'hd_sata_avulso',
    ],
]:
    subprocess.run(cmd, check=True)

print('PROCEDURAIS_CHAMADOS_OK', flush=True)
