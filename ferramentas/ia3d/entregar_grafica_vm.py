"""Última revisão de arte, folha conjunta e pacote, em sequência verificável."""
import subprocess
from finalizar_grafica_vm import finalizar

subprocess.run(['/usr/local/bin/python','/content/preparar_arte_grafica.py'],check=True)
finalizar(['cadeira_balcao','impressora_multifuncional'])
for cmd in [
    ['/content/blender/blender','-b','--python-exit-code','1','--python','/content/folha_grafica_blender.py'],
    ['/usr/local/bin/python','/content/empacotar_grafica.py'],
]:
    subprocess.run(cmd,check=True)
print('ENTREGA_GRAFICA_OK',flush=True)
