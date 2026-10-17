"""Blender 5.2: moveis procedurais do quarto (mesa, monitor, teclado, mouse, estante, caixa de papelao, notebook).

blender -b --python moveis_blender.py -- <peca> --texturas <pasta> --saida <pasta GLB> --previas <pasta> [--previas-gpu]

Eixos de construcao (Blender): x largura, y profundidade, z altura; FRENTE = -Y (vira +Z no glTF/Godot, como o Kenney).
Origem no centro da base. As UV sao em metros (mapeamento planar por face), sem repeticao: a textura inteira cobre S metros.
Atlas: linhas de cima (6%) = faixa de borda gasta, usada so pelos chanfros. Ver texturas_moveis.py.
"""
import argparse
import json
import math
import sys
from pathlib import Path
import bpy
import bmesh
from mathutils import Vector, Matrix, noise
import random

sys.path.insert(0, str(Path(__file__).resolve().parent))
import finalizar_blender as fb  # noqa: E402  (estudio, renderizar, exportar, configurar_cycles_gpu)

FAIXA = 0.06
TETO_TRIS = 10000
EIXOS = [(1, 2), (0, 2), (0, 1)]  # plano de UV para normal x, y, z


class Construtor:
    """Acumula varios solidos em um unico bmesh, com varios materiais e UV em metros."""

    def __init__(self, nome, pasta_tex, semente=1):
        self.nome = nome
        self.pasta = Path(pasta_tex)
        self.bm = bmesh.new()
        self.uv = self.bm.loops.layers.uv.new('UVMap')
        self.materiais = []
        self.rng = random.Random(semente)
        self.pular_normais = set()

    # ---------- materiais ----------
    def material(self, chave, arquivo=None, rugosidade=0.8, cor=None):
        for i, m in enumerate(self.materiais):
            if m.name == f'{self.nome}_{chave}':
                return i
        m = bpy.data.materials.new(f'{self.nome}_{chave}')
        m.use_nodes = True
        p = next(n for n in m.node_tree.nodes if n.type == 'BSDF_PRINCIPLED')
        p.inputs['Metallic'].default_value = 0.0
        p.inputs['Roughness'].default_value = rugosidade
        if arquivo:
            img = bpy.data.images.load(str(self.pasta / arquivo), check_existing=False)
            img.pack()
            t = m.node_tree.nodes.new('ShaderNodeTexImage')
            t.image = img
            t.interpolation = 'Linear'
            m.node_tree.links.new(t.outputs['Color'], p.inputs['Base Color'])
        else:
            p.inputs['Base Color'].default_value = (*cor, 1)
        self.materiais.append(m)
        return len(self.materiais) - 1

    # ---------- UV ----------
    def _uv_plano(self, face, S, lo_ref=None, offs=None):
        n = face.normal
        a = max(range(3), key=lambda i: abs(n[i]))
        if abs(n[a]) < 0.97:
            return self._uv_chanfro(face)
        b, c = EIXOS[a]
        co = [l.vert.co for l in face.loops]
        mb, mc = min(p[b] for p in co), min(p[c] for p in co)
        eb, ec = max(p[b] for p in co) - mb, max(p[c] for p in co) - mc
        if offs is None:
            ob, oc = self.rng.uniform(0, max(0, S - eb)), self.rng.uniform(0, max(0, S - ec))
            for l in face.loops:
                l[self.uv].uv = ((l.vert.co[b] - mb + ob) / S, (1 - FAIXA) * (l.vert.co[c] - mc + oc) / S)
        else:
            for l in face.loops:
                l[self.uv].uv = ((l.vert.co[b] - lo_ref[b] + offs[a][0]) / S, (1 - FAIXA) * (l.vert.co[c] - lo_ref[c] + offs[a][1]) / S)

    def _uv_chanfro(self, face):
        v0 = 1 - FAIXA + 0.006 + self.rng.random() * (FAIXA - 0.014)
        eixo = max(range(3), key=lambda i: max(l.vert.co[i] for l in face.loops) - min(l.vert.co[i] for l in face.loops))
        base = self.rng.random()
        for l in face.loops:
            l[self.uv].uv = (0.03 + 0.94 * ((l.vert.co[eixo] * 1.9 + base) % 1.0), v0)

    # ---------- primitivas ----------
    def caixa(self, lo, hi, mat, S=0.6, bisel=0.002, especial=None, segmentos_bisel=1):
        """especial: {(eixo, sinal): (material, fn(co)->(u,v))} para faces com UV e material proprios."""
        antes = set(self.bm.faces)
        verts = bmesh.ops.create_cube(self.bm, size=1.0)['verts']
        for v in verts:
            v.co = Vector([lo[i] + (hi[i] - lo[i]) * (v.co[i] + 0.5) for i in range(3)])
        if bisel > 0:
            arestas = list({e for v in verts for e in v.link_edges})
            bmesh.ops.bevel(self.bm, geom=arestas, offset=bisel, offset_type='OFFSET', segments=segmentos_bisel, affect='EDGES')
        novas = [f for f in self.bm.faces if f not in antes]
        for f in novas:
            f.material_index = mat
            f.smooth = False
            chave = None
            if especial:
                n = f.normal
                a = max(range(3), key=lambda i: abs(n[i]))
                if abs(n[a]) > 0.97:
                    chave = (a, 1 if n[a] > 0 else -1)
            if chave in (especial or {}):
                m2, fn = especial[chave]
                f.material_index = m2
                for l in f.loops:
                    l[self.uv].uv = fn(l.vert.co)
            else:
                self._uv_plano(f, S)
        return novas

    def cilindro(self, centro, raio, altura, mat, S=0.3, segmentos=16, eixo='z', raio2=None, rot=None, escala=(1, 1, 1)):
        antes = set(self.bm.faces)
        r2 = raio if raio2 is None else raio2
        geom = bmesh.ops.create_cone(self.bm, cap_ends=True, segments=segmentos, radius1=raio, radius2=r2, depth=altura)
        verts = geom['verts']
        m = Matrix.Identity(3)
        if eixo == 'x':
            m = Matrix.Rotation(math.radians(90), 3, 'Y')
        elif eixo == 'y':
            m = Matrix.Rotation(math.radians(90), 3, 'X')
        if rot is not None:
            m = rot @ m
        for v in verts:
            v.co = m @ Vector((v.co.x * escala[0], v.co.y * escala[1], v.co.z * escala[2])) + Vector(centro)
        bmesh.ops.recalc_face_normals(self.bm, faces=list({f for v in verts for f in v.link_faces}))
        novas = [f for f in self.bm.faces if f not in antes]
        for f in novas:
            f.material_index = mat
            f.smooth = False
            self._uv_plano_livre(f, S)
        return novas

    def _uv_plano_livre(self, face, S):
        """Triplanar absoluto (sem offsets aleatorios), usado em formas curvas."""
        n = face.normal
        a = max(range(3), key=lambda i: abs(n[i]))
        b, c = EIXOS[a]
        for l in face.loops:
            l[self.uv].uv = (0.05 + (l.vert.co[b] % S) / S * 0.9, 0.05 + (l.vert.co[c] % S) / S * 0.9 * (1 - FAIXA))

    def quad(self, p0, p1, p2, p3, mat, uvs=((0, 0), (1, 0), (1, 1), (0, 1))):
        vs = [self.bm.verts.new(Vector(p)) for p in (p0, p1, p2, p3)]
        f = self.bm.faces.new(vs)
        f.material_index = mat
        for l, uv in zip(f.loops, uvs):
            l[self.uv].uv = uv
        return f

    def grade(self, x0, x1, y0, y1, nx, ny, zf, mat, S=1.0, base=None, aberta=False, liso=True):
        """Superficie por mapa de alturas z=zf(x,y), com malha mais densa nas bordas (espacamento em cosseno).
        base: se dado, fecha por baixo com uma saia ate z=base e uma tampa (solido fechado). aberta: tecido de dupla face (sem normais recalculadas)."""
        gx = [x0 + (x1 - x0) * (0.5 - 0.5 * math.cos(math.pi * i / nx)) for i in range(nx + 1)]
        gy = [y0 + (y1 - y0) * (0.5 - 0.5 * math.cos(math.pi * j / ny)) for j in range(ny + 1)]
        vs = [[self.bm.verts.new(Vector((x, y, zf(x, y)))) for y in gy] for x in gx]
        faces = []
        for i in range(nx):
            for j in range(ny):
                faces.append(self.bm.faces.new([vs[i][j], vs[i + 1][j], vs[i + 1][j + 1], vs[i][j + 1]]))
        if base is not None:
            anel = [vs[i][0] for i in range(nx + 1)] + [vs[nx][j] for j in range(1, ny + 1)] + [vs[i][ny] for i in range(nx - 1, -1, -1)] + [vs[0][j] for j in range(ny - 1, 0, -1)]
            baixo = [self.bm.verts.new(Vector((v.co.x, v.co.y, base))) for v in anel]
            for k in range(len(anel)):
                k2 = (k + 1) % len(anel)
                faces.append(self.bm.faces.new([anel[k], baixo[k], baixo[k2], anel[k2]]))
            faces.append(self.bm.faces.new(list(reversed(baixo))))
        for f in faces:
            f.material_index = mat
            f.smooth = liso
            if aberta:
                self.pular_normais.add(f)
        bmesh.ops.recalc_face_normals(self.bm, faces=[f for f in faces if f not in self.pular_normais])
        for f in faces:
            for l in f.loops:
                p = l.vert.co
                n = f.normal
                if abs(n.z) > 0.55:
                    l[self.uv].uv = (0.02 + (p.x - x0) / S, (1 - FAIXA) * (0.02 + (p.y - y0) / S))
                elif abs(n.x) >= abs(n.y):
                    l[self.uv].uv = (0.02 + (p.y - y0) / S, (1 - FAIXA) * (0.02 + (p.z % 0.5) / S))
                else:
                    l[self.uv].uv = (0.02 + (p.x - x0) / S, (1 - FAIXA) * (0.02 + (p.z % 0.5) / S))
        return faces

    def tubo(self, pontos, raio, mat, lados=6, S=0.3):
        """Tubo (cabo) por uma lista de pontos."""
        aneis = []
        for i, p in enumerate(pontos):
            t = (Vector(pontos[min(i + 1, len(pontos) - 1)]) - Vector(pontos[max(i - 1, 0)])).normalized()
            ref = Vector((0, 0, 1)) if abs(t.z) < 0.9 else Vector((1, 0, 0))
            u = t.cross(ref).normalized()
            w = t.cross(u).normalized()
            aneis.append([self.bm.verts.new(Vector(p) + (u * math.cos(2 * math.pi * k / lados) + w * math.sin(2 * math.pi * k / lados)) * raio) for k in range(lados)])
        for i in range(len(aneis) - 1):
            for k in range(lados):
                f = self.bm.faces.new([aneis[i][k], aneis[i][(k + 1) % lados], aneis[i + 1][(k + 1) % lados], aneis[i + 1][k]])
                f.material_index = mat
                f.smooth = True
                for l in f.loops:
                    l[self.uv].uv = (0.1 + (l.vert.co.x % S) / S * 0.8, 0.1 + (l.vert.co.y % S) / S * 0.8)

    # ---------- saida ----------
    def objeto(self):
        bmesh.ops.recalc_face_normals(self.bm, faces=[f for f in self.bm.faces if f not in self.pular_normais])
        malha = bpy.data.meshes.new(self.nome)
        self.bm.to_mesh(malha)
        self.bm.free()
        for m in self.materiais:
            malha.materials.append(m)
        obj = bpy.data.objects.new(self.nome, malha)
        bpy.context.scene.collection.objects.link(obj)
        bpy.context.view_layer.objects.active = obj
        return obj


def exportar_glb(obj, caminho):
    """GLB com texturas em JPEG (qualidade 88): os atlas ruidosos em PNG passavam de 10 MB."""
    bpy.ops.object.select_all(action='DESELECT')
    obj.select_set(True)
    bpy.context.view_layer.objects.active = obj
    bpy.ops.export_scene.gltf(filepath=str(caminho), export_format='GLB', use_selection=True, export_apply=True, export_yup=True,
                              export_image_format='JPEG', export_jpeg_quality=88, export_materials='EXPORT')


def triangular(obj):
    bpy.context.view_layer.objects.active = obj
    obj.select_set(True)
    mod = obj.modifiers.new('Triangulos', 'TRIANGULATE')
    bpy.ops.object.modifier_apply(modifier=mod.name)


# ======================================================================================
# Pecas
# ======================================================================================

def mesa(b):
    t = b.material('mdf', 'tex_mdf_mesa.png', 0.7)
    pe = b.material('pe', cor=(0.03, 0.03, 0.03), rugosidade=0.6)
    S = 1.6
    b.caixa((-0.75, -0.33, 0.735), (0.75, 0.33, 0.76), t, S, 0.003)
    for sinal in (-1, 1):
        x0, x1 = (-0.72, -0.702) if sinal < 0 else (0.702, 0.72)
        b.caixa((x0, -0.31, 0.012), (x1, 0.31, 0.735), t, S, 0.0025)
        for y in (-0.24, 0.24):
            b.cilindro((sinal * 0.711, y, 0.006), 0.016, 0.012, pe, 0.2, 10)
    b.caixa((-0.702, 0.292, 0.34), (0.702, 0.31, 0.735), t, S, 0.002)      # fundo (rodape de cabos)
    b.caixa((-0.702, -0.29, 0.14), (0.702, 0.292, 0.158), t, S, 0.002)     # prateleira baixa
    return {}


def estante(b):
    t = b.material('mdf', 'tex_mdf_estante.png', 0.75)
    S = 1.0
    b.caixa((-0.25, -0.17, 0.602), (0.25, 0.17, 0.62), t, S, 0.0025)       # tampo
    for x0, x1 in ((-0.25, -0.232), (0.232, 0.25)):
        b.caixa((x0, -0.17, 0.0), (x1, 0.17, 0.602), t, S, 0.002)
    b.caixa((-0.232, -0.16, 0.303), (0.232, 0.163, 0.32), t, S, 0.002)    # prateleira (topo em y=0,32 no sistema do Godot)
    b.caixa((-0.232, -0.165, 0.0), (0.232, 0.163, 0.02), t, S, 0.002)    # fundo/rodape (topo em 0,02)
    b.caixa((-0.232, 0.163, 0.02), (0.232, 0.17, 0.602), t, S, 0.0)      # costas
    return {}


def caixa_papelao(b):
    from mathutils import noise as ns
    t = b.material('papelao', 'tex_papelao.png', 0.92)
    fita = b.material('fita', 'tex_fita.png', 0.3)
    L, A = 0.1055, 0.275
    antes = set(b.bm.faces)
    verts = bmesh.ops.create_cube(b.bm, size=1.0)['verts']
    for v in verts:
        v.co = Vector((v.co.x * 2 * L, v.co.y * 2 * L, (v.co.z + 0.5) * A))
    bmesh.ops.bevel(b.bm, geom=list({e for v in verts for e in v.link_edges}), offset=0.005, offset_type='OFFSET', segments=1, affect='EDGES')
    corpo = [f for f in b.bm.faces if f not in antes]
    arestas = list({e for f in corpo for e in f.edges})
    bmesh.ops.subdivide_edges(b.bm, edges=arestas, cuts=5, use_grid_fill=True)
    corpo = [f for f in b.bm.faces if f not in antes]
    vs = list({v for f in corpo for v in f.verts})
    # lados levemente estufados, amassados e ruido de papelao usado
    amassados = [(Vector((b.rng.uniform(-1, 1) * L, b.rng.choice([-L, L]), b.rng.uniform(0.05, 0.22))), b.rng.uniform(0.025, 0.045), b.rng.uniform(0.003, 0.006)) for _ in range(4)]
    for v in vs:
        p = v.co
        estufa = 0.0025 * math.sin(math.pi * min(max(p.z / A, 0), 1))
        d = Vector((p.x, p.y, 0)).normalized() * estufa if abs(p.z) > 0.001 and abs(p.z - A) > 0.001 else Vector()
        r = ns.noise(p * 22 + Vector((3, 7, 1))) * 0.0013
        dd = Vector()
        for c, raio, prof in amassados:
            dist = (p - c).length
            if dist < raio:
                dd -= Vector((p.x, p.y, 0)).normalized() * prof * (1 - dist / raio) ** 2
        v.co = p + d + Vector((p.x, p.y, 0)).normalized() * r + dd
    for f in corpo:
        f.material_index = t
        f.smooth = False
        b._uv_plano(f, 0.5, lo_ref=(-L, -L, 0), offs=[(0.05, 0.05)] * 3)
    # abas do topo: duas abas grandes, com folga na emenda, levemente arqueadas para cima
    for s in (-1, 1):
        y0, y1 = (0.0015, L) if s > 0 else (-L, -0.0015)
        aba = b.caixa((-L, y0, A), (L, y1, A + 0.003), t, 0.5, 0.0008)
    # fita sobre a emenda e descendo pelas laterais
    zt = A + 0.0032
    b.caixa((-L, -0.024, zt), (L, 0.024, zt + 0.0009), fita, 0.3, 0.0)
    for s in (-1, 1):
        x0, x1 = (L + 0.0004, L + 0.0013) if s > 0 else (-L - 0.0013, -L - 0.0004)
        b.caixa((x0, -0.024, 0.205), (x1, 0.024, zt + 0.0009), fita, 0.3, 0.0)
    return {}


def teclado(b):
    plast = b.material('plastico', 'tex_plastico_preto.png', 0.55)
    tecla = b.material('teclas', 'tex_teclas.png', 0.4)
    W, D = 0.44, 0.15
    z_frente, z_fundo = 0.0095, 0.0185
    ang = math.atan2(z_fundo - z_frente, D)
    # corpo em cunha: caixa com o topo inclinado
    antes = set(b.bm.faces)
    verts = bmesh.ops.create_cube(b.bm, size=1.0)['verts']
    for v in verts:
        topo = v.co.z > 0
        y = v.co.y * D
        v.co = Vector((v.co.x * W, y, (z_frente + (y + D / 2) / D * (z_fundo - z_frente)) if topo else 0.0))
    bmesh.ops.bevel(b.bm, geom=list({e for v in verts for e in v.link_edges}), offset=0.0025, offset_type='OFFSET', segments=1, affect='EDGES')
    for f in [f for f in b.bm.faces if f not in antes]:
        f.material_index = plast
        f.smooth = False
        b._uv_plano(f, 0.5)
    # teclas: cada linha {larguras em unidades}; passo 0,0185
    passo = 0.0185
    folga = 0.0028
    linhas = [
        [1] * 13,                                   # F1..F12 + Esc (representado)
        [1] * 13 + [2],
        [1.5] + [1] * 12 + [1.5],
        [1.75] + [1] * 11 + [2.25],
        [2.25] + [1] * 10 + [2.75],
        [1.25, 1.25, 1.25, 6.25, 1.25, 1.25, 1.25, 1.25],
    ]
    bloco_larg = 15 * passo
    x0 = -W / 2 + 0.014
    # linha de cima (F) mais afastada; y de tras para frente
    ys = [D / 2 - 0.016 - i * passo for i in range(6)]
    ys[0] += 0.0
    for i in range(1, 6):
        ys[i] -= 0.006
    seq = []
    for i, larguras in enumerate(linhas):
        x = x0
        for w in larguras:
            seq.append((x + w * passo / 2, ys[i], w))
            x += w * passo
    # bloco de navegacao (3 colunas x 2 linhas) e teclado numerico (4 x 5)
    xn = x0 + bloco_larg + 0.008
    for i in range(1, 3):
        for j in range(3):
            seq.append((xn + (j + 0.5) * passo, ys[i], 1))
    for j in range(3):
        seq.append((xn + (j + 0.5) * passo, ys[4] + 0.0, 1))
    seq.append((xn + 1.5 * passo, ys[5], 1))
    xk = xn + 3 * passo + 0.008
    for i in range(1, 6):
        for j in range(4):
            seq.append((xk + (j + 0.5) * passo, ys[i], 1))
    for cx, cy, w in seq:
        zc = z_frente + (cy + D / 2) / D * (z_fundo - z_frente)
        antes = set(b.bm.faces)
        vv = bmesh.ops.create_cube(b.bm, size=1.0)['verts']
        for v in vv:
            topo = v.co.z > 0
            sx = (w * passo - folga) / 2
            sy = (passo - folga) / 2
            enc = 0.78 if topo else 1.0
            local = Vector((v.co.x * 2 * sx * enc, v.co.y * 2 * sy * enc, 0.0045 if topo else 0.0))
            local = Matrix.Rotation(ang, 3, 'X') @ local   # acompanha a inclinacao do corpo
            v.co = local + Vector((cx, cy, zc - 0.0003))
        ou, ov = b.rng.uniform(0, 0.8), b.rng.uniform(0, 0.8)
        for f in [f for f in b.bm.faces if f not in antes]:
            f.material_index = tecla
            f.smooth = False
            for l in f.loops:
                l[b.uv].uv = (ou + (l.vert.co.x % 0.1) * 1.8, ov * (1 - FAIXA) + (l.vert.co.y % 0.1) * 1.8)
    return {}


def mouse(b):
    plast = b.material('plastico', 'tex_plastico_preto.png', 0.5)
    tecla = b.material('teclas', 'tex_teclas.png', 0.4)
    Lx, Ly, Lz = 0.030, 0.043, 0.0295
    geom = bmesh.ops.create_uvsphere(b.bm, u_segments=24, v_segments=14, radius=1.0)
    bmesh.ops.bisect_plane(b.bm, geom=list(b.bm.verts) + list(b.bm.edges) + list(b.bm.faces), plane_co=(0, 0, 0), plane_no=(0, 0, 1), clear_inner=True, clear_outer=False)
    borda = [e for e in b.bm.edges if e.is_boundary]
    bmesh.ops.holes_fill(b.bm, edges=borda, sides=0)

    def afila(yn):
        return 1 - 0.42 * max(0, yn + 0.05) ** 1.2

    def superficie(y):
        yn = y / Ly
        return Lz * max(0, 1 - yn * yn) ** 0.35 * afila(yn)   # z^0,7 de (1-yn^2)^0,5

    for v in b.bm.verts:
        yn = v.co.y
        v.co = Vector((v.co.x * Lx * (1 - 0.22 * max(0, yn) + 0.06 * max(0, -yn)), v.co.y * Ly, max(v.co.z, 0) ** 0.7 * Lz * afila(yn)))
    for f in b.bm.faces:
        f.material_index = plast
        f.smooth = True
    bmesh.ops.recalc_face_normals(b.bm, faces=list(b.bm.faces))
    for f in b.bm.faces:
        for l in f.loops:   # projecao vertical: sem emendas visiveis no domo
            l[b.uv].uv = (0.1 + (l.vert.co.x + Lx) / 0.2, (1 - FAIXA) * (0.1 + (l.vert.co.y + Ly) / 0.2))
    # sulco entre os botoes (tubo rente a superficie) e rodinha
    ys = [0.014 + (0.040 - 0.014) * k / 8 for k in range(9)]
    b.tubo([(0, y, superficie(y) + 0.0001) for y in ys], 0.0011, tecla, 5, 0.1)
    b.cilindro((0, 0.022, superficie(0.022) + 0.0004), 0.0052, 0.0034, tecla, 0.1, 12, eixo='x')
    # cabo curto saindo da frente
    pts = [(0, 0.039, 0.007), (0.001, 0.046, 0.0065), (0.003, 0.052, 0.006), (0.0045, 0.0575, 0.0045)]
    b.tubo(pts, 0.0016, plast, 6, 0.1)
    return {}


def monitor(b):
    plast = b.material('plastico', 'tex_plastico_preto.png', 0.5)
    tela = b.material('tela', 'tex_tela.png', 0.12)
    W, H, D = 0.5615, 0.4208, 0.1487
    yf = -0.045                      # frente do bisel
    zb0 = 0.0368                     # base do corpo
    S = 0.7
    # base oval e pescoco
    b.cilindro((0, 0.0, 0.006), 0.085, 0.012, plast, S, 28, raio2=0.08, escala=(1, 0.86, 1))
    for v in b.bm.verts:
        pass
    b.caixa((-0.028, -0.012, 0.012), (0.028, 0.030, 0.062), plast, S, 0.003)
    b.caixa((-0.04, -0.01, 0.055), (0.04, 0.034, 0.075), plast, S, 0.004)
    # corpo: moldura em 4 partes (bisel grosso) + costas com calombo
    bs, bt, bb = 0.025, 0.025, 0.04   # lateral, topo, base
    prof_frente = 0.035
    yb = yf + prof_frente
    z1 = zb0 + H - (zb0 + 0.0)       # altura do corpo
    ztopo = H
    b.caixa((-W / 2, yf, zb0), (-W / 2 + bs, yb, ztopo), plast, S, 0.003)
    b.caixa((W / 2 - bs, yf, zb0), (W / 2, yb, ztopo), plast, S, 0.003)
    b.caixa((-W / 2 + bs, yf, ztopo - bt), (W / 2 - bs, yb, ztopo), plast, S, 0.003)
    b.caixa((-W / 2 + bs, yf, zb0), (W / 2 - bs, yb, zb0 + bb), plast, S, 0.003)
    # fundo da cavidade da tela + tela plana (2 mm de rebaixo)
    sw, sh = W - 2 * bs, (ztopo - bt) - (zb0 + bb)
    zc = zb0 + bb + sh / 2
    b.caixa((-W / 2 + bs, yf + 0.0025, zb0 + bb), (W / 2 - bs, yb, ztopo - bt), plast, S, 0.0)
    ytela = yf + 0.0021
    b.quad((-sw / 2, ytela, zc - sh / 2), (sw / 2, ytela, zc - sh / 2), (sw / 2, ytela, zc + sh / 2), (-sw / 2, ytela, zc + sh / 2), tela,
           uvs=((0.0, 0.0), (1.0, 0.0), (1.0, 1.0), (0.0, 1.0)))
    # costas: calombo de tras
    b.caixa((-0.215, yb - 0.004, zb0 + 0.045), (0.215, D / 2 - 0.0, ztopo - 0.05), plast, S, 0.006)
    # frestas de ventilacao nas costas
    for i in range(7):
        z = zb0 + 0.12 + i * 0.012
        b.caixa((-0.11, D / 2 - 0.0004, z), (0.11, D / 2 + 0.0004, z + 0.0035), plast, S, 0.0)
    # botoes na borda inferior direita
    for i in range(5):
        b.caixa((0.12 + i * 0.016, yf - 0.0006, zb0 + 0.012), (0.12 + i * 0.016 + 0.009, yf, zb0 + 0.019), plast, S, 0.0006)
    b.cilindro((0.205, yf - 0.0005, zb0 + 0.0155), 0.0035, 0.001, plast, 0.1, 10, eixo='y')
    return {'tela': {'centro_construcao': (0, ytela, zc), 'largura': sw, 'altura': sh, 'normal_construcao': (0, -1, 0)}}


def notebook(b):
    plast = b.material('plastico', 'tex_plastico_preto.png', 0.5)
    tampa = b.material('tampa', 'tex_tampa_notebook.png', 0.45)
    deck = b.material('deck', 'tex_deck_notebook.png', 0.55)
    tela = b.material('tela', 'tex_tela.png', 0.12)
    led = b.material('led', cor=(0.05, 0.28, 0.08), rugosidade=0.4)
    W = 0.33
    Db = 0.244
    y_f = -0.132
    y_t = y_f + Db
    zb0, zb1 = 0.004, 0.024
    S = 0.5
    # base
    b.caixa((-W / 2, y_f, zb0), (W / 2, y_t, zb1), plast, S, 0.003,
            especial={(2, 1): (deck, lambda co: ((co.x + W / 2) / W, 0.02 + 0.96 * (co.y - y_f) / Db))})
    for sx in (-1, 1):
        for y in (y_f + 0.02, y_t - 0.02):
            b.cilindro((sx * 0.135, y, 0.002), 0.008, 0.004, plast, 0.1, 10)
    # portas na lateral esquerda: rede + 2 USB
    for k, (yy, ww, hh) in enumerate(((-0.05, 0.016, 0.0125), (0.0, 0.013, 0.0055), (0.03, 0.013, 0.0055))):
        b.caixa((-W / 2 - 0.0003, yy - ww / 2, 0.013 - hh / 2 + 0.002), (-W / 2 + 0.0002, yy + ww / 2, 0.013 + hh / 2 + 0.002), tela, 0.1, 0.0)
    # led de energia
    b.caixa((W / 2 - 0.03, y_f - 0.0003, 0.011), (W / 2 - 0.027, y_f + 0.0003, 0.013), led, 0.1, 0.0)
    # tampa (construida na vertical e girada em torno da dobradica)
    L = 0.184
    esp = 0.011
    y_h = y_t - 0.004
    z_h = zb1 - 0.002
    antes = set(b.bm.faces)
    bs, bt, bb = 0.034, 0.016, 0.022
    # painel de tras (casca) com a face externa (+y) mapeada na tampa
    b.caixa((-W / 2, y_h + 0.003, z_h), (W / 2, y_h + esp, z_h + L), plast, S, 0.0025,
            especial={(1, 1): (tampa, lambda co: (((W / 2 - co.x) / W), 0.0 + (co.z - z_h) / L))})
    # moldura do bisel (frente) e tela plana
    b.caixa((-W / 2, y_h, z_h), (-W / 2 + bs, y_h + 0.003, z_h + L), plast, S, 0.0015)
    b.caixa((W / 2 - bs, y_h, z_h), (W / 2, y_h + 0.003, z_h + L), plast, S, 0.0015)
    b.caixa((-W / 2 + bs, y_h, z_h + L - bt), (W / 2 - bs, y_h + 0.003, z_h + L), plast, S, 0.0015)
    b.caixa((-W / 2 + bs, y_h, z_h), (W / 2 - bs, y_h + 0.003, z_h + bb), plast, S, 0.0015)
    sw, sh = W - 2 * bs, L - bt - bb
    zc = z_h + bb + sh / 2
    yt = y_h + 0.0024
    b.quad((-sw / 2, yt, zc - sh / 2), (sw / 2, yt, zc - sh / 2), (sw / 2, yt, zc + sh / 2), (-sw / 2, yt, zc + sh / 2), tela)
    # webcam pontinho
    b.caixa((-0.002, y_h - 0.0003, z_h + L - 0.009), (0.002, y_h + 0.0003, z_h + L - 0.005), tela, 0.1, 0.0)
    tampa_faces = [f for f in b.bm.faces if f not in antes]
    verts_tampa = list({v for f in tampa_faces for v in f.verts})
    alfa = math.radians(15)
    bmesh.ops.rotate(b.bm, cent=Vector((0, y_h, z_h)), matrix=Matrix.Rotation(-alfa, 3, 'X'), verts=verts_tampa)
    # dobradicas
    for sx in (-1, 1):
        b.cilindro((sx * 0.11, y_h + 0.0065, z_h + 0.003), 0.0075, 0.045, plast, 0.1, 12, eixo='x')
    centro_tela = Vector((0, yt, zc))
    centro_tela = Vector((0, y_h, z_h)) + Matrix.Rotation(-alfa, 3, 'X') @ (centro_tela - Vector((0, y_h, z_h)))
    normal = Matrix.Rotation(-alfa, 3, 'X') @ Vector((0, -1, 0))
    return {'tela': {'centro_construcao': tuple(centro_tela), 'largura': sw, 'altura': sh, 'normal_construcao': tuple(normal)}}


def cama(b):
    """Cama de solteiro procedural: estrutura de MDF/pinus gasta + colchao com lencol estampado, travesseiro e manta xadrez,
    tecidos como mapas de altura com rugas. Cabeceira (alta) no fundo (+Y no Blender = -Z no Godot)."""
    from mathutils import noise as ns
    mad = b.material('madeira', 'tex_mdf_mesa.png', 0.75)
    lencol = b.material('lencol', 'tex_lencol.png', 0.95)
    manta = b.material('manta', 'tex_manta.png', 0.95)
    fronha = b.material('fronha', 'tex_fronha.png', 0.95)
    manta_m = bpy.data.materials[b.materiais[manta].name]
    manta_m.use_backface_culling = False
    W, L = 0.92, 1.95
    hw, hl = W / 2, L / 2
    S = 2.0
    # estrutura
    for x0, x1 in ((-0.46, -0.41), (0.41, 0.46)):
        for y0, y1 in ((-0.975, -0.925), (0.925, 0.975)):
            b.caixa((x0, y0, 0.0), (x1, y1, 0.10), mad, S, 0.003)
    for x0, x1 in ((-0.46, -0.43), (0.43, 0.46)):
        b.caixa((x0, -0.95, 0.10), (x1, 0.95, 0.22), mad, S, 0.003)
    b.caixa((-0.43, 0.945, 0.10), (0.43, 0.975, 0.55), mad, S, 0.004)         # cabeceira
    b.caixa((-0.46, 0.945, 0.10), (-0.43, 0.975, 0.55), mad, S, 0.004)
    b.caixa((0.43, 0.945, 0.10), (0.46, 0.975, 0.55), mad, S, 0.004)
    b.caixa((-0.43, -0.975, 0.10), (0.43, -0.95, 0.30), mad, S, 0.004)       # peseira baixa
    # colchao
    ZB, ZT, RIM = 0.20, 0.37, 0.04
    mx0, mx1, my0, my1 = -0.43, 0.43, -0.94, 0.94

    def borda(x, y, x0, x1, y0, y1):
        return min(x - x0, x1 - x, y - y0, y1 - y)

    def perfil(d):
        return RIM * (1 - math.sqrt(max(0.0, 1 - ((RIM - d) / RIM) ** 2))) if d < RIM else 0.0

    def z_colchao(x, y):
        return ZT - perfil(borda(x, y, mx0, mx1, my0, my1)) + ns.noise(Vector((x * 3, y * 3, 1.3))) * 0.003
    b.grade(mx0, mx1, my0, my1, 16, 34, z_colchao, lencol, S, base=ZB)
    # travesseiro: bolha com bordas coladas no colchao
    px, py, pw, pl = 0.0, 0.70, 0.27, 0.17
    def z_trav(x, y):
        u, v = (x - px) / pw, (y - py) / pl
        r = max(abs(u), abs(v))
        e = max(0.0, 1 - (u * u) ** 2) ** 0.5 * max(0.0, 1 - (v * v) ** 2) ** 0.5
        return ZT + 0.004 + 0.125 * e ** 0.8 * (1 + 0.15 * ns.noise(Vector((x * 9, y * 9, 4)))) - 0.02 * (u * u + v * v) * 0.0
    b.grade(px - pw, px + pw, py - pl, py + pl, 14, 10, z_trav, fronha, 0.6, base=ZT + 0.002)
    # manta xadrez: cai pelos lados e pelo pe; dobra na ponta de cima, rugas
    bx0, bx1, by0, by1 = -0.46, 0.46, -0.965, 0.18

    def z_manta(x, y):
        cx, cy = min(max(x, mx0), mx1), min(max(y, my0), my1)
        zm = z_colchao(cx, cy)
        z = zm + 0.024
        dx, dy = abs(x) - 0.43 if abs(x) > 0.43 else 0.0, -y - 0.94 if y < -0.94 else 0.0
        z -= min(0.16, 5.0 * math.hypot(dx, dy))
        z += 0.011 * ns.noise(Vector((x * 6, y * 6, 9))) + 0.006 * ns.noise(Vector((x * 16, y * 16, 2)))
        z += 0.012 * math.sin((x * 3.2 + y * 5.5) * 3.0 + 1.0) * math.exp(-((y + 0.3) / 0.7) ** 2)   # prega diagonal de manta mal esticada
        z += 0.022 * math.exp(-((y - 0.15) / 0.035) ** 2) * (0.7 + 0.3 * ns.noise(Vector((x * 6, 0, 0))))   # dobra no alto
        return z
    b.grade(bx0, bx1, by0, by1, 18, 30, z_manta, manta, 1.2, aberta=True)
    return {}


def livros(b):
    """Fileira de livros e cadernos em pe, lombada para a frente (-Y). Capas de cores lisas gastas, sem texto."""
    capa = b.material('capas', 'tex_capas_livros.png', 0.6)
    papel = b.material('papel', 'tex_papel.png', 0.9)
    W, H, D = 0.2558, 0.1766, 0.1606
    # (espessura, altura, profundidade, coluna de cor, inclinacao em graus)
    lista = [(0.030, 0.1766, 0.1606, 0, 0), (0.024, 0.165, 0.150, 1, 0), (0.017, 0.158, 0.140, 2, 0), (0.012, 0.150, 0.130, 3, 0),
             (0.027, 0.172, 0.152, 4, 0), (0.016, 0.145, 0.125, 5, 0), (0.026, 0.168, 0.1606, 6, 0), (0.020, 0.160, 0.145, 7, 0),
             (0.012, 0.170, 0.150, 8, 0), (0.025, 0.160, 0.155, 9, 14)]
    ang = math.radians(lista[-1][4])
    # a ultima (inclinada para fora) abre a largura efetiva: resolve a escala das espessuras para fechar W
    esc = (W - 0.006 - lista[-1][1] * math.sin(ang)) / (sum(t for t, *_ in lista[:-1]) + lista[-1][0] * math.cos(ang))
    x = -W / 2
    for t, h, d, col, incl in lista:
        t *= esc
        u0 = col * 0.1 + 0.012
        un = lambda co, t_=t: u0 + 0.076 * min(max((co.x - (x_ - t_ / 2)) / t_, 0), 1)
        x_ = x + t / 2 if not incl else x + 0.006 + t / 2
        zoff = 0.0
        antes = set(b.bm.faces)
        # tres tabuas de capa (lombada + duas capas) e bloco de paginas
        cobre = 0.0016
        for lo, hi, in (((x_ - t / 2, -d / 2, 0), (x_ - t / 2 + cobre, d / 2, h)), ((x_ + t / 2 - cobre, -d / 2, 0), (x_ + t / 2, d / 2, h)), ((x_ - t / 2, -d / 2, 0), (x_ + t / 2, -d / 2 + cobre * 1.2, h))):
            b.caixa(lo, hi, capa, 0.1, 0.0006)
        b.caixa((x_ - t / 2 + cobre, -d / 2 + cobre * 1.2, 0.0016), (x_ + t / 2 - cobre, d / 2 - 0.0015, h - 0.0016), papel, 0.1, 0.0)
        novas = [f for f in b.bm.faces if f not in antes]
        # cor da capa: toda face de capa usa a coluna 'col' do atlas; faixas horizontais ao longo da altura
        for f in novas:
            if f.material_index == capa:
                for l in f.loops:
                    l[b.uv].uv = (u0 + 0.076 * ((l.vert.co.x * 37 + l.vert.co.y * 11) % 1.0), 0.04 + 0.9 * min(max(l.vert.co.z / 0.18, 0), 1))
        if incl:
            vs = list({v for f in novas for v in f.verts})
            bmesh.ops.rotate(b.bm, cent=Vector((x_ - t / 2, 0, 0)), matrix=Matrix.Rotation(math.radians(incl), 3, 'Y'), verts=vs)
            bmesh.ops.translate(b.bm, vec=Vector((0, 0, t * math.sin(math.radians(incl)))), verts=vs)   # apoia a quina no tampo
        x += t
    return {}


PECAS = {
    'mesa_mdf': (mesa, 'mesa'),
    'monitor_lcd': (monitor, 'monitor'),
    'teclado': (teclado, 'teclado'),
    'mouse': (mouse, 'mouse'),
    'estante_baixa': (estante, 'estante'),
    'caixa_papelao': (caixa_papelao, 'caixa'),
    'notebook_servidor': (notebook, 'notebook'),
    'cama_solteiro': (cama, 'cama'),
    'livros_estante': (livros, 'livros'),
}


def renderizar_moveis(camera, obj, nome, previas, vistas=None):
    """Vistas pela elevacao e azimute (pecas achatadas, como o teclado, pedem camera alta)."""
    d = obj.dimensions
    t = max(d)
    alvo = Vector((0, 0, d.z * 0.48))
    camera.data.ortho_scale = max(d.x, d.y, d.z) * 1.35 if t > 3 * d.z else math.sqrt(d.x ** 2 + d.y ** 2 + d.z ** 2) * 1.1
    for vista, (elev, azim) in (vistas or {'frente': (10, 0), 'tres_quartos': (28, 38), 'tras': (28, 215)}).items():
        e, a = math.radians(elev), math.radians(azim)
        camera.location = alvo + Vector((math.sin(a) * math.cos(e), -math.cos(a) * math.cos(e), math.sin(e))) * (t * 6)
        fb.apontar(camera, alvo)
        bpy.context.scene.render.filepath = str(previas / f'{nome}_original_{vista}.png')
        bpy.ops.render.render(write_still=True)


def construir(nome, pasta_tex, alvo, saida, previas, gpu, semente=1):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    funcao, _ = PECAS[nome]
    b = Construtor(nome, pasta_tex, semente)
    extra = funcao(b)
    obj = b.objeto()
    triangular(obj)
    pts = [obj.matrix_world @ Vector(c) for c in obj.bound_box]
    mn = Vector([min(p[i] for p in pts) for i in range(3)])
    mx = Vector([max(p[i] for p in pts) for i in range(3)])
    deslocamento = Vector(((mn.x + mx.x) / 2, (mn.y + mx.y) / 2, mn.z))
    for v in obj.data.vertices:
        v.co -= deslocamento
    obj.data.update()
    dim = obj.dimensions
    medidas = [round(dim.x, 4), round(dim.z, 4), round(dim.y, 4)]   # largura, altura, profundidade
    erros = [abs(medidas[i] / alvo[i] - 1) for i in range(3)]
    tris = len(obj.data.polygons)
    assert tris <= TETO_TRIS, f'{nome}: {tris} triangulos'
    for p in obj.data.polygons:
        p.use_smooth = p.use_smooth
    dados = {'peca': nome, 'triangulos': tris, 'medidas_largura_altura_profundidade_m': medidas, 'alvo_kenney_m': alvo,
             'erro_relativo': [round(e, 4) for e in erros], 'materiais': [m.name for m in obj.data.materials], 'frente': '-Y no Blender = +Z no glTF/Godot',
             'metodo': 'procedural no Blender + texturas FLUX'}
    assert max(erros) <= 0.05, f'{nome}: fora da tolerancia de 5%: {medidas} vs {alvo}'
    saida = Path(saida)
    previas = Path(previas)
    saida.mkdir(parents=True, exist_ok=True)
    previas.mkdir(parents=True, exist_ok=True)
    exportar_glb(obj, saida / f'{nome}.glb')
    if 'tela' in extra:
        t = extra['tela']
        c = Vector(t['centro_construcao']) - deslocamento
        n = Vector(t['normal_construcao'])
        # Blender (x,y,z) -> glTF/Godot (x, z, -y)
        godot = lambda v: [round(v.x, 5), round(v.z, 5), round(-v.y, 5)]
        info = {'peca': nome, 'centro_tela_m': godot(c), 'tamanho_visivel_m': [round(t['largura'], 5), round(t['altura'], 5)],
                'normal_tela': godot(n), 'eixos': 'Godot/glTF: x direita, y cima, z frente; origem no centro da base do glb',
                'observacao': 'A tela e uma face plana retangular (material "tela") rebaixada; o jogo desenha nela'}
        (saida / f'{nome}_tela.json').write_text(json.dumps(info, indent=1, ensure_ascii=False))
        dados['tela'] = info
    fb.PREVIAS = previas
    fb.CYCLES = gpu
    camera = fb.estudio(obj)
    renderizar_moveis(camera, obj, nome, previas)
    (previas / f'{nome}_dados.json').write_text(json.dumps(dados, indent=1, ensure_ascii=False))
    print('MOVEL_OK', json.dumps(dados, ensure_ascii=False), flush=True)


if __name__ == '__main__':
    p = argparse.ArgumentParser()
    p.add_argument('peca')
    p.add_argument('--texturas', required=True)
    p.add_argument('--saida', required=True)
    p.add_argument('--previas', required=True)
    p.add_argument('--alvo', required=True, help='largura,altura,profundidade do Kenney em metros')
    p.add_argument('--previas-gpu', action='store_true')
    p.add_argument('--semente', type=int, default=1)
    a = p.parse_args(sys.argv[sys.argv.index('--') + 1:])
    construir(a.peca, a.texturas, [float(x) for x in a.alvo.split(',')], a.saida, a.previas, a.previas_gpu, a.semente)
