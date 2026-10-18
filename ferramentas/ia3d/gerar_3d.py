"""TRELLIS na L4. Exportação texturizada sem renderizadores Gaussian/Octree.

Uso remoto: /content/ia3d-env/bin/python gerar_3d.py mochila [--tentativa 1]
As cores RGB vêm do decodificador de malha do TRELLIS, não de projeção da foto.
"""
import argparse
import json
import os
from pathlib import Path
import sys
import time

os.environ['ATTN_BACKEND'] = 'xformers'
os.environ['SPCONV_ALGO'] = 'native'
sys.path.insert(0, os.environ.get('TRELLIS_RAIZ', '/content/TRELLIS'))
import numpy as np
import torch
import open3d as o3d
import xatlas
import trimesh
from scipy.ndimage import distance_transform_edt
from PIL import Image
from huggingface_hub import snapshot_download
from trellis.pipelines import TrellisImageTo3DPipeline

RAIZ = Path(os.environ.get('IA3D_RAIZ', '/content/ia3d'))
REVISAO_MODELO = '25e0d31ffbebe4b5a97464dd851910efc3002d96'
REVISAO_CODIGO = '442aa1e1afb9014e80681d3bf604e8d728a86ee7'


def criar_textura(vertices, faces, cores, tamanho=1024):
    mapa, triangulos, uv = xatlas.parametrize(vertices, faces)
    cores = cores[mapa]
    pixels_uv = uv * (tamanho - 1)
    pixels_uv[:, 1] = tamanho - 1 - pixels_uv[:, 1]
    textura = np.zeros((tamanho, tamanho, 3), dtype=np.float32)
    mascara = np.zeros((tamanho, tamanho), dtype=bool)
    for indices in triangulos:
        a, b, c = pixels_uv[indices]
        minimo = np.maximum(np.floor(np.minimum(np.minimum(a,b),c)).astype(int), 0)
        maximo = np.minimum(np.ceil(np.maximum(np.maximum(a,b),c)).astype(int), tamanho-1)
        if np.any(maximo < minimo):
            continue
        xx, yy = np.meshgrid(np.arange(minimo[0],maximo[0]+1), np.arange(minimo[1],maximo[1]+1))
        den = (b[1]-c[1])*(a[0]-c[0]) + (c[0]-b[0])*(a[1]-c[1])
        if abs(den) < 1e-10:
            continue
        p = ((b[1]-c[1])*(xx-c[0]) + (c[0]-b[0])*(yy-c[1])) / den
        q = ((c[1]-a[1])*(xx-c[0]) + (a[0]-c[0])*(yy-c[1])) / den
        r = 1-p-q
        dentro = (p >= -1e-5) & (q >= -1e-5) & (r >= -1e-5)
        rgb = p[...,None]*cores[indices[0]] + q[...,None]*cores[indices[1]] + r[...,None]*cores[indices[2]]
        textura[yy[dentro],xx[dentro]] = rgb[dentro]
        mascara[yy[dentro],xx[dentro]] = True
    assert mascara.any(), 'UV sem pixels cobertos'
    # Dilata as bordas das ilhas UV para evitar linhas pretas na filtragem.
    _, indices = distance_transform_edt(~mascara, return_indices=True)
    textura[~mascara] = textura[tuple(indices[:,~mascara])]
    imagem = Image.fromarray((np.clip(textura,0,1)*255).astype(np.uint8))
    return vertices[mapa], triangulos, uv, imagem


def gerar(nome, tentativa):
    inicio = time.time()
    registros = json.loads((RAIZ / 'escolhas.json').read_text())
    escolha = registros[nome]
    pasta = RAIZ / nome
    saida = pasta / f'original_{tentativa}.glb'
    if saida.exists():
        print('JA_EXISTE', saida, flush=True)
        return
    pesos = Path(snapshot_download('microsoft/TRELLIS-image-large',revision=REVISAO_MODELO,allow_patterns=[
        'pipeline.json','ckpts/*ss_flow*','ckpts/*ss_dec*','ckpts/*slat_flow*','ckpts/*slat_dec_mesh*']))
    local = RAIZ / 'modelo_trellis'
    local.mkdir(exist_ok=True)
    config = json.loads((pesos / 'pipeline.json').read_text())
    config['args']['models'] = {k:v for k,v in config['args']['models'].items()
        if k not in ['slat_decoder_gs','slat_decoder_rf']}
    (local / 'pipeline.json').write_text(json.dumps(config))
    if not (local / 'ckpts').exists():
        (local / 'ckpts').symlink_to(pesos / 'ckpts',target_is_directory=True)
    pipeline = TrellisImageTo3DPipeline.from_pretrained(str(local))
    pipeline.cuda()
    entrada = Image.open(escolha['arquivo'])
    if tentativa==1:
        import rembg
        limpa=np.asarray(rembg.remove(entrada,session=rembg.new_session('u2net'))).copy()
        limpa[:,:,3]=np.where(limpa[:,:,3]>=240,255,0).astype(np.uint8)
        entrada=Image.fromarray(limpa,'RGBA')
        entrada.save(pasta/'entrada_sem_sombra.png')
    resultados = pipeline.run(entrada, seed=81000 + list(registros).index(nome)*100+tentativa,
        formats=['mesh'], sparse_structure_sampler_params={'steps': 12},
        slat_sampler_params={'steps': 12})
    malha = resultados['mesh'][0]
    vertices = malha.vertices.detach().cpu().numpy()
    faces = malha.faces.detach().cpu().numpy().astype(np.int32)
    assert malha.vertex_attrs is not None, 'TRELLIS não retornou cores'
    cores = malha.vertex_attrs[:,:3].detach().cpu().numpy()
    print('MALHA',nome,vertices.shape,faces.shape,'CORES',float(cores.min()),float(cores.max()),flush=True)
    np.savez_compressed(pasta / f'malha_{tentativa}.npz',vertices=vertices,faces=faces,cores=cores)
    geometria = o3d.geometry.TriangleMesh(o3d.utility.Vector3dVector(vertices),o3d.utility.Vector3iVector(faces))
    geometria.vertex_colors = o3d.utility.Vector3dVector(np.clip(cores,0,1))
    if len(faces)>20000:
        geometria = geometria.simplify_quadric_decimation(20000)
    v,f,uv,textura = criar_textura(np.asarray(geometria.vertices),np.asarray(geometria.triangles),np.asarray(geometria.vertex_colors))
    # TRELLIS z-up -> glTF y-up. Blender importará novamente em z-up.
    v = v @ np.array([[1,0,0],[0,0,-1],[0,1,0]])
    material = trimesh.visual.material.PBRMaterial(baseColorTexture=textura,
        metallicFactor=0.0, roughnessFactor=0.85, doubleSided=True)
    exportavel = trimesh.Trimesh(v,f,process=False,
        visual=trimesh.visual.TextureVisuals(uv=uv,material=material))
    # O nome final só aparece quando o GLB está completo, evitando baixar
    # um arquivo vazio enquanto o exportador ainda serializa a malha.
    temporario=saida.with_suffix('.glb.part')
    temporario.write_bytes(exportavel.export(file_type='glb'))
    temporario.replace(saida)
    (pasta / f'geracao_{tentativa}.json').write_text(json.dumps({
        'modelo_3d':'microsoft/TRELLIS-image-large','licenca':'MIT',
        'seed_3d':81000+list(registros).index(nome)*100+tentativa,
        'faces_decodificador':len(faces),'faces_bruto':len(f),
        'metodo_textura':'RGB do decodificador de malha; interpolação baricêntrica em atlas UV xatlas',
        'segundos':time.time()-inicio,'entrada':escolha,
        'preprocessamento':'u2net com alfa >=240 sem sombra' if tentativa else 'padrão TRELLIS/u2net',
        'commit_trellis':REVISAO_CODIGO,'revisao_modelo':REVISAO_MODELO
    },ensure_ascii=False,indent=2))
    print('GLB_CONCLUIDO',saida,flush=True)


if __name__ == '__main__':
    argumentos = argparse.ArgumentParser()
    argumentos.add_argument('nome')
    argumentos.add_argument('--tentativa',type=int,default=0,choices=[0,1])
    args = argumentos.parse_args()
    gerar(args.nome,args.tentativa)
