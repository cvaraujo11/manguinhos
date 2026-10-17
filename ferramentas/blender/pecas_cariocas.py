"""Peças cariocas da prova de interiores, modeladas por código no Blender.

Uso (Blender 5.2, sem interface):
    blender -b --python ferramentas/blender/pecas_cariocas.py -- game/assets/modelos/carioca

Cada peça vira um .glb em low-poly com cores chapadas, no mesmo registro dos modelos do Kenney.
Convenções: metros; no Blender a frente fica em -Y, que o exportador glTF leva para +Z (frente do Godot).
Peças de chão têm a origem no centro da base; peças de parede, no centro da face encostada na parede.
"""
import math
import os
import sys

import bpy

SAIDA = sys.argv[sys.argv.index("--") + 1] if "--" in sys.argv else "."


def limpar():
    bpy.ops.wm.read_factory_settings(use_empty=True)


def material(nome, cor, aspereza=0.6, emissao=0.0):
    m = bpy.data.materials.get(nome)
    if m:
        return m
    m = bpy.data.materials.new(nome)
    m.use_nodes = True
    bsdf = m.node_tree.nodes["Principled BSDF"]
    rgba = tuple(int(cor[i:i + 2], 16) / 255 for i in (1, 3, 5)) + (1,)
    bsdf.inputs["Base Color"].default_value = rgba
    bsdf.inputs["Metallic"].default_value = 0.0
    bsdf.inputs["Roughness"].default_value = aspereza
    if emissao:
        bsdf.inputs["Emission Color"].default_value = rgba
        bsdf.inputs["Emission Strength"].default_value = emissao
    return m


def _final(ob, mat, rotacao=None):
    if rotacao:
        ob.rotation_euler = [math.radians(a) for a in rotacao]
    ob.data.materials.append(mat)
    for p in ob.data.polygons:
        p.use_smooth = False
    return ob


def caixa(tamanho, centro, mat, rotacao=None):
    bpy.ops.mesh.primitive_cube_add(size=1, location=centro)
    ob = bpy.context.object
    ob.scale = tamanho
    return _final(ob, mat, rotacao)


def cilindro(raio, altura, centro, mat, lados=12, rotacao=None, raio_topo=None):
    if raio_topo is None:
        bpy.ops.mesh.primitive_cylinder_add(vertices=lados, radius=raio, depth=altura, location=centro)
    else:
        bpy.ops.mesh.primitive_cone_add(vertices=lados, radius1=raio, radius2=raio_topo, depth=altura, location=centro)
    return _final(bpy.context.object, mat, rotacao)


def anel(raio, espessura, centro, mat, rotacao=None):
    bpy.ops.mesh.primitive_torus_add(major_radius=raio, minor_radius=espessura, major_segments=20, minor_segments=4, location=centro)
    return _final(bpy.context.object, mat, rotacao)


def esfera(raios, centro, mat, segmentos=14, aneis=8):
    bpy.ops.mesh.primitive_uv_sphere_add(segments=segmentos, ring_count=aneis, radius=1, location=centro)
    ob = bpy.context.object
    ob.scale = raios
    return _final(ob, mat)


def exportar(nome):
    bpy.ops.object.select_all(action="SELECT")
    bpy.context.view_layer.objects.active = bpy.context.selected_objects[0]
    bpy.ops.object.transform_apply(location=False, rotation=True, scale=True)
    caminho = os.path.join(SAIDA, nome + ".glb")
    bpy.ops.export_scene.gltf(filepath=caminho, export_format="GLB", export_apply=True)
    print("EXPORTADO", caminho, len(bpy.context.selected_objects), "objetos")


# ---------- Peças ----------

def ar_condicionado_janela():
    """Aparelho de janela, origem no centro da caixa (atravessa a parede)."""
    bege, grade, escuro = material("bege_aparelho", "#E6E0CC"), material("grade_aparelho", "#B9B3A0"), material("botao", "#4A4A48")
    caixa((0.66, 0.55, 0.42), (0, 0, 0), bege)
    for i in range(9):
        caixa((0.44, 0.012, 0.012), (-0.09, -0.278, -0.16 + i * 0.036), grade)
    caixa((0.16, 0.01, 0.34), (0.23, -0.276, 0), material("painel_aparelho", "#D4CDB6"))
    for z in (0.08, -0.04):
        cilindro(0.025, 0.02, (0.23, -0.29, z), escuro, lados=10, rotacao=(90, 0, 0))
    for i in range(6):
        caixa((0.012, 0.3, 0.012), (-0.25 + i * 0.1, 0.05, 0.212), grade)
    exportar("ar_condicionado_janela")


def ventilador_parede():
    """Ventilador de parede preto, origem na placa encostada na parede."""
    preto, cinza = material("plastico_preto", "#1F1F22", 0.5), material("pa_cinza", "#3A3D42", 0.5)
    caixa((0.1, 0.03, 0.14), (0, -0.015, 0), preto)
    caixa((0.035, 0.18, 0.035), (0, -0.11, -0.02), preto, rotacao=(-12, 0, 0))
    cilindro(0.065, 0.14, (0, -0.24, 0.0), preto, lados=12, rotacao=(90, 0, 0))
    centro = (0, -0.34, 0.0)
    for r in (0.22, 0.15, 0.08):
        anel(r, 0.004, (0, -0.37, 0), preto, rotacao=(90, 0, 0))
        anel(r, 0.004, (0, -0.31, 0), preto, rotacao=(90, 0, 0))
    for i in range(12):
        a = i * 30
        caixa((0.004, 0.06, 0.004), (0.22 * math.cos(math.radians(a)), -0.34, 0.22 * math.sin(math.radians(a))), preto)
    for i in range(3):
        caixa((0.07, 0.008, 0.19), centro, cinza, rotacao=(0, i * 120, 18))
    cilindro(0.03, 0.03, (0, -0.375, 0), preto, lados=10, rotacao=(90, 0, 0))
    exportar("ventilador_parede")


def bebedouro_galao():
    """Bebedouro com galão azul de 20 L, origem no centro da base."""
    branco, azul = material("bebedouro_branco", "#EDEDE8"), material("galao_azul", "#4A90C8", 0.25)
    caixa((0.32, 0.32, 0.92), (0, 0, 0.46), branco)
    caixa((0.24, 0.02, 0.1), (0, -0.165, 0.62), material("bandeja_bebedouro", "#9C9C98"))
    cilindro(0.016, 0.05, (-0.05, -0.17, 0.78), material("torneira_azul", "#2E6FB0"), lados=8, rotacao=(90, 0, 0))
    cilindro(0.016, 0.05, (0.05, -0.17, 0.78), material("torneira_vermelha", "#C23B33"), lados=8, rotacao=(90, 0, 0))
    cilindro(0.04, 0.06, (0, 0, 0.95), azul, lados=12)
    cilindro(0.135, 0.36, (0, 0, 1.16), azul, lados=14)
    cilindro(0.135, 0.06, (0, 0, 1.37), azul, lados=14, raio_topo=0.1)
    exportar("bebedouro_galao")


def garrafa_termica():
    """Bandeja de inox com garrafa térmica de café, copinhos e açucareiro. Origem no centro da bandeja."""
    inox, vermelho = material("inox", "#A9ADB1", 0.35), material("garrafa_vermelha", "#B8322B", 0.4)
    branco, preto = material("copinho", "#F3F3EE", 0.5), material("tampa_preta", "#222222", 0.5)
    caixa((0.34, 0.22, 0.012), (0, 0, 0.006), inox)
    cilindro(0.055, 0.26, (-0.08, 0, 0.142), vermelho, lados=14)
    cilindro(0.045, 0.05, (-0.08, 0, 0.297), preto, lados=12)
    caixa((0.05, 0.03, 0.02), (-0.08, -0.04, 0.33), preto)
    for i in range(3):
        cilindro(0.028, 0.09 + i * 0.008, (0.06, -0.04, 0.012 + (0.09 + i * 0.008) / 2), branco, lados=10, raio_topo=0.034)
    cilindro(0.028, 0.07, (0.06, 0.06, 0.047), branco, lados=10, raio_topo=0.034)
    cilindro(0.04, 0.07, (0.13, 0.03, 0.047), material("acucareiro", "#E8D9A8"), lados=10)
    exportar("garrafa_termica")


def nobreak():
    """Nobreak preto de 600 VA, origem no centro da base."""
    caixa((0.14, 0.3, 0.2), (0, 0, 0.1), material("nobreak", "#232325", 0.5))
    caixa((0.1, 0.005, 0.03), (0, -0.152, 0.16), material("visor_nobreak", "#3C4048"))
    cilindro(0.012, 0.01, (0, -0.155, 0.1), material("led_verde", "#4CE07A", 0.3, emissao=3.0), lados=8, rotacao=(90, 0, 0))
    exportar("nobreak")


def gabinete(nome, cor):
    """Gabinete torre doado, origem no centro da base."""
    corpo = material("gabinete_" + nome, cor, 0.55)
    caixa((0.19, 0.42, 0.4), (0, 0, 0.2), corpo)
    for z in (0.33, 0.28):
        caixa((0.15, 0.01, 0.035), (0, -0.212, z), material("baia_" + nome, "#2E2E30" if nome == "bege" else "#55585C"))
    cilindro(0.012, 0.01, (0.05, -0.214, 0.12), material("led_azul", "#5AB4E6", 0.3, emissao=2.5), lados=8, rotacao=(90, 0, 0))
    exportar("gabinete_" + nome)


def rack_parede():
    """Rack de parede 6U com switch e patch panel, origem na face encostada na parede."""
    preto, cinza = material("rack_preto", "#1C1C1E", 0.5), material("switch_cinza", "#6E7378", 0.45)
    caixa((0.55, 0.4, 0.34), (0, -0.2, 0), preto)
    caixa((0.48, 0.01, 0.045), (0, -0.405, 0.06), cinza)
    caixa((0.48, 0.01, 0.045), (0, -0.405, -0.01), material("patch_panel", "#2B2B2E"))
    verde = material("led_switch", "#4CE07A", 0.3, emissao=3.0)
    for i in range(8):
        caixa((0.012, 0.006, 0.008), (-0.2 + i * 0.03, -0.412, 0.075), verde)
    azul = material("cabo_azul", "#3E8FCB", 0.6)
    for i in range(6):
        caixa((0.008, 0.008, 0.2), (-0.15 + i * 0.04, -0.41, -0.13), azul)
    exportar("rack_parede")


def vista_urca():
    """Pão de Açúcar, Morro da Urca e o mar, em escala real reduzida para fundo de janela.

    Origem na base do Pão de Açúcar. O Godot posiciona a vista longe da janela.
    """
    granito, mata = material("granito", "#8C8A84", 0.9), material("mata_atlantica", "#3F6B3A", 0.9)
    mar = material("mar_baia", "#3E7FA6", 0.3)
    esfera((110, 95, 395), (0, 0, 0), granito, segmentos=16, aneis=10)
    esfera((150, 130, 120), (0, 10, 0), mata, segmentos=14, aneis=8)
    esfera((260, 180, 215), (-420, 140, 0), mata, segmentos=14, aneis=8)
    esfera((120, 90, 150), (-430, 120, 0), granito, segmentos=12, aneis=8)
    caixa((6000, 6000, 2), (0, 0, -1), mar)
    cabo = material("cabo_bondinho", "#1E1E22")
    caixa((430, 0.8, 0.8), (-215, 70, 300), cabo, rotacao=(0, math.degrees(math.atan2(395 - 215, 430)), 0))
    exportar("vista_urca")


def extintor():
    """Extintor de pó químico vermelho no suporte de parede, origem no centro da base do cilindro."""
    vermelho, preto = material("extintor", "#C8262B", 0.35), material("extintor_preto", "#1E1E20", 0.5)
    cilindro(0.075, 0.5, (0, 0, 0.25), vermelho, lados=14)
    cilindro(0.06, 0.06, (0, 0, 0.53), vermelho, lados=12, raio_topo=0.03)
    caixa((0.05, 0.03, 0.06), (0, 0, 0.58), preto)
    caixa((0.12, 0.02, 0.015), (0.03, 0, 0.62), preto, rotacao=(0, -15, 0))
    cilindro(0.012, 0.32, (0.09, -0.02, 0.38), preto, lados=8)
    caixa((0.11, 0.004, 0.09), (0, -0.077, 0.3), material("rotulo_extintor", "#F2EFE6"))
    exportar("extintor")


def armario_aco():
    """Armário de aço cinza de duas portas, de repartição, origem no centro da base."""
    cinza, escuro = material("aco_cinza", "#9EA3A6", 0.45), material("aco_escuro", "#5C6064", 0.5)
    caixa((0.9, 0.45, 1.98), (0, 0, 0.99), cinza)
    caixa((0.004, 0.01, 1.9), (0, -0.226, 0.99), escuro)
    for x in (-0.03, 0.03):
        caixa((0.015, 0.02, 0.12), (x, -0.235, 1.05), escuro)
    for i in range(5):
        caixa((0.3, 0.006, 0.01), (-0.22, -0.227, 1.7 + i * 0.03), escuro)
        caixa((0.3, 0.006, 0.01), (0.22, -0.227, 1.7 + i * 0.03), escuro)
    exportar("armario_aco")


def relogio_parede():
    """Relógio de parede branco, origem na face encostada na parede."""
    cilindro(0.16, 0.04, (0, -0.02, 0), material("relogio_aro", "#2A2A2C", 0.4), lados=20, rotacao=(90, 0, 0))
    cilindro(0.145, 0.01, (0, -0.042, 0), material("relogio_mostrador", "#F5F5F0", 0.6), lados=20, rotacao=(90, 0, 0))
    preto = material("relogio_ponteiro", "#1E1E20")
    caixa((0.008, 0.004, 0.1), (0, -0.05, 0.045), preto)
    caixa((0.075, 0.004, 0.008), (0.035, -0.05, 0), preto, rotacao=(0, 30, 0))
    for i in range(12):
        a = math.radians(i * 30)
        caixa((0.006, 0.003, 0.02), (0.125 * math.sin(a), -0.048, 0.125 * math.cos(a)), preto, rotacao=(0, -i * 30, 0))
    exportar("relogio_parede")


def caneca(nome, cor):
    """Caneca de café, origem no centro da base."""
    m = material("caneca_" + nome, cor, 0.4)
    cilindro(0.04, 0.095, (0, 0, 0.0475), m, lados=12)
    anel(0.028, 0.008, (0.045, 0, 0.05), m, rotacao=(90, 0, 0))
    cilindro(0.034, 0.005, (0, 0, 0.088), material("cafe", "#3B2414", 0.2), lados=12)
    exportar("caneca_" + nome)


def telefone_ip():
    """Telefone fixo de mesa, origem no centro da base."""
    preto = material("telefone", "#2A2A2C", 0.5)
    caixa((0.2, 0.18, 0.05), (0, 0, 0.025), preto, rotacao=(12, 0, 0))
    caixa((0.05, 0.2, 0.04), (-0.065, 0.0, 0.07), preto, rotacao=(12, 0, 0))
    caixa((0.08, 0.004, 0.04), (0.04, -0.075, 0.05), material("visor_telefone", "#8FB6C9", 0.3), rotacao=(-78, 0, 0))
    exportar("telefone_ip")


def mochila():
    """Mochila escolar no chão, origem no centro da base."""
    azul, preto = material("mochila_azul", "#2F4A7A", 0.8), material("mochila_alca", "#1E1E22", 0.8)
    caixa((0.3, 0.16, 0.4), (0, 0, 0.2), azul)
    caixa((0.24, 0.06, 0.18), (0, -0.1, 0.12), azul)
    caixa((0.26, 0.005, 0.012), (0, -0.131, 0.19), preto)
    for x in (-0.08, 0.08):
        caixa((0.04, 0.03, 0.34), (x, 0.09, 0.22), preto)
    exportar("mochila")


def filtro_linha():
    """Filtro de linha branco com plugues e o cabo, origem no centro da base."""
    branco = material("filtro_branco", "#ECECE6", 0.5)
    caixa((0.32, 0.06, 0.04), (0, 0, 0.02), branco)
    caixa((0.025, 0.012, 0.006), (-0.13, 0, 0.042), material("interruptor", "#C23B33", 0.4))
    for i in range(3):
        caixa((0.035, 0.035, 0.05), (-0.06 + i * 0.07, 0, 0.065), material("plugue", "#2A2A2C", 0.5))
    caixa((0.4, 0.01, 0.01), (0.36, 0, 0.005), material("cabo_filtro", "#2A2A2C"))
    exportar("filtro_linha")


os.makedirs(SAIDA, exist_ok=True)
for peca in (ar_condicionado_janela, ventilador_parede, bebedouro_galao, garrafa_termica, nobreak, rack_parede, vista_urca,
             extintor, armario_aco, relogio_parede, telefone_ip, mochila, filtro_linha):
    limpar()
    peca()
for nome, cor in (("bege", "#CFC6B0"), ("preto", "#2A2A2C"), ("prata", "#B7BBC0")):
    limpar()
    gabinete(nome, cor)
for nome, cor in (("flamengo", "#C8262B"), ("branca", "#F3F3EE"), ("amarela", "#F2C230")):
    limpar()
    caneca(nome, cor)
