"""M5.4.2 — Cena de estudo tridimensional do quarto da protagonista (Blender 5.3.1 / EEVEE).

Preserva a cena aberta do usuário (ex.: Scene com Cube, Light e Camera) e cria/reconstrói
uma cena separada chamada ``M542_Estudo_Quarto``, em metros, com conversão exata de eixos
e FOV vertical em relação ao Godot 4.8.

Uso dentro do Blender (MCP ou CLI):
    blender --background --python ferramentas/blender/m542_estudo_quarto.py -- --render --saida builds/M5.4/02-guia-arte/r1
"""

from __future__ import annotations

import json
import math
import os
import sys
from pathlib import Path

try:
    import bmesh
    import bpy
    from mathutils import Euler, Matrix, Vector
    HAS_BPY = True
except ImportError:
    HAS_BPY = False

try:
    from PIL import Image, ImageDraw, ImageFont
    HAS_PIL = True
except ImportError:
    HAS_PIL = False

SCENE_NAME = "M542_Estudo_Quarto"
REPO_ROOT = Path(os.environ.get("MANGUINHOS_ROOT", Path(__file__).resolve().parents[2]))
MODEL_ROOT = REPO_ROOT / "game" / "assets" / "modelos"
FONT_SANS = REPO_ROOT / "game" / "fontes" / "AdwaitaSans-Regular.ttf"
FONT_MONO = REPO_ROOT / "game" / "fontes" / "AdwaitaMono-Regular.ttf"

# Dimensões do cômodo (metros, origem no centro do piso — idêntico ao Godot)
MEIA_LARG = 2.0
MEIA_PROF = 1.7
PE_DIREITO = 2.6
ALTURA_MESA = 0.76


def g2b(x: float, y: float, z: float) -> Vector:
    """Conversão própria (+90° em X, det=+1) de Godot (+X dir, +Y cima, +Z trás)
    para Blender (+X dir, +Y frente, +Z cima)."""
    return Vector((x, -z, y))


def g2b_vec(v) -> Vector:
    return g2b(float(v[0]), float(v[1]), float(v[2]))


def b2g(v: Vector) -> tuple[float, float, float]:
    return (float(v.x), float(v.z), float(-v.y))


def hex_to_rgba(h: str, alpha: float = 1.0) -> tuple[float, float, float, float]:
    h = h.lstrip("#")
    r, g, b = (int(h[i:i + 2], 16) / 255.0 for i in (0, 2, 4))
    # Converter sRGB para linear (Blender usa linear em Base Color)
    def lin(c: float) -> float:
        return c / 12.92 if c <= 0.04045 else ((c + 0.055) / 1.055) ** 2.4
    return (lin(r), lin(g), lin(b), alpha)


def load_font(path: Path, size: int):
    if not HAS_PIL:
        return None
    if path.exists():
        return ImageFont.truetype(str(path), size=size)
    return ImageFont.load_default()


def gerar_texturas_estudo(tex_dir: Path) -> dict[str, Path]:
    """Gera texturas originais (próprias / CC0) para telas, etiquetas e quadro de avisos.
    Se Pillow não estiver no Python do Blender, reutiliza os PNGs já gerados em ``tex_dir``."""
    tex_dir.mkdir(parents=True, exist_ok=True)
    esperados = {
        "tela_monitor_08h": tex_dir / "tela_mourisco_08h.png",
        "tela_monitor_20h": tex_dir / "tela_mourisco_20h.png",
        "tela_servidor": tex_dir / "tela_servidor.png",
        "quadro_cortica": tex_dir / "quadro_cortica.png",
        "etiqueta_roteador": tex_dir / "etiqueta_roteador.png",
        "etiqueta_servidor": tex_dir / "etiqueta_servidor.png",
        "etiqueta_baia": tex_dir / "etiqueta_baia.png",
        "etiqueta_cabo": tex_dir / "etiqueta_cabo.png",
    }
    if not HAS_PIL:
        encontrados = {k: p for k, p in esperados.items() if p.exists()}
        if len(encontrados) == len(esperados):
            print(f"[OK] Reutilizando {len(encontrados)} texturas pré-geradas em {tex_dir}.")
        else:
            faltando = sorted(set(esperados) - set(encontrados))
            print(f"[AVISO] Pillow indisponível e faltam texturas: {faltando}")
        return encontrados
    out: dict[str, Path] = {}

    # 1. Tela do monitor MouriscoOS
    for modo, path in [("08h", tex_dir / "tela_mourisco_08h.png"), ("20h", tex_dir / "tela_mourisco_20h.png")]:
        img = Image.new("RGB", (640, 400), (225, 198, 174))
        d = ImageDraw.Draw(img)
        # Gradiente papel de parede MouriscoOS (creme -> terracota suave)
        for y in range(400):
            t = y / 399.0
            r = int(236 * (1 - t) + 190 * t)
            g = int(214 * (1 - t) + 114 * t)
            b = int(186 * (1 - t) + 86 * t)
            d.line([(0, y), (640, y)], fill=(r, g, b))
        # Painel superior Adwaita
        d.rectangle([0, 0, 640, 28], fill=(24, 24, 28))
        d.text((12, 6), "Atividades", fill=(242, 240, 236), font=load_font(FONT_SANS, 14))
        d.text((285, 6), "08:00" if modo == "08h" else "20:00", fill=(242, 240, 236), font=load_font(FONT_SANS, 14))
        d.text((540, 6), "MouriscoOS", fill=(180, 192, 196), font=load_font(FONT_SANS, 13))
        # Janela do terminal escura com borda sutil
        d.rounded_rectangle([38, 48, 602, 368], radius=12, fill=(18, 22, 24), outline=(58, 66, 72), width=2)
        d.rounded_rectangle([38, 48, 602, 82], radius=12, fill=(32, 37, 41))
        d.rectangle([38, 70, 602, 82], fill=(32, 37, 41))
        d.text((56, 56), "terminal — aluna@estacao: ~", fill=(224, 228, 232), font=load_font(FONT_SANS, 14))
        d.ellipse([560, 58, 574, 72], fill=(78, 86, 94))
        d.ellipse([580, 58, 594, 72], fill=(214, 102, 74))
        fm = load_font(FONT_MONO, 19)
        linhas = [
            ("aluna@estacao:~$ ip -br addr eth0", (140, 242, 166)),
            ("eth0  UP  192.168.1.10/24", (226, 232, 236)),
            ("aluna@estacao:~$ curl -I http://portal.lab", (140, 242, 166)),
            ("HTTP/1.1 200 OK  ·  servidor .100", (90, 180, 230)),
            ("", (220, 220, 220)),
            ("Etapa: Implantacao", (242, 194, 48)),
            ("Valide a resposta do portal no", (226, 232, 236)),
            ("navegador antes de responder.", (226, 232, 236)),
        ]
        y = 104
        for txt, col in linhas:
            d.text((58, y), txt, fill=col, font=fm)
            y += 28
        img.save(path)
        out[f"tela_monitor_{modo}"] = path

    # 2. Tela do servidor notebook
    p_srv = tex_dir / "tela_servidor.png"
    img = Image.new("RGB", (512, 320), (11, 16, 18))
    d = ImageDraw.Draw(img)
    d.rectangle([0, 0, 512, 26], fill=(22, 40, 52))
    d.text((12, 5), "mouriscoos-server · 192.168.1.100", fill=(138, 206, 244), font=load_font(FONT_MONO, 15))
    fm = load_font(FONT_MONO, 21)
    y = 52
    for txt, col in [
        ("$ uptime", (140, 242, 166)),
        (" up 12 days, 04:18", (220, 232, 236)),
        ("$ systemctl is-active httpd", (140, 242, 166)),
        (" active", (90, 180, 230)),
        ("$ ss -tlnp | grep :80", (140, 242, 166)),
        (" LISTEN 0.0.0.0:80", (220, 232, 236)),
        ("$ _", (140, 242, 166)),
    ]:
        d.text((20, y), txt, fill=col, font=fm)
        y += 33
    img.save(p_srv)
    out["tela_servidor"] = p_srv

    # 3. Quadro de cortiça (horário escolar + mapa rápido de IPs + bilhete)
    p_cort = tex_dir / "quadro_cortica.png"
    img = Image.new("RGB", (640, 460), (168, 126, 86))
    d = ImageDraw.Draw(img)
    import random
    rng = random.Random(542)
    for _ in range(5500):
        px, py = rng.randrange(640), rng.randrange(460)
        dv = rng.randint(-18, 18)
        d.point((px, py), fill=(max(0, min(255, 168 + dv)), max(0, min(255, 126 + dv)), max(0, min(255, 86 + dv))))
    # Folha de horário escolar
    d.rectangle([26, 28, 300, 340], fill=(244, 240, 230), outline=(196, 190, 178), width=2)
    d.ellipse([156, 36, 172, 52], fill=(194, 70, 52))
    d.text((54, 62), "HORÁRIO · 3º REDES", fill=(38, 79, 69), font=load_font(FONT_SANS, 20))
    d.line([(46, 94), (280, 94)], fill=(38, 79, 69), width=2)
    for idx, row in enumerate(["SEG  mat · port · lab", "TER  fís · hist · redes", "QUA  quí · ed.f · seg", "QUI  redes · proj · bio", "SEX  lab · ing · red"]):
        d.text((46, 114 + idx * 36), row, fill=(42, 42, 46), font=load_font(FONT_MONO, 17))
    # Cartão de rede homelab
    d.rectangle([332, 34, 612, 238], fill=(236, 244, 249), outline=(120, 158, 186), width=2)
    d.ellipse([464, 42, 480, 58], fill=(62, 143, 203))
    d.text((352, 68), "REDE DO QUARTO", fill=(24, 62, 104), font=load_font(FONT_SANS, 19))
    for idx, row in enumerate([".1    Roteador Wi-Fi", ".10   PC da bancada", ".100  Servidor (nb)", "SSID  Mourisco-Home"]):
        d.text((350, 106 + idx * 28), row, fill=(36, 48, 58), font=load_font(FONT_MONO, 17))
    # Post-it amarelo
    d.rectangle([358, 272, 580, 424], fill=(242, 210, 88), outline=(210, 176, 62), width=2)
    d.ellipse([462, 280, 476, 294], fill=(47, 125, 91))
    d.text((378, 308), "Lembretes:", fill=(40, 34, 22), font=load_font(FONT_SANS, 18))
    d.text((378, 338), "• Prender cabo azul", fill=(40, 34, 22), font=load_font(FONT_SANS, 16))
    d.text((378, 366), "• Testar disco SATA", fill=(40, 34, 22), font=load_font(FONT_SANS, 16))
    d.text((378, 394), "• Edital Col. Imperial", fill=(40, 34, 22), font=load_font(FONT_SANS, 16))
    img.save(p_cort)
    out["quadro_cortica"] = p_cort

    # 4. Etiquetas físicas de fita (roteador, servidor, baia SATA, energia)
    etiquetas = [
        ("etiqueta_roteador", "ROTEADOR · 192.168.1.1", (245, 241, 228), (28, 56, 84)),
        ("etiqueta_servidor", "SERVIDOR · .100 · HTTP", (242, 246, 248), (20, 74, 112)),
        ("etiqueta_baia", "SATA · DADOS", (240, 198, 56), (26, 26, 28)),
        ("etiqueta_cabo", "ETH0 → PC", (62, 143, 203), (250, 250, 248)),
    ]
    for chave, texto, bg, fg in etiquetas:
        p = tex_dir / f"{chave}.png"
        img = Image.new("RGB", (512, 96), bg)
        d = ImageDraw.Draw(img)
        d.rectangle([4, 4, 507, 91], outline=fg, width=4)
        d.text((24, 28), texto, fill=fg, font=load_font(FONT_MONO, 32))
        img.save(p)
        out[chave] = p

    return out


# ---------- Materiais PBR ----------

def ensure_mat(name: str) -> bpy.types.Material:
    mat = bpy.data.materials.get(name)
    if mat is None:
        mat = bpy.data.materials.new(name=name)
    mat.use_nodes = True
    nt = mat.node_tree
    nt.nodes.clear()
    out = nt.nodes.new("ShaderNodeOutputMaterial")
    out.location = (400, 0)
    bsdf = nt.nodes.new("ShaderNodeBsdfPrincipled")
    bsdf.location = (100, 0)
    nt.links.new(bsdf.outputs["BSDF"], out.inputs["Surface"])
    return mat


def mat_cor(name: str, hex_col: str, roughness: float = 0.8, metallic: float = 0.0,
            coat: float = 0.0, emission_hex: str | None = None, emission_str: float = 0.0,
            alpha: float = 1.0, noise_bump: float = 0.0, noise_scale: float = 30.0) -> bpy.types.Material:
    mat = ensure_mat(name)
    nt = mat.node_tree
    bsdf = nt.nodes["Principled BSDF"]
    bsdf.inputs["Base Color"].default_value = hex_to_rgba(hex_col, alpha)
    bsdf.inputs["Roughness"].default_value = roughness
    bsdf.inputs["Metallic"].default_value = metallic
    if "Coat Weight" in bsdf.inputs:
        bsdf.inputs["Coat Weight"].default_value = coat
    if alpha < 1.0:
        bsdf.inputs["Alpha"].default_value = alpha
        mat.surface_render_method = "BLENDED" if hasattr(mat, "surface_render_method") else "DITHERED"
    if emission_hex and emission_str > 0.0:
        bsdf.inputs["Emission Color"].default_value = hex_to_rgba(emission_hex)
        bsdf.inputs["Emission Strength"].default_value = emission_str
    if noise_bump > 0.0:
        tc = nt.nodes.new("ShaderNodeTexCoord")
        tc.location = (-600, -180)
        nz = nt.nodes.new("ShaderNodeTexNoise")
        nz.location = (-400, -180)
        nz.inputs["Scale"].default_value = noise_scale
        nz.inputs["Detail"].default_value = 6.0
        bump = nt.nodes.new("ShaderNodeBump")
        bump.location = (-160, -180)
        bump.inputs["Strength"].default_value = noise_bump
        bump.inputs["Distance"].default_value = 0.008
        nt.links.new(tc.outputs["Object"], nz.inputs["Vector"])
        nt.links.new(nz.outputs["Fac"], bump.inputs["Height"])
        nt.links.new(bump.outputs["Normal"], bsdf.inputs["Normal"])
    return mat


def mat_imagem(name: str, path: Path, roughness: float = 0.5, emission_str: float = 0.0) -> bpy.types.Material:
    mat = ensure_mat(name)
    nt = mat.node_tree
    bsdf = nt.nodes["Principled BSDF"]
    tex = nt.nodes.new("ShaderNodeTexImage")
    tex.location = (-300, 100)
    img = bpy.data.images.load(str(path), check_existing=True)
    img.reload()
    tex.image = img
    nt.links.new(tex.outputs["Color"], bsdf.inputs["Base Color"])
    bsdf.inputs["Roughness"].default_value = roughness
    if emission_str > 0.0:
        nt.links.new(tex.outputs["Color"], bsdf.inputs["Emission Color"])
        bsdf.inputs["Emission Strength"].default_value = emission_str
    return mat


def mat_tijolo(name: str) -> bpy.types.Material:
    """Alvenaria aparente dessaturada com variação por bloco e rejunte com relevo."""
    mat = ensure_mat(name)
    nt = mat.node_tree
    bsdf = nt.nodes["Principled BSDF"]
    tc = nt.nodes.new("ShaderNodeTexCoord")
    tc.location = (-900, 0)
    mp = nt.nodes.new("ShaderNodeMapping")
    mp.location = (-720, 0)
    nt.links.new(tc.outputs["Object"], mp.inputs["Vector"])

    # Como a parede do fundo é alinhada em X (largura) e Z (altura), usamos Brick em XZ via Separate/Combine
    sep = nt.nodes.new("ShaderNodeSeparateXYZ")
    sep.location = (-560, 0)
    comb = nt.nodes.new("ShaderNodeCombineXYZ")
    comb.location = (-400, 0)
    nt.links.new(mp.outputs["Vector"], sep.inputs["Vector"])
    nt.links.new(sep.outputs["X"], comb.inputs["X"])
    nt.links.new(sep.outputs["Z"], comb.inputs["Y"])

    brick = nt.nodes.new("ShaderNodeTexBrick")
    brick.location = (-200, 120)
    brick.offset = 0.5
    brick.inputs["Color1"].default_value = hex_to_rgba("#9E5B3E")  # mais calmo que #B5653F
    brick.inputs["Color2"].default_value = hex_to_rgba("#874A33")
    brick.inputs["Mortar"].default_value = hex_to_rgba("#7F7B72")
    brick.inputs["Scale"].default_value = 3.25
    brick.inputs["Brick Width"].default_value = 0.98
    brick.inputs["Row Height"].default_value = 0.65
    brick.inputs["Mortar Size"].default_value = 0.032
    brick.inputs["Mortar Smooth"].default_value = 0.25
    brick.inputs["Bias"].default_value = -0.1
    nt.links.new(comb.outputs["Vector"], brick.inputs["Vector"])

    nz = nt.nodes.new("ShaderNodeTexNoise")
    nz.location = (-200, -180)
    nz.inputs["Scale"].default_value = 26.0
    nz.inputs["Detail"].default_value = 8.0
    nt.links.new(mp.outputs["Vector"], nz.inputs["Vector"])

    mix_r = nt.nodes.new("ShaderNodeMapRange")
    mix_r.location = (-20, -180)
    mix_r.inputs["To Min"].default_value = 0.80
    mix_r.inputs["To Max"].default_value = 0.96
    nt.links.new(nz.outputs["Fac"], mix_r.inputs["Value"])

    bump = nt.nodes.new("ShaderNodeBump")
    bump.location = (-20, -30)
    bump.inputs["Strength"].default_value = 0.42
    bump.inputs["Distance"].default_value = 0.012
    nt.links.new(brick.outputs["Fac"], bump.inputs["Height"])

    nt.links.new(brick.outputs["Color"], bsdf.inputs["Base Color"])
    nt.links.new(mix_r.outputs["Result"], bsdf.inputs["Roughness"])
    nt.links.new(bump.outputs["Normal"], bsdf.inputs["Normal"])
    return mat


def mat_ceramica(name: str) -> bpy.types.Material:
    """Piso cerâmico 40×40 cm com leve variação de tom, brilho semi-acetinado e rejunte."""
    mat = ensure_mat(name)
    nt = mat.node_tree
    bsdf = nt.nodes["Principled BSDF"]
    tc = nt.nodes.new("ShaderNodeTexCoord")
    tc.location = (-720, 0)
    brick = nt.nodes.new("ShaderNodeTexBrick")
    brick.location = (-360, 100)
    brick.offset = 0.0
    brick.inputs["Color1"].default_value = hex_to_rgba("#B6A38A")
    brick.inputs["Color2"].default_value = hex_to_rgba("#AB9880")
    brick.inputs["Mortar"].default_value = hex_to_rgba("#7E7162")
    brick.inputs["Scale"].default_value = 2.5
    brick.inputs["Brick Width"].default_value = 1.0
    brick.inputs["Row Height"].default_value = 1.0
    brick.inputs["Mortar Size"].default_value = 0.016
    brick.inputs["Mortar Smooth"].default_value = 0.15
    nt.links.new(tc.outputs["Object"], brick.inputs["Vector"])

    mr = nt.nodes.new("ShaderNodeMapRange")
    mr.location = (-120, -80)
    mr.inputs["To Min"].default_value = 0.44
    mr.inputs["To Max"].default_value = 0.88
    nt.links.new(brick.outputs["Fac"], mr.inputs["Value"])

    bump = nt.nodes.new("ShaderNodeBump")
    bump.location = (-120, -240)
    bump.inputs["Strength"].default_value = 0.22
    bump.inputs["Distance"].default_value = 0.004
    nt.links.new(brick.outputs["Fac"], bump.inputs["Height"])

    nt.links.new(brick.outputs["Color"], bsdf.inputs["Base Color"])
    nt.links.new(mr.outputs["Result"], bsdf.inputs["Roughness"])
    nt.links.new(bump.outputs["Normal"], bsdf.inputs["Normal"])
    return mat


def mat_madeira_prateleira(name: str) -> bpy.types.Material:
    mat = ensure_mat(name)
    nt = mat.node_tree
    bsdf = nt.nodes["Principled BSDF"]
    tc = nt.nodes.new("ShaderNodeTexCoord")
    nz = nt.nodes.new("ShaderNodeTexNoise")
    nz.inputs["Scale"].default_value = 12.0
    nz.inputs["Detail"].default_value = 6.0
    ramp = nt.nodes.new("ShaderNodeValToRGB")
    ramp.color_ramp.elements[0].color = hex_to_rgba("#7C5838")
    ramp.color_ramp.elements[1].color = hex_to_rgba("#9B724C")
    bump = nt.nodes.new("ShaderNodeBump")
    bump.inputs["Strength"].default_value = 0.12
    bump.inputs["Distance"].default_value = 0.003
    nt.links.new(tc.outputs["Object"], nz.inputs["Vector"])
    nt.links.new(nz.outputs["Fac"], ramp.inputs["Fac"])
    nt.links.new(ramp.outputs["Color"], bsdf.inputs["Base Color"])
    bsdf.inputs["Roughness"].default_value = 0.62
    nt.links.new(nz.outputs["Fac"], bump.inputs["Height"])
    nt.links.new(bump.outputs["Normal"], bsdf.inputs["Normal"])
    return mat


# ---------- Primitivas utilitárias ----------

def link_obj(col: bpy.types.Collection, obj: bpy.types.Object):
    for c in list(obj.users_collection):
        c.objects.unlink(obj)
    col.objects.link(obj)


def criar_colecao(scene: bpy.types.Scene, nome: str) -> bpy.types.Collection:
    col = bpy.data.collections.new(nome)
    scene.collection.children.link(col)
    return col


def add_box(col, name: str, size_g: tuple[float, float, float], pos_g: tuple[float, float, float],
            mat: bpy.types.Material, bevel: float = 0.0, rot_deg_b=(0.0, 0.0, 0.0), parent=None):
    """Cria uma caixa usando dimensões e posição em coordenadas Godot (x, y, z)."""
    mesh = bpy.data.meshes.new(name + "_mesh")
    bm = bmesh.new()
    bmesh.ops.create_cube(bm, size=1.0)
    sx, sy, sz = size_g[0], size_g[2], size_g[1]  # Godot (X,Z,Y) -> Blender (X,Y,Z)
    bmesh.ops.scale(bm, vec=(sx, sy, sz), verts=bm.verts)
    if bevel > 0.0:
        bmesh.ops.bevel(bm, geom=list(bm.edges), offset=bevel, segments=2, affect="EDGES", clamp_overlap=True)
    bm.to_mesh(mesh)
    bm.free()
    obj = bpy.data.objects.new(name, mesh)
    obj.location = g2b(*pos_g)
    obj.rotation_euler = Euler(tuple(math.radians(a) for a in rot_deg_b), "XYZ")
    obj.data.materials.append(mat)
    link_obj(col, obj)
    if parent is not None:
        obj.parent = parent
    return obj


def add_cyl(col, name: str, r: float, h: float, pos_g: tuple[float, float, float], mat: bpy.types.Material,
            segs: int = 20, rot_deg_b=(0.0, 0.0, 0.0), parent=None, r_base: float | None = None):
    mesh = bpy.data.meshes.new(name + "_mesh")
    bm = bmesh.new()
    bmesh.ops.create_cone(
        bm, cap_ends=True, cap_tris=False, segments=segs,
        radius1=r if r_base is None else r_base, radius2=r, depth=h
    )
    bm.to_mesh(mesh)
    bm.free()
    obj = bpy.data.objects.new(name, mesh)
    obj.location = g2b(*pos_g)
    obj.rotation_euler = Euler(tuple(math.radians(a) for a in rot_deg_b), "XYZ")
    obj.data.materials.append(mat)
    for p in obj.data.polygons:
        p.use_smooth = True
    link_obj(col, obj)
    if parent is not None:
        obj.parent = parent
    return obj


def add_plano_uv(col, name: str, largura: float, altura: float, pos_g: tuple[float, float, float],
                 mat: bpy.types.Material, normal_g=(0.0, 0.0, 1.0), rot_deg_b=None, parent=None):
    """Plano com UV 0..1 voltado para normal_g (padrão: +Z Godot = -Y Blender, frente para a câmera)."""
    mesh = bpy.data.meshes.new(name + "_mesh")
    hw, hh = largura / 2.0, altura / 2.0
    # Verts no plano local XZ do Blender (normal -Y)
    verts = [(-hw, 0.0, -hh), (hw, 0.0, -hh), (hw, 0.0, hh), (-hw, 0.0, hh)]
    faces = [(0, 1, 2, 3)]
    mesh.from_pydata(verts, [], faces)
    uv = mesh.uv_layers.new(name="UVMap")
    uvs = [(0.0, 0.0), (1.0, 0.0), (1.0, 1.0), (0.0, 1.0)]
    for i, loop in enumerate(mesh.loops):
        uv.data[i].uv = uvs[i]
    mesh.update()
    obj = bpy.data.objects.new(name, mesh)
    obj.location = g2b(*pos_g)
    if rot_deg_b is not None:
        obj.rotation_euler = Euler(tuple(math.radians(a) for a in rot_deg_b), "XYZ")
    else:
        n_b = g2b(*normal_g).normalized()
        obj.rotation_euler = n_b.to_track_quat("-Y", "Z").to_euler()
    obj.data.materials.append(mat)
    link_obj(col, obj)
    if parent is not None:
        obj.parent = parent
    return obj


def add_cabo_curva(col, name: str, pontos_g: list[tuple[float, float, float]], raio: float,
                   mat: bpy.types.Material, bevel_res: int = 4):
    curve = bpy.data.curves.new(name + "_curva", type="CURVE")
    curve.dimensions = "3D"
    curve.bevel_depth = raio
    curve.bevel_resolution = bevel_res
    curve.resolution_u = 16
    sp = curve.splines.new(type="NURBS")
    sp.points.add(len(pontos_g) - 1)
    for i, pt in enumerate(pontos_g):
        bp = g2b(*pt)
        sp.points[i].co = (bp.x, bp.y, bp.z, 1.0)
    sp.use_endpoint_u = True
    sp.order_u = min(3, len(pontos_g))
    obj = bpy.data.objects.new(name, curve)
    obj.data.materials.append(mat)
    link_obj(col, obj)
    return obj


def importar_glb(col, name: str, rel_path: str, pos_g: tuple[float, float, float],
                 rot_y_deg_g: float = 0.0, scale: float = 1.0):
    full = MODEL_ROOT / rel_path
    if not full.exists():
        print(f"[ERRO] GLB ausente: {full}")
        return None
    antes = set(bpy.data.objects)
    bpy.ops.import_scene.gltf(filepath=str(full))
    novos = [o for o in bpy.data.objects if o not in antes]
    raiz = bpy.data.objects.new(name, None)
    raiz.empty_display_size = 0.08
    raiz.location = g2b(*pos_g)
    raiz.rotation_euler = Euler((0.0, 0.0, math.radians(rot_y_deg_g)), "XYZ")
    raiz.scale = (scale, scale, scale)
    link_obj(col, raiz)
    for o in novos:
        link_obj(col, o)
        if o.parent is None:
            o.parent = raiz
    bpy.context.view_layer.update()
    return raiz


# ---------- Construção da cena ----------

def criar_cena_limpa() -> bpy.types.Scene:
    if SCENE_NAME in bpy.data.scenes:
        velha = bpy.data.scenes[SCENE_NAME]
        # Trocar temporariamente se estiver ativa
        if bpy.context.window.scene == velha:
            fallback = next((s for s in bpy.data.scenes if s != velha), None)
            if fallback is not None:
                bpy.context.window.scene = fallback
        bpy.data.scenes.remove(velha, do_unlink=True)
    scene = bpy.data.scenes.new(SCENE_NAME)
    bpy.context.window.scene = scene
    return scene


def configurar_render(scene: bpy.types.Scene):
    scene.unit_settings.system = "METRIC"
    scene.unit_settings.scale_length = 1.0
    scene.render.engine = "BLENDER_EEVEE"
    scene.render.resolution_x = 1920
    scene.render.resolution_y = 1080
    scene.render.resolution_percentage = 100
    scene.render.image_settings.file_format = "PNG"
    scene.render.image_settings.color_mode = "RGB"

    # AgX alinhado ao Godot (Iluminacao.cs)
    scene.view_settings.view_transform = "AgX"
    try:
        scene.view_settings.look = "AgX - Medium High Contrast"
    except Exception:
        scene.view_settings.look = "None"
    scene.view_settings.exposure = 0.12

    ee = scene.eevee
    ee.taa_render_samples = 64
    ee.use_shadows = True
    ee.shadow_ray_count = 3
    ee.shadow_step_count = 8
    ee.shadow_resolution_scale = 1.0
    ee.use_raytracing = True
    ee.use_fast_gi = True
    ee.fast_gi_ray_count = 4
    ee.fast_gi_step_count = 12
    ee.fast_gi_quality = 0.65
    ee.gi_diffuse_bounces = 3
    ee.gi_irradiance_pool_size = "1024"


def montar_arquitetura(col, mats):
    # Piso, teto e paredes (exatamente nas cotas de MontagemQuarto.cs)
    add_box(col, "Piso", (4.2, 0.2, 3.6), (0.0, -0.1, 0.0), mats["ceramica"])
    add_box(col, "Teto", (4.2, 0.1, 3.6), (0.0, PE_DIREITO + 0.05, 0.0), mats["teto"])
    add_box(col, "ParedeFundo", (4.2, PE_DIREITO, 0.1), (0.0, PE_DIREITO / 2, -MEIA_PROF - 0.05), mats["tijolo"])
    # Parede frente com vão da porta (x = -1.4 .. -0.6, y = 0 .. 2.1)
    zf = MEIA_PROF + 0.05
    add_box(col, "ParedeFrenteEsq", (0.7, PE_DIREITO, 0.1), (-1.75, PE_DIREITO / 2, zf), mats["reboco"])
    add_box(col, "ParedeFrenteDir", (2.7, PE_DIREITO, 0.1), (0.75, PE_DIREITO / 2, zf), mats["reboco"])
    add_box(col, "ParedeFrenteLintel", (0.8, PE_DIREITO - 2.1, 0.1), (-1.0, (PE_DIREITO + 2.1) / 2, zf), mats["reboco"])
    add_box(col, "ParedeDireita", (0.1, PE_DIREITO, 3.4), (MEIA_LARG + 0.05, PE_DIREITO / 2, 0.0), mats["reboco"])
    # Parede esquerda com vão da janela (z = -0.9 .. 0.3, y = 1.0 .. 2.1)
    xe = -MEIA_LARG - 0.05
    add_box(col, "ParedeEsqBaixo", (0.1, 1.0, 3.4), (xe, 0.5, 0.0), mats["reboco"])
    add_box(col, "ParedeEsqAlto", (0.1, 0.5, 3.4), (xe, 2.35, 0.0), mats["reboco"])
    add_box(col, "ParedeEsqFundo", (0.1, 1.1, 0.8), (xe, 1.55, -1.3), mats["reboco"])
    add_box(col, "ParedeEsqFrente", (0.1, 1.1, 1.4), (xe, 1.55, 1.0), mats["reboco"])

    # Proposta M5.4.2: rodapé cerâmico (0,08 m) e moldura sutil no teto
    add_box(col, "RodapeFundo", (4.0, 0.08, 0.015), (0.0, 0.04, -MEIA_PROF + 0.008), mats["rodape"])
    add_box(col, "RodapeDireita", (0.015, 0.08, 3.4), (MEIA_LARG - 0.008, 0.04, 0.0), mats["rodape"])
    add_box(col, "RodapeEsquerda", (0.015, 0.08, 3.4), (-MEIA_LARG + 0.008, 0.04, 0.0), mats["rodape"])
    add_box(col, "MolduraTetoFundo", (4.0, 0.035, 0.03), (0.0, PE_DIREITO - 0.018, -MEIA_PROF + 0.015), mats["teto"])

    # Porta de madeira no batente
    add_box(col, "BatentePortaEsq", (0.06, 2.16, 0.06), (-1.43, 1.08, MEIA_PROF - 0.01), mats["madeira"])
    add_box(col, "BatentePortaDir", (0.06, 2.16, 0.06), (-0.57, 1.08, MEIA_PROF - 0.01), mats["madeira"])
    add_box(col, "BatentePortaSup", (0.92, 0.06, 0.06), (-1.0, 2.13, MEIA_PROF - 0.01), mats["madeira"])
    add_box(col, "FolhaPorta", (0.80, 2.10, 0.04), (-1.0, 1.05, MEIA_PROF - 0.02), mats["madeira_clara"])

    # Janela com peitoril de concreto e grade verde portão (barras a cada 15 cm)
    add_box(col, "PeitorilJanela", (0.28, 0.045, 1.32), (xe + 0.03, 1.02, -0.3), mats["concreto"], bevel=0.004)
    for i in range(1, 8):
        add_box(col, f"GradeV_{i}", (0.016, 1.1, 0.016), (xe, 1.55, -0.9 + 0.15 * i), mats["grade"])
    for y in (1.35, 1.78):
        add_box(col, f"GradeH_{y}", (0.016, 0.016, 1.2), (xe, y, -0.3), mats["grade"])
    for y in (1.0, 2.1):
        add_box(col, f"GradeMoldH_{y}", (0.03, 0.03, 1.2), (xe, y, -0.3), mats["grade"])
    for z in (-0.9, 0.3):
        add_box(col, f"GradeMoldV_{z}", (0.03, 1.1, 0.03), (xe, 1.55, z), mats["grade"])

    # Lâmpada de teto + soquete + fio
    add_cyl(col, "FioLampada", 0.006, 0.15, (0.0, 2.525, 0.0), mats["fio_preto"], segs=8)
    add_cyl(col, "SoqueteLampada", 0.028, 0.055, (0.0, 2.44, 0.0), mats["plastico_branco"], segs=12)
    bpy.ops.mesh.primitive_uv_sphere_add(radius=0.042, segments=16, ring_count=10, location=g2b(0.0, 2.385, 0.0))
    bulbo = bpy.context.active_object
    bulbo.name = "BulboLampada"
    bulbo.data.materials.append(mats["bulbo"])
    for p in bulbo.data.polygons:
        p.use_smooth = True
    link_obj(col, bulbo)

    # Tomadas duplas e canaleta PVC na parede do fundo (organização real de cabos)
    for tx in (-1.15, 1.15):
        add_box(col, f"Tomada_{tx}", (0.085, 0.125, 0.012), (tx, 0.30, -MEIA_PROF + 0.006), mats["plastico_branco"], bevel=0.002)
        add_box(col, f"Espelho_{tx}", (0.042, 0.065, 0.016), (tx, 0.30, -MEIA_PROF + 0.008), mats["grafite"], bevel=0.001)
    # Canaleta vertical do roteador até a tomada + canaleta horizontal sob a bancada
    add_box(col, "CanaletaVert", (0.024, 1.12, 0.014), (-1.15, 0.87, -MEIA_PROF + 0.007), mats["canaleta"], bevel=0.002)
    add_box(col, "CanaletaHoriz", (1.82, 0.024, 0.014), (-0.25, 0.12, -MEIA_PROF + 0.007), mats["canaleta"], bevel=0.002)

    # Exterior visto pela janela (laje vizinha + caixa d'água azul + poste)
    add_box(col, "LajeVizinha", (6.0, 0.15, 8.0), (-5.8, 0.25, 0.0), mats["concreto"])
    add_box(col, "CasaVizinha", (5.8, 3.2, 7.8), (-5.8, -1.4, 0.0), mats["tijolo"])
    add_cyl(col, "CaixaDagua", 0.56, 0.72, (-4.9, 0.68, -1.2), mats["azul_caixa"], segs=16, r_base=0.46)
    add_cyl(col, "TampaCaixa", 0.59, 0.065, (-4.9, 1.07, -1.2), mats["azul_caixa_esc"], segs=16)
    add_cyl(col, "Poste", 0.11, 7.0, (-3.1, 0.5, -2.6), mats["concreto"], segs=8, r_base=0.14)


def montar_gabinete_piloto(col, mats, tex_paths):
    """Gabinete bege piloto M5.4.2 com chanfros, ventilação, USB frontal, botão esculpido,
    baia SATA com trava amarela e tampa de vidro com parafusos recartilhados.
    Preserva exatamente a posição/caixa/pivôs de MontagemQuarto.cs."""
    cx, cy, cz = 0.62, ALTURA_MESA + 0.21, -1.38
    raiz = bpy.data.objects.new("Gabinete_Piloto", None)
    raiz.location = g2b(cx, cy, cz)
    link_obj(col, raiz)

    def box_loc(name, size_g, pos_loc_g, mat, bevel=0.0, rot_deg_b=(0, 0, 0)):
        return add_box(col, name, size_g, pos_loc_g, mat, bevel=bevel, rot_deg_b=rot_deg_b, parent=raiz)

    def cyl_loc(name, r, h, pos_loc_g, mat, segs=16, rot_deg_b=(0, 0, 0)):
        return add_cyl(col, name, r, h, pos_loc_g, mat, segs=segs, rot_deg_b=rot_deg_b, parent=raiz)

    # 4 pés de borracha (elevação sutil para sombra de contato sobre o tapete antiestático)
    for px in (-0.075, 0.075):
        for pz in (-0.165, 0.165):
            cyl_loc(f"Pe_{px}_{pz}", 0.015, 0.012, (px, -0.204, pz), mats["borracha"], segs=12)

    # Chassi de aço pintado com chanfros (bevel visível na luz!)
    box_loc("ChassiDir", (0.014, 0.412, 0.416), (0.093, 0.004, 0.0), mats["aco_pc"], bevel=0.003)
    box_loc("ChassiSup", (0.200, 0.014, 0.416), (0.0, 0.203, 0.0), mats["aco_pc"], bevel=0.003)
    box_loc("ChassiInf", (0.200, 0.014, 0.416), (0.0, -0.195, 0.0), mats["aco_pc"], bevel=0.003)
    box_loc("ChassiTras", (0.198, 0.408, 0.014), (0.0, 0.004, -0.201), mats["metal_escuro"], bevel=0.002)

    # Moldura frontal ABS bege envelhecido com chanfro generoso
    box_loc("FrenteBege", (0.202, 0.414, 0.022), (0.0, 0.004, 0.201), mats["bege_pc"], bevel=0.005)
    # Recuo escuro decorativo lateral da frente (quebra o bloco monolítico)
    box_loc("FrisoFrente", (0.204, 0.006, 0.006), (0.0, -0.055, 0.210), mats["metal_escuro"])
    box_loc("FrisoFrenteSup", (0.204, 0.004, 0.006), (0.0, 0.088, 0.210), mats["metal_escuro"])

    # Grade frontal de ventilação inferior (9 aletas reais recuadas)
    box_loc("FundoGrade", (0.156, 0.104, 0.006), (0.0, -0.125, 0.209), mats["metal_escuro"], bevel=0.001)
    for i in range(8):
        box_loc(f"Aleta_{i}", (0.152, 0.005, 0.010), (0.0, -0.168 + i * 0.0125, 0.213), mats["bege_pc"], bevel=0.001)

    # Faixa frontal USB + Áudio (acima da grade)
    box_loc("PainelIO", (0.156, 0.026, 0.008), (0.0, -0.042, 0.212), mats["metal_escuro"], bevel=0.002)
    for ux in (-0.045, -0.012):
        box_loc(f"Usb_{ux}", (0.018, 0.008, 0.006), (ux, -0.042, 0.216), mats["azul_usb"])
    cyl_loc("P2Verde", 0.0045, 0.006, (0.028, -0.042, 0.216), mats["grade"], segs=12, rot_deg_b=(90, 0, 0))
    cyl_loc("P2Rosa", 0.0045, 0.006, (0.046, -0.042, 0.216), mats["vermelho_tijolo"], segs=12, rot_deg_b=(90, 0, 0))

    # BOTÃO POWER esculpido (alvo preservado em (0, +0.02, +0.223))
    cyl_loc("BotaoAnel", 0.030, 0.014, (0.0, 0.020, 0.216), mats["metal_escuro"], segs=24, rot_deg_b=(90, 0, 0))
    cyl_loc("BotaoMiolo", 0.022, 0.012, (0.0, 0.020, 0.222), mats["aco_escovado"], segs=24, rot_deg_b=(90, 0, 0))
    # Símbolo luminoso circular sutil + barra vertical no botão
    cyl_loc("BotaoSimbolo", 0.013, 0.003, (0.0, 0.020, 0.228), mats["bege_pc"], segs=20, rot_deg_b=(90, 0, 0))
    box_loc("BotaoTraco", (0.004, 0.012, 0.004), (0.0, 0.025, 0.229), mats["metal_escuro"])
    # LED de energia em moldura recuada
    cyl_loc("LedMoldura", 0.010, 0.008, (0.056, 0.020, 0.214), mats["metal_escuro"], segs=14, rot_deg_b=(90, 0, 0))
    cyl_loc("LedPc", 0.006, 0.006, (0.056, 0.020, 0.217), mats["led_fosforo"], segs=14, rot_deg_b=(90, 0, 0))
    # LED de atividade HDD (âmbar menor)
    cyl_loc("LedHddMoldura", 0.006, 0.006, (0.056, 0.002, 0.214), mats["metal_escuro"], segs=12, rot_deg_b=(90, 0, 0))
    cyl_loc("LedHdd", 0.0035, 0.005, (0.056, 0.002, 0.216), mats["ambar"], segs=12, rot_deg_b=(90, 0, 0))

    # BAIA 5.25" / SATA hot-swap (alvo preservado em (0, +0.13, +0.220))
    box_loc("BaiaMoldura", (0.162, 0.052, 0.018), (0.0, 0.130, 0.214), mats["metal_escuro"], bevel=0.003)
    box_loc("BaiaFrente", (0.142, 0.036, 0.014), (0.0, 0.130, 0.220), mats["aco_escovado"], bevel=0.002)
    # Alça de extração com trava amarela comércio
    box_loc("BaiaTrava", (0.088, 0.011, 0.014), (-0.012, 0.130, 0.227), mats["amarelo_comercio"], bevel=0.002)
    # Ranhuras de ventilação da baia
    for i in range(5):
        box_loc(f"BaiaVent_{i}", (0.006, 0.014, 0.004), (0.044 + i * 0.009, 0.130, 0.227), mats["metal_escuro"])
    if "etiqueta_baia" in tex_paths:
        add_plano_uv(col, "BaiaEtiqueta", 0.068, 0.013, (-0.015, 0.147, 0.229), mats["etiqueta_baia"], parent=raiz)
    # Parafusos laterais da baia
    for sx in (-0.073, 0.073):
        cyl_loc(f"BaiaParaf_{sx}", 0.004, 0.006, (sx, 0.130, 0.224), mats["aco_pc"], segs=10, rot_deg_b=(90, 0, 0))

    # Interior detalhado (placa-mãe, VRM, RAM, CPU cooler 7 pás, GPU, PSU, cabos)
    box_loc("PlacaMae", (0.005, 0.30, 0.30), (0.082, 0.035, -0.03), mats["pcb_verde"])
    box_loc("DissipadorVrm", (0.022, 0.08, 0.026), (0.068, 0.125, -0.145), mats["aco_pc"], bevel=0.002)
    box_loc("DissipadorChipset", (0.016, 0.055, 0.055), (0.072, -0.085, 0.055), mats["metal_escuro"], bevel=0.002)
    # Cooler CPU (dissipador aletado + 7 pás visíveis!)
    cyl_loc("CoolerBloco", 0.046, 0.036, (0.060, 0.095, -0.035), mats["aco_pc"], segs=24, rot_deg_b=(0, 90, 0))
    cyl_loc("CoolerCubo", 0.013, 0.014, (0.040, 0.095, -0.035), mats["metal_escuro"], segs=16, rot_deg_b=(0, 90, 0))
    for i in range(7):
        ang = i * (360.0 / 7.0)
        rad = math.radians(ang)
        py = 0.095 + 0.026 * math.cos(rad)
        pz = -0.035 + 0.026 * math.sin(rad)
        box_loc(f"CoolerPa_{i}", (0.005, 0.028, 0.012), (0.040, py, pz), mats["bege_pc"],
                rot_deg_b=(ang, 22, 0))
    # 2 pentes de memória RAM
    for rz in (0.035, 0.053):
        box_loc(f"Ram_{rz}", (0.032, 0.128, 0.006), (0.064, 0.090, rz), mats["metal_escuro"], bevel=0.001)
    # Placa de vídeo (carenagem com acento vermelho tijolo escuro)
    box_loc("Gpu", (0.112, 0.036, 0.242), (0.024, -0.040, -0.025), mats["metal_escuro"], bevel=0.003)
    box_loc("GpuFaixa", (0.004, 0.010, 0.215), (-0.032, -0.038, -0.025), mats["vermelho_tijolo"])
    # Fonte ATX + grade
    box_loc("Fonte", (0.152, 0.086, 0.142), (0.0, -0.146, -0.122), mats["metal_escuro"], bevel=0.002)
    # Cabos internos coloridos da fonte para a placa-mãe
    for nome_c, dz, mc in [("CaboIntAm", 0.0, mats["amarelo_comercio"]),
                           ("CaboIntVm", 0.012, mats["vermelho_tijolo"]),
                           ("CaboIntPt", 0.024, mats["fio_preto"])]:
        p = add_cabo_curva(col, nome_c, [
            (cx - 0.02, cy - 0.11, cz - 0.06 + dz),
            (cx + 0.01, cy - 0.02, cz + 0.02 + dz),
            (cx + 0.065, cy + 0.03, cz + 0.09 + dz),
        ], 0.0032, mc)

    # Tampa lateral de vidro temperado + moldura de aço + 4 parafusos recartilhados
    box_loc("TampaVidro", (0.005, 0.376, 0.378), (-0.102, 0.004, 0.0), mats["vidro"])
    for lado in (-1, 1):
        box_loc(f"TampaMoldV_{lado}", (0.010, 0.408, 0.022), (-0.102, 0.004, 0.194 * lado), mats["aco_pc"], bevel=0.002)
        box_loc(f"TampaMoldH_{lado}", (0.010, 0.022, 0.410), (-0.102, 0.004 + 0.193 * lado, 0.0), mats["aco_pc"], bevel=0.002)
    box_loc("TampaPuxador", (0.014, 0.022, 0.105), (-0.110, -0.165, 0.0), mats["metal_escuro"], bevel=0.002)
    for py in (-0.165, 0.172):
        for pz in (-0.175, 0.175):
            cyl_loc(f"Parafuso_{py}_{pz}", 0.007, 0.010, (-0.110, py, pz), mats["aco_escovado"], segs=12, rot_deg_b=(0, 90, 0))


def montar_cadeira(col, mats):
    """Cadeira de plástico branca (mesma posição de MontagemQuarto.cs, com encosto curvado/bevel)."""
    raiz = bpy.data.objects.new("Cadeira", None)
    raiz.location = g2b(-0.10, 0.0, -0.72)
    raiz.rotation_euler = Euler((0.0, 0.0, math.radians(8.0)), "XYZ")
    link_obj(col, raiz)
    mp = mats["plastico_branco"]
    # Cadeira de plástico branca (friso de encosto e pernas ligeiramente afinadas)
    add_box(col, "CadAssento", (0.44, 0.036, 0.42), (0.0, 0.44, 0.0), mp, bevel=0.012, parent=raiz)
    for px in (-0.19, 0.19):
        for pz in (-0.18, 0.18):
            add_cyl(col, f"CadPerna_{px}_{pz}", 0.019, 0.44, (px, 0.22, pz), mp, segs=12, r_base=0.013, parent=raiz)
    add_box(col, "CadEncosto", (0.44, 0.34, 0.028), (0.0, 0.67, 0.208), mp, bevel=0.012, rot_deg_b=(-10, 0, 0), parent=raiz)
    add_box(col, "CadEncostoFriso", (0.30, 0.018, 0.032), (0.0, 0.72, 0.214), mats["concreto"], bevel=0.004, rot_deg_b=(-10, 0, 0), parent=raiz)
    for px in (-0.21, 0.21):
        add_box(col, f"CadBraco_{px}", (0.034, 0.028, 0.36), (px, 0.60, 0.01), mp, bevel=0.008, parent=raiz)
        add_box(col, f"CadApoio_{px}", (0.028, 0.16, 0.028), (px, 0.51, -0.15), mp, bevel=0.006, parent=raiz)


def montar_caneca_e_ferramentas(col, mats):
    """Objetos de acabamento M5.4.2: caneca cerâmica real, tapetes de zona, chave Phillips e caderno."""
    topo = ALTURA_MESA
    # Zona de Estudo: desk pad de feltro grafite-petróleo unificando teclado + mouse
    add_box(col, "TapeteEstudo", (0.70, 0.004, 0.36), (-0.09, topo + 0.002, -1.17), mats["feltro_estudo"], bevel=0.002)
    # Zona de Manutenção: tapete antiestático azul-ardósia sob o gabinete piloto
    add_box(col, "TapeteAntiestatico", (0.36, 0.004, 0.48), (0.62, topo + 0.002, -1.36), mats["tapete_esd"], bevel=0.002)
    add_box(col, "BandejaParafusos", (0.095, 0.014, 0.074), (0.38, topo + 0.007, -1.47), mats["aco_escovado"], bevel=0.003)
    for i, (dx, dz) in enumerate([(-0.02, -0.01), (0.01, 0.005), (0.025, -0.015), (-0.005, 0.018)]):
        add_cyl(col, f"ParafM3_{i}", 0.0038, 0.007, (0.38 + dx, topo + 0.016, -1.47 + dz), mats["aco_pc"], segs=8)

    # Chave Phillips modelada ao lado do gabinete (afastada do puxador da tampa!)
    add_cyl(col, "ChaveCabo", 0.013, 0.095, (0.39, topo + 0.014, -1.27), mats["amarelo_comercio"], segs=12, rot_deg_b=(90, 0, -18))
    add_cyl(col, "ChaveCaboPreto", 0.0135, 0.022, (0.383, topo + 0.014, -1.248), mats["borracha"], segs=12, rot_deg_b=(90, 0, -18))
    add_cyl(col, "ChaveHaste", 0.0032, 0.115, (0.422, topo + 0.012, -1.362), mats["aco_pc"], segs=10, rot_deg_b=(90, 0, -18))

    # Caneca cerâmica amarela real (fora da borda do desk pad!)
    mx, mz = 0.37, -1.09
    mesh = bpy.data.meshes.new("Caneca_mesh")
    bm = bmesh.new()
    # Perfil oco em revolução
    perfil = [
        (0.0, 0.0), (0.036, 0.0), (0.040, 0.008), (0.041, 0.088),
        (0.039, 0.094), (0.035, 0.094), (0.035, 0.010), (0.0, 0.010),
    ]
    verts = [bm.verts.new((r, 0.0, z)) for r, z in perfil]
    edges = [bm.edges.new((verts[i], verts[i + 1])) for i in range(len(verts) - 1)]
    bmesh.ops.spin(bm, geom=verts + edges, cent=(0, 0, 0), axis=(0, 0, 1), angle=math.tau, steps=28)
    bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=1e-5)
    bm.to_mesh(mesh)
    bm.free()
    caneca = bpy.data.objects.new("CanecaCeramica", mesh)
    caneca.location = g2b(mx, topo, mz)
    caneca.data.materials.append(mats["caneca_amarela"])
    for p in caneca.data.polygons:
        p.use_smooth = True
    link_obj(col, caneca)
    # Alça curva
    add_cabo_curva(col, "CanecaAlca", [
        (mx + 0.038, topo + 0.072, mz),
        (mx + 0.064, topo + 0.066, mz),
        (mx + 0.064, topo + 0.028, mz),
        (mx + 0.038, topo + 0.022, mz),
    ], 0.006, mats["caneca_amarela"], bevel_res=5)
    # Café dentro da caneca
    add_cyl(col, "Cafe", 0.0345, 0.002, (mx, topo + 0.072, mz), mats["cafe"], segs=20)

    # Caderno aberto de estudo com pauta + caneta
    add_box(col, "CadernoCapa", (0.24, 0.006, 0.17), (-0.54, topo + 0.003, -1.16), mats["azul_caixa"], bevel=0.002, rot_deg_b=(0, 0, -10))
    add_box(col, "CadernoPaginas", (0.228, 0.008, 0.158), (-0.54, topo + 0.008, -1.16), mats["papel"], bevel=0.001, rot_deg_b=(0, 0, -10))
    add_box(col, "CadernoLombada", (0.004, 0.011, 0.160), (-0.54, topo + 0.009, -1.16), mats["rodape"], rot_deg_b=(0, 0, -10))
    add_cyl(col, "CanetaEstudo", 0.004, 0.145, (-0.48, topo + 0.016, -1.14), mats["vermelho_tijolo"], segs=8, rot_deg_b=(90, 0, 32))


def montar_rede_e_cabos(col, mats, tex_paths, com_interruptor_roteador: bool = False):
    """Prateleira do roteador, base do servidor, etiquetas legíveis e caminho visível dos cabos."""
    # Prateleira com mão-francesa (coordenadas de MontagemQuarto.cs)
    add_box(col, "PrateleiraRoteador", (0.52, 0.026, 0.24), (-1.40, 1.43, -1.58), mats["madeira_prat"], bevel=0.003)
    for lx in (-1.58, -1.22):
        add_box(col, f"MaoFrancesaV_{lx}", (0.020, 0.14, 0.022), (lx, 1.355, -1.685), mats["metal_escuro"], bevel=0.002)
        add_box(col, f"MaoFrancesaD_{lx}", (0.018, 0.13, 0.018), (lx, 1.375, -1.615), mats["metal_escuro"], rot_deg_b=(-45, 0, 0))
    if "etiqueta_roteador" in tex_paths:
        add_plano_uv(col, "EtiquetaRoteador", 0.24, 0.026, (-1.40, 1.430, -1.458), mats["etiqueta_roteador"])

    # Roteador GLB + 4 LEDs fósforo acesos (interruptor externo removido a pedido em 21/12/2026)
    importar_glb(col, "Roteador_GLB", "ia/quarto/roteador_domestico.glb", (-1.40, 1.442, -1.56), 0.0)
    for i in range(4):
        add_box(col, f"RotLed_{i}", (0.008, 0.005, 0.005), (-1.46 + 0.03 * i, 1.462, -1.474), mats["led_fosforo"])
    if com_interruptor_roteador:
        add_box(col, "RotChaveBase", (0.062, 0.072, 0.060), (-1.199, 1.478, -1.510), mats["metal_escuro"], bevel=0.002)
        add_box(col, "RotChaveTecla", (0.040, 0.048, 0.018), (-1.199, 1.478, -1.474), mats["amarelo_comercio"], bevel=0.002)

    # Base ventilada escura sob o servidor + etiqueta física na faixa frontal da estante
    add_box(col, "BaseServidor", (0.38, 0.014, 0.32), (-1.40, 0.627, -1.45), mats["tapete_esd"], bevel=0.003)
    if "etiqueta_servidor" in tex_paths:
        add_plano_uv(col, "EtiquetaServidor", 0.28, 0.032, (-1.40, 0.606, -1.326), mats["etiqueta_servidor"])
    # LED azul de serviço do servidor
    add_box(col, "ServidorLedPortal", (0.016, 0.006, 0.006), (-1.297, 0.648, -1.320), mats["led_azul"])

    # CABO DE REDE AZUL CAT6 — visível do roteador -> abraçadeira -> trás da estante -> canaleta -> gabinete!
    add_cabo_curva(col, "CaboRedeAzul", [
        (-1.49, 1.45, -1.52),
        (-1.58, 1.40, -1.55),
        (-1.68, 1.24, -1.62),
        (-1.68, 0.68, -1.65),
        (-1.68, 0.16, -1.65),
        (-1.68, 0.09, -1.66),
        (-1.20, 0.10, -1.66),
        (-0.55, 0.12, -1.65),
        (0.55, 0.12, -1.65),
        (0.62, 0.72, -1.65),
        (0.62, 0.88, -1.59),
    ], 0.0085, mats["cabo_azul"])
    # Segundo cabo curto (azul-ciano) ligando o servidor ao roteador (evidencia topologia!)
    add_cabo_curva(col, "CaboServidorRoteador", [
        (-1.43, 1.44, -1.58),
        (-1.47, 1.24, -1.66),
        (-1.46, 0.92, -1.66),
        (-1.44, 0.68, -1.58),
    ], 0.0065, mats["cabo_azul_srv"])
    # Abraçadeiras visíveis na parede ao longo do cabo azul
    for ay in (1.12, 0.78, 0.42):
        add_box(col, f"Abracadeira_{ay}", (0.032, 0.014, 0.016), (-1.68, ay, -1.66), mats["plastico_branco"], bevel=0.002)
    if "etiqueta_cabo" in tex_paths:
        add_plano_uv(col, "EtiquetaCabo", 0.105, 0.022, (-1.632, 0.96, -1.632), mats["etiqueta_cabo"])

    # Cabos de energia pretos separados + filtro de linha no chão
    add_box(col, "FiltroLinha", (0.30, 0.036, 0.062), (0.76, 0.018, -1.56), mats["plastico_branco"], bevel=0.004)
    add_cabo_curva(col, "CaboEnergiaRoteador", [
        (-1.32, 1.44, -1.65),
        (-1.16, 1.41, -1.67),
        (-1.15, 0.34, -1.68),
    ], 0.0048, mats["fio_preto"])
    add_cabo_curva(col, "CaboEnergiaFiltro", [
        (0.91, 0.02, -1.56),
        (1.15, 0.02, -1.66),
        (1.15, 0.28, -1.67),
    ], 0.005, mats["fio_preto"])
    add_cabo_curva(col, "CaboEnergiaPc", [
        (0.68, 0.03, -1.56),
        (0.64, 0.12, -1.66),
        (0.64, 0.84, -1.66),
        (0.62, 0.86, -1.59),
    ], 0.005, mats["fio_preto"])


def montar_moveis_e_objetos(col, mats, tex_paths):
    # GLBs reais do projeto nas coordenadas de Quarto.tscn / MontagemQuarto.cs
    importar_glb(col, "Mesa_GLB", "ia/moveis/mesa_mdf.glb", (0.10, 0.0, -1.33), 0.0)
    importar_glb(col, "Monitor_GLB", "ia/moveis/monitor_lcd.glb", (-0.15, 0.76, -1.50), 0.0)
    importar_glb(col, "Teclado_GLB", "ia/moveis/teclado.glb", (-0.15, 0.764, -1.17), 0.0)
    importar_glb(col, "Mouse_GLB", "ia/moveis/mouse.glb", (0.22, 0.764, -1.13), 0.0)
    importar_glb(col, "Cama_GLB", "ia/moveis/cama_solteiro.glb", (1.53, 0.0, 0.62), 0.0)
    importar_glb(col, "Estante_GLB", "ia/moveis/estante_baixa.glb", (-1.40, 0.0, -1.50), 0.0)
    importar_glb(col, "Livros_GLB", "ia/moveis/livros_estante.glb", (-1.4996, 0.32, -1.50), 0.0)
    importar_glb(col, "Caixa_GLB", "ia/moveis/caixa_papelao.glb", (-1.40, 0.02, -1.50), 0.0)
    importar_glb(col, "Servidor_GLB", "ia/moveis/notebook_servidor.glb", (-1.40, 0.634, -1.45), 0.0)

    importar_glb(col, "Luminaria_GLB", "ia/quarto/luminaria_articulada.glb", (-0.50, ALTURA_MESA, -1.50), 25.0)
    importar_glb(col, "Jiboia_GLB", "ia/quarto/jiboia_vaso.glb", (-1.88, 1.04, 0.05), 0.0, scale=0.65)
    importar_glb(col, "Chinelo_GLB", "ia/quarto/chinelo_dedo.glb", (0.90, 0.0, 0.35), -70.0)
    importar_glb(col, "Apostilas_GLB", "ia/quarto/pilha_apostilas.glb", (-0.95, 0.0, -1.45), 12.0)

    importar_glb(col, "MapaRJ_GLB", "ia/quarto/mapa_estado_rj.glb", (-0.20, 1.46, -MEIA_PROF + 0.014), 0.0)
    importar_glb(col, "PosterReggae_GLB", "ia/quarto/poster_banda_reggae.glb", (MEIA_LARG - 0.005, 1.30, 0.20), -90.0)
    importar_glb(col, "PosterPunk_GLB", "ia/quarto/poster_banda_punk.glb", (MEIA_LARG - 0.005, 1.30, 0.80), -90.0)
    importar_glb(col, "Bandeira_GLB", "ia/quarto/bandeira_clube.glb", (0.65, 1.30, MEIA_PROF - 0.023), 180.0)
    importar_glb(col, "QuadroMod_GLB", "ia/quarto/quadro_modernista.glb", (-MEIA_LARG + 0.014, 1.30, 1.00), 90.0)

    # Quadro de cortiça com moldura (substitui o papel branco solto sobre o tijolo!)
    add_box(col, "MolduraCortica", (0.52, 0.38, 0.022), (0.62, 1.46, -MEIA_PROF + 0.011), mats["madeira_prat"], bevel=0.003)
    if "quadro_cortica" in tex_paths:
        add_plano_uv(col, "QuadroCortica", 0.48, 0.34, (0.62, 1.46, -MEIA_PROF + 0.024), mats["quadro_cortica"])

    # Tela do monitor (exata em Quarto.tscn Monitor/Tela)
    tela_mon = add_plano_uv(col, "TelaMonitor", 0.5115, 0.319, (-0.15, 1.08 - 0.0837, -1.50 + 0.0465), mats["tela_monitor_08h"])
    # Tela do servidor notebook (alinhada ao visor do notebook_servidor sobre a base ventilada)
    tela_srv = add_plano_uv(col, "TelaServidor", 0.275, 0.158, (-1.40, 0.742, -1.556), mats["tela_servidor"], rot_deg_b=(15.0, 0.0, 0.0))

    # Ventilador de coluna estilizado no canto esquerdo (x=-1.55, z=0.90)
    vent = bpy.data.objects.new("Ventilador", None)
    vent.location = g2b(-1.55, 0.0, 0.90)
    vent.rotation_euler = Euler((0.0, 0.0, math.radians(138.0)), "XYZ")
    link_obj(col, vent)
    add_cyl(col, "VentBase", 0.17, 0.04, (0.0, 0.02, 0.0), mats["metal_escuro"], segs=20, r_base=0.19, parent=vent)
    add_cyl(col, "VentHaste", 0.016, 1.05, (0.0, 0.56, 0.0), mats["plastico_branco"], segs=12, parent=vent)
    add_cyl(col, "VentMotor", 0.062, 0.13, (0.0, 1.12, -0.05), mats["plastico_branco"], segs=16, rot_deg_b=(90, 0, 0), parent=vent)
    # Grade circular do ventilador + pás contidas dentro do aro
    bpy.ops.mesh.primitive_torus_add(major_radius=0.195, minor_radius=0.008, major_segments=28, minor_segments=8,
                                     location=g2b(0.0, 1.12, 0.075), rotation=(math.radians(90), 0, 0))
    aro = bpy.context.active_object
    aro.name = "VentGrade"
    aro.data.materials.append(mats["metal_escuro"])
    link_obj(col, aro)
    aro.parent = vent
    add_cyl(col, "VentCubo", 0.028, 0.032, (0.0, 1.12, 0.075), mats["metal_escuro"], segs=16, rot_deg_b=(90, 0, 0), parent=vent)
    for i in range(3):
        ang = i * 120.0
        add_box(col, f"VentPa_{i}", (0.068, 0.125, 0.006),
                (0.086 * math.sin(math.radians(ang)), 1.12 + 0.086 * math.cos(math.radians(ang)), 0.075),
                mats["azul_caixa"], rot_deg_b=(0, -ang, 15), parent=vent)

    # Mochila encostada aos pés da cama
    add_box(col, "Mochila", (0.30, 0.40, 0.17), (0.90, 0.20, 1.45), mats["mochila"], bevel=0.03, rot_deg_b=(0, 0, 20))

    return tela_mon, tela_srv


def criar_camera_lookat(col, name: str, pos_g: tuple[float, float, float],
                        alvo_g: tuple[float, float, float], fov_v_deg: float = 70.0) -> bpy.types.Object:
    cam_data = bpy.data.cameras.new(name + "_data")
    cam_data.sensor_fit = "VERTICAL"
    cam_data.sensor_height = 24.0
    cam_data.lens = (cam_data.sensor_height / 2.0) / math.tan(math.radians(fov_v_deg / 2.0))
    cam_data.clip_start = 0.05
    cam_data.clip_end = 150.0
    cam = bpy.data.objects.new(name, cam_data)
    p_b = g2b(*pos_g)
    a_b = g2b(*alvo_g)
    cam.location = p_b
    fwd = (a_b - p_b).normalized()
    up_w = Vector((0.0, 0.0, 1.0))
    right = fwd.cross(up_w).normalized()
    up = right.cross(fwd).normalized()
    rot_m = Matrix((
        (right.x, up.x, -fwd.x),
        (right.y, up.y, -fwd.y),
        (right.z, up.z, -fwd.z),
    ))
    cam.rotation_euler = rot_m.to_euler()
    link_obj(col, cam)
    return cam


def criar_camera_euler_godot(col, name: str, pos_g: tuple[float, float, float],
                             rot_g_deg: tuple[float, float, float], fov_v_deg: float = 70.0) -> bpy.types.Object:
    """Converte pose Godot (Euler YXZ em graus, forward local -Z, up +Y) para Blender
    sem copiar ângulos diretamente: constrói a base 3D completa e converte os vetores."""
    rx, ry, rz = (math.radians(a) for a in rot_g_deg)
    # Ordem intrínseca padrão do Godot (Node3D YXZ): R = Ry * Rx * Rz
    R_g = Matrix.Rotation(ry, 3, "Y") @ Matrix.Rotation(rx, 3, "X") @ Matrix.Rotation(rz, 3, "Z")
    fwd_g = R_g @ Vector((0.0, 0.0, -1.0))
    up_g = R_g @ Vector((0.0, 1.0, 0.0))
    p_b = g2b(*pos_g)
    fwd_b = g2b(fwd_g.x, fwd_g.y, fwd_g.z).normalized()
    up_b = g2b(up_g.x, up_g.y, up_g.z).normalized()
    right_b = fwd_b.cross(up_b).normalized()
    up_b = right_b.cross(fwd_b).normalized()

    cam_data = bpy.data.cameras.new(name + "_data")
    cam_data.sensor_fit = "VERTICAL"
    cam_data.sensor_height = 24.0
    cam_data.lens = (cam_data.sensor_height / 2.0) / math.tan(math.radians(fov_v_deg / 2.0))
    cam_data.clip_start = 0.05
    cam_data.clip_end = 150.0
    cam = bpy.data.objects.new(name, cam_data)
    cam.location = p_b
    rot_m = Matrix((
        (right_b.x, up_b.x, -fwd_b.x),
        (right_b.y, up_b.y, -fwd_b.y),
        (right_b.z, up_b.z, -fwd_b.z),
    ))
    cam.rotation_euler = rot_m.to_euler()
    link_obj(col, cam)
    return cam


def montar_luzes(col, scene):
    world = bpy.data.worlds.new("M542_World")
    scene.world = world
    world.use_nodes = True
    nt = world.node_tree
    bg = nt.nodes["Background"]
    bg.inputs["Color"].default_value = hex_to_rgba("#9FD3F0")
    bg.inputs["Strength"].default_value = 0.8

    # Sol (08h: entra baixo pela janela esquerda e projeta a grade verde sobre o tampo!)
    sun_d = bpy.data.lights.new("Sol_Manha", type="SUN")
    sun_d.energy = 6.5
    sun_d.color = hex_to_rgba("#FFE4BC")[:3]
    sun_d.angle = math.radians(0.65)
    sol = bpy.data.objects.new("Sol_Manha", sun_d)
    sol.location = g2b(-4.0, 2.8, -0.3)
    # Apontar da janela (-2.05, 1.55, -0.3) em direção ao tampo da mesa (0.05, 0.72, -1.18)
    dir_b = (g2b(0.05, 0.72, -1.18) - g2b(-2.05, 1.58, -0.30)).normalized()
    sol.rotation_euler = dir_b.to_track_quat("-Z", "Y").to_euler()
    link_obj(col, sol)

    # Preenchimento frio da janela (bounce do céu)
    jan_d = bpy.data.lights.new("Fill_Janela", type="AREA")
    jan_d.shape = "RECTANGLE"
    jan_d.size = 1.15
    jan_d.size_y = 1.05
    jan_d.energy = 14.0
    jan_d.color = hex_to_rgba("#BFE0F5")[:3]
    fill_jan = bpy.data.objects.new("Fill_Janela", jan_d)
    fill_jan.location = g2b(-1.82, 1.55, -0.30)
    fill_jan.rotation_euler = g2b(1.0, -0.15, -0.35).normalized().to_track_quat("-Z", "Y").to_euler()
    link_obj(col, fill_jan)

    # Lâmpada quente de teto (noite)
    lamp_d = bpy.data.lights.new("Lampada_Teto", type="POINT")
    lamp_d.energy = 38.0
    lamp_d.color = hex_to_rgba("#FFD29B")[:3]
    lamp_d.shadow_soft_size = 0.14
    lamp = bpy.data.objects.new("Lampada_Teto", lamp_d)
    lamp.location = g2b(0.0, 2.28, 0.0)
    link_obj(col, lamp)

    # Luminária articulada da mesa (foco quente na zona de estudo à noite!)
    lum_d = bpy.data.lights.new("Luminaria_Mesa", type="SPOT")
    lum_d.energy = 18.0
    lum_d.color = hex_to_rgba("#FFE2B8")[:3]
    lum_d.spot_size = math.radians(78.0)
    lum_d.spot_blend = 0.55
    lum_d.shadow_soft_size = 0.05
    lum = bpy.data.objects.new("Luminaria_Mesa", lum_d)
    lum.location = g2b(-0.46, 1.16, -1.36)
    d_lum = (g2b(-0.36, 0.76, -1.18) - g2b(-0.46, 1.16, -1.36)).normalized()
    lum.rotation_euler = d_lum.to_track_quat("-Z", "Y").to_euler()
    link_obj(col, lum)

    # Brilho frio do monitor
    mon_d = bpy.data.lights.new("Brilho_Monitor", type="AREA")
    mon_d.shape = "RECTANGLE"
    mon_d.size = 0.48
    mon_d.size_y = 0.28
    mon_d.energy = 1.6
    mon_d.color = hex_to_rgba("#AED8FF")[:3]
    mon_l = bpy.data.objects.new("Brilho_Monitor", mon_d)
    mon_l.location = g2b(-0.15, 1.00, -1.41)
    mon_l.rotation_euler = g2b(0.0, -0.1, 1.0).normalized().to_track_quat("-Z", "Y").to_euler()
    link_obj(col, mon_l)

    # Sódio da rua (noite, entrando suave pela grade)
    sod_d = bpy.data.lights.new("Sodio_Rua", type="AREA")
    sod_d.shape = "RECTANGLE"
    sod_d.size = 1.2
    sod_d.size_y = 0.9
    sod_d.energy = 16.0
    sod_d.color = hex_to_rgba("#F29A3A")[:3]
    sod = bpy.data.objects.new("Sodio_Rua", sod_d)
    sod.location = g2b(-2.75, 1.85, -0.35)
    sod.rotation_euler = (g2b(0.0, 0.76, -1.0) - g2b(-2.75, 1.85, -0.35)).normalized().to_track_quat("-Z", "Y").to_euler()
    link_obj(col, sod)

    return {"sol": sol, "fill_jan": fill_jan, "lamp": lamp, "lum": lum, "mon": mon_l, "sodio": sod}


def aplicar_horario(scene, luzes, mats, tela_mon, horario: str):
    bg = scene.world.node_tree.nodes["Background"]
    if horario == "08h":
        bg.inputs["Color"].default_value = hex_to_rgba("#9FD3F0")
        bg.inputs["Strength"].default_value = 0.75
        luzes["sol"].hide_render = luzes["sol"].hide_viewport = False
        luzes["fill_jan"].hide_render = luzes["fill_jan"].hide_viewport = False
        luzes["lamp"].hide_render = luzes["lamp"].hide_viewport = True
        luzes["lum"].hide_render = luzes["lum"].hide_viewport = True
        luzes["sodio"].hide_render = luzes["sodio"].hide_viewport = True
        luzes["mon"].data.energy = 1.4
        mats["bulbo"].node_tree.nodes["Principled BSDF"].inputs["Emission Strength"].default_value = 0.0
        mats["tela_monitor_08h"].node_tree.nodes["Principled BSDF"].inputs["Emission Strength"].default_value = 1.45
        tela_mon.data.materials[0] = mats["tela_monitor_08h"]
        mats["tela_servidor"].node_tree.nodes["Principled BSDF"].inputs["Emission Strength"].default_value = 1.5
        mats["led_fosforo"].node_tree.nodes["Principled BSDF"].inputs["Emission Strength"].default_value = 6.0
        mats["led_azul"].node_tree.nodes["Principled BSDF"].inputs["Emission Strength"].default_value = 6.0
        scene.view_settings.exposure = 0.05
    else:  # 20h
        bg.inputs["Color"].default_value = hex_to_rgba("#0B1626")
        bg.inputs["Strength"].default_value = 0.22
        luzes["sol"].hide_render = luzes["sol"].hide_viewport = True
        luzes["fill_jan"].hide_render = luzes["fill_jan"].hide_viewport = False
        luzes["fill_jan"].data.energy = 2.8
        luzes["fill_jan"].data.color = hex_to_rgba("#4A6E9E")[:3]
        luzes["lamp"].hide_render = luzes["lamp"].hide_viewport = False
        luzes["lamp"].data.energy = 34.0
        luzes["lum"].hide_render = luzes["lum"].hide_viewport = False
        luzes["lum"].data.energy = 20.0
        luzes["sodio"].hide_render = luzes["sodio"].hide_viewport = False
        luzes["sodio"].data.energy = 18.0
        luzes["mon"].data.energy = 5.5
        mats["bulbo"].node_tree.nodes["Principled BSDF"].inputs["Emission Strength"].default_value = 9.0
        mats["tela_monitor_20h"].node_tree.nodes["Principled BSDF"].inputs["Emission Strength"].default_value = 2.2
        tela_mon.data.materials[0] = mats["tela_monitor_20h"]
        mats["tela_servidor"].node_tree.nodes["Principled BSDF"].inputs["Emission Strength"].default_value = 2.4
        mats["led_fosforo"].node_tree.nodes["Principled BSDF"].inputs["Emission Strength"].default_value = 9.5
        mats["led_azul"].node_tree.nodes["Principled BSDF"].inputs["Emission Strength"].default_value = 9.5
        scene.view_settings.exposure = 0.18
    # Restaurar fill da janela ao voltar para 08h
    if horario == "08h":
        luzes["fill_jan"].data.energy = 14.0
        luzes["fill_jan"].data.color = hex_to_rgba("#BFE0F5")[:3]


def projetar_pontos(scene, cam_obj, pontos_g: dict[str, tuple[float, float, float]]) -> dict[str, list[float]]:
    from bpy_extras.object_utils import world_to_camera_view
    res = {}
    rx, ry = scene.render.resolution_x, scene.render.resolution_y
    for k, pt in pontos_g.items():
        co = world_to_camera_view(scene, cam_obj, g2b(*pt))
        # world_to_camera_view tem origem no canto inferior esquerdo; converter para topo-esquerdo como Godot
        res[k] = [round(co.x * rx, 2), round((1.0 - co.y) * ry, 2), round(co.x, 5), round(1.0 - co.y, 5)]
    return res


def construir(saida_dir: Path | None = None, renderizar: bool = False):
    if saida_dir is None:
        saida_dir = REPO_ROOT / "builds" / "M5.4" / "02-guia-arte" / "r1"
    tex_dir = saida_dir / "texturas"
    tex_paths = gerar_texturas_estudo(tex_dir)

    scene = criar_cena_limpa()
    configurar_render(scene)

    col_arq = criar_colecao(scene, "01_Arquitetura")
    col_mov = criar_colecao(scene, "02_Moveis_e_Objetos")
    col_gab = criar_colecao(scene, "03_Gabinete_Piloto")
    col_red = criar_colecao(scene, "04_Rede_e_Cabos")
    col_luz = criar_colecao(scene, "05_Iluminacao")
    col_cam = criar_colecao(scene, "06_Cameras")

    mats = {
        "tijolo": mat_tijolo("M542_Tijolo"),
        "ceramica": mat_ceramica("M542_Ceramica"),
        "reboco": mat_cor("M542_Reboco", "#D2C5AE", roughness=0.92, noise_bump=0.08, noise_scale=22.0),
        "teto": mat_cor("M542_Teto", "#E3DAC8", roughness=0.95),
        "rodape": mat_cor("M542_Rodape", "#7C6E5F", roughness=0.62),
        "concreto": mat_cor("M542_Concreto", "#8A8882", roughness=0.88, noise_bump=0.12),
        "madeira": mat_madeira_prateleira("M542_Madeira"),
        "madeira_prat": mat_madeira_prateleira("M542_MadeiraPrat"),
        "madeira_clara": mat_cor("M542_MadeiraClara", "#A7845C", roughness=0.72),
        "grade": mat_cor("M542_GradeVerde", "#2F7D5B", roughness=0.45, metallic=0.62),
        "azul_caixa": mat_cor("M542_AzulCaixa", "#3E8FCB", roughness=0.48),
        "azul_caixa_esc": mat_cor("M542_AzulCaixaEsc", "#29648F", roughness=0.52),
        "cabo_azul": mat_cor("M542_CaboRedeAzul", "#2D7BC2", roughness=0.42),
        "cabo_azul_srv": mat_cor("M542_CaboSrvAzul", "#3AA6C9", roughness=0.44),
        "fio_preto": mat_cor("M542_FioPreto", "#1E1E22", roughness=0.55),
        "canaleta": mat_cor("M542_CanaletaPVC", "#DDD7C9", roughness=0.50),
        "plastico_branco": mat_cor("M542_PlasticoBranco", "#E9E5DB", roughness=0.44),
        "grafite": mat_cor("M542_Grafite", "#2A2A2E", roughness=0.60),
        "bege_pc": mat_cor("M542_BegePC", "#D2C8B2", roughness=0.52, noise_bump=0.04, noise_scale=85.0),
        "aco_pc": mat_cor("M542_AcoPC", "#B4B1A8", roughness=0.40, metallic=0.48),
        "aco_escovado": mat_cor("M542_AcoEscovado", "#8E9398", roughness=0.30, metallic=0.82),
        "metal_escuro": mat_cor("M542_MetalEscuro", "#24282E", roughness=0.44, metallic=0.55),
        "borracha": mat_cor("M542_Borracha", "#1B1D20", roughness=0.85),
        "pcb_verde": mat_cor("M542_PcbVerde", "#265936", roughness=0.46, metallic=0.18),
        "azul_usb": mat_cor("M542_AzulUSB", "#2566A6", roughness=0.42),
        "vidro": mat_cor("M542_VidroTemp", "#5B8088", roughness=0.10, coat=0.8, alpha=0.22),
        "amarelo_comercio": mat_cor("M542_AmareloComercio", "#EBB926", roughness=0.40),
        "vermelho_tijolo": mat_cor("M542_VermelhoTijolo", "#B84C38", roughness=0.50),
        "caneca_amarela": mat_cor("M542_CanecaAmarela", "#E5B434", roughness=0.22, coat=0.75),
        "cafe": mat_cor("M542_Cafe", "#26160D", roughness=0.12),
        "papel": mat_cor("M542_Papel", "#EFECE2", roughness=0.88),
        "mochila": mat_cor("M542_Mochila", "#3B4A5C", roughness=0.86),
        "feltro_estudo": mat_cor("M542_FeltroEstudo", "#263136", roughness=0.92, noise_bump=0.06, noise_scale=120.0),
        "tapete_esd": mat_cor("M542_TapeteESD", "#2A4A5A", roughness=0.68, noise_bump=0.04, noise_scale=140.0),
        "bulbo": mat_cor("M542_Bulbo", "#FFF3DC", roughness=0.20, emission_hex="#FFD59E", emission_str=0.0),
        "led_fosforo": mat_cor("M542_LedFosforo", "#8CF2A6", roughness=0.20, emission_hex="#8CF2A6", emission_str=6.0),
        "led_azul": mat_cor("M542_LedAzul", "#5AB4E6", roughness=0.20, emission_hex="#5AB4E6", emission_str=6.0),
        "ambar": mat_cor("M542_Ambar", "#F2C14E", roughness=0.25, emission_hex="#F2C14E", emission_str=4.5),
    }
    for k, p in tex_paths.items():
        if k.startswith("tela_"):
            mats[k] = mat_imagem(f"M542_{k}", p, roughness=0.32, emission_str=1.5)
        else:
            mats[k] = mat_imagem(f"M542_{k}", p, roughness=0.72, emission_str=0.0)

    montar_arquitetura(col_arq, mats)
    montar_gabinete_piloto(col_gab, mats, tex_paths)
    montar_cadeira(col_mov, mats)
    montar_caneca_e_ferramentas(col_mov, mats)
    montar_rede_e_cabos(col_red, mats, tex_paths)
    tela_mon, tela_srv = montar_moveis_e_objetos(col_mov, mats, tex_paths)
    luzes = montar_luzes(col_luz, scene)

    # Câmeras: poses de controle (M5.4.1 / TelaInicial) + proposta Entrada + porta física
    cams = {
        "entrada": criar_camera_lookat(col_cam, "Cam_Entrada", (0.30, 1.60, 0.70), (0.04, 1.14, -1.33), 70.0),
        "entrada_controle": criar_camera_euler_godot(col_cam, "Cam_Entrada_Controle", (0.30, 1.60, 0.70), (0.0, 0.0, 0.0), 70.0),
        "porta_fisica": criar_camera_lookat(col_cam, "Cam_Porta_Fisica", (-0.98, 1.56, 1.44), (0.06, 1.08, -1.25), 70.0),
        "posto": criar_camera_euler_godot(col_cam, "Cam_Posto", (-0.28, 1.37, -0.05), (-14.470347, -5.500411, 0.0), 70.0),
        "detalhe": criar_camera_euler_godot(col_cam, "Cam_Detalhe", (0.32, 1.33, -0.67), (-30.728067, -31.633757, 0.0), 70.0),
        "menu": criar_camera_lookat(col_cam, "Cam_Menu", (1.35, 1.65, 1.25), (-0.40, 1.12, -1.40), 70.0),
    }
    scene.camera = cams["entrada"]
    aplicar_horario(scene, luzes, mats, tela_mon, "08h")
    bpy.context.view_layer.update()

    # Registrar metadados de câmera e projeção de pontos fixos
    pontos_fixos = {
        "mesa_centro_tampo": (0.10, 0.76, -1.33),
        "monitor_tela": (-0.15, 0.9963, -1.4535),
        "gabinete_centro_frente": (0.62, 0.97, -1.17),
        "roteador_centro": (-1.40, 1.46, -1.56),
        "servidor_centro": (-1.40, 0.74, -1.45),
        "cadeira_assento": (-0.10, 0.44, -0.72),
        "porta_centro": (-1.00, 1.05, 1.68),
    }
    meta = {
        "blender_version": bpy.app.version_string,
        "scene": SCENE_NAME,
        "engine": scene.render.engine,
        "resolucao": [scene.render.resolution_x, scene.render.resolution_y],
        "view_transform": scene.view_settings.view_transform,
        "look": scene.view_settings.look,
        "conversao_eixos": "Blender(x,y,z) = Godot(x,-z,y); det=+1",
        "cameras": {},
    }
    for nome_c, cam in cams.items():
        fwd_b = cam.matrix_world.to_3x3() @ Vector((0.0, 0.0, -1.0))
        up_b = cam.matrix_world.to_3x3() @ Vector((0.0, 1.0, 0.0))
        meta["cameras"][nome_c] = {
            "pos_godot_m": [round(v, 4) for v in b2g(cam.location)],
            "pos_blender_m": [round(v, 4) for v in cam.location],
            "forward_godot": [round(v, 5) for v in b2g(fwd_b)],
            "up_godot": [round(v, 5) for v in b2g(up_b)],
            "fov_v_deg": 70.0,
            "lens_mm": round(cam.data.lens, 4),
            "pontos_fixos_proj": projetar_pontos(scene, cam, pontos_fixos),
        }

    saida_dir.mkdir(parents=True, exist_ok=True)
    (saida_dir / "cameras_blender.json").write_text(json.dumps(meta, indent=2, ensure_ascii=False), encoding="utf-8")

    # Salvar fonte editável (.blend) preservando todas as cenas do arquivo
    blend_path = saida_dir / "m542_estudo_quarto.blend"
    bpy.ops.wm.save_as_mainfile(filepath=str(blend_path))
    print(f"[OK] Cena salva em {blend_path}")

    if renderizar:
        estudos_dir = saida_dir / "renders"
        estudos_dir.mkdir(parents=True, exist_ok=True)
        alvos = [
            ("entrada", "08h", "entrada-08h.png"),
            ("entrada", "20h", "entrada-20h.png"),
            ("posto", "08h", "posto-08h.png"),
            ("posto", "20h", "posto-20h.png"),
            ("detalhe", "08h", "detalhe-08h.png"),
            ("detalhe", "20h", "detalhe-20h.png"),
            ("menu", "08h", "menu-08h.png"),
            ("menu", "20h", "menu-20h.png"),
            ("porta_fisica", "08h", "controle-porta-08h.png"),
        ]
        for cam_k, hr, arq in alvos:
            scene.camera = cams[cam_k]
            aplicar_horario(scene, luzes, mats, tela_mon, hr)
            scene.render.filepath = str(estudos_dir / arq)
            bpy.ops.render.render(write_still=True)
            print(f"[RENDER] {arq} ({cam_k} @ {hr})")
        # Voltar para entrada 08h
        scene.camera = cams["entrada"]
        aplicar_horario(scene, luzes, mats, tela_mon, "08h")
        bpy.ops.wm.save_as_mainfile(filepath=str(blend_path))

    return scene, meta


if __name__ == "__main__":
    argv = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else sys.argv[1:]
    render = "--render" in argv
    apenas_texturas = "--apenas-texturas" in argv
    saida = Path(argv[argv.index("--saida") + 1]).resolve() if "--saida" in argv else REPO_ROOT / "builds" / "M5.4" / "02-guia-arte" / "r1"
    if apenas_texturas:
        res = gerar_texturas_estudo(saida / "texturas")
        print(f"[OK] {len(res)} texturas geradas em {saida / 'texturas'}")
    else:
        construir(saida_dir=saida, renderizar=render)
