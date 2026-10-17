"""Blender 5.2: ventilador de mesa branco, procedural (fallback: o TRELLIS fragmenta a grade fina duas vezes).

blender -b --python ventilador_procedural.py -- --saida DIR --previas DIR [--previas-gpu]
Convenção: escala real (0,32 x 0,45 x 0,25 m), frente para -Y, origem no centro da base, metallic 0.
"""
import argparse
import json
import math
import sys
from pathlib import Path
import bpy
from mathutils import Vector

sys.path.insert(0, str(Path(__file__).resolve().parent))
import finalizar_blender as fb  # noqa: E402

NOME = 'ventilador_mesa'
R = 0.16          # raio da grade (largura total 0,32)
CZ = 0.29         # altura do eixo da hélice (topo da grade em 0,45)
YF, YT = -0.045, 0.035  # planos frontal e traseiro da grade


def cilindro(a, b, raio, verts=6):
    a, b = Vector(a), Vector(b)
    d = b - a
    bpy.ops.mesh.primitive_cylinder_add(vertices=verts, radius=raio, depth=d.length, location=(a + b) / 2)
    o = bpy.context.object
    o.rotation_mode = 'QUATERNION'
    o.rotation_quaternion = d.to_track_quat('Z', 'Y')
    return o


def anel(raio, y, tubo=0.004):
    bpy.ops.mesh.primitive_torus_add(major_radius=raio, minor_radius=tubo, major_segments=32, minor_segments=6,
        location=(0, y, CZ), rotation=(math.pi / 2, 0, 0))
    return bpy.context.object


def montar():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    m = bpy.data.materials.new('Plastico branco')
    m.use_nodes = True
    p = next(n for n in m.node_tree.nodes if n.type == 'BSDF_PRINCIPLED')
    p.inputs['Base Color'].default_value = (0.9, 0.9, 0.88, 1)
    p.inputs['Metallic'].default_value = 0.0
    p.inputs['Roughness'].default_value = 0.45
    partes = []
    bpy.ops.mesh.primitive_cylinder_add(vertices=32, radius=0.12, depth=0.03, location=(0, 0, 0.015)); partes.append(bpy.context.object)
    bpy.ops.mesh.primitive_cone_add(vertices=32, radius1=0.12, radius2=0.05, depth=0.025, location=(0, 0, 0.0425)); partes.append(bpy.context.object)
    partes.append(cilindro((0, 0.01, 0.05), (0, 0.01, CZ - 0.03), 0.02, 12))
    bpy.ops.mesh.primitive_cylinder_add(vertices=24, radius=0.048, depth=0.09, location=(0, 0.045, CZ), rotation=(math.pi / 2, 0, 0)); partes.append(bpy.context.object)
    bpy.ops.mesh.primitive_uv_sphere_add(segments=16, ring_count=8, radius=0.035, location=(0, -0.018, CZ)); bpy.context.object.scale = (1, 0.8, 1); partes.append(bpy.context.object)
    for i in range(3):
        a = i * 2 * math.pi / 3 + 0.3
        bpy.ops.mesh.primitive_uv_sphere_add(segments=16, ring_count=8, radius=1, location=(0, -0.02, CZ))
        b = bpy.context.object
        b.scale = (0.05, 0.006, 0.085)
        bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)
        for v in b.data.vertices:
            v.co.z += 0.06       # pá afastada do cubo
            v.co.x += v.co.z * 0.08  # leve torção
        b.location = (0, -0.02, CZ)
        b.rotation_euler = (0, a, 0)
        b.rotation_euler.rotate_axis('X', 0)
        partes.append(b)
    for y, aneis in ((YF, (R, 0.11, 0.06)), (YT, (R,))):
        for r in aneis:
            partes.append(anel(r, y))
        for k in range(12):
            a = k * math.pi / 6
            partes.append(cilindro((0.025 * math.cos(a), y, CZ + 0.025 * math.sin(a)), (R * math.cos(a), y, CZ + R * math.sin(a)), 0.0035))
    for k in range(12):
        a = k * math.pi / 6
        x, z = R * math.cos(a), CZ + R * math.sin(a)
        partes.append(cilindro((x, YF, z), (x, YT, z), 0.0035))
    bpy.ops.object.select_all(action='DESELECT')
    for o in partes:
        o.select_set(True)
        o.data.materials.clear()
        o.data.materials.append(m)
    bpy.context.view_layer.objects.active = partes[0]
    bpy.ops.object.join()
    o = bpy.context.object
    o.name = NOME
    bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
    for pol in o.data.polygons:
        pol.use_smooth = True
    tri = o.modifiers.new('Tri', 'TRIANGULATE')
    bpy.ops.object.modifier_apply(modifier=tri.name)
    c = [Vector(v) for v in o.bound_box]
    mn = Vector([min(v[i] for v in c) for i in range(3)]); mx = Vector([max(v[i] for v in c) for i in range(3)])
    d = Vector(((mn.x + mx.x) / 2, (mn.y + mx.y) / 2, mn.z))
    for v in o.data.vertices:
        v.co -= d
    o.data.update()
    return o


def exportar(o, caminho):
    bpy.ops.object.select_all(action='DESELECT')
    o.select_set(True)
    bpy.context.view_layer.objects.active = o
    bpy.ops.export_scene.gltf(filepath=str(caminho), export_format='GLB', use_selection=True, export_apply=True,
        export_yup=True, export_materials='EXPORT')


if __name__ == '__main__':
    a = argparse.ArgumentParser()
    a.add_argument('--saida', type=Path, required=True); a.add_argument('--previas', type=Path, required=True)
    a.add_argument('--previas-gpu', action='store_true')
    args = a.parse_args(sys.argv[sys.argv.index('--') + 1:])
    for p in (args.saida, args.previas):
        p.mkdir(parents=True, exist_ok=True)
    o = montar()
    bpy.context.view_layer.update()
    exportar(o, args.saida / f'{NOME}.glb')
    exportar(o, args.saida / f'{NOME}_estilizada.glb')  # cor única: a variante estilizada é idêntica
    fb.CYCLES = args.previas_gpu
    fb.PREVIAS = args.previas
    cam = fb.estudio(o)
    for v in ('original', 'estilizada'):
        fb.renderizar(cam, o, NOME, v)
    dados = {'faces': len(o.data.polygons), 'medidas_lap_m': [round(o.dimensions.x, 4), round(o.dimensions.z, 4), round(o.dimensions.y, 4)],
        'metodo': 'procedural no Blender (fallback do TRELLIS)', 'metalico': 0.0, 'frente_blender': '-Y', 'origem': 'centro da base'}
    (args.previas / f'{NOME}_dados.json').write_text(json.dumps(dados, indent=2, ensure_ascii=False))
    print('FINALIZADO', NOME, json.dumps(dados), flush=True)
