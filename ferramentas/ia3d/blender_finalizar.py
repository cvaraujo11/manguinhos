"""Finalizador de assets no Blender: escala, pivot, decimação, materiais e renders."""
import argparse
import json
import math
from pathlib import Path
import sys
import bpy
import bmesh
from mathutils import Vector


def apontar(objeto, alvo):
    objeto.rotation_euler = (Vector(alvo) - objeto.location).to_track_quat("-Z", "Y").to_euler()


def renderizar_previas(objeto, nome, previas_dir):
    previas_dir = Path(previas_dir)
    previas_dir.mkdir(parents=True, exist_ok=True)
    cena = bpy.context.scene
    cena.render.engine = "BLENDER_EEVEE"
    cena.eevee.taa_render_samples = 32
    cena.render.resolution_x = cena.render.resolution_y = 768
    cena.render.image_settings.file_format = "PNG"
    cena.render.film_transparent = False
    
    cena.world = bpy.data.worlds.new("Estudio")
    cena.world.use_nodes = True
    cena.world.node_tree.nodes["Background"].inputs["Color"].default_value = (0.75, 0.75, 0.75, 1.0)
    cena.world.node_tree.nodes["Background"].inputs["Strength"].default_value = 0.7
    
    h = objeto.dimensions.z
    tamanho = max(objeto.dimensions)
    
    # Luzes de estúdio de 3 pontos
    for pos, pot in [((-2, -3, 3), 150), ((3, -1, 2), 80), ((1, 3, 3), 100)]:
        bpy.ops.object.light_add(type="AREA", location=tuple(v * tamanho for v in pos))
        luz = bpy.context.object
        luz.data.energy = pot * tamanho * tamanho
        luz.data.size = tamanho * 1.5
        apontar(luz, (0, 0, h * 0.5))
        
    bpy.ops.object.camera_add()
    cam = bpy.context.object
    cena.camera = cam
    cam.data.type = "ORTHO"
    cam.data.ortho_scale = max(h, objeto.dimensions.x, objeto.dimensions.y) * 1.45
    
    # 1. Frente
    cam.location = (0, -4 * tamanho, 1.0 * h)
    apontar(cam, (0, 0, h * 0.45))
    cena.render.filepath = str(previas_dir / f"{nome}_frente.png")
    bpy.ops.render.render(write_still=True)
    
    # 2. Três quartos
    cam.location = (2.5 * tamanho, -3.5 * tamanho, 1.8 * h)
    apontar(cam, (0, 0, h * 0.45))
    cena.render.filepath = str(previas_dir / f"{nome}_tres_quartos.png")
    bpy.ops.render.render(write_still=True)


def finalizar(entrada, destino, nome, dimensoes_lap, faces_alvo, previas_dir):
    entrada = Path(entrada)
    destino = Path(destino)
    destino.parent.mkdir(parents=True, exist_ok=True)
    
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.gltf(filepath=str(entrada), merge_vertices=True)
    
    objetos = [o for o in bpy.context.scene.objects if o.type == "MESH"]
    assert objetos, f"Nenhuma malha importada de {entrada}"
    
    bpy.ops.object.select_all(action="DESELECT")
    for o in objetos:
        o.select_set(True)
    bpy.context.view_layer.objects.active = objetos[0]
    if len(objetos) > 1:
        bpy.ops.object.join()
        
    obj = bpy.context.object
    obj.name = nome
    bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
    
    faces_iniciais = len(obj.data.polygons)
    if faces_iniciais > faces_alvo:
        mod_dec = obj.modifiers.new("Decimacao", "DECIMATE")
        mod_dec.ratio = faces_alvo / faces_iniciais
        mod_dec.use_collapse_triangulate = True
        bpy.ops.object.modifier_apply(modifier=mod_dec.name)
        
    mod_tri = obj.modifiers.new("Triangulacao", "TRIANGULATE")
    bpy.ops.object.modifier_apply(modifier=mod_tri.name)
    
    # Dimensões e escala
    # dimensoes_lap: [Largura (X), Altura (Z no Blender), Profundidade (Y no Blender)]
    L_alvo, A_alvo, P_alvo = dimensoes_lap
    
    dim_atual_x = max(obj.dimensions.x, 1e-4)
    dim_atual_y = max(obj.dimensions.y, 1e-4)
    dim_atual_z = max(obj.dimensions.z, 1e-4)
    
    obj.scale = (L_alvo / dim_atual_x, P_alvo / dim_atual_y, A_alvo / dim_atual_z)
    bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)
    
    # Centro na base (X=0, Y=0, Z_min=0)
    verts = [v.co for v in obj.data.vertices]
    min_x = min(v.x for v in verts)
    max_x = max(v.x for v in verts)
    min_y = min(v.y for v in verts)
    max_y = max(v.y for v in verts)
    min_z = min(v.z for v in verts)
    
    centro_base = Vector(((min_x + max_x) / 2.0, (min_y + max_y) / 2.0, min_z))
    for v in obj.data.vertices:
        v.co -= centro_base
    obj.location = (0, 0, 0)
    obj.data.update()
    
    for poly in obj.data.polygons:
        poly.use_smooth = True
        
    # Normalização de material PBR
    for mat in obj.data.materials:
        if mat and mat.use_nodes:
            for n in mat.node_tree.nodes:
                if n.type == "BSDF_PRINCIPLED":
                    n.inputs["Metallic"].default_value = 0.0
                    n.inputs["Roughness"].default_value = 0.85
                    
    # Exportação GLB com export_yup=True (frente +Z, altura +Y no Godot)
    bpy.ops.object.select_all(action="DESELECT")
    obj.select_set(True)
    bpy.context.view_layer.objects.active = obj
    
    bpy.ops.export_scene.gltf(
        filepath=str(destino),
        export_format="GLB",
        use_selection=True,
        export_apply=True,
        export_yup=True,
        export_image_format="AUTO",
        export_materials="EXPORT"
    )
    
    if previas_dir:
        renderizar_previas(obj, nome, previas_dir)
        
    res = {
        "nome": nome,
        "arquivo": str(destino),
        "triangulos": len(obj.data.polygons),
        "dimensoes_LxAxP_m": [round(obj.dimensions.x, 4), round(obj.dimensions.z, 4), round(obj.dimensions.y, 4)],
        "centro_base": [0.0, 0.0, 0.0]
    }
    return res


if __name__ == "__main__":
    args_raw = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else sys.argv[1:]
    parser = argparse.ArgumentParser()
    parser.add_argument("--entrada", type=str, required=True)
    parser.add_argument("--destino", type=str, required=True)
    parser.add_argument("--nome", type=str, required=True)
    parser.add_argument("--dimensoes", type=str, required=True, help="L,A,P em metros")
    parser.add_argument("--faces", type=int, default=5500)
    parser.add_argument("--previas-dir", type=str, default="")
    args = parser.parse_args(args_raw)
    
    lap = [float(x) for x in args.dimensoes.split(",")]
    resultado = finalizar(args.entrada, args.destino, args.nome, lap, args.faces, args.previas_dir)
    print(f"RESULTADO_BLENDER:{json.dumps(resultado)}")
