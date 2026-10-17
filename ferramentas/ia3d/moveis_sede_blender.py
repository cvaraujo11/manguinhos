"""Móveis procedurais da sede da Guanabara Jr. (Blender 5.2, roda na VM do Colab ou local).

blender -b --python moveis_sede_blender.py -- mesa_escritorio --texturas /content/texturas \
    --saida /content/saida_sede/modelos --previas /content/saida_sede/previas --gpu --res 2048

Fluxo de cada peça: geometria em caixas, cilindros e tubos (eixos do jogo: x largura, y altura, z frente)
→ ajuste fino ao alvo L×A×P de moveis_sede.json → UV (Smart UV) → bake de COR (Cycles) de um material
com textura do FLUX, desgaste de borda (nó Bevel), sujeira (AO), riscos e manchas → um único material
Principled (metallic 0) → GLB (textura JPEG) → prévias. Origem no centro da base, frente em +Z do glTF.
Sem as texturas do FLUX (teste local), cada material cai numa cor base.
"""
import argparse
import json
import math
import random
import sys
from pathlib import Path

import bmesh
import bpy
from mathutils import Euler, Vector

PASTA = Path(__file__).resolve().parent if '__file__' in globals() else Path('/content')
PARTES = []
MATERIAIS = {}
RNG = random.Random(7)

# Cada material: textura FLUX (nome do arquivo em --texturas), escala (repetições por metro), cor base de reserva,
# cor da borda lascada, intensidade da borda, riscos, manchas, sujeira nos cantos e rugosidade final.
CONFIG_MATERIAL = {
    'laminado': dict(tex='formica_cinza', escala=1 / 0.7, base=(0.5, 0.5, 0.48), borda=(0.4, 0.29, 0.19), forca_borda=1.0, tinta=(0.88, 0.88, 0.85),
                     riscos=0.6, manchas=0.5, sujeira=0.7, rug=0.5),
    'mdf': dict(tex='mdf_bege', escala=1 / 0.7, base=(0.62, 0.52, 0.38), borda=(0.66, 0.54, 0.4), forca_borda=1.0, tinta=(1.0, 0.82, 0.64),
                riscos=0.7, manchas=0.5, sujeira=0.6, rug=0.6),
    'aco': dict(tex='aco_cinza', escala=1 / 0.6, base=(0.46, 0.48, 0.48), borda=(0.5, 0.46, 0.42), forca_borda=1.0, tinta=(0.72, 0.74, 0.76),
                riscos=0.7, manchas=0.65, sujeira=0.75, rug=0.55, ferrugem=0.7),
    'esmalte': dict(tex='esmalte_amarelado', escala=1 / 0.7, base=(0.8, 0.77, 0.66), borda=(0.42, 0.27, 0.17), forca_borda=1.0, tinta=(1.0, 0.97, 0.84),
                    riscos=0.4, manchas=0.45, sujeira=0.6, rug=0.4, ferrugem=0.45),
    'papelao': dict(tex='papelao', escala=1 / 0.6, base=(0.6, 0.44, 0.27), borda=(0.78, 0.66, 0.48), forca_borda=1.0, tinta=(0.8, 0.68, 0.55),
                    riscos=0.3, manchas=0.7, sujeira=0.7, rug=0.9),
    'tecido_azul': dict(tex='tecido_azul', escala=1 / 0.3, base=(0.12, 0.2, 0.42), borda=(0.3, 0.33, 0.42), forca_borda=0.8, tinta=(0.72, 0.74, 0.82),
                        riscos=0.0, manchas=0.8, sujeira=0.7, rug=0.95),
    'tecido_preto': dict(tex='tecido_preto', escala=1 / 0.3, base=(0.07, 0.07, 0.075), borda=(0.24, 0.24, 0.24), forca_borda=0.9, tinta=(0.85, 0.85, 0.85),
                         riscos=0.0, manchas=0.8, sujeira=0.6, rug=0.95),
    'aco_poste': dict(tex='aco_cinza', escala=1 / 0.6, base=(0.46, 0.48, 0.48), borda=(0.5, 0.46, 0.42), forca_borda=1.0, tinta=(0.72, 0.74, 0.76),
                      riscos=0.7, manchas=0.65, sujeira=0.75, rug=0.55, ferrugem=0.7, furos=(0.0325, 0.33, 0.199)),
    'plastico': dict(tex='plastico_cinza', escala=1 / 0.4, base=(0.16, 0.16, 0.165), borda=(0.36, 0.36, 0.35), forca_borda=1.0, tinta=(0.8, 0.8, 0.8),
                     riscos=0.28, manchas=0.6, sujeira=0.7, rug=0.55),
    'plastico_claro': dict(tex='plastico_cinza', escala=1 / 0.4, base=(0.42, 0.42, 0.41), borda=(0.6, 0.6, 0.58), forca_borda=0.7,
                           riscos=0.5, manchas=0.3, sujeira=0.5, rug=0.5, tinta=(2.4, 2.4, 2.4)),
    'borracha': dict(tex=None, escala=1.0, base=(0.03, 0.03, 0.03), borda=(0.08, 0.08, 0.08), forca_borda=0.3,
                     riscos=0.1, manchas=0.2, sujeira=0.3, rug=0.9),
    'papel': dict(tex=None, escala=1.0, base=(0.78, 0.77, 0.72), borda=(0.85, 0.84, 0.8), forca_borda=0.2,
                  riscos=0.0, manchas=0.7, sujeira=0.5, rug=0.9),
    'cabo_preto': dict(tex=None, escala=1.0, base=(0.025, 0.025, 0.028), borda=(0.06, 0.06, 0.06), forca_borda=0.2,
                       riscos=0.0, manchas=0.2, sujeira=0.2, rug=0.6),
    'cabo_cinza': dict(tex=None, escala=1.0, base=(0.35, 0.35, 0.36), borda=(0.45, 0.45, 0.45), forca_borda=0.2,
                       riscos=0.0, manchas=0.3, sujeira=0.4, rug=0.6),
    'cabo_azul': dict(tex=None, escala=1.0, base=(0.07, 0.2, 0.5), borda=(0.12, 0.28, 0.55), forca_borda=0.2,
                      riscos=0.0, manchas=0.3, sujeira=0.4, rug=0.6),
    'cabo_branco': dict(tex=None, escala=1.0, base=(0.68, 0.66, 0.6), borda=(0.75, 0.74, 0.7), forca_borda=0.2,
                        riscos=0.0, manchas=0.4, sujeira=0.5, rug=0.6),
    'terra': dict(tex=None, escala=1.0, base=(0.1, 0.065, 0.045), borda=(0.15, 0.1, 0.07), forca_borda=0.0,
                  riscos=0.0, manchas=0.8, sujeira=0.2, rug=1.0),
}


# ---------- Construção ----------

def G(x, y, z):
    """Eixos do jogo (x direita, y acima, z frente) para o Blender (x, -z, y): a frente +Z do glTF vira -Y."""
    return Vector((x, -z, y))


def material(chave):
    if chave not in MATERIAIS:
        MATERIAIS[chave] = bpy.data.materials.new(chave)
    return MATERIAIS[chave]


def _objeto(nome, verts, faces, chave):
    malha = bpy.data.meshes.new(nome)
    malha.from_pydata([tuple(v) for v in verts], [], faces)
    malha.update()
    o = bpy.data.objects.new(nome, malha)
    bpy.context.collection.objects.link(o)
    o.data.materials.append(material(chave))
    return o


def _ativar(o):
    bpy.ops.object.select_all(action='DESELECT')
    o.select_set(True)
    bpy.context.view_layer.objects.active = o


def _bevel(o, largura, segmentos):
    if largura <= 0:
        return
    m = o.modifiers.new('b', 'BEVEL')
    m.width = largura
    m.segments = segmentos
    m.limit_method = 'ANGLE'
    m.angle_limit = math.radians(30)
    _ativar(o)
    bpy.ops.object.modifier_apply(modifier=m.name)


def caixa(chave, w, h, d, cx, y0, cz, bevel=0.002, seg=1, rot_y=0.0, rot=(0, 0, 0), nome='caixa'):
    """Caixa com a base em y0, centrada em (cx, cz); w, h, d em x, y, z do jogo. rot em graus (euler do Blender)."""
    hx, hy, hz = w / 2, d / 2, h / 2   # Blender: y é a profundidade
    verts = [(sx * hx, sy * hy, sz * hz) for sx in (-1, 1) for sy in (-1, 1) for sz in (-1, 1)]
    faces = [(0, 1, 3, 2), (4, 6, 7, 5), (0, 4, 5, 1), (2, 3, 7, 6), (0, 2, 6, 4), (1, 5, 7, 3)]
    o = _objeto(nome, verts, faces, chave)
    o.rotation_euler = Euler([math.radians(a) for a in (rot[0], rot[1], rot[2] + rot_y)])
    o.location = G(cx, y0 + h / 2, cz)
    _bevel(o, min(bevel, min(w, h, d) / 2.2), seg)
    PARTES.append(o)
    return o


def cilindro(chave, r, h, cx, y0, cz, r2=None, seg=16, bevel=0.0, tampas=True, nome='cil', escala_xz=(1, 1), rot_y=0.0):
    """Cilindro/cone de eixo vertical, base em y0."""
    bm = bmesh.new()
    bmesh.ops.create_cone(bm, cap_ends=tampas, cap_tris=False, segments=seg, radius1=r, radius2=r if r2 is None else r2, depth=h)
    verts = [v.co.copy() for v in bm.verts]
    faces = [[v.index for v in f.verts] for f in bm.faces]
    bm.free()
    verts = [Vector((v.x * escala_xz[0], v.y * escala_xz[1], v.z)) for v in verts]
    o = _objeto(nome, verts, faces, chave)
    o.location = G(cx, y0 + h / 2, cz)
    o.rotation_euler = Euler((0, 0, math.radians(rot_y)))
    _bevel(o, bevel, 1)
    PARTES.append(o)
    return o


def tubo(chave, p0, p1, r, seg=8, nome='tubo', tampas=True):
    """Cilindro entre dois pontos (eixos do jogo)."""
    a, b = G(*p0), G(*p1)
    d = b - a
    bm = bmesh.new()
    bmesh.ops.create_cone(bm, cap_ends=tampas, cap_tris=False, segments=seg, radius1=r, radius2=r, depth=d.length)
    verts = [v.co.copy() for v in bm.verts]
    faces = [[v.index for v in f.verts] for f in bm.faces]
    bm.free()
    o = _objeto(nome, verts, faces, chave)
    o.location = (a + b) / 2
    o.rotation_mode = 'QUATERNION'
    o.rotation_quaternion = Vector((0, 0, 1)).rotation_difference(d.normalized())
    PARTES.append(o)
    return o


def barra(chave, p0, p1, largura, espessura, nome='barra', bevel=0.0008):
    """Barra de seção retangular entre dois pontos; a largura fica no plano xz do jogo (perpendicular a y)."""
    a, b = G(*p0), G(*p1)
    d = b - a
    hx, hy, hz = largura / 2, espessura / 2, d.length / 2
    verts = [(sx * hx, sy * hy, sz * hz) for sx in (-1, 1) for sy in (-1, 1) for sz in (-1, 1)]
    faces = [(0, 1, 3, 2), (4, 6, 7, 5), (0, 4, 5, 1), (2, 3, 7, 6), (0, 2, 6, 4), (1, 5, 7, 3)]
    o = _objeto(nome, verts, faces, chave)
    o.location = (a + b) / 2
    o.rotation_mode = 'QUATERNION'
    o.rotation_quaternion = Vector((0, 0, 1)).rotation_difference(d.normalized())
    _bevel(o, bevel, 1)
    PARTES.append(o)
    return o


def esfera(chave, r, cx, cy, cz, escala=(1, 1, 1), seg=12, aneis=8, ruido=0.0, nome='esfera'):
    bm = bmesh.new()
    bmesh.ops.create_uvsphere(bm, u_segments=seg, v_segments=aneis, radius=r)
    verts = []
    for v in bm.verts:
        c = v.co.copy()
        c = Vector((c.x * escala[0], c.y * escala[2], c.z * escala[1]))
        if ruido:
            c += Vector((RNG.uniform(-1, 1), RNG.uniform(-1, 1), RNG.uniform(-1, 1))) * ruido
        verts.append(c)
    faces = [[v.index for v in f.verts] for f in bm.faces]
    bm.free()
    o = _objeto(nome, verts, faces, chave)
    o.location = G(cx, cy, cz)
    PARTES.append(o)
    return o


def toro(chave, R, r, cx, cy, cz, rot=(0, 0, 0), seg=20, seg_r=6, escala=(1, 1), nome='toro'):
    """Toro com o plano do anel em xz do jogo (horizontal), centro em (cx, cy, cz)."""
    verts, faces = [], []
    for i in range(seg):
        a = 2 * math.pi * i / seg
        for j in range(seg_r):
            b = 2 * math.pi * j / seg_r
            rr = R + r * math.cos(b)
            verts.append((rr * math.cos(a) * escala[0], rr * math.sin(a) * escala[1], r * math.sin(b)))
    for i in range(seg):
        for j in range(seg_r):
            a0, a1 = i * seg_r + j, i * seg_r + (j + 1) % seg_r
            b0, b1 = ((i + 1) % seg) * seg_r + j, ((i + 1) % seg) * seg_r + (j + 1) % seg_r
            faces.append((a0, b0, b1, a1))
    o = _objeto(nome, verts, faces, chave)
    o.location = G(cx, cy, cz)
    o.rotation_euler = Euler([math.radians(a) for a in rot])
    PARTES.append(o)
    return o


def curva_tubo(chave, pontos, r, seg=6, nome='cabo'):
    """Tubo que segue uma curva suave pelos pontos (eixos do jogo)."""
    c = bpy.data.curves.new(nome, 'CURVE')
    c.dimensions = '3D'
    c.bevel_depth = r
    c.bevel_resolution = max(1, seg // 4)
    c.resolution_u = 6
    c.use_fill_caps = True
    s = c.splines.new('BEZIER')
    s.bezier_points.add(len(pontos) - 1)
    for bp, p in zip(s.bezier_points, pontos):
        bp.co = G(*p)
        bp.handle_left_type = bp.handle_right_type = 'AUTO'
    o = bpy.data.objects.new(nome, c)
    bpy.context.collection.objects.link(o)
    _ativar(o)
    bpy.ops.object.convert(target='MESH')
    o = bpy.context.view_layer.objects.active
    o.data.materials.append(material(chave))
    PARTES.append(o)
    return o


# ---------- Peças ----------

def mesa_escritorio():
    W, H, D = 1.285, 0.673, 0.687
    esp = 0.028
    caixa('laminado', W, esp, D, 0, H - esp, 0, bevel=0.003, nome='tampo')
    # Fita de borda frontal um pouco mais escura e gasta.
    caixa('plastico', W - 0.004, esp - 0.004, 0.006, 0, H - esp + 0.002, D / 2 - 0.001, bevel=0.0015, nome='fita_borda')
    # Pedestal de gavetas à direita (lado -z do giro 90 usado no jogo: o gabinete fica à esquerda).
    px, pl, pp = 0.43, 0.40, 0.58
    caixa('aco', pl, H - esp - 0.045, pp, px, 0.045, -0.03, bevel=0.002, nome='pedestal')
    caixa('plastico', pl - 0.03, 0.045, pp - 0.05, px, 0, -0.03, bevel=0.002, nome='rodape_pedestal')
    gh = (H - esp - 0.045 - 0.05) / 3
    for i in range(3):
        y = 0.045 + 0.015 + i * gh
        caixa('laminado', pl - 0.02, gh - 0.01, 0.02, px, y, -0.03 + pp / 2 + 0.009, bevel=0.002, nome='gaveta')
        caixa('aco', 0.12, 0.014, 0.014, px, y + (gh - 0.01) * 0.62, -0.03 + pp / 2 + 0.027, bevel=0.003, seg=2, nome='puxador')
    # Perna da esquerda: moldura de tubo quadrado com painel lateral fino.
    lx = -W / 2 + 0.03
    for z in (-D / 2 + 0.05, D / 2 - 0.05):
        caixa('aco', 0.04, H - esp, 0.04, lx, 0, z, bevel=0.002, nome='perna')
        caixa('plastico', 0.05, 0.012, 0.05, lx, 0, z, bevel=0.002, nome='pe')
    caixa('aco', 0.03, 0.06, D - 0.14, lx, H - esp - 0.06, 0, bevel=0.0015, nome='travessa_sup')
    caixa('aco', 0.025, 0.04, D - 0.14, lx, 0.12, 0, bevel=0.0015, nome='travessa_inf')
    # Travessa traseira que une a perna ao pedestal, sem painel (o filtro de linha e o gabinete ficam atrás).
    caixa('aco', W - 0.12, 0.07, 0.02, 0.0, H - esp - 0.07, -D / 2 + 0.09, bevel=0.0015, nome='travessa_traseira')
    # Passa-fios redondo no tampo e fechadura na primeira gaveta.
    cilindro('plastico', 0.032, 0.004, -0.33, H - 0.003, -0.18, seg=20, nome='passa_fios')
    cilindro('aco', 0.007, 0.004, px - 0.1, 0.045 + 0.015 + gh * 0.5, -0.03 + pp / 2 + 0.019, seg=10, nome='fechadura').rotation_euler = Euler((math.pi / 2, 0, 0))
    # Suportes do tampo sobre o pedestal.
    caixa('aco', pl, 0.01, pp - 0.02, px, H - esp - 0.01, -0.03, bevel=0.0015, nome='cantoneira')


def cadeira_giratoria():
    W, H, D = 0.586, 1.063, 0.55
    R = 0.225
    # Base de cinco pés, coluna a gás e rodízios.
    for i in range(5):
        a = math.radians(90 + 72 * i)   # um pé aponta para a frente (+z)
        dx, dz = math.cos(a), math.sin(a)
        p0 = (dx * 0.03, 0.075, dz * 0.03)
        p1 = (dx * R, 0.055, dz * R)
        barra('plastico', p0, p1, 0.045, 0.028, nome='pe_base', bevel=0.004)
        cx, cz = dx * (R + 0.003), dz * (R + 0.003)
        caixa('plastico', 0.04, 0.03, 0.04, cx, 0.045, cz, bevel=0.004, rot_y=-math.degrees(a), nome='garfo')
        cilindro('borracha', 0.024, 0.035, cx, 0.0065, cz, seg=12, nome='rodizio').rotation_euler = Euler((math.pi / 2, 0, -a))
    cilindro('plastico', 0.04, 0.09, 0, 0.075, 0, seg=14, bevel=0.003, nome='cubo_base')
    cilindro('plastico', 0.03, 0.26, 0, 0.16, 0, r2=0.027, seg=14, nome='coluna')
    cilindro('plastico', 0.05, 0.05, 0, 0.395, 0.0, r2=0.045, seg=14, nome='mecanismo')
    caixa('plastico', 0.3, 0.035, 0.26, 0, 0.38, -0.02, bevel=0.008, seg=2, nome='casca_assento')
    # Assento e encosto estofados.
    caixa('tecido_preto', 0.5, 0.075, 0.46, 0, 0.415, 0.03, bevel=0.022, seg=3, nome='assento')
    caixa('tecido_preto', 0.46, 0.49, 0.075, 0, 0.575, -0.215, bevel=0.03, seg=3, rot=(-4, 0, 0), nome='encosto')
    caixa('plastico', 0.1, 0.17, 0.035, 0, 0.5, -0.19, bevel=0.006, rot=(-4, 0, 0), nome='suporte_encosto')
    # Braços: coluna e apoio.
    for lado in (-1, 1):
        x = lado * 0.268
        caixa('plastico', 0.03, 0.2, 0.03, x, 0.455, -0.03, bevel=0.004, nome='poste_braco')
        caixa('plastico', 0.05, 0.03, 0.26, x, 0.655, 0.02, bevel=0.012, seg=2, nome='apoio_braco')
        caixa('plastico', 0.05, 0.012, 0.045, lado * 0.255, 0.445, -0.03, bevel=0.003, nome='encaixe_braco')


def frigobar():
    W, H, D = 0.753, 1.05, 0.511
    pe = 0.04
    zp = D / 2 - 0.02            # face da frente da porta
    corpo_f = zp - 0.022         # face da frente do corpo
    caixa('esmalte', W, H - pe, corpo_f + D / 2, 0, pe, (corpo_f - D / 2) / 2, bevel=0.022, seg=3, nome='corpo')
    # Porta com folga de borracha preta em volta.
    caixa('borracha', W - 0.03, H - pe - 0.04, 0.012, 0, pe + 0.02, corpo_f, bevel=0.002, nome='vedacao')
    caixa('esmalte', W - 0.04, H - pe - 0.05, 0.022, 0, pe + 0.025, zp - 0.011, bevel=0.014, seg=2, nome='porta')
    # Puxador vertical (plástico cinza) e dobradiças.
    caixa('plastico_claro', 0.022, 0.4, 0.02, W / 2 - 0.075, 0.42, zp + 0.008, bevel=0.006, seg=2, nome='puxador')
    for y in (0.06 + pe, H - 0.075):
        caixa('plastico_claro', 0.014, 0.05, 0.012, -W / 2 + 0.03, y, zp, bevel=0.002, nome='dobradica')
    caixa('plastico', W - 0.12, 0.035, 0.006, 0, pe + 0.002, zp - 0.003, bevel=0.001, nome='grade_inferior')
    for x in (-W / 2 + 0.07, W / 2 - 0.07):
        for z in (-D / 2 + 0.07, D / 2 - 0.07):
            cilindro('plastico', 0.022, pe, x, 0, z, r2=0.026, seg=10, nome='pe')


def estante_aco():
    W, H, D = 0.7, 1.54, 0.438
    t = 0.0035
    pl = 0.04
    # Colunas em L perfuradas nos quatro cantos.
    for sx in (-1, 1):
        for sz in (-1, 1):
            x, z = sx * (W / 2 - pl / 2), sz * (D / 2 - pl / 2)
            caixa('aco_poste', pl, H - 0.025, t, x, 0.025, z + sz * (pl / 2 - t / 2), bevel=0.0006, nome='coluna_a')
            caixa('aco_poste', t, H - 0.025, pl, x + sx * (pl / 2 - t / 2), 0.025, z, bevel=0.0006, nome='coluna_b')
            cilindro('plastico', 0.016, 0.025, x, 0.0, z, r2=0.014, seg=8, nome='ponteira')
    # Cinco prateleiras de chapa dobrada: tampo, aba da frente e aba de trás.
    niveis = [0.08, 0.41, 0.74, 1.07, 1.4]
    for y in niveis:
        caixa('aco', W - 0.012, 0.012, D - 0.012, 0, y, 0, bevel=0.0012, nome='prateleira')
        caixa('aco', W - 0.012, 0.045, 0.004, 0, y - 0.035, D / 2 - 0.008, bevel=0.0008, nome='aba_frente')
        caixa('aco', W - 0.012, 0.045, 0.004, 0, y - 0.035, -D / 2 + 0.008, bevel=0.0008, nome='aba_fundo')
    # Contraventamento em X atrás e nas laterais.
    zf = -D / 2 + 0.006
    barra('aco', (-W / 2 + 0.03, 0.12, zf), (W / 2 - 0.03, H - 0.16, zf), 0.022, 0.003, nome='diagonal')
    barra('aco', (W / 2 - 0.03, 0.12, zf), (-W / 2 + 0.03, H - 0.16, zf), 0.022, 0.003, nome='diagonal')
    for sx in (-1, 1):
        x = sx * (W / 2 - 0.013)
        barra('aco', (x, 0.12, -D / 2 + 0.03), (x, 0.7, D / 2 - 0.03), 0.02, 0.003, nome='diagonal_lat')


def caixa_papelao_aberta():
    W, H, D = 0.586, 0.443, 0.335
    t = 0.0045
    bd = 0.24
    bw = 0.51
    bh = 0.33
    # Corpo aberto: fundo e quatro paredes finas.
    caixa('papelao', bw, t, bd, 0, 0, 0, bevel=0.001, nome='fundo')
    caixa('papelao', bw, bh, t, 0, 0, bd / 2 - t / 2, bevel=0.0012, nome='parede_frente')
    caixa('papelao', bw, bh, t, 0, 0, -bd / 2 + t / 2, bevel=0.0012, nome='parede_fundo')
    caixa('papelao', t, bh, bd - 2 * t, bw / 2 - t / 2, 0, 0, bevel=0.0012, nome='parede_dir')
    caixa('papelao', t, bh, bd - 2 * t, -bw / 2 + t / 2, 0, 0, bevel=0.0012, nome='parede_esq')

    def aba(lado, ang, comp, largura, dobra=0.0):
        """Aba articulada no topo da parede; ang = abertura em graus a partir da vertical, para fora."""
        # lado: 'f','t','d','e' (frente, trás, direita, esquerda)
        a = math.radians(ang)
        if lado in 'ft':
            s = 1 if lado == 'f' else -1
            z0 = s * bd / 2
            # Aba como caixa fina inclinada em torno do eixo x, articulada em (0, bh, z0).
            c = (0, bh + comp / 2 * math.cos(a), z0 + s * comp / 2 * math.sin(a))
            caixa('papelao', largura, comp, t, c[0], c[1] - comp / 2, c[2], bevel=0.001, rot=(s * math.degrees(a), 0, 0), nome='aba')
        else:
            s = 1 if lado == 'd' else -1
            x0 = s * bw / 2
            c = (x0 + s * comp / 2 * math.sin(a), bh + comp / 2 * math.cos(a), 0)
            caixa('papelao', t, comp, largura, c[0], c[1] - comp / 2, c[2], bevel=0.001, rot=(0, s * math.degrees(a), 0), nome='aba')

    aba('f', 18, bd / 2, bw - 0.004)
    aba('t', 26, bd / 2, bw - 0.004)
    aba('d', 30, bd / 2 - 0.004, bd - 0.01)
    aba('e', 8, bd / 2 - 0.004, bd - 0.01)
    # Cabos dentro: pilha de bobinas (cabo de rede, de força, HDMI) até perto da borda e laços soltos por cima.
    cores = ['cabo_preto', 'cabo_cinza', 'cabo_azul', 'cabo_branco', 'cabo_preto', 'cabo_azul']
    n = 0
    for camada in range(8):
        for k in range(3):
            raio = RNG.uniform(0.045, 0.072)
            x = (k - 1) * 0.15 + RNG.uniform(-0.03, 0.03)
            z = RNG.uniform(-0.035, 0.035)
            y = 0.012 + camada * 0.032 + RNG.uniform(0, 0.006)
            toro(cores[n % len(cores)], raio, 0.0085, x, y, z, seg=16, seg_r=5, escala=(1, 0.8), nome='bobina',
                 rot=(RNG.uniform(-8, 8), RNG.uniform(-8, 8), RNG.uniform(0, 180)))
            n += 1
    for pontos, cor, r in (([(-0.2, 0.2, -0.06), (-0.1, 0.34, 0.03), (0.03, 0.3, -0.04), (0.17, 0.36, 0.05)], 'cabo_azul', 0.0045),
                           ([(0.2, 0.2, 0.07), (0.08, 0.35, 0.0), (-0.02, 0.37, 0.06), (-0.14, 0.32, -0.03)], 'cabo_preto', 0.0055),
                           ([(-0.05, 0.25, 0.08), (0.05, 0.36, 0.03), (0.15, 0.33, -0.06)], 'cabo_branco', 0.004)):
        curva_tubo(cor, pontos, r, nome='cabo_solto')


def mesa_reuniao():
    W, H, D = 1.473, 0.572, 0.783
    esp = 0.03
    caixa('mdf', W, esp, D, 0, H - esp, 0, bevel=0.003, nome='tampo')
    # Travessas (saia) por baixo do tampo.
    s = 0.075
    caixa('mdf', W - 0.2, s, 0.025, 0, H - esp - s, D / 2 - 0.085, bevel=0.002, nome='saia')
    caixa('mdf', W - 0.2, s, 0.025, 0, H - esp - s, -D / 2 + 0.085, bevel=0.002, nome='saia')
    caixa('mdf', 0.025, s, D - 0.2, W / 2 - 0.085, H - esp - s, 0, bevel=0.002, nome='saia')
    caixa('mdf', 0.025, s, D - 0.2, -W / 2 + 0.085, H - esp - s, 0, bevel=0.002, nome='saia')
    for sx in (-1, 1):
        for sz in (-1, 1):
            x, z = sx * (W / 2 - 0.085), sz * (D / 2 - 0.085)
            caixa('mdf', 0.065, H - esp - 0.015, 0.065, x, 0.015, z, bevel=0.003, nome='perna')
            cilindro('plastico', 0.028, 0.015, x, 0, z, seg=10, nome='sapata')
    # Travessa baixa entre as pernas de uma das laterais e uma emenda de MDF remendada.
    caixa('mdf', 0.02, 0.06, D - 0.25, W / 2 - 0.085, 0.16, 0, bevel=0.002, nome='travessa_baixa')
    caixa('mdf', 0.02, 0.06, D - 0.25, -W / 2 + 0.085, 0.16, 0, bevel=0.002, nome='travessa_baixa')


def cadeira_fixa():
    W, H, D = 0.35, 0.822, 0.35
    r = 0.0105
    xl, zl = W / 2 - 0.0135, D / 2 - 0.02
    ys = 0.40   # altura do assento (parte de baixo)
    # Pernas dianteiras retas e traseiras que sobem até o encosto.
    for sx in (-1, 1):
        tubo('plastico', (sx * xl, 0.0, zl), (sx * xl, ys, zl), r, seg=8, nome='perna_f')
        tubo('plastico', (sx * xl, 0.0, -zl), (sx * xl, 0.822, -zl - 0.006), r, seg=8, nome='perna_t')
        cilindro('plastico', 0.0135, 0.016, sx * xl, 0, zl, seg=8, nome='ponteira')
        cilindro('plastico', 0.0135, 0.016, sx * xl, 0, -zl, seg=8, nome='ponteira')
        tubo('plastico', (sx * xl, 0.17, zl), (sx * xl, 0.17, -zl), 0.008, seg=6, nome='travessa_lat')
        tubo('plastico', (sx * xl, ys, zl), (sx * xl, ys, -zl), 0.008, seg=6, nome='trilho_assento')
    tubo('plastico', (-xl, 0.2, zl), (xl, 0.2, zl), 0.008, seg=6, nome='travessa_f')
    tubo('plastico', (-xl, 0.62, -zl - 0.007), (xl, 0.62, -zl - 0.007), 0.0075, seg=6, nome='travessa_encosto')
    # Assento e encosto estofados em azul, com casca de plástico.
    caixa('plastico', 0.3, 0.012, 0.3, 0, ys, 0.0, bevel=0.004, nome='casca_assento')
    caixa('tecido_azul', 0.335, 0.04, 0.33, 0, ys + 0.012, 0.005, bevel=0.012, seg=3, nome='assento')
    caixa('tecido_azul', 0.3, 0.2, 0.034, 0, 0.545, -zl - 0.003, bevel=0.011, seg=3, rot=(-4, 0, 0), nome='encosto')
    caixa('plastico', 0.29, 0.19, 0.01, 0, 0.55, -zl - 0.018, bevel=0.004, rot=(-4, 0, 0), nome='casca_encosto')


def lixeira_escritorio():
    W, H, D = 0.208, 0.428, 0.234
    alt = 0.372
    # Casca cônica de seção oval, oca (solidify), com borda reforçada.
    bm = bmesh.new()
    bmesh.ops.create_cone(bm, cap_ends=False, cap_tris=False, segments=32, radius1=0.44, radius2=0.5, depth=alt)
    verts = [Vector((v.co.x * W, v.co.y * D, v.co.z)) for v in bm.verts]
    faces = [[v.index for v in f.verts] for f in bm.faces]
    bm.free()
    o = _objeto('casca', verts, faces, 'plastico')
    o.location = G(0, alt / 2, 0)
    m = o.modifiers.new('s', 'SOLIDIFY')
    m.thickness = 0.0035
    m.offset = -1
    _ativar(o)
    bpy.ops.object.modifier_apply(modifier=m.name)
    PARTES.append(o)
    cilindro('plastico', 0.5, 0.012, 0, alt - 0.012, 0, seg=32, tampas=False, escala_xz=(W * 1.015, D * 1.015), nome='aro')
    cilindro('plastico', 0.44, 0.006, 0, 0.0, 0, seg=32, escala_xz=(W, D), nome='fundo')
    # Papéis amassados que sobem acima da borda (a altura final é a do alvo).
    for (x, y, z, r) in [(-0.03, alt - 0.01, 0.0, 0.058), (0.04, alt - 0.015, 0.02, 0.05), (0.0, alt - 0.04, -0.04, 0.052)]:
        esfera('papel', r, x, y + 0.012, z, seg=9, aneis=6, ruido=0.011, nome='papel_amassado')


def caixinha_som_pc():
    W, H, D = 0.259, 0.521, 0.233
    zb = D / 2 - 0.012          # face da frente do gabinete
    zt = -D / 2 + 0.02          # face de trás
    caixa('plastico', W, H - 0.015, zb - zt, 0, 0.015, (zb + zt) / 2, bevel=0.012, seg=2, nome='gabinete')
    for x in (-W / 2 + 0.03, W / 2 - 0.03):
        for z in (zt + 0.03, zb - 0.03):
            cilindro('borracha', 0.016, 0.015, x, 0, z, seg=10, nome='pe')
    # Painel frontal levemente saliente com dois alto-falantes (woofer embaixo, tweeter em cima).
    caixa('plastico', W - 0.03, H - 0.07, 0.008, 0, 0.04, zb + 0.001, bevel=0.003, nome='painel')
    zf = zb + 0.006
    for (cy, rr) in ((0.165, 0.092), (0.395, 0.052)):
        cilindro('borracha', rr, 0.012, 0, cy - 0.006, zf, r2=rr * 0.97, seg=24, nome='suspensao').rotation_euler = Euler((math.pi / 2, 0, 0))
        cilindro('plastico', rr * 0.82, 0.02, 0, cy - 0.016, zf + 0.001, r2=rr * 0.28, seg=24, tampas=False, nome='cone').rotation_euler = Euler((-math.pi / 2, 0, 0))
        esfera('plastico', rr * 0.3, 0, cy, zf - 0.005, escala=(1, 1, 0.4), seg=14, aneis=8, nome='calota')
    # Botão de volume e duto de graves no painel.
    cilindro('plastico_claro', 0.014, 0.012, W / 2 - 0.04, 0.045, zf, seg=14, nome='botao').rotation_euler = Euler((math.pi / 2, 0, 0))
    caixa('borracha', 0.04, 0.012, 0.004, -W / 2 + 0.05, 0.05, zf - 0.004, bevel=0.002, nome='duto')
    # Cabo de força saindo atrás.
    curva_tubo('cabo_preto', [(0.03, 0.06, zt + 0.002), (0.05, 0.04, zt - 0.012), (0.03, 0.02, zt - 0.019)], 0.0035, nome='cabo')


PECAS = {
    'mesa_escritorio': (mesa_escritorio, 'laminado'),
    'cadeira_giratoria': (cadeira_giratoria, 'tecido_preto'),
    'frigobar': (frigobar, 'esmalte'),
    'estante_aco': (estante_aco, 'aco'),
    'caixa_papelao_aberta': (caixa_papelao_aberta, 'papelao'),
    'mesa_reuniao': (mesa_reuniao, 'mdf'),
    'cadeira_fixa': (cadeira_fixa, 'tecido_azul'),
    'lixeira_escritorio': (lixeira_escritorio, 'plastico'),
    'caixinha_som_pc': (caixinha_som_pc, 'plastico'),
}


# ---------- Material de bake ----------

def _no(nt, tipo, x=0, y=0, **props):
    n = nt.nodes.new(tipo)
    n.location = (x, y)
    for k, v in props.items():
        setattr(n, k, v)
    return n


def _misturar(nt, a, b, fator, modo='MIX'):
    n = _no(nt, 'ShaderNodeMix', data_type='RGBA', blend_type=modo)
    if isinstance(fator, (int, float)):
        n.inputs[0].default_value = fator
    else:
        nt.links.new(fator, n.inputs[0])
    for idx, v in ((6, a), (7, b)):
        if isinstance(v, (tuple, list)):
            n.inputs[idx].default_value = (*v[:3], 1.0)
        else:
            nt.links.new(v, n.inputs[idx])
    return n.outputs[2]


def _rampa(nt, entrada, p0, p1, c0=0.0, c1=1.0):
    n = _no(nt, 'ShaderNodeValToRGB')
    n.color_ramp.elements[0].position = p0
    n.color_ramp.elements[0].color = (c0, c0, c0, 1)
    n.color_ramp.elements[1].position = p1
    n.color_ramp.elements[1].color = (c1, c1, c1, 1)
    nt.links.new(entrada, n.inputs['Fac'])
    return n.outputs['Color']


def _ruido(nt, coord, escala, detalhe=5.0, rug=0.55, distorcao=0.0, mapa=None, w=0.0):
    mp = _no(nt, 'ShaderNodeMapping')
    nt.links.new(coord, mp.inputs['Vector'])
    mp.inputs['Scale'].default_value = mapa if mapa else (1, 1, 1)
    n = _no(nt, 'ShaderNodeTexNoise')
    n.noise_dimensions = '4D'
    n.inputs['Scale'].default_value = escala
    n.inputs['Detail'].default_value = detalhe
    n.inputs['Roughness'].default_value = rug
    n.inputs['Distortion'].default_value = distorcao
    n.inputs['W'].default_value = w
    nt.links.new(mp.outputs['Vector'], n.inputs['Vector'])
    return n.outputs['Fac']


def montar_shader(mat, chave, pasta_tex, imagem_bake):
    cfg = CONFIG_MATERIAL[chave]
    mat.use_nodes = True
    nt = mat.node_tree
    nt.nodes.clear()
    saida = _no(nt, 'ShaderNodeOutputMaterial')
    bsdf = _no(nt, 'ShaderNodeBsdfPrincipled')
    nt.links.new(bsdf.outputs['BSDF'], saida.inputs['Surface'])
    bsdf.inputs['Metallic'].default_value = 0.0
    coord = _no(nt, 'ShaderNodeTexCoord').outputs['Object']
    sujo = cfg['sujeira']
    mancha = cfg['manchas']
    # 1. Cor de base: textura FLUX por projeção em caixa (sem costuras visíveis) ou cor lisa, vezes um tom de envelhecimento.
    arquivo = None
    if cfg.get('tex') and pasta_tex:
        arquivo = next((q for q in (Path(pasta_tex) / f"{cfg['tex']}.png", Path(pasta_tex) / f"{cfg['tex']}.jpg") if q.exists()), None)
    if arquivo:
        mp = _no(nt, 'ShaderNodeMapping')
        nt.links.new(coord, mp.inputs['Vector'])
        mp.inputs['Scale'].default_value = (cfg['escala'],) * 3
        mp.inputs['Location'].default_value = (RNG.random(), RNG.random(), RNG.random())
        ti = _no(nt, 'ShaderNodeTexImage', projection='BOX', interpolation='Cubic')
        ti.projection_blend = 0.25
        ti.image = bpy.data.images.load(str(arquivo), check_existing=True)
        ti.image.colorspace_settings.name = 'sRGB'
        nt.links.new(mp.outputs['Vector'], ti.inputs['Vector'])
        cor = ti.outputs['Color']
    else:
        cor = _misturar(nt, tuple(cfg['base']), tuple(cfg['base']), 0.0)
    if cfg.get('tinta'):
        cor = _misturar(nt, cor, tuple(cfg['tinta']), 1.0, 'MULTIPLY')
    # 2. Variação de tom em escala grande (partes desbotadas e partes mais escuras).
    r0 = _ruido(nt, coord, 1.6, 3, 0.5, w=RNG.random() * 9)
    cor = _misturar(nt, cor, (0.62, 0.6, 0.55), _rampa(nt, r0, 0.5, 0.15, 0.0, 0.55 * mancha), 'MULTIPLY')
    # 3. Manchas médias (café, mão suja) e pontos pequenos escuros.
    r1 = _ruido(nt, coord, 6.0, 7, 0.62, distorcao=0.3, w=RNG.random() * 9 + 11)
    cor = _misturar(nt, cor, (0.34, 0.27, 0.19), _rampa(nt, r1, 0.5, 0.78, 0.0, 0.8 * mancha), 'MULTIPLY')
    r2 = _ruido(nt, coord, 28.0, 5, 0.6, w=RNG.random() * 9 + 31)
    cor = _misturar(nt, cor, (0.3, 0.26, 0.2), _rampa(nt, r2, 0.62, 0.78, 0.0, 0.6 * mancha), 'MULTIPLY')
    # 4. Escorridos verticais de sujeira (esticados em z).
    rv = _ruido(nt, coord, 9.0, 4, 0.6, mapa=(1.0, 1.0, 0.07), w=RNG.random() * 9 + 41)
    cor = _misturar(nt, cor, (0.35, 0.3, 0.24), _rampa(nt, rv, 0.55, 0.8, 0.0, 0.7 * sujo), 'MULTIPLY')
    # 5. Riscos finos, só em manchas de uso (a máscara evita um quadriculado regular).
    if cfg['riscos'] > 0:
        uso = _rampa(nt, _ruido(nt, coord, 3.2, 2, 0.5, w=RNG.random() * 9 + 51), 0.5, 0.62)
        clara = (0.9, 0.88, 0.82) if cfg['base'][0] > 0.25 else (0.55, 0.56, 0.58)
        for mapa in ((2.0, 220.0, 2.0), (220.0, 2.0, 2.0), (2.0, 2.0, 160.0), (60.0, 140.0, 2.0)):
            rs = _ruido(nt, coord, 1.0, 1, 0.5, mapa=mapa, w=RNG.random() * 50)
            f = _no(nt, 'ShaderNodeMath', operation='MULTIPLY', use_clamp=True)
            nt.links.new(_rampa(nt, rs, 0.69, 0.74, 0.0, 0.85 * cfg['riscos']), f.inputs[0])
            nt.links.new(uso, f.inputs[1])
            cor = _misturar(nt, cor, clara, f.outputs['Value'], 'MIX')
    # 5b. Furos de montagem das colunas de aço (passo, centros x e z das chapas), em preto.
    if cfg.get('furos'):
        passo, cx, cz = cfg['furos']
        sepf = _no(nt, 'ShaderNodeSeparateXYZ')
        nt.links.new(coord, sepf.inputs['Vector'])
        pp = _no(nt, 'ShaderNodeMath', operation='PINGPONG')
        nt.links.new(sepf.outputs['Z'], pp.inputs[0])
        pp.inputs[1].default_value = passo / 2
        faixa_z = _rampa(nt, pp.outputs['Value'], 0.004, 0.0075, 1.0, 0.0)
        bandas = []
        for eixo, centro in ((sepf.outputs['X'], cx), (sepf.outputs['Y'], cz)):
            ab = _no(nt, 'ShaderNodeMath', operation='ABSOLUTE')
            nt.links.new(eixo, ab.inputs[0])
            sub = _no(nt, 'ShaderNodeMath', operation='SUBTRACT')
            nt.links.new(ab.outputs['Value'], sub.inputs[0])
            sub.inputs[1].default_value = centro
            ab2 = _no(nt, 'ShaderNodeMath', operation='ABSOLUTE')
            nt.links.new(sub.outputs['Value'], ab2.inputs[0])
            bandas.append(_rampa(nt, ab2.outputs['Value'], 0.0045, 0.0075, 1.0, 0.0))
        soma = _no(nt, 'ShaderNodeMath', operation='ADD', use_clamp=True)
        nt.links.new(bandas[0], soma.inputs[0])
        nt.links.new(bandas[1], soma.inputs[1])
        furo = _no(nt, 'ShaderNodeMath', operation='MULTIPLY', use_clamp=True)
        nt.links.new(faixa_z, furo.inputs[0])
        nt.links.new(soma.outputs['Value'], furo.inputs[1])
        cor = _misturar(nt, cor, (0.02, 0.02, 0.02), furo.outputs['Value'], 'MIX')
    # 6. Ferrugem em pontos e escorridos (aço e esmalte).
    if cfg.get('ferrugem'):
        rf = _ruido(nt, coord, 10.0, 7, 0.65, distorcao=0.5, mapa=(1, 1, 0.6), w=RNG.random() * 30)
        cor = _misturar(nt, cor, (0.36, 0.15, 0.06), _rampa(nt, rf, 0.62, 0.7, 0.0, 0.9 * cfg['ferrugem']), 'MIX')
    # 7. Borda lascada: onde a normal arredondada (nó Bevel) difere da normal da face, a superfície está gasta.
    bev = _no(nt, 'ShaderNodeBevel')
    bev.inputs['Radius'].default_value = 0.011
    bev.samples = 12
    geo = _no(nt, 'ShaderNodeNewGeometry')
    ponto = _no(nt, 'ShaderNodeVectorMath', operation='DOT_PRODUCT')
    nt.links.new(bev.outputs['Normal'], ponto.inputs[0])
    nt.links.new(geo.outputs['Normal'], ponto.inputs[1])
    inv = _no(nt, 'ShaderNodeMath', operation='SUBTRACT')
    inv.inputs[0].default_value = 1.0
    nt.links.new(ponto.outputs['Value'], inv.inputs[1])
    borda = _rampa(nt, inv.outputs['Value'], 0.002, 0.03)
    rb = _ruido(nt, coord, 38.0, 6, 0.65, distorcao=0.5, w=RNG.random() * 30)
    lasca = _rampa(nt, rb, 0.3, 0.52)
    cobre = _rampa(nt, _ruido(nt, coord, 4.0, 2, 0.5, w=RNG.random() * 9 + 61), 0.3, 0.6, 0.35, 1.0)
    m1 = _no(nt, 'ShaderNodeMath', operation='MULTIPLY', use_clamp=True)
    nt.links.new(borda, m1.inputs[0])
    nt.links.new(lasca, m1.inputs[1])
    m2 = _no(nt, 'ShaderNodeMath', operation='MULTIPLY', use_clamp=True)
    nt.links.new(m1.outputs['Value'], m2.inputs[0])
    nt.links.new(cobre, m2.inputs[1])
    m3 = _no(nt, 'ShaderNodeMath', operation='MULTIPLY', use_clamp=True)
    nt.links.new(m2.outputs['Value'], m3.inputs[0])
    m3.inputs[1].default_value = 2.6 * cfg['forca_borda']
    cor = _misturar(nt, cor, tuple(cfg['borda']), m3.outputs['Value'], 'MIX')
    # 8. Sujeira acumulada nos cantos (oclusão ambiental) e perto do chão.
    ao = _no(nt, 'ShaderNodeAmbientOcclusion', samples=14)
    ao.inputs['Distance'].default_value = 0.1
    cor = _misturar(nt, cor, (0.1, 0.085, 0.065), _rampa(nt, ao.outputs['AO'], 0.55, 0.05, 0.0, 0.75 * sujo), 'MIX')
    sep = _no(nt, 'ShaderNodeSeparateXYZ')
    nt.links.new(coord, sep.inputs['Vector'])
    chao = _rampa(nt, sep.outputs['Z'], 0.0, 0.22, 0.6 * sujo, 0.0)
    cor = _misturar(nt, cor, (0.13, 0.11, 0.085), chao, 'MIX')
    nt.links.new(cor, bsdf.inputs['Base Color'])
    bsdf.inputs['Roughness'].default_value = cfg['rug']
    # Nó de imagem de destino do bake, ativo.
    alvo = _no(nt, 'ShaderNodeTexImage')
    alvo.image = imagem_bake
    nt.nodes.active = alvo
    alvo.select = True
    return alvo


# ---------- Ajuste, UV, bake, exportação ----------

def juntar():
    bpy.ops.object.select_all(action='DESELECT')
    for o in PARTES:
        if o.name in bpy.context.scene.objects:
            o.select_set(True)
    bpy.context.view_layer.objects.active = PARTES[0]
    bpy.ops.object.join()
    o = bpy.context.view_layer.objects.active
    o.name = 'peca'
    bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
    return o


def limites(o):
    xs = [v.co.x for v in o.data.vertices]
    ys = [v.co.y for v in o.data.vertices]
    zs = [v.co.z for v in o.data.vertices]
    return (min(xs), max(xs)), (min(ys), max(ys)), (min(zs), max(zs))


def ajustar_ao_alvo(o, alvo):
    """Escala por eixo até L×A×P exatos, origem no centro da base. Retorna o fator aplicado e as medidas antes."""
    (x0, x1), (y0, y1), (z0, z1) = limites(o)
    antes = [x1 - x0, z1 - z0, y1 - y0]   # L, A, P do jogo
    L, A, P = alvo
    fx, fz, fy = L / (x1 - x0), A / (z1 - z0), P / (y1 - y0)
    cx, cy = (x0 + x1) / 2, (y0 + y1) / 2
    for v in o.data.vertices:
        v.co.x = (v.co.x - cx) * fx
        v.co.y = (v.co.y - cy) * fy
        v.co.z = (v.co.z - z0) * fz
    o.data.update()
    return {'antes_LxAxP': antes, 'fator_LxAxP': [fx, fz, fy]}


def suavizar(o, limite=40):
    bm = bmesh.new()
    bm.from_mesh(o.data)
    for f in bm.faces:
        f.smooth = True
    for e in bm.edges:
        if len(e.link_faces) == 2:
            e.smooth = e.calc_face_angle(0) < math.radians(limite)
        else:
            e.smooth = True
    bm.to_mesh(o.data)
    bm.free()


def desdobrar(o):
    _ativar(o)
    bpy.ops.object.mode_set(mode='EDIT')
    bpy.ops.mesh.select_all(action='SELECT')
    bpy.ops.uv.smart_project(angle_limit=math.radians(80), island_margin=0.004, area_weight=0.0, correct_aspect=True, scale_to_bounds=False)
    bpy.ops.uv.average_islands_scale()
    bpy.ops.uv.pack_islands(margin=0.004, rotate=True)
    bpy.ops.object.mode_set(mode='OBJECT')


def configurar_cycles(gpu, amostras):
    cena = bpy.context.scene
    cena.render.engine = 'CYCLES'
    cena.cycles.samples = amostras
    cena.cycles.use_denoising = False
    if gpu:
        pref = bpy.context.preferences.addons['cycles'].preferences
        escolhido = None
        for tipo in ('OPTIX', 'CUDA'):
            try:
                pref.compute_device_type = tipo
                pref.refresh_devices()
            except Exception:
                continue
            if [d for d in pref.devices if d.type == tipo]:
                for d in pref.devices:
                    d.use = d.type == tipo
                escolhido = tipo
                break
        assert escolhido, 'Sem GPU OptiX/CUDA'
        cena.cycles.device = 'GPU'
        print('CYCLES_GPU', escolhido, flush=True)
    else:
        cena.cycles.device = 'CPU'


def assar_cor(o, pasta_tex, res, rugosidade_final, amostras):
    img = bpy.data.images.new('bake_cor', res, res, alpha=False)
    img.generated_color = (0.3, 0.3, 0.3, 1)
    for slot in o.material_slots:
        chave = slot.material.name.split('.')[0]
        montar_shader(slot.material, chave, pasta_tex, img)
    _ativar(o)
    bpy.context.scene.cycles.samples = amostras
    bpy.ops.object.bake(type='DIFFUSE', pass_filter={'COLOR'}, margin=10, margin_type='EXTEND', use_clear=True)
    return img


def material_final(o, img, rug, nome):
    mat = bpy.data.materials.new(nome)
    mat.use_nodes = True
    nt = mat.node_tree
    nt.nodes.clear()
    saida = _no(nt, 'ShaderNodeOutputMaterial')
    bsdf = _no(nt, 'ShaderNodeBsdfPrincipled')
    ti = _no(nt, 'ShaderNodeTexImage')
    ti.image = img
    ti.interpolation = 'Linear'
    nt.links.new(ti.outputs['Color'], bsdf.inputs['Base Color'])
    nt.links.new(bsdf.outputs['BSDF'], saida.inputs['Surface'])
    bsdf.inputs['Metallic'].default_value = 0.0
    bsdf.inputs['Roughness'].default_value = rug
    o.data.materials.clear()
    o.data.materials.append(mat)
    return mat


def exportar(o, caminho, jpeg=True):
    _ativar(o)
    bpy.ops.export_scene.gltf(filepath=str(caminho), export_format='GLB', use_selection=True, export_apply=True, export_yup=True,
                              export_image_format='JPEG' if jpeg else 'AUTO', export_jpeg_quality=90, export_materials='EXPORT')


def apontar(objeto, alvo):
    objeto.rotation_euler = (Vector(alvo) - objeto.location).to_track_quat('-Z', 'Y').to_euler()


def preparar_estudio(o, gpu, amostras=48, resolucao=800):
    cena = bpy.context.scene
    configurar_cycles(gpu, amostras)
    cena.cycles.use_denoising = gpu
    cena.render.resolution_x = cena.render.resolution_y = resolucao
    cena.render.image_settings.file_format = 'PNG'
    cena.world = bpy.data.worlds.new('fundo')
    cena.world.use_nodes = True
    cena.world.node_tree.nodes['Background'].inputs['Color'].default_value = (0.72, 0.72, 0.72, 1)
    cena.world.node_tree.nodes['Background'].inputs['Strength'].default_value = 0.65
    cena.view_settings.view_transform = 'AgX'
    h = o.dimensions.z
    t = max(o.dimensions)
    bpy.ops.mesh.primitive_plane_add(size=t * 200, location=(0, 0, -0.001))
    piso = bpy.context.object
    mp = bpy.data.materials.new('piso')
    mp.diffuse_color = (0.72, 0.72, 0.72, 1)
    piso.data.materials.append(mp)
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
    cam.data.ortho_scale = max(h, o.dimensions.x, o.dimensions.y) * 1.43
    cam.data.clip_end = t * 400
    return cam


def renderizar(cam, o, nome, previas):
    h = o.dimensions.z
    t = max(o.dimensions)
    for ang, pos in (('frente', (0, -4, 1.05)), ('tres_quartos', (2.8, -4, 2.1)), ('alta', (1.6, -2.6, 4.2))):
        cam.location = (pos[0] * t, pos[1] * t, pos[2] * h)
        apontar(cam, (0, 0, h * 0.48))
        bpy.context.scene.render.filepath = str(previas / f'{nome}_{ang}.png')
        bpy.ops.render.render(write_still=True)


def executar(a):
    config = json.loads(Path(a.config).read_text())['pecas'][a.peca]
    alvo = config['alvo_m_LxAxP']
    bpy.ops.wm.read_factory_settings(use_empty=True)
    funcao, chave_rug = PECAS[a.peca]
    funcao()
    o = juntar()
    ajuste = ajustar_ao_alvo(o, alvo)
    suavizar(o)
    desdobrar(o)
    configurar_cycles(a.gpu, a.amostras)
    img = assar_cor(o, a.texturas, a.res, CONFIG_MATERIAL[chave_rug]['rug'], a.amostras)
    a.saida.mkdir(parents=True, exist_ok=True)
    a.previas.mkdir(parents=True, exist_ok=True)
    bruto = a.saida.parent / 'brutos'
    bruto.mkdir(parents=True, exist_ok=True)
    img.filepath_raw = str(bruto / f'{a.peca}_cor.png')
    img.file_format = 'PNG'
    img.save()
    material_final(o, img, CONFIG_MATERIAL[chave_rug]['rug'], a.peca)
    bpy.context.view_layer.update()
    tri = sum(len(p.vertices) - 2 for p in o.data.polygons)
    dados = {'peca': a.peca, 'triangulos': tri, 'alvo_LxAxP': alvo,
             'medidas_LxAxP': [round(o.dimensions.x, 4), round(o.dimensions.z, 4), round(o.dimensions.y, 4)],
             'ajuste': ajuste, 'textura': a.res, 'metalico': 0.0}
    assert tri <= 10000, tri
    exportar(o, a.saida / f'{a.peca}.glb')
    cam = preparar_estudio(o, a.gpu, a.amostras_previa, a.res_previa)
    renderizar(cam, o, a.peca, a.previas)
    (a.previas / f'{a.peca}_dados.json').write_text(json.dumps(dados, indent=2, ensure_ascii=False))
    print('PROCEDURAL_OK', json.dumps(dados), flush=True)


if __name__ == '__main__':
    p = argparse.ArgumentParser()
    p.add_argument('peca', choices=list(PECAS))
    p.add_argument('--config', type=Path, default=PASTA / 'moveis_sede.json')
    p.add_argument('--texturas', type=Path, default=None)
    p.add_argument('--saida', type=Path, required=True)
    p.add_argument('--previas', type=Path, required=True)
    p.add_argument('--res', type=int, default=1024)
    p.add_argument('--amostras', type=int, default=32)
    p.add_argument('--amostras-previa', type=int, default=48)
    p.add_argument('--res-previa', type=int, default=800)
    p.add_argument('--gpu', action='store_true')
    executar(p.parse_args(sys.argv[sys.argv.index('--') + 1:]))
