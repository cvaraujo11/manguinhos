"""Folha conjunta das 8 peças dos chamados na mesma escala métrica, com o gabinete do laboratório como referência."""
import json
from pathlib import Path
import sys
import bpy

sys.path.insert(0, str(Path(__file__).resolve().parent))
import moveis_sede_blender as ms

if __name__ == '__main__':
    raiz = Path('/content/saida_chamados')
    cfg = json.loads(Path('/content/chamados_lab.json').read_text())['pecas']
    bpy.ops.wm.read_factory_settings(use_empty=True)
    x = 0.0
    partes = []
    posicoes = {}

    itens = [('gabinete_ref', {'alvo_m_LxAxP': [0.18, 0.40, 0.42], 'caminho': Path('/content/gabinete_preto_antigo.glb')})]
    for nome, c in cfg.items():
        itens.append((nome, {'alvo_m_LxAxP': c['alvo_m_LxAxP'], 'caminho': raiz / 'modelos' / f'{nome}.glb'}))

    for nome, item in itens:
        antes = set(bpy.context.scene.objects)
        bpy.ops.import_scene.gltf(filepath=str(item['caminho']))
        objetos = [o for o in bpy.context.scene.objects if o not in antes and o.type == 'MESH']
        largura = item['alvo_m_LxAxP'][0]
        for o in objetos:
            ms._ativar(o)
            bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
            o.location.x += x + largura / 2
        posicoes[nome] = x + largura / 2
        partes.extend(objetos)
        x += largura + 0.18

    ms.PARTES[:] = partes
    o = ms.juntar()
    centro = (min(v.co.x for v in o.data.vertices) + max(v.co.x for v in o.data.vertices)) / 2
    for v in o.data.vertices:
        v.co.x -= centro
    bpy.context.view_layer.update()

    cam = ms.preparar_estudio(o, True, 64, 1000)
    cena = bpy.context.scene
    cena.render.resolution_x = 2800
    cena.render.resolution_y = 1000
    cam.data.ortho_scale = o.dimensions.x * 1.08
    cam.location = (0, -12, 3.2)
    ms.apontar(cam, (0, 0, 0.35))
    cena.render.filepath = str(raiz / 'previas/todas_pecas.png')
    bpy.ops.render.render(write_still=True)
    (raiz / 'previas/folha_posicoes.json').write_text(json.dumps({
        'largura_m': o.dimensions.x,
        'ortho_scale': cam.data.ortho_scale,
        'centros_x_m': {n: round(v - centro, 4) for n, v in posicoes.items()},
    }, indent=2))
