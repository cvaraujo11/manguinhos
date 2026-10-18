"""Worker TRELLIS-image-large isolado em GPU específica (tipicamente GPU 1)."""
import argparse
import json
import os
from pathlib import Path
import sys
import time

os.environ["ATTN_BACKEND"] = "xformers"
os.environ["SPCONV_ALGO"] = "native"
TRELLIS_DIR = os.environ.get("TRELLIS_RAIZ", "/home/desktopuser/TRELLIS")
if TRELLIS_DIR not in sys.path:
    sys.path.insert(0, TRELLIS_DIR)

import numpy as np
import torch
import open3d as o3d
import xatlas
import trimesh
from scipy.ndimage import distance_transform_edt
from PIL import Image
import rembg
from trellis.pipelines import TrellisImageTo3DPipeline


def criar_textura(vertices, faces, cores, tamanho=1024):
    mapa, triangulos, uv = xatlas.parametrize(vertices, faces)
    cores = cores[mapa]
    pixels_uv = uv * (tamanho - 1)
    pixels_uv[:, 1] = tamanho - 1 - pixels_uv[:, 1]
    textura = np.zeros((tamanho, tamanho, 3), dtype=np.float32)
    mascara = np.zeros((tamanho, tamanho), dtype=bool)
    for indices in triangulos:
        a, b, c = pixels_uv[indices]
        minimo = np.maximum(np.floor(np.minimum(np.minimum(a, b), c)).astype(int), 0)
        maximo = np.minimum(np.ceil(np.maximum(np.maximum(a, b), c)).astype(int), tamanho - 1)
        if np.any(maximo < minimo):
            continue
        xx, yy = np.meshgrid(np.arange(minimo[0], maximo[0] + 1), np.arange(minimo[1], maximo[1] + 1))
        den = (b[1] - c[1]) * (a[0] - c[0]) + (c[0] - b[0]) * (a[1] - c[1])
        if abs(den) < 1e-10:
            continue
        p = ((b[1] - c[1]) * (xx - c[0]) + (c[0] - b[0]) * (yy - c[1])) / den
        q = ((c[1] - a[1]) * (xx - c[0]) + (a[0] - c[0]) * (yy - c[1])) / den
        r = 1 - p - q
        dentro = (p >= -1e-5) & (q >= -1e-5) & (r >= -1e-5)
        rgb = p[..., None] * cores[indices[0]] + q[..., None] * cores[indices[1]] + r[..., None] * cores[indices[2]]
        textura[yy[dentro], xx[dentro]] = rgb[dentro]
        mascara[yy[dentro], xx[dentro]] = True
    assert mascara.any(), "UV sem pixels cobertos"
    _, indices = distance_transform_edt(~mascara, return_indices=True)
    textura[~mascara] = textura[tuple(indices[:, ~mascara])]
    imagem = Image.fromarray((np.clip(textura, 0, 1) * 255).astype(np.uint8))
    return vertices[mapa], triangulos, uv, imagem


def reconstruir_3d(imagem_caminho, destino_glb, seed_3d=81000, limpar_fundo=True):
    destino_glb = Path(destino_glb)
    destino_glb.parent.mkdir(parents=True, exist_ok=True)
    t0 = time.monotonic()
    
    print(f"[TRELLIS] Carregando modelo na GPU ({torch.cuda.get_device_name(0)})...", flush=True)
    pipeline = TrellisImageTo3DPipeline.from_pretrained("microsoft/TRELLIS-image-large")
    pipeline.cuda()
    t_carga = time.monotonic() - t0
    print(f"[TRELLIS] Pipeline carregado em {t_carga:.1f}s. Processando imagem...", flush=True)
    
    entrada = Image.open(imagem_caminho)
    if limpar_fundo:
        limpa = np.asarray(rembg.remove(entrada, session=rembg.new_session("u2net"))).copy()
        limpa[:, :, 3] = np.where(limpa[:, :, 3] >= 240, 255, 0).astype(np.uint8)
        entrada = Image.fromarray(limpa, "RGBA")
    
    torch.cuda.reset_peak_memory_stats()
    t_gen = time.monotonic()
    print(f"[TRELLIS] Reconstruindo malha 3D (seed {seed_3d})...", flush=True)
    resultados = pipeline.run(
        entrada,
        seed=seed_3d,
        formats=["mesh"],
        sparse_structure_sampler_params={"steps": 12},
        slat_sampler_params={"steps": 12}
    )
    torch.cuda.synchronize()
    tempo_inferencia = time.monotonic() - t_gen
    
    malha = resultados["mesh"][0]
    vertices = malha.vertices.detach().cpu().numpy()
    faces = malha.faces.detach().cpu().numpy().astype(np.int32)
    assert malha.vertex_attrs is not None, "TRELLIS não retornou cores"
    cores = malha.vertex_attrs[:, :3].detach().cpu().numpy()
    
    print(f"[TRELLIS] Malha bruta: {len(vertices)} vértices, {len(faces)} faces.", flush=True)
    
    # Decimação preliminar para parametrização UV rápida
    geometria = o3d.geometry.TriangleMesh(o3d.utility.Vector3dVector(vertices), o3d.utility.Vector3iVector(faces))
    geometria.vertex_colors = o3d.utility.Vector3dVector(np.clip(cores, 0, 1))
    if len(faces) > 20000:
        geometria = geometria.simplify_quadric_decimation(20000)
    
    v_simp = np.asarray(geometria.vertices)
    f_simp = np.asarray(geometria.triangles)
    c_simp = np.asarray(geometria.vertex_colors)
    
    print(f"[TRELLIS] Gerando atlas UV com xatlas...", flush=True)
    v_uv, f_uv, uv, textura = criar_textura(v_simp, f_simp, c_simp, tamanho=1024)
    
    # TRELLIS z-up -> glTF y-up
    v_export = v_uv @ np.array([[1, 0, 0], [0, 0, -1], [0, 1, 0]])
    material = trimesh.visual.material.PBRMaterial(
        baseColorTexture=textura,
        metallicFactor=0.0,
        roughnessFactor=0.85,
        doubleSided=True
    )
    exportavel = trimesh.Trimesh(v_export, f_uv, process=False, visual=trimesh.visual.TextureVisuals(uv=uv, material=material))
    
    temp = destino_glb.with_suffix(".glb.tmp")
    temp.write_bytes(exportavel.export(file_type="glb"))
    temp.replace(destino_glb)
    
    duracao_total = time.monotonic() - t0
    pico_vram = round(torch.cuda.max_memory_allocated() / (1024**3), 2)
    print(f"[TRELLIS] Raw GLB exportado em {destino_glb} ({duracao_total:.1f}s, pico {pico_vram} GiB)", flush=True)
    
    resultado = {
        "arquivo": str(destino_glb),
        "seed_3d": seed_3d,
        "faces_brutas": len(faces),
        "faces_exportadas": len(f_uv),
        "tempo_carga_s": round(t_carga, 2),
        "tempo_inferencia_s": round(tempo_inferencia, 2),
        "tempo_total_s": round(duracao_total, 2),
        "pico_vram_gib": pico_vram,
        "gpu": torch.cuda.get_device_name(0)
    }
    return resultado


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description="Reconstrutor TRELLIS")
    parser.add_argument("--imagem", type=str, required=True)
    parser.add_argument("--saida", type=str, required=True)
    parser.add_argument("--seed", type=int, default=81000)
    parser.add_argument("--remover-fundo", action="store_true", default=True)
    args = parser.parse_args()
    
    res = reconstruir_3d(args.imagem, args.saida, args.seed, args.remover_fundo)
    print(f"RESULTADO_TRELLIS:{json.dumps(res)}")
