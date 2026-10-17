"""Comparação lado a lado com o Kenney, na mesma escala (Blender 5.2; na VM com --gpu).

blender -b --python comparar_sede.py -- NOME KENNEY.glb ESCALA NOVO.glb SAIDA_PREFIXO [--gpu]
O Kenney (esquerda) entra com a escala usada em SalaGuanabaraJr.cs; a peça nova (direita) com escala 1. Ambos com a
origem no centro da base. Gera SAIDA_PREFIXO_frente.png e _tres_quartos.png.
"""
import sys
from pathlib import Path

import bpy
from mathutils import Vector


def importar(caminho, escala, desloc_x):
    antes = set(bpy.context.scene.objects)
    bpy.ops.import_scene.gltf(filepath=str(caminho))
    novos = [o for o in bpy.context.scene.objects if o not in antes]
    raiz = bpy.data.objects.new('raiz', None)
    bpy.context.collection.objects.link(raiz)
    for o in novos:
        if o.parent is None:
            o.parent = raiz
    raiz.scale = (escala,) * 3
    bpy.context.view_layer.update()
    pts = [o.matrix_world @ Vector(c) for o in novos if o.type == 'MESH' for c in o.bound_box]
    mn = Vector([min(p[i] for p in pts) for i in range(3)])
    mx = Vector([max(p[i] for p in pts) for i in range(3)])
    raiz.location = (desloc_x - (mn.x + mx.x) / 2, -(mn.y + mx.y) / 2, -mn.z)
    bpy.context.view_layer.update()
    return raiz, mx - mn


def apontar(o, alvo):
    o.rotation_euler = (Vector(alvo) - o.location).to_track_quat('-Z', 'Y').to_euler()


def main(a):
    nome, kenney, escala, novo, prefixo = a[0], a[1], float(a[2]), a[3], Path(a[4])
    gpu = '--gpu' in a
    bpy.ops.wm.read_factory_settings(use_empty=True)
    cena = bpy.context.scene
    rk, dk = importar(kenney, escala, 0)
    rn, dn = importar(novo, 1.0, 0)
    folga = max(dk.x, dn.x) * 0.12 + 0.05
    # Kenney à esquerda, novo à direita
    rk.location.x -= dk.x / 2 + folga / 2
    rn.location.x += dn.x / 2 + folga / 2
    h = max(dk.z, dn.z)
    larg = dk.x + dn.x + folga
    cena.render.engine = 'CYCLES'
    cena.cycles.samples = 48
    cena.cycles.use_denoising = gpu
    if gpu:
        pref = bpy.context.preferences.addons['cycles'].preferences
        for tipo in ('OPTIX', 'CUDA'):
            try:
                pref.compute_device_type = tipo
                pref.refresh_devices()
            except Exception:
                continue
            if [d for d in pref.devices if d.type == tipo]:
                for d in pref.devices:
                    d.use = d.type == tipo
                break
        cena.cycles.device = 'GPU'
    cena.render.resolution_x, cena.render.resolution_y = 1400, 800
    cena.render.image_settings.file_format = 'PNG'
    cena.world = bpy.data.worlds.new('fundo')
    cena.world.use_nodes = True
    cena.world.node_tree.nodes['Background'].inputs['Color'].default_value = (0.72, 0.72, 0.72, 1)
    cena.world.node_tree.nodes['Background'].inputs['Strength'].default_value = 0.65
    cena.view_settings.view_transform = 'AgX'
    t = max(larg, h)
    bpy.ops.mesh.primitive_plane_add(size=t * 200, location=(0, 0, -0.001))
    mp = bpy.data.materials.new('piso')
    mp.diffuse_color = (0.72, 0.72, 0.72, 1)
    bpy.context.object.data.materials.append(mp)
    for pos, en, esc in [((-2, -3, 4), 180, 3), ((3, -1, 2), 90, 2), ((1, 3, 4), 120, 2)]:
        bpy.ops.object.light_add(type='AREA', location=tuple(v * t for v in pos))
        luz = bpy.context.object
        luz.data.energy = en * t * t
        luz.data.shape = 'DISK'
        luz.data.size = esc * t
        apontar(luz, (0, 0, h / 2))
    bpy.ops.object.camera_add()
    cam = bpy.context.object
    cena.camera = cam
    cam.data.type = 'ORTHO'
    cam.data.ortho_scale = max(larg * 1.3, h * 1.3 * 1400 / 800)   # a escala ortográfica vale para a largura da imagem
    cam.data.clip_end = t * 400
    for ang, pos in (('frente', (0, -4, 1.05)), ('tres_quartos', (2.2, -4, 1.9))):
        cam.location = (pos[0] * t, pos[1] * t, pos[2] * h)
        apontar(cam, (0, 0, h * 0.48))
        cena.render.filepath = f'{prefixo}_{ang}.png'
        bpy.ops.render.render(write_still=True)
    print('COMPARACAO_OK', nome, dk[:], dn[:], flush=True)


main(sys.argv[sys.argv.index('--') + 1:])
