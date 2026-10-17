"""Corrige o corte do punho após a primeira fila; refaz folhas e pacote."""
import subprocess,time
from pathlib import Path
p=Path('/content/colegio_entrega.tar.gz');inicio=time.time()
while not p.exists():
    assert time.time()-inicio<1200,'A fila inicial não terminou em 20 minutos'
    time.sleep(3)
if not Path('/content/revisao_colegio_ok').exists():time.sleep(10)
for cmd in [
    ['/usr/local/bin/python','-u','/content/compor_cartazes_colegio.py'],
    ['/usr/local/bin/python','-u','/content/finalizar_grafica_vm_colegio.py','poster_banda_punk','carteira_formica','quadro_verde','mesa_professor_madeira','armario_madeira_antigo'],
    ['/content/blender/blender','-b','--python-exit-code','1','--python','/content/folha_grafica_blender_colegio.py'],
    ['/usr/local/bin/python','-u','/content/empacotar_grafica_colegio.py'],
]:subprocess.run(cmd,check=True)
Path('/content/revisao_colegio_ok').write_text(str(time.time()))
print('REVISAO_COLEGIO_OK',flush=True)
