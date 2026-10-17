"""Fecha a revisão estrutural da cadeira após a revisão de materiais."""
from pathlib import Path
import subprocess,time
p=Path('/content/revisao_colegio_ok');inicio=time.time()
while not p.exists() or float(p.read_text()) < 1792264242.3161306:
    assert time.time()-inicio<900,'Revisão de materiais não terminou'
    time.sleep(3)
for cmd in [
    ['/usr/local/bin/python','-u','/content/finalizar_grafica_vm_colegio.py','cadeira_escolar'],
    ['/content/blender/blender','-b','--python-exit-code','1','--python','/content/folha_grafica_blender_colegio.py'],
    ['/usr/local/bin/python','-u','/content/empacotar_grafica_colegio.py'],
]:subprocess.run(cmd,check=True)
Path('/content/entrega_final_colegio_ok').write_text(str(time.time()))
print('ENTREGA_FINAL_COLEGIO_OK',flush=True)
