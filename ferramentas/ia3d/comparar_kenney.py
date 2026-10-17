"""Blender: renderiza o movel do Kenney (com a escala do Quarto.tscn) ao lado da peca nova, na mesma escala.

blender -b --python comparar_kenney.py -- <kenney.glb> <novo.glb> <saida_base> --escala sx,sy,sz [--previas-gpu]
A escala e a do nó em Quarto.tscn (eixos do Godot: x, y, z). Gera <saida_base>_frente.png e _tres_quartos.png.
Esquerda: Kenney. Direita: peca nova. Camera ortografica; frente = +Z do Godot (-Y no Blender).
"""
import argparse
import math
import sys
from pathlib import Path
import bpy
from mathutils import Vector

sys.path.insert(0, str(Path(__file__).resolve().parent))
import finalizar_blender as fb  # noqa: E402


def importar(caminho, escala_godot=None):
    antes = set(bpy.context.scene.objects)
    bpy.ops.import_scene.gltf(filepath=str(caminho))
    novos = [o for o in bpy.context.scene.objects if o not in antes]
    raiz = bpy.data.objects.new('raiz_' + Path(caminho).stem, None)
    bpy.context.scene.collection.objects.link(raiz)
    for o in novos:
        if o.parent is None:
            o.parent = raiz
    if escala_godot:
        raiz.scale = (escala_godot[0], escala_godot[2], escala_godot[1])
    bpy.context.view_layer.update()
    pts = [o.matrix_world @ Vector(c) for o in novos if o.type == 'MESH' for c in o.bound_box]
    mn = Vector([min(p[i] for p in pts) for i in range(3)])
    mx = Vector([max(p[i] for p in pts) for i in range(3)])
    raiz.location = Vector((-(mn.x + mx.x) / 2, -(mn.y + mx.y) / 2, -mn.z))
    bpy.context.view_layer.update()
    return raiz, mx - mn


def main(a):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    k, dk = importar(a.kenney, [float(x) for x in a.escala.split(',')])
    n, dn = importar(a.novo)
    folga = max(dk.x, dn.x) * 0.4
    k.location.x -= max(dk.x, dn.x) / 2 + folga / 2
    n.location.x += max(dk.x, dn.x) / 2 + folga / 2
    largura = 2 * max(dk.x, dn.x) + folga
    prof = max(dk.y, dn.y)
    altura = max(dk.z, dn.z)
    tam = max(largura, altura, prof)
    sc = bpy.context.scene
    if a.previas_gpu:
        fb.configurar_cycles_gpu(sc)
    else:
        sc.render.engine = 'BLENDER_EEVEE'
    sc.render.resolution_x, sc.render.resolution_y = 1400, 800
    sc.render.image_settings.file_format = 'PNG'
    sc.world = bpy.data.worlds.new('fundo')
    sc.world.use_nodes = True
    sc.world.node_tree.nodes['Background'].inputs['Color'].default_value = (0.72, 0.72, 0.72, 1)
    sc.world.node_tree.nodes['Background'].inputs['Strength'].default_value = 0.65
    sc.view_settings.view_transform = 'AgX'
    bpy.ops.mesh.primitive_plane_add(size=tam * 40, location=(0, 0, -0.001))
    mat = bpy.data.materials.new('chao')
    mat.diffuse_color = (0.72, 0.72, 0.72, 1)
    bpy.context.object.data.materials.append(mat)
    for pos, en, esc in [((-2, -3, 4), 180, 3), ((3, -1, 2), 90, 2), ((1, 3, 4), 120, 2)]:
        bpy.ops.object.light_add(type='AREA', location=tuple(v * tam for v in pos))
        luz = bpy.context.object
        luz.data.energy = en * tam * tam
        luz.data.shape = 'DISK'
        luz.data.size = esc * tam
        fb.apontar(luz, (0, 0, altura / 2))
    bpy.ops.object.camera_add()
    cam = bpy.context.object
    sc.camera = cam
    cam.data.type = 'ORTHO'
    cam.data.clip_end = tam * 400
    alvo = Vector((0, 0, altura * 0.45))
    for nome, (elev, azim) in {'frente': (8, 0), 'tres_quartos': (28, 32)}.items():
        e, ang = math.radians(elev), math.radians(azim)
        cam.location = alvo + Vector((math.sin(ang) * math.cos(e), -math.cos(ang) * math.cos(e), math.sin(e))) * tam * 8
        fb.apontar(cam, alvo)
        horiz = largura * math.cos(ang) + prof * math.sin(ang)
        vert = altura * math.cos(e) + prof * math.sin(e)
        cam.data.ortho_scale = max(horiz * 1.15, vert * 1.3 * 1400 / 800)
        sc.render.filepath = f'{a.saida}_{nome}.png'
        bpy.ops.render.render(write_still=True)
    print('COMPARACAO_OK', a.saida, flush=True)


if __name__ == '__main__':
    p = argparse.ArgumentParser()
    p.add_argument('kenney', type=Path)
    p.add_argument('novo', type=Path)
    p.add_argument('saida')
    p.add_argument('--escala', required=True)
    p.add_argument('--previas-gpu', action='store_true')
    main(p.parse_args(sys.argv[sys.argv.index('--') + 1:]))
