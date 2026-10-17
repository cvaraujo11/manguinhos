"""Peças do Colégio Imperial (variante Argon para o quadro branco); Blender 5.2 na L4.

Otimiza o empacotamento UV do quadro branco para dedicar ~96% × 72% do atlas 1024²
à superfície escrita frontal (aumentando em 3,4× a densidade de texels sem alterar
a resolução de 1024 px do contrato) e renderiza as prévias de frente, três-quartos,
alta e a 4 metros reais de distância (perspectiva FOV 70° vertical, escala 1080p).
"""
import argparse
import copy
import json
import math
from pathlib import Path
import sys
import time

import bpy
import bmesh
from mathutils import Vector

sys.path.insert(0, str(Path(__file__).resolve().parent))
import moveis_blender as mb
import moveis_sede_blender as ms

FONTES = {}
TELA = None
P = Path('/content')


def material_cfg(base, borda=None, **ajustes):
    c = copy.deepcopy(ms.CONFIG_MATERIAL['plastico'])
    c.update(tex=None, base=base, borda=borda or tuple(min(1, v * 2.5) for v in base), tinta=(1, 1, 1),
             riscos=0.5, manchas=0.4, sujeira=0.35, forca_borda=0.7, rug=0.68)
    c.update(ajustes)
    return c


def configurar_materiais():
    ms.CONFIG_MATERIAL.update({
        'preto': material_cfg((0.021, 0.023, 0.027), (0.10, 0.105, 0.11), riscos=0.28, forca_borda=0.55),
        'chapa': material_cfg((0.035, 0.039, 0.043), (0.17, 0.17, 0.15), ferrugem=0.22, riscos=0.28, forca_borda=0.55),
        'aco_lab': material_cfg((0.27, 0.29, 0.29), (0.46, 0.35, 0.22), ferrugem=0.35),
        'aluminio': material_cfg((0.48, 0.5, 0.51), (0.6, 0.6, 0.58), manchas=0.18, sujeira=0.2, forca_borda=0.35),
        'cavidade': material_cfg((0.004, 0.005, 0.006), riscos=0.0, manchas=0.1, forca_borda=0.0),
        'borracha_lab': material_cfg((0.011, 0.013, 0.014), rug=0.9, forca_borda=0.2),
        'marfim': material_cfg((0.61, 0.58, 0.48), riscos=0.15, manchas=0.25),
        'led': material_cfg((0.06, 0.6, 0.11), riscos=0, manchas=0, sujeira=0, forca_borda=0),
        'tela': material_cfg((0.003, 0.006, 0.009), riscos=0, manchas=0, sujeira=0, forca_borda=0, rug=0.25),
        'etiqueta': material_cfg((0.75, 0.74, 0.66), manchas=0.12, sujeira=0.12, riscos=0.15, forca_borda=0.3),
        # No quadro branco, riscos=0 evita que riscos claros apaguem os traços escuros do marcador
        'quadro': material_cfg((0.88, 0.89, 0.86), manchas=0.015, sujeira=0.015, riscos=0.0, forca_borda=0.06, rug=0.38),
        'azul': material_cfg((0.022, 0.11, 0.34), (0.14, 0.29, 0.47), rug=0.64),
        'verde': material_cfg((0.028, 0.16, 0.035), (0.16, 0.22, 0.065), riscos=0.05, manchas=0.18, forca_borda=0.3),
        'ia': material_cfg((0.2, 0.2, 0.2), (0.26, 0.27, 0.24), riscos=0.2, manchas=0.18, sujeira=0.18, forca_borda=0.25)
    })
    ms.CONFIG_MATERIAL['laminado'].update(tex='formica_cinza', tinta=(0.47, 0.49, 0.49), riscos=0.65,
                                           manchas=0.28, sujeira=0.3, forca_borda=0.85)


def painel(chave, w, h, x, y0, z, nome):
    o = ms._objeto(nome, [ms.G(x - w / 2, y0, z), ms.G(x + w / 2, y0, z),
                          ms.G(x + w / 2, y0 + h, z), ms.G(x - w / 2, y0 + h, z)], [(0, 1, 2, 3)], chave)
    uv = o.data.uv_layers.new(name='UV_original')
    for l, t in zip(uv.data, [(0, 0), (1, 0), (1, 1), (0, 1)]):
        l.uv = t
    ms.PARTES.append(o)
    return o


def quadro():
    w, h, moldura = 1.2, 0.9, 0.022
    ms.caixa('marfim', w - 0.015, h - 0.015, 0.013, 0, 0.0075, -0.02, bevel=0.002, nome='fundo')
    painel('quadro', w - 2 * moldura, h - 2 * moldura, 0, moldura, -0.011, 'superficie_plana')
    FONTES['quadro'] = P / 'texturas_laboratorio/quadro.png'
    for x in [-w / 2 + moldura / 2, w / 2 - moldura / 2]:
        ms.caixa('aluminio', moldura, h, 0.026, x, 0, -0.015, bevel=0.003, seg=2, nome='moldura_vertical')
    for y in [0, h - moldura]:
        ms.caixa('aluminio', w - 2 * moldura, moldura, 0.026, 0, y, -0.015, bevel=0.003, seg=2, nome='moldura_horizontal')
    for x in [-0.582, 0.582]:
        for y in [0.006, 0.87]:
            ms.caixa('preto', 0.028, 0.024, 0.028, x, y, -0.015, bevel=0.003, nome='cantoneira')
    ms.caixa('aluminio', 1.04, 0.008, 0.058, 0, 0.021, 0.003, bevel=0.001, nome='bandeja')
    ms.caixa('aluminio', 1.04, 0.014, 0.004, 0, 0.021, 0.03, bevel=0.001, nome='aba_bandeja')


def otimizar_uv_quadro(o):
    """Reserva [0.02, 0.98] x [0.25, 0.97] do UV_bake para a superfície escrita do quadro.

    As demais ilhas (moldura, bandeja, cantoneiras e verso) ficam empacotadas sem
    sobreposição na faixa inferior [0.02, 0.98] x [0.02, 0.21].
    """
    uv_orig = o.data.uv_layers['UV_original'].data
    uv_bake = o.data.uv_layers['UV_bake'].data
    for poly in o.data.polygons:
        mat_nome = o.material_slots[poly.material_index].material.name.split('.')[0]
        if mat_nome == 'quadro':
            for li in poly.loop_indices:
                u0, v0 = uv_orig[li].uv
                uv_bake[li].uv = (0.02 + u0 * 0.96, 0.25 + v0 * 0.72)
        else:
            for li in poly.loop_indices:
                u, v = uv_bake[li].uv
                uv_bake[li].uv = (0.02 + u * 0.96, 0.02 + v * 0.19)
    o.data.update()


def assar(o, res, nome):
    img = bpy.data.images.new('cor_final', res, res, alpha=False)
    for slot in o.material_slots:
        mat = slot.material
        chave = mat.name.split('.')[0]
        alvo = ms.montar_shader(mat, chave, P / 'texturas_laboratorio', img)
        if chave in FONTES:
            nt = mat.node_tree
            mix = next(n for n in nt.nodes if n.bl_idname == 'ShaderNodeMix')
            fonte = FONTES[chave]
            if isinstance(fonte, Path):
                fonte = bpy.data.images.load(str(fonte), check_existing=True)
            uv = nt.nodes.new('ShaderNodeUVMap')
            uv.uv_map = 'UV_original'
            tex = nt.nodes.new('ShaderNodeTexImage')
            tex.image = fonte
            tex.interpolation = 'Cubic'
            nt.links.new(uv.outputs['UV'], tex.inputs['Vector'])
            cor = tex.outputs['Color']
            nt.links.new(cor, mix.inputs[6])
            nt.links.new(cor, mix.inputs[7])
            nt.nodes.active = alvo
            alvo.select = True
    ms._ativar(o)
    margem = 4 if nome == 'quadro_branco' else 10
    bpy.ops.object.bake(type='DIFFUSE', pass_filter={'COLOR'}, margin=margem, margin_type='EXTEND', use_clear=True)
    return img


def renderizar_4m(cam, o, nome_base, previas):
    """Renderiza a peça a 4,0 m reais da face frontal com câmera em perspectiva (FOV 70° vertical, 1080p)."""
    cena = bpy.context.scene
    res_x_ant, res_y_ant = cena.render.resolution_x, cena.render.resolution_y
    tipo_ant = cam.data.type
    escala_ant = cam.data.ortho_scale

    # Simula visão em 1ª pessoa do Godot (Jogador.cs: Fov = 70 vertical) em altura 1080p
    cena.render.resolution_x = 1440
    cena.render.resolution_y = 1080
    cam.data.type = 'PERSP'
    cam.data.sensor_fit = 'VERTICAL'
    cam.data.angle = math.radians(70.0)

    h = o.dimensions.z
    # Face frontal do quadro está em y ~ 0 (glTF +Z = Blender -Y); câmera a 4,0 m exatos
    cam.location = (0.0, -4.0, h * 0.5)
    ms.apontar(cam, (0.0, 0.0, h * 0.5))
    cena.render.filepath = str(previas / f'{nome_base}_4m.png')
    bpy.ops.render.render(write_still=True)

    cam.data.type = tipo_ant
    cam.data.ortho_scale = escala_ant
    cena.render.resolution_x, cena.render.resolution_y = res_x_ant, res_y_ant


def renderizar_antigo(caminho_antigo: Path, previas: Path):
    """Importa o GLB antigo num estúdio idêntico e renderiza frente, tres_quartos e 4m para comparação."""
    if not caminho_antigo or not caminho_antigo.exists():
        return
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.gltf(filepath=str(caminho_antigo))
    malhas = [obj for obj in bpy.context.scene.objects if obj.type == 'MESH']
    for obj in malhas:
        ms._ativar(obj)
        bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
    ms.PARTES[:] = malhas
    o_ant = ms.juntar()
    cam = ms.preparar_estudio(o_ant, True, 48, 800)
    ms.renderizar(cam, o_ant, 'quadro_branco_antigo', previas)
    renderizar_4m(cam, o_ant, 'quadro_branco_antigo', previas)


def executar(a):
    global P
    P = a.raiz
    inicio = time.time()
    cfg = json.loads(a.config.read_text())['pecas'][a.peca]
    bpy.ops.wm.read_factory_settings(use_empty=True)
    ms.PARTES.clear()
    ms.MATERIAIS.clear()
    FONTES.clear()
    ms.RNG.seed(cfg['semente_geometria'])
    configurar_materiais()

    if a.peca != 'quadro_branco':
        raise ValueError('laboratorio_blender_argon.py é dedicado ao quadro_branco')

    quadro()
    o = ms.juntar()
    ajuste = ms.ajustar_ao_alvo(o, cfg['alvo_m_LxAxP'])
    if not o.data.uv_layers:
        o.data.uv_layers.new(name='UV_original')
    uv = o.data.uv_layers.new(name='UV_bake')
    o.data.uv_layers.active = uv
    uv.active_render = True
    ms.suavizar(o)
    ms.desdobrar(o)
    otimizar_uv_quadro(o)
    ms.configurar_cycles(True, 32)

    imagem = assar(o, cfg['textura_px'], a.peca)
    while len(o.data.uv_layers) > 1:
        o.data.uv_layers.remove(o.data.uv_layers['UV_original'])
    ms.material_final(o, imagem, 0.38, a.peca)
    for p in o.data.polygons:
        p.material_index = 0

    bpy.context.view_layer.update()
    tri = sum(len(p.vertices) - 2 for p in o.data.polygons)
    assert tri < 2000, tri
    a.saida.mkdir(parents=True, exist_ok=True)
    a.previas.mkdir(parents=True, exist_ok=True)

    o.name = a.peca
    mb.exportar_glb(o, a.saida / f'{a.peca}.glb')

    # Salva também o atlas assado em PNG após exportar o GLB (preserva name='cor_final' no glTF)
    imagem.filepath_raw = str(a.saida / f'{a.peca}_cor_final.png')
    imagem.file_format = 'PNG'
    imagem.save()

    dados = dict(
        peca=a.peca,
        triangulos=tri,
        alvo_LxAxP=cfg['alvo_m_LxAxP'],
        medidas_LxAxP=[round(o.dimensions.x, 6), round(o.dimensions.z, 6), round(o.dimensions.y, 6)],
        ajuste=ajuste,
        textura_px=cfg['textura_px'],
        metallic=0,
        bake='Cycles OptiX, cor + Bevel/AO/manchas, UV frontal otimizado (96%x72%), 32 amostras',
        entrada_trellis=None,
        giro=0,
    )
    cam = ms.preparar_estudio(o, True, 48, 800)
    ms.renderizar(cam, o, a.peca, a.previas)
    renderizar_4m(cam, o, a.peca, a.previas)

    if a.antigo:
        renderizar_antigo(a.antigo, a.previas)

    dados['segundos'] = round(time.time() - inicio, 2)
    (a.previas / f'{a.peca}_dados.json').write_text(json.dumps(dados, indent=2, ensure_ascii=False))
    print('LABORATORIO_ARGON_OK', json.dumps(dados), flush=True)


if __name__ == '__main__':
    p = argparse.ArgumentParser()
    p.add_argument('peca', default='quadro_branco', nargs='?')
    p.add_argument('--raiz', type=Path, default=Path('/content'))
    p.add_argument('--config', type=Path, default=Path('/content/laboratorio.json'))
    p.add_argument('--saida', type=Path, default=Path('/content/saida_argon/modelos'))
    p.add_argument('--previas', type=Path, default=Path('/content/saida_argon/previas'))
    p.add_argument('--antigo', type=Path, default=Path('/content/quadro_branco_antigo.glb'))
    argv = sys.argv[sys.argv.index('--') + 1:] if '--' in sys.argv else []
    executar(p.parse_args(argv))
