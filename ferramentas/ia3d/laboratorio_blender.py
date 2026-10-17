"""Peças do Colégio Imperial; Blender 5.2 na L4.

Reutiliza primitivas/UV/bake da sede e o Construtor/exportador do quarto.
O objeto exportado fica em escala 1, base no zero, frente +Z no glTF.
"""
import argparse
import copy
import json
import math
from pathlib import Path
import random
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
    c.update(tex=None, base=base, borda=borda or tuple(min(1, v*2.5) for v in base), tinta=(1, 1, 1),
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
        'quadro': material_cfg((0.83, 0.84, 0.80), manchas=0.03, sujeira=0.03, riscos=0.08, forca_borda=0.15, rug=0.42),
        'azul': material_cfg((0.022, 0.11, 0.34), (0.14, 0.29, 0.47), rug=0.64),
        'verde': material_cfg((0.028, 0.16, 0.035), (0.16, 0.22, 0.065), riscos=0.05, manchas=0.18, forca_borda=0.3),
        'ia': material_cfg((0.2, 0.2, 0.2), (0.26, 0.27, 0.24), riscos=0.2, manchas=0.18, sujeira=0.18, forca_borda=0.25)
    })
    ms.CONFIG_MATERIAL['laminado'].update(tex='formica_cinza', tinta=(0.47, 0.49, 0.49), riscos=0.65,
                                           manchas=0.28, sujeira=0.3, forca_borda=0.85)


def painel(chave, w, h, x, y0, z, nome):
    # Plano de frente +Z do jogo = -Y Blender, com UV de origem preservada.
    o = ms._objeto(nome, [ms.G(x-w/2, y0, z), ms.G(x+w/2, y0, z),
                         ms.G(x+w/2, y0+h, z), ms.G(x-w/2, y0+h, z)], [(0, 1, 2, 3)], chave)
    uv = o.data.uv_layers.new(name='UV_original')
    for l, t in zip(uv.data, [(0, 0), (1, 0), (1, 1), (0, 1)]): l.uv = t
    ms.PARTES.append(o)
    return o


def etiqueta(x, y, z, w=0.047, h=0.024):
    painel('etiqueta', w, h, x, y, z, 'patrimonio')
    FONTES['etiqueta'] = P / 'texturas_laboratorio/etiqueta.png'


def parafuso(x, y, z, r=0.0025):
    ms.tubo('aco_lab', (x, y, z-0.001), (x, y, z+0.001), r, seg=8, nome='parafuso')
    ms.caixa('cavidade', r*1.3, r*0.22, 0.0004, x, y-r*0.11, z+0.0011, bevel=0, nome='fenda')


def tomada(x, y, z, w=0.034, h=0.031):
    ms.caixa('marfim', w, h, 0.003, x, y, z, bevel=0.002, nome='tomada')
    for dx, dy in [(-0.008, 0.011), (0.008, 0.011), (0, 0.022)]:
        ms.tubo('cavidade', (x+dx, y+dy, z+0.001), (x+dx, y+dy, z+0.002), 0.0021, seg=8, nome='furo_tomada')


def bancada():
    ms.caixa('laminado', 2.4, 0.025, 0.7, 0, 0.725, 0, bevel=0.0025, nome='tampo_formica')
    ms.caixa('preto', 2.394, 0.021, 0.004, 0, 0.727, 0.347, bevel=0.0007, nome='fita_borda')
    for x in [-1.15, -0.4, 0.4, 1.15]:
        for z in [-0.275, 0.275]:
            ms.caixa('aco_lab', 0.035, 0.705, 0.035, x, 0.02, z, bevel=0.0015, nome='perna_aco')
            ms.caixa('borracha_lab', 0.048, 0.02, 0.048, x, 0, z, bevel=0.002, nome='ponteira')
        ms.caixa('aco_lab', 0.03, 0.035, 0.57, x, 0.13, 0, bevel=0.001, nome='travessa')
        ms.caixa('aco_lab', 0.035, 0.035, 0.57, x, 0.69, 0, bevel=0.001, nome='suporte_tampo')
    for z in [-0.275, 0.275]:
        ms.caixa('aco_lab', 2.29, 0.04, 0.025, 0, 0.68, z, bevel=0.001, nome='longarina')
    ms.caixa('aco_lab', 2.27, 0.085, 0.07, 0, 0.59, -0.28, bevel=0.001, nome='calha_tomadas')
    for x in [-0.97, -0.65, -0.17, 0.15, 0.63, 0.95]: tomada(x, 0.616, -0.242)
    for x in [-0.8, 0, 0.8]:
        ms.cilindro('preto', 0.025, 0.002, x, 0.748, -0.23, seg=20, nome='passa_fios')
        ms.caixa('cavidade', 0.028, 0.001, 0.006, x, 0.7493, -0.23, bevel=0.001, nome='abertura_passafios')
    etiqueta(1.07, 0.692, 0.289, w=0.08, h=0.022)


def gabinete():
    ms.caixa('chapa', 0.18, 0.388, 0.4, 0, 0.012, -0.01, bevel=0.003, nome='chassi')
    ms.caixa('preto', 0.178, 0.383, 0.023, 0, 0.014, 0.1985, bevel=0.004, seg=2, nome='frente_abs')
    # Tampa lateral, emendas e parafusos; grelha inferior sem vidro e sem marca.
    ms.caixa('chapa', 0.0015, 0.34, 0.35, 0.089, 0.033, -0.016, bevel=0.0005, nome='tampa_lateral')
    for y in [0.045, 0.355]:
        for z in [-0.17, 0.15]:
            ms.tubo('aco_lab', (0.089, y, z), (0.090, y, z), 0.003, seg=8, nome='parafuso_lateral')
    for z in [0.192, 0.174]:
        ms.caixa('cavidade', 0.002, 0.285, 0.0015, 0.0895, 0.06, z, bevel=0, nome='emenda')
    for y in [0.303, 0.349]:
        ms.caixa('cavidade', 0.15, 0.042, 0.0015, 0, y, 0.210, bevel=0.001, nome='baia_525')
        ms.caixa('preto', 0.143, 0.035, 0.002, 0, y+0.003, 0.2105, bevel=0.001, nome='tampa_baia')
    ms.caixa('cavidade', 0.115, 0.0018, 0.002, -0.005, 0.326, 0.212, bevel=0, nome='fenda_dvd')
    ms.caixa('aco_lab', 0.011, 0.003, 0.002, 0.053, 0.310, 0.212, bevel=0.0005, nome='ejetar')
    for x in [-0.053, -0.031]:
        ms.caixa('cavidade', 0.013, 0.005, 0.002, x, 0.242, 0.211, bevel=0.0005, nome='usb2')
    for x in [0.028, 0.047]:
        ms.tubo('cavidade', (x, 0.245, 0.21), (x, 0.245, 0.212), 0.0032, seg=10, nome='audio')
    ms.tubo('aco_lab', (0.05, 0.279, 0.21), (0.05, 0.279, 0.212), 0.009, seg=16, nome='botao_power')
    for y in [0.045+i*0.009 for i in range(16)]:
        ms.caixa('cavidade', 0.12, 0.0026, 0.0012, 0, y, 0.211, bevel=0.0006, nome='grelha_frente')
    etiqueta(-0.022, 0.203, 0.212, w=0.075, h=0.025)
    # Traseira: fonte ATX, ventoinha, espelho I/O e quatro slots.
    ms.caixa('aco_lab', 0.15, 0.34, 0.002, 0, 0.035, -0.209, bevel=0.001, nome='traseira')
    for i in range(7):
        ms.caixa('cavidade', 0.079, 0.003, 0.001, -0.014, 0.318+i*0.006, -0.2105, bevel=0, nome='grelha_fonte')
    ms.caixa('cavidade', 0.028, 0.018, 0.002, 0.046, 0.338, -0.211, bevel=0.001, nome='iec_c14')
    ms.caixa('aluminio', 0.039, 0.143, 0.002, -0.043, 0.153, -0.211, bevel=0.001, nome='espelho_io')
    for i in range(5): ms.caixa('cavidade', 0.025, 0.009, 0.001, -0.043, 0.165+i*0.024, -0.212, bevel=0.001, nome='conector_io')
    for i in range(4): ms.caixa('cavidade', 0.115, 0.012, 0.001, 0.005, 0.055+i*0.019, -0.211, bevel=0.001, nome='slot_pci')
    for x in [-0.065, 0.065]:
        for z in [-0.15, 0.15]: ms.cilindro('borracha_lab', 0.013, 0.012, x, 0, z, seg=10, nome='pe')


def monitor():
    global TELA
    b = mb.Construtor('lab_monitor', P/'texturas_laboratorio', 17105004)
    preto = b.material('preto', cor=(0.021, 0.023, 0.027))
    tela = b.material('tela', cor=(0.003, 0.006, 0.009))
    led = b.material('led', cor=(0.05, 0.6, 0.1))
    W, H, sw, sh = 0.38, 0.38, 0.34544, 0.25908
    yf, yb, baixo, topo_tela = -0.037, 0.022, 0.069, 0.36
    base_tela = topo_tela-sh
    bs = (W-sw)/2
    b.cilindro((0, 0, 0.007), 0.09, 0.014, preto, segmentos=40, raio2=0.085)
    b.caixa((-0.021, -0.01, 0.014), (0.021, 0.029, 0.12), preto, bisel=0.003)
    for lo, hi in [((-W/2, yf, baixo), (-sw/2, yb, H)), ((sw/2, yf, baixo), (W/2, yb, H)),
                   ((-sw/2, yf, topo_tela), (sw/2, yb, H)), ((-sw/2, yf, baixo), (sw/2, yb, base_tela))]:
        b.caixa(lo, hi, preto, bisel=0.002)
    b.caixa((-0.16, 0.006, 0.085), (0.16, 0.038, 0.35), preto, bisel=0.007, segmentos_bisel=2)
    yt = yf+0.0012
    b.quad((-sw/2, yt, base_tela), (sw/2, yt, base_tela), (sw/2, yt, topo_tela), (-sw/2, yt, topo_tela), tela)
    for i in range(5): b.caixa((0.065+i*0.016, yf-0.0007, 0.079), (0.074+i*0.016, yf, 0.083), preto, bisel=0.0005)
    b.quad((0.15, yf-0.0002, 0.080), (0.153, yf-0.0002, 0.080), (0.153, yf-0.0002, 0.082), (0.15, yf-0.0002, 0.082), led)
    for i in range(12): b.caixa((-0.105, 0.0378, 0.25+i*0.005), (0.105, 0.0385, 0.252+i*0.005), preto, bisel=0)
    o = b.objeto()
    o.data.uv_layers.active.name = 'UV_original'
    for m in o.data.materials: m.name = m.name.removeprefix('lab_monitor_')
    ms.PARTES.append(o)
    TELA = {'centro_construcao': [0, yt, (base_tela+topo_tela)/2], 'tamanho_visivel_m': [sw, sh]}


def estabilizador():
    ms.caixa('chapa', 0.25, 0.088, 0.176, 0, 0.012, -0.002, bevel=0.005, seg=2, nome='carcaca')
    ms.caixa('preto', 0.246, 0.084, 0.008, 0, 0.014, 0.086, bevel=0.003, nome='frente')
    ms.caixa('cavidade', 0.025, 0.026, 0.002, -0.086, 0.049, 0.090, bevel=0.002, nome='chave')
    ms.caixa('led', 0.006, 0.003, 0.001, -0.045, 0.061, 0.090, bevel=0.001, nome='led_verde')
    etiqueta(0.059, 0.041, 0.091, w=0.072, h=0.026)
    for x in [-0.085, 0.085]:
        for z in [-0.055, 0.055]: ms.cilindro('borracha_lab', 0.011, 0.012, x, 0, z, seg=10, nome='pe')
    for i in range(13):
        ms.caixa('cavidade', 0.002, 0.033, 0.0023, 0.1245, 0.037, -0.06+i*0.009, bevel=0.0005, nome='ventilacao_lateral')
    # Tomadas em duas duplas atrás; seus recessos mantêm-se dentro do envelope.
    for x in [-0.078, -0.026, 0.026, 0.078]:
        ms.caixa('cavidade', 0.034, 0.031, 0.001, x, 0.043, -0.090, bevel=0.002, nome='tomada_traseira')
        for dx, dy in [(-0.008, 0.011), (0.008, 0.011), (0, 0.022)]:
            ms.tubo('aco_lab', (x+dx, 0.043+dy, -0.0905), (x+dx, 0.043+dy, -0.091), 0.0018, seg=8, nome='contato')
    for x in [-0.111, 0.111]: parafuso(x, 0.082, 0.090)


def quadro():
    w, h, moldura = 1.2, 0.9, 0.022
    ms.caixa('marfim', w-0.015, h-0.015, 0.013, 0, 0.0075, -0.02, bevel=0.002, nome='fundo')
    painel('quadro', w-2*moldura, h-2*moldura, 0, moldura, -0.011, 'superficie_plana')
    FONTES['quadro'] = P/'texturas_laboratorio/quadro.png'
    for x in [-w/2+moldura/2, w/2-moldura/2]:
        ms.caixa('aluminio', moldura, h, 0.026, x, 0, -0.015, bevel=0.003, seg=2, nome='moldura_vertical')
    for y in [0, h-moldura]:
        ms.caixa('aluminio', w-2*moldura, moldura, 0.026, 0, y, -0.015, bevel=0.003, seg=2, nome='moldura_horizontal')
    for x in [-0.582, 0.582]:
        for y in [0.006, 0.87]: ms.caixa('preto', 0.028, 0.024, 0.028, x, y, -0.015, bevel=0.003, nome='cantoneira')
    ms.caixa('aluminio', 1.04, 0.008, 0.058, 0, 0.021, 0.003, bevel=0.001, nome='bandeja')
    ms.caixa('aluminio', 1.04, 0.014, 0.004, 0, 0.021, 0.03, bevel=0.001, nome='aba_bandeja')


def cadeira_reserva():
    """Reserva se as duas reconstruções perderem pernas ou fundirem a concha."""
    perfil = [(0.44, 0.23), (0.423, 0.16), (0.425, -0.10), (0.46, -0.175),
              (0.53, -0.21), (0.66, -0.23), (0.79, -0.225), (0.80, -0.215)]
    verts, faces = [], []
    for i, (y, z) in enumerate(perfil):
        for j in range(17):
            u = (j/16-0.5)*2
            verts.append(ms.G(u*0.215*(0.97 if i == 7 else 1), y+0.02*u*u, z+0.018*u*u))
    for i in range(len(perfil)-1):
        for j in range(16):
            k = i*17+j; faces.append((k, k+1, k+18, k+17))
    o = ms._objeto('concha_procedural', verts, faces, 'azul'); ms._ativar(o)
    m = o.modifiers.new('Espessura_concha', 'SOLIDIFY'); m.thickness=0.005
    bpy.ops.object.modifier_apply(modifier=m.name); ms.PARTES.append(o)
    for sx in [-1, 1]:
        for sz in [-1, 1]:
            ms.tubo('aco_lab', (sx*0.205, 0.012, sz*0.22), (sx*0.165, 0.435, sz*0.15), 0.010, seg=10, nome='perna')
            ms.cilindro('borracha_lab', 0.012, 0.016, sx*0.205, 0, sz*0.22, seg=10, nome='ponteira')
        ms.tubo('aco_lab', (sx*0.165, 0.425, -0.15), (sx*0.165, 0.425, 0.15), 0.009, seg=8, nome='trilho_concha')


def samambaia_reserva():
    """Folhas pinadas explícitas para o caso de massa fundida nas duas tentativas."""
    ms.cilindro('preto', 0.052, 0.12, 0, 0, 0, r2=0.071, seg=24, nome='vaso')
    ms.toro('preto', 0.07, 0.004, 0, 0.119, 0, seg=24, seg_r=6, nome='borda_vaso')
    ms.cilindro('terra', 0.066, 0.003, 0, 0.115, 0, seg=24, nome='terra')
    verts, faces = [], []
    for i in range(28):
        a = i*2.399963
        radial = Vector((math.cos(a), 0, math.sin(a)))
        lateral = Vector((-math.sin(a), 0, math.cos(a)))
        R = 0.13+0.045*(i%4)/3; alto=0.16+0.045*(i%3)/2
        novo = i%7 == 0
        if novo: R=0.08
        def centro(t): return radial*(0.013+R*t)+Vector((0, 0.118+alto*math.sin(math.pi*t*(0.7 if novo else 1.0))-0.025*t, 0))
        pts = [tuple(centro(k/12)) for k in range(13)]
        for k in range(12): ms.tubo('verde', pts[k], pts[k+1], 0.0005, seg=5, nome='raquis', tampas=False)
        for k in range(1, 13):
            t=k/13; comprimento=0.055*(math.sin(math.pi*t)**0.4)
            for sinal in [-1, 1]:
                tt=t+(0.017 if sinal < 0 else 0)
                c=centro(tt)
                tangente=(centro(min(1,tt+0.01))-centro(max(0,tt-0.01))).normalized()
                normal=tangente.cross(lateral).normalized()
                if normal.y < 0: normal=-normal
                ponta=c+lateral*(sinal*comprimento)+tangente*0.013
                meio=(c+ponta)/2; largura=0.009*(1-t*0.5)
                v=[c, meio+tangente*largura, ponta, meio-tangente*largura, meio+normal*0.002]
                inicio=len(verts); verts.extend(ms.G(*p) for p in v)
                faces.extend([(inicio,inicio+1,inicio+4),(inicio,inicio+4,inicio+3),
                              (inicio+1,inicio+2,inicio+4),(inicio+4,inicio+2,inicio+3)])
    o=ms._objeto('frondes_pinadas',verts,faces,'verde'); ms.PARTES.append(o)


def importar_trellis(arquivo, giro):
    bpy.ops.import_scene.gltf(filepath=str(arquivo))
    ms.PARTES[:] = [o for o in bpy.context.scene.objects if o.type == 'MESH']
    o = ms.juntar()
    if giro:
        o.rotation_euler.z = math.radians(giro)
        ms._ativar(o); bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
    o.data.uv_layers.active.name = 'UV_original'
    for i, m in enumerate(o.data.materials):
        fonte = next((n.image for n in m.node_tree.nodes if n.type == 'TEX_IMAGE' and n.image), None)
        m.name = 'ia' if i == 0 else f'ia_{i}'
        ms.CONFIG_MATERIAL[m.name] = copy.deepcopy(ms.CONFIG_MATERIAL['ia'])
        if fonte: FONTES[m.name] = fonte
    tri = sum(len(p.vertices)-2 for p in o.data.polygons)
    if tri >= 9000:
        ms._ativar(o)
        mod = o.modifiers.new('Limite_9000', 'DECIMATE'); mod.ratio = 8800/tri
        bpy.ops.object.modifier_apply(modifier=mod.name)
    return o


def assar(o, res, nome):
    img = bpy.data.images.new('cor_final', res, res, alpha=False)
    for slot in o.material_slots:
        mat = slot.material
        chave = mat.name.split('.')[0]
        alvo = ms.montar_shader(mat, chave, P/'texturas_laboratorio', img)
        if max(o.dimensions) < 0.85:
            for n in mat.node_tree.nodes:
                if n.bl_idname == 'ShaderNodeBevel': n.inputs['Radius'].default_value = 0.0035
                # A máscara original de 3,2/m atravessa o gabinete inteiro: 18/m
                # quebra os riscos em marcas locais de alguns centímetros.
                if n.bl_idname == 'ShaderNodeTexNoise' and abs(n.inputs['Scale'].default_value-3.2) < 0.01:
                    n.inputs['Scale'].default_value = 18
        if chave in FONTES:
            nt = mat.node_tree
            mix = next(n for n in nt.nodes if n.bl_idname == 'ShaderNodeMix')
            fonte = FONTES[chave]
            if isinstance(fonte, Path): fonte = bpy.data.images.load(str(fonte), check_existing=True)
            uv = nt.nodes.new('ShaderNodeUVMap'); uv.uv_map = 'UV_original'
            tex = nt.nodes.new('ShaderNodeTexImage'); tex.image = fonte
            nt.links.new(uv.outputs['UV'], tex.inputs['Vector'])
            cor = tex.outputs['Color']
            if nome == 'cadeira_polipropileno_azul' and chave.startswith('ia'):
                hsv = nt.nodes.new('ShaderNodeSeparateColor'); hsv.mode = 'HSV'
                nt.links.new(cor, hsv.inputs['Color'])
                ajuste = nt.nodes.new('ShaderNodeHueSaturation')
                ajuste.inputs['Hue'].default_value = 0.59
                ajuste.inputs['Saturation'].default_value = 1.15
                ajuste.inputs['Value'].default_value = 0.72
                nt.links.new(cor, ajuste.inputs['Color'])
                cor = ms._misturar(nt, cor, ajuste.outputs['Color'], ms._rampa(nt,hsv.outputs[1],0.08,0.25))
                # Retoca pixels claros na concha junto à alça, preservando o aço
                # das pernas e a abertura geométrica (não acrescenta faces).
                coord = nt.nodes.new('ShaderNodeTexCoord')
                xyz = nt.nodes.new('ShaderNodeSeparateXYZ'); nt.links.new(coord.outputs['Object'],xyz.inputs['Vector'])
                def comparar(entrada, operacao, valor):
                    n=nt.nodes.new('ShaderNodeMath'); n.operation=operacao
                    nt.links.new(entrada,n.inputs[0]); n.inputs[1].default_value=valor
                    return n.outputs[0]
                ab=nt.nodes.new('ShaderNodeMath'); ab.operation='ABSOLUTE'; nt.links.new(xyz.outputs['X'],ab.inputs[0])
                fatores=[comparar(xyz.outputs['Z'],'GREATER_THAN',0.48),comparar(ab.outputs[0],'LESS_THAN',0.12),
                         comparar(hsv.outputs[2],'GREATER_THAN',0.15),comparar(hsv.outputs[1],'LESS_THAN',0.25)]
                fator=fatores[0]
                for f in fatores[1:]:
                    n=nt.nodes.new('ShaderNodeMath'); n.operation='MULTIPLY'
                    nt.links.new(fator,n.inputs[0]); nt.links.new(f,n.inputs[1]); fator=n.outputs[0]
                cor=ms._misturar(nt,cor,(0.02,0.09,0.28),fator)
            nt.links.new(cor, mix.inputs[6]); nt.links.new(cor, mix.inputs[7])
            nt.nodes.active = alvo
            alvo.select = True
    ms._ativar(o)
    bpy.ops.object.bake(type='DIFFUSE', pass_filter={'COLOR'}, margin=10, margin_type='EXTEND', use_clear=True)
    return img


def executar(a):
    global TELA
    inicio = time.time()
    cfg = json.loads(a.config.read_text())['pecas'][a.peca]
    bpy.ops.wm.read_factory_settings(use_empty=True)
    ms.PARTES.clear(); ms.MATERIAIS.clear(); FONTES.clear(); TELA = None
    ms.RNG.seed(cfg['semente_geometria'])
    configurar_materiais()
    if a.peca == 'cadeira_polipropileno_azul' and a.entrada:
        ms.CONFIG_MATERIAL['ia'].update(forca_borda=0.4, manchas=0.28, riscos=0.25, sujeira=0.2)
    if a.entrada:
        o = importar_trellis(a.entrada, a.giro)
    else:
        {'bancada_laboratorio': bancada, 'gabinete_preto_antigo': gabinete,
         'monitor_lcd_17': monitor, 'estabilizador': estabilizador, 'quadro_branco': quadro,
         'cadeira_polipropileno_azul': cadeira_reserva, 'samambaia_vaso': samambaia_reserva}[a.peca]()
        o = ms.juntar()
    ajuste = ms.ajustar_ao_alvo(o, cfg['alvo_m_LxAxP'])
    if a.peca == 'samambaia_vaso' and a.entrada:
        # As folhas não recebem lascas de tinta ou riscos de plástico; esses
        # efeitos continuam no vaso. Conserva a cor e UV originais do TRELLIS.
        originais = list(o.data.materials)
        substitutos = {}
        for i, mat in enumerate(originais):
            chave = f'folhas_ia_{i}'
            novo = mat.copy(); novo.name = chave
            o.data.materials.append(novo); substitutos[i] = len(o.data.materials)-1
            ms.CONFIG_MATERIAL[chave] = material_cfg((0.04, 0.2, 0.04), riscos=0, manchas=0.04, sujeira=0.04, forca_borda=0)
            if mat.name in FONTES: FONTES[chave] = FONTES[mat.name]
        for face in o.data.polygons:
            z = sum(o.data.vertices[v].co.z for v in face.vertices)/len(face.vertices)
            if z > cfg['alvo_m_LxAxP'][1]*0.38: face.material_index = substitutos[face.material_index]
    if TELA:
        TELA['centro_tela_m'] = [TELA['centro_construcao'][0], TELA['centro_construcao'][2], -TELA['centro_construcao'][1]]
        assert max(abs(f-1) for f in ajuste['fator_LxAxP']) < 0.001, 'Recalcular tela se a geometria for reescalada'
    if not o.data.uv_layers: o.data.uv_layers.new(name='UV_original')
    uv = o.data.uv_layers.new(name='UV_bake'); o.data.uv_layers.active = uv
    uv.active_render = True
    ms.suavizar(o); ms.desdobrar(o); ms.configurar_cycles(True, 32)
    especiais = {i: slot.material.name.split('.')[0] for i, slot in enumerate(o.material_slots)
                 if slot.material.name.split('.')[0] in ('led', 'tela')}
    faces_especiais = {p.index: especiais[p.material_index] for p in o.data.polygons if p.material_index in especiais}
    imagem = assar(o, cfg['textura_px'], a.peca)
    # A textura de origem deixa de ser necessária no glTF, que usa apenas o atlas assado.
    while len(o.data.uv_layers) > 1:
        o.data.uv_layers.remove(o.data.uv_layers['UV_original'])
    ms.material_final(o, imagem, 0.67, a.peca)
    for p in o.data.polygons: p.material_index = 0
    for chave in sorted(set(faces_especiais.values())):
        anterior = bpy.data.materials.get(chave)
        if anterior: anterior.name = chave+'_fonte'
        m = bpy.data.materials.new(chave); m.use_nodes = True
        pr = m.node_tree.nodes.get('Principled BSDF'); pr.inputs['Metallic'].default_value = 0
        pr.inputs['Base Color'].default_value = (0.003, 0.006, 0.009, 1) if chave == 'tela' else (0.03, 0.55, 0.07, 1)
        pr.inputs['Roughness'].default_value = 0.27 if chave == 'tela' else 0.4
        if chave == 'led':
            pr.inputs['Emission Color'].default_value = (0.03, 0.5, 0.06, 1); pr.inputs['Emission Strength'].default_value = 0.6
        indice = len(o.data.materials); o.data.materials.append(m)
        for p in o.data.polygons:
            if faces_especiais.get(p.index) == chave: p.material_index = indice
    if TELA:
        # O recálculo global do Construtor pode virar o plano aberto da tela.
        # A face visível precisa ter normal -Y Blender = +Z glTF.
        bm = bmesh.new(); bm.from_mesh(o.data)
        inverter = [f for f in bm.faces if o.data.materials[f.material_index].name == 'tela' and f.normal.y > 0]
        bmesh.ops.reverse_faces(bm, faces=inverter)
        bm.to_mesh(o.data); bm.free(); o.data.update()
    bpy.context.view_layer.update()
    tri = sum(len(p.vertices)-2 for p in o.data.polygons)
    assert tri < 10000, tri
    a.saida.mkdir(parents=True, exist_ok=True); a.previas.mkdir(parents=True, exist_ok=True)
    o.name = a.peca
    mb.exportar_glb(o, a.saida/f'{a.peca}.glb')
    if TELA:
        meta = dict(peca=a.peca, centro_tela_m=TELA['centro_tela_m'], tamanho_visivel_m=TELA['tamanho_visivel_m'],
                    normal_tela=[0, 0, 1], eixos='glTF/Godot: x direita, y cima, z frente; origem no centro da base',
                    observacao='Tela plana retangular de 17 polegadas, 4:3; material tela independente, sem emissão.')
        (a.saida/f'{a.peca}_tela.json').write_text(json.dumps(meta, indent=2, ensure_ascii=False))
    dados = dict(peca=a.peca, triangulos=tri, alvo_LxAxP=cfg['alvo_m_LxAxP'],
                 medidas_LxAxP=[round(o.dimensions.x, 6), round(o.dimensions.z, 6), round(o.dimensions.y, 6)],
                 ajuste=ajuste, textura_px=cfg['textura_px'], metallic=0,
                 bake='Cycles OptiX, cor + Bevel/AO/manchas/riscos, 32 amostras',
                 entrada_trellis=str(a.entrada) if a.entrada else None, giro=a.giro)
    cam = ms.preparar_estudio(o, True, 48, 800)
    ms.renderizar(cam, o, a.peca, a.previas)
    dados['segundos'] = round(time.time()-inicio, 2)
    (a.previas/f'{a.peca}_dados.json').write_text(json.dumps(dados, indent=2, ensure_ascii=False))
    print('LABORATORIO_OK', json.dumps(dados), flush=True)


if __name__ == '__main__':
    p = argparse.ArgumentParser()
    p.add_argument('peca'); p.add_argument('--config', type=Path, default=P/'laboratorio.json')
    p.add_argument('--entrada', type=Path); p.add_argument('--giro', type=float, default=0)
    p.add_argument('--saida', type=Path, default=P/'saida_laboratorio/modelos')
    p.add_argument('--previas', type=Path, default=P/'saida_laboratorio/previas')
    executar(p.parse_args(sys.argv[sys.argv.index('--')+1:]))
