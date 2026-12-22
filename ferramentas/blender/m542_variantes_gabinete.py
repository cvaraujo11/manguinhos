"""Quatro estudos modernos de gabinete para a M5.4.2 (rodada r2-gabinetes).

Todas as variantes preservam exatamente o envelope (0,20 × 0,42 × 0,42 m),
a origem em Godot (0,62, 0,97, -1,38) e as zonas interativas de MontagemQuarto.cs:
  - Botão de energia (frente central)
  - Baia SATA removível (frente superior)
  - Tampa lateral de vidro temperado (lado esquerdo, -X)
  - Cooler de 7 pás e hardware interno
"""

from __future__ import annotations

import math
import bpy
from mathutils import Vector

import m542_estudo_quarto as base

VARIANTES = {
    "v1_minimal": {
        "titulo": "V1 · Minimalista Madeira (North-inspired)",
        "resumo": "Aço grafite fosco, ripas verticais de nogueira, painel I/O de alumínio escovado, botão luminoso circular e baia SATA discreta com trava âmbar.",
    },
    "v2_airflow": {
        "titulo": "V2 · Mesh Airflow Branco-Gelo",
        "resumo": "Aço branco-acetinado com frente perfurada grafite, duas ventoinhas frontais visíveis por trás da grade, I/O chanfrado USB-C e baia SATA com trava azul.",
    },
    "v3_workstation": {
        "titulo": "V3 · Workstation Industrial",
        "resumo": "Chassi cinza-ardósia com moldura de alumínio chanfrada, alças frontais estilo rack, grade inferior reforçada, botão com anel de proteção e baia com trava amarela.",
    },
    "v4_retromoderno": {
        "titulo": "V4 · Retro-Moderno Carioca",
        "resumo": "Off-white quente com faixa terracota/cobre, cantos chanfrados, rasgos de ventilação horizontais, botão em latão escovado e baia SATA minimalista.",
    },
}


def criar_materiais_variantes() -> dict[str, bpy.types.Material]:
    return {
        "grafite_fosco": base.mat_cor("M542V_GrafiteFosco", "#23272D", roughness=0.46, metallic=0.42, noise_bump=0.025, noise_scale=95),
        "nogueira": base.mat_cor("M542V_Nogueira", "#7A4F31", roughness=0.52, noise_bump=0.08, noise_scale=28),
        "nogueira_esc": base.mat_cor("M542V_NogueiraEsc", "#5D3B23", roughness=0.58, noise_bump=0.08, noise_scale=28),
        "branco_gelo": base.mat_cor("M542V_BrancoGelo", "#DFE4E8", roughness=0.38, metallic=0.14),
        "cinza_mesh": base.mat_cor("M542V_CinzaMesh", "#282E35", roughness=0.60, metallic=0.55),
        "ardosia_ind": base.mat_cor("M542V_ArdosiaInd", "#303A42", roughness=0.42, metallic=0.58, noise_bump=0.03, noise_scale=110),
        "alum_escov": base.mat_cor("M542V_AlumEscov", "#AEB4BA", roughness=0.26, metallic=0.88),
        "alum_escuro": base.mat_cor("M542V_AlumEscuro", "#4B525A", roughness=0.32, metallic=0.80),
        "creme_quente": base.mat_cor("M542V_CremeQuente", "#E2DACB", roughness=0.44, metallic=0.10),
        "terracota": base.mat_cor("M542V_Terracota", "#B85E40", roughness=0.44, metallic=0.12),
        "latao": base.mat_cor("M542V_Latao", "#CFA85E", roughness=0.26, metallic=0.86),
        "cobre_vivo": base.mat_cor("M542V_CobreVivo", "#A86646", roughness=0.30, metallic=0.82),
        "vidro_fume": base.mat_cor("M542V_VidroFume", "#3B4B52", roughness=0.08, coat=0.88, alpha=0.26),
        "vidro_claro": base.mat_cor("M542V_VidroClaro", "#6C8A94", roughness=0.07, coat=0.88, alpha=0.19),
        "led_anel_verde": base.mat_cor("M542V_LedVerde", "#8CF2A6", roughness=0.15, emission_hex="#8CF2A6", emission_str=7.5),
        "led_anel_azul": base.mat_cor("M542V_LedAzul", "#5AB4E6", roughness=0.15, emission_hex="#5AB4E6", emission_str=7.5),
        "led_ambar": base.mat_cor("M542V_LedAmbar", "#F2C14E", roughness=0.20, emission_hex="#F2C14E", emission_str=5.5),
        "azul_trava": base.mat_cor("M542V_AzulTrava", "#2F86C9", roughness=0.36),
        "amarelo_trava": base.mat_cor("M542V_AmareloTrava", "#EBB926", roughness=0.36),
        "verde_portao": base.mat_cor("M542V_VerdePortao", "#2F7D5B", roughness=0.42),
    }


def limpar_colecao_gabinete(col: bpy.types.Collection):
    for obj in list(col.objects):
        data = obj.data
        bpy.data.objects.remove(obj, do_unlink=True)
        if data is not None and data.users == 0:
            if isinstance(data, bpy.types.Mesh):
                bpy.data.meshes.remove(data)
            elif isinstance(data, bpy.types.Curve):
                bpy.data.curves.remove(data)


def _montar_interior_e_tampa(col, raiz, mats_b, mats_v, cx, cy, cz, cor_moldura, vidro_mat, cor_cooler):
    def box_l(n, s, p, m, bev=0.0, rot=(0, 0, 0)):
        return base.add_box(col, n, s, p, m, bevel=bev, rot_deg_b=rot, parent=raiz)

    def cyl_l(n, r, h, p, m, seg=18, rot=(0, 0, 0)):
        return base.add_cyl(col, n, r, h, p, m, segs=seg, rot_deg_b=rot, parent=raiz)

    # Interior moderno organizado (placa-mãe escura/verde, VRM alumínio, RAM, cooler 7 pás, GPU shroud, PSU shroud)
    box_l("Int_Pcb", (0.005, 0.295, 0.295), (0.080, 0.042, -0.028), mats_b["pcb_verde"])
    box_l("Int_Vrm", (0.022, 0.085, 0.028), (0.066, 0.130, -0.145), mats_v["alum_escov"], bev=0.002)
    box_l("Int_Chipset", (0.014, 0.052, 0.052), (0.071, -0.078, 0.052), mats_v["alum_escuro"], bev=0.002)
    cyl_l("Int_CoolerTorre", 0.046, 0.038, (0.056, 0.098, -0.034), mats_v["alum_escov"], seg=24, rot=(0, 90, 0))
    cyl_l("Int_CoolerCubo", 0.013, 0.014, (0.035, 0.098, -0.034), mats_v["grafite_fosco"], seg=16, rot=(0, 90, 0))
    for i in range(7):
        ang = i * (360.0 / 7.0)
        rad = math.radians(ang)
        box_l(f"Int_Pa_{i}", (0.004, 0.029, 0.011),
              (0.035, 0.098 + 0.027 * math.cos(rad), -0.034 + 0.027 * math.sin(rad)),
              cor_cooler, rot=(ang, 22, 0))
    for rz in (0.034, 0.052):
        box_l(f"Int_Ram_{rz}", (0.032, 0.128, 0.006), (0.062, 0.094, rz), mats_v["alum_escuro"], bev=0.001)
    box_l("Int_Gpu", (0.116, 0.038, 0.248), (0.020, -0.034, -0.022), mats_v["grafite_fosco"], bev=0.004)
    box_l("Int_GpuStrip", (0.004, 0.007, 0.215), (-0.038, -0.034, -0.022), mats_v["alum_escov"])
    # PSU shroud moderna cobrindo a base
    box_l("Int_PsuShroud", (0.172, 0.094, 0.365), (0.006, -0.142, -0.010), mats_v["grafite_fosco"], bev=0.003)
    # Cabos trançados curtos e organizados
    for nome_c, dz, mc in [("Int_Cabo1", 0.0, mats_v["alum_escov"]), ("Int_Cabo2", 0.012, mats_b["fio_preto"])]:
        base.add_cabo_curva(col, nome_c, [
            (cx - 0.01, cy - 0.09, cz - 0.04 + dz),
            (cx + 0.02, cy - 0.01, cz + 0.03 + dz),
            (cx + 0.066, cy + 0.04, cz + 0.09 + dz),
        ], 0.003, mc)

    # Tampa lateral de vidro temperado edge-to-edge + moldura fina + 4 parafusos recartilhados
    box_l("TampaVidro", (0.005, 0.382, 0.382), (-0.100, 0.005, 0.0), vidro_mat)
    for lado in (-1, 1):
        box_l(f"TampaMoldV_{lado}", (0.009, 0.408, 0.018), (-0.100, 0.005, 0.194 * lado), cor_moldura, bev=0.002)
        box_l(f"TampaMoldH_{lado}", (0.009, 0.018, 0.406), (-0.100, 0.005 + 0.194 * lado, 0.0), cor_moldura, bev=0.002)
    box_l("TampaPuxador", (0.014, 0.020, 0.096), (-0.109, -0.165, 0.0), mats_v["grafite_fosco"], bev=0.003)
    for py in (-0.168, 0.174):
        for pz in (-0.176, 0.176):
            cyl_l(f"Parafuso_{py}_{pz}", 0.0068, 0.009, (-0.108, py, pz), mats_v["alum_escov"], seg=14, rot=(0, 90, 0))


def _montar_pes(col, raiz, mats_b, mats_v, estilo="cil"):
    for px in (-0.072, 0.072):
        for pz in (-0.162, 0.162):
            if estilo == "largo":
                base.add_box(col, f"Pe_{px}_{pz}", (0.038, 0.014, 0.046), (px, -0.203, pz), mats_b["borracha"], bevel=0.003, parent=raiz)
                base.add_box(col, f"PeAnel_{px}_{pz}", (0.036, 0.004, 0.044), (px, -0.196, pz), mats_v["alum_escov"], bevel=0.001, parent=raiz)
            else:
                base.add_cyl(col, f"Pe_{px}_{pz}", 0.016, 0.014, (px, -0.203, pz), mats_b["borracha"], segs=16, parent=raiz)
                base.add_cyl(col, f"PeAnel_{px}_{pz}", 0.017, 0.004, (px, -0.197, pz), mats_v["alum_escov"], segs=16, parent=raiz)


def montar_variante(col: bpy.types.Collection, variante: str, mats_b: dict, mats_v: dict, tex_paths: dict):
    limpar_colecao_gabinete(col)
    cx, cy, cz = 0.62, base.ALTURA_MESA + 0.21, -1.38
    raiz = bpy.data.objects.new(f"Gabinete_{variante}", None)
    raiz.location = base.g2b(cx, cy, cz)
    base.link_obj(col, raiz)

    def box_l(n, s, p, m, bev=0.0, rot=(0, 0, 0)):
        return base.add_box(col, n, s, p, m, bevel=bev, rot_deg_b=rot, parent=raiz)

    def cyl_l(n, r, h, p, m, seg=24, rot=(0, 0, 0)):
        return base.add_cyl(col, n, r, h, p, m, segs=seg, rot_deg_b=rot, parent=raiz)

    if variante == "v1_minimal":
        # Minimalista madeira + grafite fosco (estilo escandinavo / Fractal North)
        _montar_pes(col, raiz, mats_b, mats_v, "cil")
        body = mats_v["grafite_fosco"]
        box_l("ChassiDir", (0.014, 0.408, 0.414), (0.093, 0.006, 0.0), body, bev=0.004)
        box_l("ChassiSup", (0.200, 0.014, 0.414), (0.0, 0.204, 0.0), body, bev=0.004)
        box_l("ChassiInf", (0.200, 0.014, 0.414), (0.0, -0.192, 0.0), body, bev=0.004)
        box_l("ChassiTras", (0.198, 0.406, 0.014), (0.0, 0.006, -0.200), body, bev=0.003)

        # Frente moldura grafite + ripas verticais de nogueira sobre mesh escuro
        box_l("FrenteBase", (0.200, 0.408, 0.016), (0.0, 0.006, 0.198), mats_v["cinza_mesh"], bev=0.003)
        for sx in (-0.092, 0.092):
            box_l(f"MoldLat_{sx}", (0.016, 0.408, 0.022), (sx, 0.006, 0.205), body, bev=0.003)
        box_l("MoldBase", (0.200, 0.020, 0.022), (0.0, -0.188, 0.205), body, bev=0.003)
        box_l("MoldTopo", (0.200, 0.020, 0.022), (0.0, 0.200, 0.205), body, bev=0.003)
        # 9 ripas verticais de nogueira na seção inferior + média (deixa baia SATA e botão em evidência!)
        for i in range(9):
            rx = -0.070 + i * 0.0175
            m_rip = mats_v["nogueira"] if i % 2 == 0 else mats_v["nogueira_esc"]
            box_l(f"Ripa_{i}", (0.011, 0.160, 0.015), (rx, -0.098, 0.211), m_rip, bev=0.002)

        # Barra I/O alumínio escovado no meio + USB-C / USB-A / P2
        box_l("BarraIO", (0.172, 0.092, 0.014), (0.0, 0.032, 0.209), body, bev=0.003)
        box_l("FrisoAlum", (0.168, 0.004, 0.008), (0.0, -0.012, 0.216), mats_v["latao"])
        box_l("UsbC", (0.012, 0.005, 0.006), (-0.056, 0.002, 0.216), mats_v["alum_escov"], bev=0.001)
        box_l("UsbA", (0.018, 0.007, 0.006), (-0.032, 0.002, 0.216), mats_b["azul_usb"])
        cyl_l("P2", 0.004, 0.006, (0.058, 0.002, 0.216), mats_v["alum_escov"], seg=12, rot=(90, 0, 0))

        # Botão circular minimalista com halo fósforo fino (z=+0.223)
        cyl_l("BotaoAnelLed", 0.022, 0.008, (0.0, 0.036, 0.216), mats_v["led_anel_verde"], seg=28, rot=(90, 0, 0))
        cyl_l("BotaoCap", 0.019, 0.010, (0.0, 0.036, 0.220), mats_v["alum_escov"], seg=28, rot=(90, 0, 0))
        cyl_l("LedHdd", 0.0032, 0.005, (0.038, 0.036, 0.217), mats_v["led_ambar"], seg=12, rot=(90, 0, 0))

        # Baia SATA discreta e refinada (topo frontal)
        box_l("BaiaMold", (0.168, 0.054, 0.018), (0.0, 0.132, 0.211), mats_v["alum_escuro"], bev=0.003)
        box_l("BaiaGaveta", (0.146, 0.036, 0.012), (0.0, 0.132, 0.218), mats_v["grafite_fosco"], bev=0.002)
        box_l("BaiaTrava", (0.082, 0.009, 0.012), (-0.014, 0.132, 0.224), mats_v["latao"], bev=0.002)
        for i in range(4):
            box_l(f"BaiaSlot_{i}", (0.005, 0.016, 0.004), (0.042 + i * 0.009, 0.132, 0.224), mats_v["alum_escov"])
        if "etiqueta_baia" in tex_paths:
            base.add_plano_uv(col, "BaiaEtiqueta", 0.064, 0.012, (-0.014, 0.147, 0.226), mats_b["etiqueta_baia"], parent=raiz)

        _montar_interior_e_tampa(col, raiz, mats_b, mats_v, cx, cy, cz, body, mats_v["vidro_fume"], mats_v["nogueira"])

    elif variante == "v2_airflow":
        # Mesh Airflow Branco-Gelo (ventoinhas frontais sutis + trava azul)
        _montar_pes(col, raiz, mats_b, mats_v, "largo")
        body = mats_v["branco_gelo"]
        box_l("ChassiDir", (0.014, 0.408, 0.414), (0.093, 0.006, 0.0), body, bev=0.005)
        box_l("ChassiSup", (0.200, 0.014, 0.414), (0.0, 0.204, 0.0), body, bev=0.005)
        box_l("ChassiInf", (0.200, 0.014, 0.414), (0.0, -0.192, 0.0), body, bev=0.005)
        box_l("ChassiTras", (0.198, 0.406, 0.014), (0.0, 0.006, -0.200), mats_v["alum_escuro"], bev=0.003)

        # Moldura frontal chanfrada branca + painel perfurado grafite com 2 ventoinhas visíveis atrás
        box_l("FrenteCorpo", (0.202, 0.412, 0.020), (0.0, 0.006, 0.200), body, bev=0.006)
        box_l("MeshFundo", (0.160, 0.175, 0.010), (0.0, -0.095, 0.208), mats_b["borracha"], bev=0.002)
        # Ventoinha frontal inferior atrás das barras
        cyl_l("FanFrenteAro", 0.064, 0.008, (0.0, -0.095, 0.206), mats_v["alum_escuro"], seg=28, rot=(90, 0, 0))
        cyl_l("FanFrenteCubo", 0.018, 0.010, (0.0, -0.095, 0.209), mats_v["alum_escov"], seg=20, rot=(90, 0, 0))
        # Grade horizontal geométrica precisa (mesh airflow)
        for i in range(11):
            box_l(f"MeshBarra_{i}", (0.156, 0.005, 0.008), (0.0, -0.170 + i * 0.015, 0.215), mats_v["cinza_mesh"], bev=0.001)
        for vx in (-0.052, 0.0, 0.052):
            box_l(f"MeshVert_{vx}", (0.004, 0.168, 0.006), (vx, -0.095, 0.214), mats_v["cinza_mesh"])

        # Faixa de controle branca/alumínio limpa com chanfro
        box_l("StripIO", (0.166, 0.082, 0.010), (0.0, 0.036, 0.210), mats_v["cinza_mesh"], bev=0.003)
        box_l("UsbC", (0.014, 0.005, 0.006), (-0.058, 0.014, 0.216), mats_v["alum_escov"], bev=0.001)
        box_l("UsbA1", (0.018, 0.007, 0.006), (-0.032, 0.014, 0.216), mats_b["azul_usb"])
        cyl_l("P2", 0.004, 0.006, (0.056, 0.014, 0.216), mats_v["led_anel_azul"], seg=12, rot=(90, 0, 0))

        # Botão power circular em alumínio + anel azul-estação
        cyl_l("BotaoColar", 0.024, 0.010, (0.0, 0.040, 0.216), mats_v["led_anel_azul"], seg=28, rot=(90, 0, 0))
        cyl_l("BotaoCap", 0.020, 0.012, (0.0, 0.040, 0.221), mats_v["alum_escov"], seg=28, rot=(90, 0, 0))
        cyl_l("LedPc", 0.004, 0.006, (0.044, 0.040, 0.217), mats_v["led_anel_verde"], seg=14, rot=(90, 0, 0))

        # Baia SATA tool-less com trava azul estação
        box_l("BaiaMold", (0.168, 0.054, 0.016), (0.0, 0.132, 0.211), mats_v["cinza_mesh"], bev=0.003)
        box_l("BaiaFrente", (0.146, 0.036, 0.012), (0.0, 0.132, 0.218), body, bev=0.002)
        box_l("BaiaTrava", (0.088, 0.010, 0.012), (-0.012, 0.132, 0.224), mats_v["azul_trava"], bev=0.002)
        for i in range(4):
            box_l(f"BaiaVent_{i}", (0.005, 0.015, 0.004), (0.044 + i * 0.009, 0.132, 0.224), mats_v["cinza_mesh"])
        if "etiqueta_baia" in tex_paths:
            base.add_plano_uv(col, "BaiaEtiqueta", 0.064, 0.012, (-0.012, 0.147, 0.226), mats_b["etiqueta_baia"], parent=raiz)

        _montar_interior_e_tampa(col, raiz, mats_b, mats_v, cx, cy, cz, mats_v["alum_escov"], mats_v["vidro_claro"], mats_v["branco_gelo"])

    elif variante == "v3_workstation":
        # Workstation Industrial / Rack-lite (alumínio escovado + cinza ardósia + alças frontais)
        _montar_pes(col, raiz, mats_b, mats_v, "largo")
        body = mats_v["ardosia_ind"]
        box_l("ChassiDir", (0.014, 0.408, 0.414), (0.093, 0.006, 0.0), body, bev=0.003)
        box_l("ChassiSup", (0.200, 0.014, 0.414), (0.0, 0.204, 0.0), body, bev=0.003)
        box_l("ChassiInf", (0.200, 0.014, 0.414), (0.0, -0.192, 0.0), body, bev=0.003)
        box_l("ChassiTras", (0.198, 0.406, 0.014), (0.0, 0.006, -0.200), body, bev=0.002)

        box_l("FrenteCorpo", (0.202, 0.410, 0.020), (0.0, 0.006, 0.200), body, bev=0.003)
        # Duas barras verticais estilo rack em alumínio escovado
        for rx in (-0.088, 0.088):
            box_l(f"TrilhoRack_{rx}", (0.016, 0.398, 0.018), (rx, 0.006, 0.214), mats_v["alum_escov"], bev=0.003)
            for py in (-0.172, 0.184):
                cyl_l(f"Reb_{rx}_{py}", 0.0045, 0.006, (rx, py, 0.223), mats_v["grafite_fosco"], seg=10, rot=(90, 0, 0))

        # Grade industrial inferior reforçada
        box_l("GradeFundo", (0.150, 0.156, 0.008), (0.0, -0.100, 0.208), mats_b["borracha"])
        for i in range(7):
            box_l(f"AletaInd_{i}", (0.146, 0.008, 0.012), (0.0, -0.164 + i * 0.021, 0.214), mats_v["alum_escuro"], bev=0.001, rot=(18, 0, 0))

        # Painel de controle industrial com botões + I/O protegido
        box_l("PainelCtrl", (0.154, 0.094, 0.012), (0.0, 0.036, 0.209), mats_v["grafite_fosco"], bev=0.002)
        box_l("FaixaUsb", (0.140, 0.020, 0.006), (0.0, 0.002, 0.216), mats_v["alum_escuro"], bev=0.001)
        for ux in (-0.048, -0.022):
            box_l(f"Usb_{ux}", (0.018, 0.007, 0.005), (ux, 0.002, 0.219), mats_b["azul_usb"])
        box_l("UsbC", (0.012, 0.005, 0.005), (0.006, 0.002, 0.219), mats_v["alum_escov"])
        # Botão power pesado com anel de proteção usinado
        cyl_l("BotaoGuarda", 0.028, 0.014, (0.0, 0.046, 0.216), mats_v["alum_escov"], seg=24, rot=(90, 0, 0))
        cyl_l("BotaoMiolo", 0.019, 0.014, (0.0, 0.046, 0.221), mats_v["grafite_fosco"], seg=24, rot=(90, 0, 0))
        cyl_l("BotaoLed", 0.011, 0.004, (0.0, 0.046, 0.228), mats_v["led_anel_verde"], seg=20, rot=(90, 0, 0))
        # Dupla barra LED status PWR / HDD
        box_l("LedPwr", (0.006, 0.014, 0.005), (0.048, 0.052, 0.217), mats_v["led_anel_verde"])
        box_l("LedHdd", (0.006, 0.014, 0.005), (0.058, 0.052, 0.217), mats_v["led_ambar"])

        # Baia hot-swap industrial com trava amarela de segurança
        box_l("BaiaMold", (0.156, 0.060, 0.018), (0.0, 0.132, 0.212), mats_v["grafite_fosco"], bev=0.002)
        box_l("BaiaFrente", (0.138, 0.040, 0.014), (0.0, 0.132, 0.220), mats_v["alum_escuro"], bev=0.002)
        box_l("BaiaTrava", (0.088, 0.012, 0.012), (-0.010, 0.132, 0.227), mats_v["amarelo_trava"], bev=0.002)
        cyl_l("BaiaLed", 0.004, 0.005, (0.052, 0.140, 0.227), mats_v["led_ambar"], seg=12, rot=(90, 0, 0))
        if "etiqueta_baia" in tex_paths:
            base.add_plano_uv(col, "BaiaEtiqueta", 0.064, 0.012, (-0.010, 0.149, 0.229), mats_b["etiqueta_baia"], parent=raiz)

        _montar_interior_e_tampa(col, raiz, mats_b, mats_v, cx, cy, cz, mats_v["grafite_fosco"], mats_v["vidro_fume"], mats_v["alum_escov"])

    else:  # v4_retromoderno
        # Retro-Moderno Carioca (off-white quente + faixa terracota/cobre + detalhes latão e verde portão)
        _montar_pes(col, raiz, mats_b, mats_v, "cil")
        body = mats_v["creme_quente"]
        box_l("ChassiDir", (0.014, 0.408, 0.414), (0.093, 0.006, 0.0), body, bev=0.007)
        box_l("ChassiSup", (0.200, 0.014, 0.414), (0.0, 0.204, 0.0), body, bev=0.007)
        box_l("ChassiInf", (0.200, 0.014, 0.414), (0.0, -0.192, 0.0), body, bev=0.007)
        box_l("ChassiTras", (0.198, 0.406, 0.014), (0.0, 0.006, -0.200), mats_v["alum_escuro"], bev=0.004)

        # Frente arredondada creme + faixa terracota de acento na base
        box_l("FrenteBase", (0.202, 0.412, 0.024), (0.0, 0.006, 0.200), body, bev=0.009)
        box_l("FaixaTerracota", (0.198, 0.020, 0.008), (0.0, -0.022, 0.212), mats_v["terracota"], bev=0.002)
        box_l("FaixaVerde", (0.056, 0.006, 0.006), (0.062, -0.022, 0.216), mats_v["verde_portao"])

        # Rasgos de ventilação estilo pílula/retro-moderno (7 fendas largas escuras)
        for i in range(7):
            box_l(f"SlotV_{i}", (0.138, 0.008, 0.008), (0.0, -0.160 + i * 0.019, 0.212), mats_v["grafite_fosco"], bev=0.002)

        # I/O fino integrado + USB-C / SD / áudio
        box_l("IoFundo", (0.148, 0.018, 0.006), (0.0, -0.002, 0.213), mats_v["grafite_fosco"], bev=0.002)
        box_l("UsbC", (0.014, 0.005, 0.005), (-0.048, -0.002, 0.216), mats_v["latao"])
        box_l("UsbA", (0.018, 0.006, 0.005), (-0.020, -0.002, 0.216), mats_v["alum_escov"])
        cyl_l("P2", 0.004, 0.005, (0.046, -0.002, 0.216), mats_v["latao"], seg=12, rot=(90, 0, 0))

        # Botão circular em latão escovado com anel luminoso fósforo
        cyl_l("BotaoMold", 0.027, 0.010, (0.0, 0.042, 0.214), mats_v["grafite_fosco"], seg=28, rot=(90, 0, 0))
        cyl_l("BotaoRing", 0.022, 0.008, (0.0, 0.042, 0.218), mats_v["led_anel_verde"], seg=28, rot=(90, 0, 0))
        cyl_l("BotaoCap", 0.018, 0.010, (0.0, 0.042, 0.222), mats_v["latao"], seg=28, rot=(90, 0, 0))
        cyl_l("LedHdd", 0.004, 0.005, (0.046, 0.042, 0.216), mats_v["led_ambar"], seg=12, rot=(90, 0, 0))

        # Baia SATA emoldurada escura com alça de cobre/alumínio
        box_l("BaiaMold", (0.160, 0.052, 0.016), (0.0, 0.132, 0.212), mats_v["grafite_fosco"], bev=0.004)
        box_l("BaiaFrente", (0.142, 0.036, 0.012), (0.0, 0.132, 0.219), mats_v["creme_quente"], bev=0.003)
        box_l("BaiaTrava", (0.088, 0.010, 0.012), (-0.010, 0.132, 0.225), mats_v["cobre_vivo"], bev=0.002)
        for i in range(4):
            box_l(f"BaiaVent_{i}", (0.005, 0.014, 0.004), (0.042 + i * 0.009, 0.132, 0.225), mats_v["grafite_fosco"])
        if "etiqueta_baia" in tex_paths:
            base.add_plano_uv(col, "BaiaEtiqueta", 0.064, 0.012, (-0.010, 0.147, 0.227), mats_b["etiqueta_baia"], parent=raiz)

        _montar_interior_e_tampa(col, raiz, mats_b, mats_v, cx, cy, cz, mats_v["terracota"], mats_v["vidro_claro"], mats_v["latao"])

    return raiz
