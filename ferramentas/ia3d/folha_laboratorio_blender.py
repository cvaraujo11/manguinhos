"""Folha de todas as peças em escala métrica comum; não exporta cenas do jogo."""
import json
from pathlib import Path
import sys
import bpy
from mathutils import Vector

sys.path.insert(0, str(Path(__file__).resolve().parent))
import moveis_sede_blender as ms

if __name__ == '__main__':
    raiz = Path('/content/saida_laboratorio')
    cfg = json.loads(Path('/content/laboratorio.json').read_text())['pecas']
    bpy.ops.wm.read_factory_settings(use_empty=True)
    x = 0
    partes = []
    posicoes = {}
    for nome, c in cfg.items():
        antes = set(bpy.context.scene.objects)
        bpy.ops.import_scene.gltf(filepath=str(raiz/'modelos'/f'{nome}.glb'))
        objetos = [o for o in bpy.context.scene.objects if o not in antes and o.type == 'MESH']
        for o in objetos:
            ms._ativar(o)
            bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
            o.location.x += x+c['alvo_m_LxAxP'][0]/2
        posicoes[nome] = x+c['alvo_m_LxAxP'][0]/2
        partes.extend(objetos)
        x += c['alvo_m_LxAxP'][0]+0.22
    ms.PARTES[:] = partes
    o = ms.juntar()
    centro = (min(v.co.x for v in o.data.vertices)+max(v.co.x for v in o.data.vertices))/2
    for v in o.data.vertices: v.co.x -= centro
    bpy.context.view_layer.update()
    cam = ms.preparar_estudio(o, True, 64, 1000)
    cena = bpy.context.scene
    cena.render.resolution_x = 2800; cena.render.resolution_y = 1000
    cam.data.ortho_scale = o.dimensions.x*1.08
    cam.location = (0, -12, 3.4); ms.apontar(cam, (0, 0, 0.38))
    cena.render.filepath = str(raiz/'previas/todas_pecas.png')
    bpy.ops.render.render(write_still=True)
    (raiz/'previas/folha_posicoes.json').write_text(json.dumps({'largura_m': o.dimensions.x, 'ortho_scale': cam.data.ortho_scale,
       'centros_x_m': {n: round(v-centro, 4) for n, v in posicoes.items()}}, indent=2))
