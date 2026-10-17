"""Prévia temporária de quatro lados, para decidir a frente antes de exportar.

blender -b --python inspecionar_orientacao.py -- bruto.glb nome [fração_de_corte]
O painel fica em /tmp/ia3d-bruto/<nome>_orientacoes.png.
"""
from pathlib import Path
import math
import subprocess
import sys
import bpy

sys.path.insert(0,str(Path(__file__).resolve().parent))
from finalizar_blender import preparar,estudio,apontar

entrada,nome,*resto=sys.argv[sys.argv.index('--')+1:]
objeto,imagens,dados=preparar(Path(entrada),nome,1.0,0,5500,float(resto[0]) if resto else 0)
camera=estudio(objeto)
cena=bpy.context.scene
cena.render.resolution_x=cena.render.resolution_y=256
cena.eevee.taa_render_samples=8
tamanho=max(objeto.dimensions)
destino=Path('/tmp/ia3d-bruto')
for indice, (x,y) in enumerate([(0,-4),(4,0),(0,4),(-4,0)]):
    camera.location=(x*tamanho,y*tamanho,1.0)
    apontar(camera,(0,0,0.5))
    cena.render.filepath=str(destino/f'{nome}_orientacao_{indice}.png')
    bpy.ops.render.render(write_still=True)
codigo="""from PIL import Image,ImageDraw
from pathlib import Path
import sys
p=Path('/tmp/ia3d-bruto');n=sys.argv[1]
painel=Image.new('RGB',(1024,280),'#dedede');d=ImageDraw.Draw(painel)
for i,t in enumerate(['Camera -Y','Camera +X','Camera +Y','Camera -X']):
 painel.paste(Image.open(p/f'{n}_orientacao_{i}.png').convert('RGB'),(i*256,24))
 d.text((i*256+12,6),t,fill='black')
painel.save(p/f'{n}_orientacoes.png')
"""
subprocess.run(['python3','-c',codigo,nome],check=True)
print('ORIENTACOES',nome,flush=True)
