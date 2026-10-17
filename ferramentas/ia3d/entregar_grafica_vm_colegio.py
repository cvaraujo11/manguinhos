"""Fila de entrega; cada etapa exige sucesso real, com log exclusivo desta leva."""
import subprocess
for cmd in [
    ['/usr/local/bin/python','-u','/content/compor_cartazes_colegio.py'],
    ['/usr/local/bin/python','-u','/content/finalizar_grafica_vm_colegio.py'],
    ['/content/blender/blender','-b','--python-exit-code','1','--python','/content/folha_grafica_blender_colegio.py'],
    ['/usr/local/bin/python','-u','/content/empacotar_grafica_colegio.py'],
]:
    print('ETAPA_COLEGIO',cmd[-1],flush=True);subprocess.run(cmd,check=True)
print('ENTREGA_COLEGIO_OK',flush=True)
