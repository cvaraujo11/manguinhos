"""Blender 5.2: peças de parede planas (quadro, pôster, mapa, bandeira) a partir de uma imagem.

blender -b --python pecas_parede_blender.py -- NOME IMAGEM --tipo quadro|poster|bandeira \
    --largura 0.70 --altura 0.50 --saida DIR --previas DIR [--cycles]
Convenção igual à dos objetos 3D: escala real, frente para -Y, origem no centro da base, metallic 0.
"""
import argparse
import json
import math
import sys
import time
from pathlib import Path
import bpy
from mathutils import Vector

sys.path.insert(0, str(Path(__file__).resolve().parent))
import finalizar_blender as fb  # noqa: E402


def material_imagem(nome, caminho, rugosidade, tamanho):
    imagem = bpy.data.images.load(str(caminho))
    imagem.scale(tamanho, tamanho * imagem.size[1] // imagem.size[0])
    imagem.pack()
    m = bpy.data.materials.new(nome)
    m.use_nodes = True
    p = next(n for n in m.node_tree.nodes if n.type == 'BSDF_PRINCIPLED')
    t = m.node_tree.nodes.new('ShaderNodeTexImage')
    t.image = imagem
    m.node_tree.links.new(t.outputs['Color'], p.inputs['Base Color'])
    p.inputs['Metallic'].default_value = 0.0
    p.inputs['Roughness'].default_value = rugosidade
    return m


def material_cor(nome, cor, rugosidade=0.7):
    m = bpy.data.materials.new(nome)
    m.use_nodes = True
    p = next(n for n in m.node_tree.nodes if n.type == 'BSDF_PRINCIPLED')
    p.inputs['Base Color'].default_value = (*cor, 1)
    p.inputs['Metallic'].default_value = 0.0
    p.inputs['Roughness'].default_value = rugosidade
    return m


def caixa(nome, tam, centro, material):
    bpy.ops.mesh.primitive_cube_add(size=1, location=centro)
    o = bpy.context.object
    o.name = nome
    o.scale = tam
    bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)
    o.data.materials.append(material)
    return o


def plano_uv(nome, larg, alt, centro, material, subdiv=(1, 1)):
    """Plano em XZ voltado para -Y, UV de 0 a 1 (u para +X, v para +Z)."""
    nx, nz = subdiv
    verts, faces, uvs = [], [], []
    for j in range(nz + 1):
        for i in range(nx + 1):
            u, v = i / nx, j / nz
            verts.append((centro[0] + (u - .5) * larg, centro[1], centro[2] + (v - .5) * alt))
            uvs.append((u, v))
    for j in range(nz):
        for i in range(nx):
            a = j * (nx + 1) + i
            faces.append((a, a + 1, a + nx + 2, a + nx + 1))
    # sentido anti-horário visto de -Y => normal para -Y
    faces = [f[::-1] for f in faces]
    malha = bpy.data.meshes.new(nome)
    malha.from_pydata(verts, [], faces)
    camada = malha.uv_layers.new(name='UVMap')
    for pol in malha.polygons:
        for k in pol.loop_indices:
            camada.data[k].uv = uvs[malha.loops[k].vertex_index]
    o = bpy.data.objects.new(nome, malha)
    bpy.context.collection.objects.link(o)
    o.data.materials.append(material)
    bpy.context.view_layer.objects.active = o
    return o


def juntar(objs, nome):
    bpy.ops.object.select_all(action='DESELECT')
    for o in objs:
        o.select_set(True)
    bpy.context.view_layer.objects.active = objs[0]
    bpy.ops.object.join()
    o = bpy.context.object
    o.name = nome
    return o


def montar(args):
    L, A = args.largura, args.altura
    tex = args.textura
    obj = []
    if args.tipo == 'quadro':
        borda, prof = args.moldura, 0.025
        madeira = material_cor('Moldura', args.cor_moldura, 0.6)
        arte = material_imagem('Arte', args.imagem, 0.55, tex)
        obj.append(plano_uv('Arte', L - 2 * borda, A - 2 * borda, (0, -prof + 0.004, A / 2), arte))
        obj.append(caixa('Fundo', (L, 0.006, A), (0, -0.003 + 0.0, A / 2), madeira))
        obj[-1].location.y = 0
        for nome, tam, c in [('Topo', (L, prof, borda), (0, -prof / 2, A - borda / 2)),
                             ('Base', (L, prof, borda), (0, -prof / 2, borda / 2)),
                             ('Esq', (borda, prof, A - 2 * borda), (-L / 2 + borda / 2, -prof / 2, A / 2)),
                             ('Dir', (borda, prof, A - 2 * borda), (L / 2 - borda / 2, -prof / 2, A / 2))]:
            obj.append(caixa(nome, tam, c, madeira))
    elif args.tipo == 'poster':
        espessura = 0.003
        arte = material_imagem('Poster', args.imagem, 0.5, tex)
        obj.append(plano_uv('Poster', L, A, (0, -espessura, A / 2), arte))
        costas = material_cor('Verso', (0.9, 0.88, 0.82), 0.9)
        obj.append(caixa('Verso', (L, espessura, A), (0, -espessura / 2, A / 2), costas))
        obj[-1].location.y = 0
        # tachinhas nos cantos superiores
        metal = material_cor('Tachinha', (0.8, 0.15, 0.12), 0.4)
        for sx in (-1, 1):
            bpy.ops.mesh.primitive_cylinder_add(vertices=10, radius=0.007, depth=0.004,
                location=(sx * (L / 2 - 0.02), -espessura - 0.002, A - 0.02), rotation=(math.pi / 2, 0, 0))
            t = bpy.context.object
            t.data.materials.append(metal)
            obj.append(t)
    else:  # bandeira
        arte = material_imagem('Bandeira', args.imagem, 0.9, tex)
        amp = 0.028
        f = plano_uv('Bandeira', L, A, (0, 0, A / 2), arte, subdiv=(48, 32))
        for v in f.data.vertices:
            u = (v.co.x / L) + .5
            w = (v.co.z / A)
            # ondas suaves entre as tachinhas: zero nos cantos e nas bordas presas
            v.co.y = -amp * math.sin(math.pi * u * 3.0) * math.sin(math.pi * w) ** 1.0 * math.cos(w * 2.2 + u * 2.0)
        obj.append(f)
        metal = material_cor('Tachinha', (0.6, 0.6, 0.62), 0.4)
        for sx, sz in [(-1, 1), (1, 1), (-1, 0), (1, 0), (0, 1), (0, 0)]:
            x = sx * (L / 2 - 0.015)
            z = A - 0.015 if sz else 0.015
            bpy.ops.mesh.primitive_cylinder_add(vertices=10, radius=0.008, depth=0.006,
                location=(x if sx else 0, -0.004, z), rotation=(math.pi / 2, 0, 0))
            t = bpy.context.object
            t.data.materials.append(metal)
            obj.append(t)
    o = juntar(obj, args.nome)
    for p in o.data.polygons:
        p.use_smooth = args.tipo == 'bandeira'
    # origem no centro da base
    c = [o.matrix_world @ Vector(v) for v in o.bound_box]
    mn = Vector([min(v[i] for v in c) for i in range(3)])
    mx = Vector([max(v[i] for v in c) for i in range(3)])
    d = Vector(((mn.x + mx.x) / 2, (mn.y + mx.y) / 2, mn.z))
    for v in o.data.vertices:
        v.co -= d
    o.data.update()
    return o


def principal(args):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    for p in (args.saida, args.previas):
        p.mkdir(parents=True, exist_ok=True)
    inicio = time.time()
    o = montar(args)
    bpy.context.view_layer.update()
    tri = o.modifiers.new('Tri', 'TRIANGULATE')
    bpy.ops.object.modifier_apply(modifier=tri.name)
    fmt = 'JPEG' if args.jpeg else 'AUTO'
    bpy.ops.object.select_all(action='DESELECT')
    o.select_set(True)
    bpy.context.view_layer.objects.active = o
    bpy.ops.export_scene.gltf(filepath=str(args.saida / f'{args.nome}.glb'), export_format='GLB',
        use_selection=True, export_apply=True, export_yup=True, export_image_format=fmt,
        export_jpeg_quality=92, export_materials='EXPORT')
    t_export = time.time() - inicio
    fb.CYCLES = args.previas_gpu
    fb.PREVIAS = args.previas
    camera = fb.estudio(o)
    t0 = time.time()
    fb.renderizar(camera, o, args.nome, 'original')
    # parede: prévia frontal reta é a mais útil
    dados = {'faces': len(o.data.polygons), 'medidas_lap_m': [round(o.dimensions.x, 4), round(o.dimensions.z, 4), round(o.dimensions.y, 4)],
        'origem': 'centro da base', 'frente_blender': '-Y', 'metalico': 0.0, 'textura_px': args.textura,
        'tipo': args.tipo, 'segundos_montagem_export': round(t_export, 2), 'segundos_previas': round(time.time() - t0, 2)}
    (args.previas / f'{args.nome}_dados.json').write_text(json.dumps(dados, indent=2, ensure_ascii=False))
    print('PAREDE_FINALIZADA', args.nome, json.dumps(dados), flush=True)


if __name__ == '__main__':
    a = argparse.ArgumentParser()
    a.add_argument('nome'); a.add_argument('imagem', type=Path)
    a.add_argument('--tipo', choices=['quadro', 'poster', 'bandeira'], required=True)
    a.add_argument('--largura', type=float, required=True); a.add_argument('--altura', type=float, required=True)
    a.add_argument('--saida', type=Path, required=True); a.add_argument('--previas', type=Path, required=True)
    a.add_argument('--textura', type=int, default=2048)
    a.add_argument('--moldura', type=float, default=0.035)
    a.add_argument('--cor-moldura', type=float, nargs=3, default=[0.30, 0.18, 0.09])
    a.add_argument('--jpeg', action='store_true')
    a.add_argument('--previas-gpu', action='store_true')
    principal(a.parse_args(sys.argv[sys.argv.index('--') + 1:]))
