"""Folha métrica comum e comparações antigo/novo, sem cenas do jogo."""
import json,sys
from pathlib import Path
import bpy
from mathutils import Vector
sys.path.insert(0,'/content')
import moveis_sede_blender as ms
P=Path('/content');R=P/'saida_colegio';PREV=R/'previas'
cfg=json.loads((P/'colegio.json').read_text())['pecas']

def importar(arq,x,z):
    antes=set(bpy.context.scene.objects);bpy.ops.import_scene.gltf(filepath=str(arq))
    objs=[o for o in bpy.context.scene.objects if o not in antes and o.type=='MESH']
    for o in objs:
        ms._ativar(o);bpy.ops.object.transform_apply(location=True,rotation=True,scale=True)
    # Coordenadas Blender após importação: X direita, Z cima, -Y frente.
    mn=min((o.matrix_world@v.co).z for o in objs for v in o.data.vertices)
    for o in objs:o.location.x+=x;o.location.z+=z-mn
    return objs

def estudio(partes,w,h,arquivo):
    ms.PARTES[:]=partes;o=ms.juntar();bpy.context.view_layer.update()
    cam=ms.preparar_estudio(o,True,48,1000);cena=bpy.context.scene
    cena.render.resolution_x=w;cena.render.resolution_y=h
    xs=[v.co.x for v in o.data.vertices];zs=[v.co.z for v in o.data.vertices]
    cx=(min(xs)+max(xs))/2;cz=(min(zs)+max(zs))/2
    cam.data.ortho_scale=max(max(xs)-min(xs)+.6,(max(zs)-min(zs)+.6)*w/h)
    cam.location=(cx,-18,cz);ms.apontar(cam,(cx,0,cz))
    cena.render.filepath=str(PREV/arquivo);bpy.ops.render.render(write_still=True)
    return {"ortho_scale_m":cam.data.ortho_scale,"centro_x_m":cx,"centro_y_m":cz,"largura_px":w,"altura_px":h}

bpy.ops.wm.read_factory_settings(use_empty=True);partes=[];pos={}
nomes=list(cfg)+['gabinete_preto_antigo']
for i,n in enumerate(nomes):
    col=i%4;linha=2-i//4;x=col*2.85;z=linha*2.22
    arq=R/'modelos'/cfg[n]['pasta']/f'{n}.glb' if n in cfg else P/f'{n}.glb'
    partes+=importar(arq,x,z);pos[n]={'x_m':x,'base_y_m':z}
escala=estudio(partes,2800,1900,'todas_pecas_mesma_escala.png')
(PREV/'folha_posicoes.json').write_text(json.dumps({'posicoes':pos,'camera':escala,'referencia':'gabinete_preto_antigo do laboratório; tamanho original, sem redimensionar'},indent=2,ensure_ascii=False))
for n,c in cfg.items():
    if 'substitui'not in c:continue
    bpy.ops.wm.read_factory_settings(use_empty=True)
    larg=c['alvo_m_LxAxP'][0];objs=importar(P/f'{c["substitui"]}.glb',-larg*.7,0)
    objs+=importar(R/'modelos/quarto'/f'{n}.glb',larg*.7,0)
    estudio(objs,1500,1000,f'comparacao_{n}.png')
print('FOLHAS_COLEGIO_OK',flush=True)
