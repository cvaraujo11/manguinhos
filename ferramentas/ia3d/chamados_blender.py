"""Peças dos chamados do laboratório do Colégio Imperial (M3); Blender 5.2 na L4.

Reutiliza o pipeline de bake Cycles OptiX, normalização e exportação do laboratório e da gráfica.
Todas as peças saem com escala 1, origem no centro da base, frente +Z no glTF e metallic 0.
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
from mathutils import Euler, Vector

sys.path.insert(0, str(Path(__file__).resolve().parent))
import laboratorio_blender as lab
from laboratorio_blender import ms, mb

P = Path('/content')
SHADER_BASE = ms.montar_shader


def shader_chamados(mat, chave, pasta_tex, imagem_bake):
    alvo = SHADER_BASE(mat, chave, P / 'texturas_chamados', imagem_bake)
    for n in mat.node_tree.nodes:
        if n.bl_idname == 'ShaderNodeTexNoise' and abs(n.inputs['Scale'].default_value - 3.2) < 0.01:
            n.inputs['Scale'].default_value = 20.0
        if n.bl_idname == 'ShaderNodeBevel':
            n.inputs['Radius'].default_value = 0.003
    return alvo


ms.montar_shader = shader_chamados


def configurar_materiais_chamados():
    lab.configurar_materiais()
    c = lab.material_cfg
    ms.CONFIG_MATERIAL.update({
        'plastico_ap': c(
            (0.76, 0.72, 0.58), (0.86, 0.82, 0.68),
            tex='plastico_bege', escala=2.2, tinta=(0.96, 0.92, 0.78),
            riscos=0.32, manchas=0.42, sujeira=0.38, forca_borda=0.65, rug=0.58,
        ),
        'bege_proj': c(
            (0.66, 0.61, 0.47), (0.78, 0.73, 0.58),
            tex='plastico_bege', escala=2.0, tinta=(0.90, 0.85, 0.70),
            riscos=0.38, manchas=0.45, sujeira=0.42, forca_borda=0.72, rug=0.62,
        ),
        'esmalte_tela': c(
            (0.78, 0.76, 0.66), (0.48, 0.44, 0.36),
            riscos=0.30, manchas=0.35, sujeira=0.35, forca_borda=0.75, ferrugem=0.18, rug=0.52,
        ),
        'verso_tela': c((0.14, 0.15, 0.16), (0.24, 0.25, 0.26), riscos=0.15, manchas=0.25, sujeira=0.25, rug=0.82),
        'tela_proj': c((0.84, 0.82, 0.74), (0.88, 0.86, 0.78), riscos=0.06, manchas=0.18, sujeira=0.15, forca_borda=0.12, rug=0.78),
        'vermelho_ferr': c(
            (0.46, 0.055, 0.045), (0.72, 0.22, 0.16),
            riscos=0.55, manchas=0.48, sujeira=0.45, forca_borda=0.95, rug=0.56,
        ),
        'azul_vga': c((0.04, 0.14, 0.42), (0.15, 0.28, 0.58), riscos=0.25, manchas=0.30, sujeira=0.30, forca_borda=0.55, rug=0.55),
        'azul_crimp': c((0.05, 0.20, 0.48), (0.18, 0.36, 0.65), riscos=0.35, manchas=0.38, sujeira=0.35, forca_borda=0.65, rug=0.64),
        'cabo_azul_rede': c((0.06, 0.22, 0.52), (0.16, 0.34, 0.64), riscos=0.22, manchas=0.36, sujeira=0.38, forca_borda=0.45, rug=0.58),
        'amarelo_crimp': c((0.68, 0.52, 0.06), (0.82, 0.68, 0.18), riscos=0.30, manchas=0.35, sujeira=0.30, forca_borda=0.55, rug=0.58),
        'plastico_saco': c((0.64, 0.67, 0.68), (0.78, 0.80, 0.80), riscos=0.18, manchas=0.22, sujeira=0.18, forca_borda=0.35, rug=0.38),
        'ouro_sata': c((0.68, 0.50, 0.12), (0.82, 0.66, 0.24), riscos=0.15, manchas=0.20, sujeira=0.20, forca_borda=0.35, rug=0.35),
        'verde_pcb': c((0.03, 0.19, 0.09), (0.12, 0.32, 0.18), riscos=0.20, manchas=0.25, sujeira=0.25, forca_borda=0.40, rug=0.52),
        'caixa_cabo': c((0.12, 0.24, 0.42), (0.48, 0.44, 0.36), riscos=0.35, manchas=0.42, sujeira=0.40, forca_borda=0.85, rug=0.78),
        'papelao_cinza': c((0.46, 0.48, 0.49), (0.62, 0.58, 0.50), riscos=0.28, manchas=0.40, sujeira=0.38, forca_borda=0.75, rug=0.82),
        'lente_vidro': c((0.04, 0.08, 0.14), (0.15, 0.22, 0.30), riscos=0.05, manchas=0.10, sujeira=0.08, forca_borda=0.20, rug=0.18),
        'fio_laranja': c((0.72, 0.28, 0.05), riscos=0.1, manchas=0.2, sujeira=0.2, forca_borda=0.2),
        'fio_verde': c((0.08, 0.45, 0.14), riscos=0.1, manchas=0.2, sujeira=0.2, forca_borda=0.2),
        'fio_marrom': c((0.32, 0.16, 0.08), riscos=0.1, manchas=0.2, sujeira=0.2, forca_borda=0.2),
        'etiqueta_pat': c((0.76, 0.75, 0.66), manchas=0.15, sujeira=0.15, riscos=0.15, forca_borda=0.25),
        'etiqueta_hd': c((0.82, 0.80, 0.74), manchas=0.16, sujeira=0.14, riscos=0.14, forca_borda=0.22),
        'frente_caixa_cabo': c((0.55, 0.58, 0.62), manchas=0.22, sujeira=0.22, riscos=0.20, forca_borda=0.40),
        'etiqueta_ferr': c((0.78, 0.75, 0.65), manchas=0.20, sujeira=0.18, riscos=0.18, forca_borda=0.25),
        'painel_proj': c((0.64, 0.60, 0.50), manchas=0.18, sujeira=0.18, riscos=0.15, forca_borda=0.25),
    })
    for chave, arq in [
        ('etiqueta_pat', 'etiqueta_patrimonio.png'),
        ('etiqueta_hd', 'etiqueta_hd.png'),
        ('frente_caixa_cabo', 'caixa_cabo_frente.png'),
        ('etiqueta_ferr', 'etiqueta_ferramentas.png'),
        ('painel_proj', 'painel_projetor.png'),
        ('tela_proj', 'superficie_tela.png'),
    ]:
        lab.FONTES[chave] = P / 'texturas_chamados' / arq


def horizontal(chave, w, d, x, y, z, nome):
    o = ms._objeto(
        nome,
        [
            ms.G(x - w / 2, y, z + d / 2),
            ms.G(x + w / 2, y, z + d / 2),
            ms.G(x + w / 2, y, z - d / 2),
            ms.G(x - w / 2, y, z - d / 2),
        ],
        [(0, 1, 2, 3)],
        chave,
    )
    uv = o.data.uv_layers.new(name='UV_original')
    for l, t in zip(uv.data, [(0, 0), (1, 0), (1, 1), (0, 1)]):
        l.uv = t
    ms.PARTES.append(o)
    return o


# ---------- 1. Ponto de acesso de teto (0,20 x 0,04 x 0,20 m) ----------

def ponto_acesso_teto():
    # Base superior de fixação no teto (+Y glTF, y = 0.032..0.040)
    ms.cilindro('aco_lab', 0.082, 0.006, 0, 0.034, 0, seg=28, bevel=0.001, nome='base_teto')
    for ang in (45, 135, 225, 315):
        rad = math.radians(ang)
        ms.cilindro('preto', 0.004, 0.002, 0.068 * math.cos(rad), 0.0385, 0.068 * math.sin(rad), seg=8, nome='bucha_teto')
    # Corpo circular chanfrado em camadas (domo voltado para baixo -Y, onde fica visível da sala)
    ms.cilindro('plastico_ap', 0.096, 0.015, 0, 0.019, 0, r2=0.100, seg=36, bevel=0.002, nome='anel_superior')
    ms.cilindro('plastico_ap', 0.068, 0.014, 0, 0.005, 0, r2=0.096, seg=36, bevel=0.002, nome='domo_medio')
    ms.cilindro('plastico_ap', 0.034, 0.005, 0, 0.000, 0, r2=0.068, seg=32, bevel=0.001, nome='domo_inferior')
    # Sulco circular e anel de LED de status (visível de baixo e em três-quartos)
    ms.toro('cavidade', 0.040, 0.0022, 0, 0.0025, 0, seg=28, seg_r=6, nome='sulco_central')
    ms.toro('led', 0.038, 0.0016, 0, 0.0014, 0, seg=24, seg_r=6, nome='anel_led')
    # Indicador LED frontal adicional no chanfro +Z e fresta de reset/cabo
    ms.caixa('led', 0.014, 0.0025, 0.004, 0, 0.008, 0.082, bevel=0.0005, nome='led_frontal')
    ms.caixa('cavidade', 0.022, 0.006, 0.018, 0, 0.028, -0.088, bevel=0.001, nome='porta_ethernet')
    ms.curva_tubo('cabo_azul_rede', [(0, 0.031, -0.082), (0.015, 0.036, -0.095), (0.035, 0.039, -0.085)], 0.0032, seg=6, nome='cabo_poe')
    horizontal('etiqueta_pat', 0.055, 0.026, 0, 0.0401, 0.02, 'patrimonio_ap')


# ---------- 2. Projetor multimídia de teto com suporte e cabo VGA (0,32 x 0,45 x 0,26 m) ----------

def projetor_teto():
    # Chapa superior de fixação no teto (+Y glTF, y = 0.438..0.450)
    ms.caixa('aco_lab', 0.13, 0.012, 0.13, 0, 0.438, -0.01, bevel=0.002, nome='canopla_teto')
    for sx in (-1, 1):
        for sz in (-1, 1):
            ms.cilindro('preto', 0.005, 0.006, sx * 0.048, 0.433, -0.01 + sz * 0.048, seg=8, nome='parafuso_teto')
    # Haste telescópica de aço
    ms.cilindro('aco_lab', 0.021, 0.15, 0, 0.29, -0.01, seg=14, nome='tubo_externo')
    ms.cilindro('preto', 0.024, 0.016, 0, 0.285, -0.01, seg=14, nome='anel_aperto')
    ms.tubo('preto', (0.022, 0.293, -0.01), (0.042, 0.293, -0.01), 0.005, seg=8, nome='manopla_ajuste')
    ms.cilindro('aco_lab', 0.016, 0.15, 0, 0.145, -0.01, seg=14, nome='tubo_interno')
    # Aranha de fixação com 4 braços articulados presos ao projetor invertido
    ms.caixa('aco_lab', 0.11, 0.008, 0.10, 0, 0.140, -0.01, bevel=0.0015, nome='placa_aranha')
    for sx, px in ((-1, -0.105), (1, 0.105)):
        for sz, pz in ((-1, -0.075), (1, 0.065)):
            ms.barra('aco_lab', (sx * 0.04, 0.142, -0.01 + sz * 0.035), (px, 0.125, pz), 0.016, 0.005, nome='braco_aranha')
            ms.cilindro('aco_lab', 0.006, 0.012, px, 0.116, pz, seg=8, nome='espacador_aranha')
    # Carcaça bege antiga do projetor (y = 0.024..0.120)
    ms.caixa('bege_proj', 0.312, 0.092, 0.232, 0, 0.026, 0.002, bevel=0.010, seg=2, nome='carcaca_projetor')
    ms.caixa('plastico', 0.296, 0.008, 0.214, 0, 0.020, 0.002, bevel=0.003, nome='tampa_inferior_invertida')
    horizontal('painel_proj', 0.11, 0.075, -0.055, 0.119, -0.015, 'painel_controle')
    # Frente (+Z): cavidade e barril da lente, anel de foco, sensor IR e grelha de exaustão
    ms.caixa('cavidade', 0.086, 0.076, 0.018, 0.074, 0.034, 0.112, bevel=0.003, nome='recesso_lente')
    ms.tubo('preto', (0.074, 0.072, 0.102), (0.074, 0.072, 0.126), 0.034, seg=20, nome='barril_lente')
    ms.tubo('chapa', (0.074, 0.072, 0.118), (0.074, 0.072, 0.129), 0.036, seg=20, nome='anel_foco')
    ms.esfera('lente_vidro', 0.029, 0.074, 0.072, 0.126, escala=(1, 1, 0.32), seg=16, aneis=8, nome='elemento_optico')
    for i in range(6):
        ms.caixa('cavidade', 0.115, 0.004, 0.004, -0.068, 0.042 + i * 0.010, 0.117, bevel=0.0005, nome='grelha_exaustao')
    ms.caixa('vermelho_ferr', 0.018, 0.012, 0.003, -0.005, 0.088, 0.118, bevel=0.001, nome='receptor_ir')
    ms.caixa('led', 0.007, 0.004, 0.002, -0.005, 0.072, 0.118, bevel=0.0005, nome='led_status')
    lab.painel('etiqueta_pat', 0.068, 0.026, -0.075, 0.088, 0.119, 'patrimonio_proj')
    # Traseira (-Z): conectores VGA, vídeo composto e AC
    ms.caixa('cavidade', 0.18, 0.048, 0.004, -0.02, 0.048, -0.114, bevel=0.002, nome='painel_traseiro')
    ms.caixa('azul_vga', 0.032, 0.014, 0.008, -0.065, 0.064, -0.117, bevel=0.002, nome='porta_vga_in')
    ms.caixa('amarelo_crimp', 0.012, 0.012, 0.008, -0.015, 0.064, -0.117, bevel=0.002, nome='porta_rca')
    ms.caixa('preto', 0.030, 0.020, 0.008, 0.045, 0.060, -0.117, bevel=0.002, nome='tomada_iec')
    # Cabo VGA pendurado (sai de trás, passa pelo suporte e desce em arco até y = 0.0, com o plugue VGA azul visível)
    pontos_vga = [
        (-0.065, 0.064, -0.120),
        (-0.095, 0.165, -0.105),
        (-0.045, 0.255, -0.035),
        (-0.115, 0.155, 0.035),
        (-0.135, 0.042, 0.065),
        (-0.105, 0.006, 0.092),
        (-0.065, 0.026, 0.108),
    ]
    ms.curva_tubo('cabo_preto', pontos_vga, 0.0045, seg=6, nome='cabo_vga_pendurado')
    # Conector VGA azul (DE-15) na ponta pendurada
    ms.caixa('azul_vga', 0.034, 0.016, 0.038, -0.056, 0.020, 0.112, bevel=0.003, rot=(12, -22, 8), nome='plugue_vga_azul')
    ms.caixa('aco_lab', 0.024, 0.010, 0.010, -0.048, 0.024, 0.128, bevel=0.001, rot=(12, -22, 8), nome='ponteira_de15')


# ---------- 3. Tela de projeção retrátil de parede (1,80 x 1,40 x 0,08 m) ----------

def tela_projecao():
    # Estojo metálico superior (y = 1.320..1.396, largura 1.80 m, profundidade 0.08 m)
    ms.caixa('esmalte_tela', 1.768, 0.074, 0.074, 0, 1.322, 0.002, bevel=0.014, seg=2, nome='estojo_metalico')
    for sx in (-1, 1):
        ms.caixa('preto', 0.018, 0.078, 0.078, sx * 0.891, 1.320, 0.001, bevel=0.004, nome='tampa_estojo')
        # Suportes traseiros que encostam na parede (-Z glTF, z = -0.04 m) e argola no topo (+Y, y = 1.40 m)
        ms.caixa('aco_lab', 0.044, 0.082, 0.006, sx * 0.72, 1.318, -0.037, bevel=0.001, nome='suporte_parede')
        ms.toro('aco_lab', 0.012, 0.003, sx * 0.72, 1.388, -0.028, rot=(90, 0, 0), seg=12, seg_r=5, nome='olhal_suspensao')
    ms.caixa('cavidade', 1.71, 0.005, 0.016, 0, 1.320, 0.008, bevel=0.001, nome='fenda_estojo')
    # Lona aberta (y = 0.064..1.324) com costas escuras e face frontal texturizada 2048 px
    ms.caixa('verso_tela', 1.70, 1.260, 0.004, 0, 0.064, 0.006, bevel=0.0005, nome='costas_lona')
    lab.painel('tela_proj', 1.70, 1.260, 0, 0.064, 0.009, 'superficie_projecao')
    # Barra de peso inferior e alça/cordão de puxar até y = 0.0
    ms.tubo('esmalte_tela', (-0.865, 0.058, 0.008), (0.865, 0.058, 0.008), 0.012, seg=14, nome='barra_peso')
    for sx in (-1, 1):
        ms.tubo('preto', (sx * 0.855, 0.058, 0.008), (sx * 0.875, 0.058, 0.008), 0.0135, seg=12, nome='ponteira_barra')
    ms.caixa('preto', 0.048, 0.022, 0.026, 0, 0.042, 0.008, bevel=0.003, nome='presilha_puxador')
    ms.toro('preto', 0.018, 0.0035, 0, 0.022, 0.008, rot=(90, 0, 0), seg=14, seg_r=6, nome='argola_puxador')
    ms.cilindro('preto', 0.006, 0.014, 0, 0.0, 0.008, seg=10, nome='ponta_puxador')


# ---------- 4. Caixa de ferramentas de plástico vermelho gasta (0,40 x 0,18 x 0,20 m) ----------

def caixa_ferramentas():
    # Baú inferior (y = 0.0..0.116)
    ms.caixa('vermelho_ferr', 0.386, 0.112, 0.186, 0, 0.0, 0, bevel=0.008, seg=2, nome='bau_inferior')
    ms.caixa('vermelho_ferr', 0.400, 0.014, 0.200, 0, 0.104, 0, bevel=0.003, nome='aro_bau')
    # Nervuras estruturais nas laterais e na frente
    for sx in (-1, 1):
        for dz in (-0.055, 0.055):
            ms.caixa('vermelho_ferr', 0.008, 0.096, 0.014, sx * 0.193, 0.008, dz, bevel=0.002, nome='nervura_lateral')
    # Tampa superior articulada (y = 0.116..0.162)
    ms.caixa('vermelho_ferr', 0.398, 0.044, 0.198, 0, 0.116, 0, bevel=0.010, seg=2, nome='tampa_superior')
    ms.caixa('preto', 0.392, 0.005, 0.192, 0, 0.114, 0, bevel=0.001, nome='fresta_tampa')
    # Compartimentos organizadores pretos no topo da tampa
    for sx in (-1, 1):
        ms.caixa('preto', 0.105, 0.006, 0.078, sx * 0.125, 0.156, 0.032, bevel=0.002, nome='organizador_tampa')
    # Recesso central e alça ergonômica preta no topo (chega a y = 0.180 m)
    ms.caixa('cavidade', 0.155, 0.010, 0.056, 0, 0.152, -0.005, bevel=0.002, nome='recesso_alca')
    for sx in (-1, 1):
        ms.caixa('preto', 0.022, 0.024, 0.032, sx * 0.062, 0.154, -0.005, bevel=0.003, nome='mancal_alca')
    ms.caixa('preto', 0.146, 0.016, 0.028, 0, 0.164, -0.005, bevel=0.005, seg=2, nome='alca_mao')
    # Dois fechos de pressão frontais (+Z), porta-cadeado e dobradiças traseiras (-Z)
    for sx in (-1, 1):
        ms.caixa('preto', 0.038, 0.052, 0.010, sx * 0.112, 0.088, 0.096, bevel=0.003, nome='fecho_frontal')
        ms.caixa('aco_lab', 0.026, 0.018, 0.004, sx * 0.112, 0.112, 0.101, bevel=0.001, nome='trava_metal')
        ms.caixa('preto', 0.042, 0.036, 0.008, sx * 0.120, 0.102, -0.097, bevel=0.002, nome='dobradica_traseira')
    ms.caixa('aco_lab', 0.022, 0.020, 0.014, 0, 0.106, 0.098, bevel=0.002, nome='porta_cadeado')
    lab.painel('etiqueta_ferr', 0.115, 0.048, 0, 0.034, 0.095, 'etiqueta_manutencao')


# ---------- 5. Kit de crimpagem sobre a mesa (0,30 x 0,05 x 0,20 m) ----------

def conector_rj45(cx, y0, cz, rot_y=0.0, com_boot=False):
    if com_boot:
        ms.caixa('azul_crimp', 0.014, 0.012, 0.018, cx, y0, cz - 0.012, bevel=0.002, rot_y=rot_y, nome='boot_rj45')
    ms.caixa('plastico_saco', 0.012, 0.010, 0.022, cx, y0 + 0.001, cz, bevel=0.0015, rot_y=rot_y, nome='corpo_rj45')
    ms.caixa('ouro_sata', 0.009, 0.003, 0.006, cx, y0 + 0.008, cz + 0.007, bevel=0.0005, rot_y=rot_y, nome='pinos_rj45')
    ms.caixa('plastico_saco', 0.006, 0.004, 0.016, cx, y0 + 0.011, cz - 0.002, bevel=0.0008, rot=(14, 0, rot_y), nome='trava_rj45')


def kit_crimpagem():
    # 1. Alicate de crimpar RJ45 (à esquerda, x ~ -0.09, apoiado em leve inclinação)
    ms.curva_tubo(
        'azul_crimp',
        [(-0.138, 0.012, 0.092), (-0.122, 0.014, 0.040), (-0.102, 0.016, -0.010)],
        0.0095, seg=8, nome='cabo_alicate_esq',
    )
    ms.curva_tubo(
        'azul_crimp',
        [(-0.052, 0.012, 0.088), (-0.068, 0.014, 0.038), (-0.082, 0.016, -0.010)],
        0.0095, seg=8, nome='cabo_alicate_dir',
    )
    ms.caixa('preto', 0.024, 0.018, 0.014, -0.106, 0.008, -0.005, bevel=0.003, rot_y=-12, nome='guarda_esq')
    ms.caixa('preto', 0.024, 0.018, 0.014, -0.078, 0.008, -0.005, bevel=0.003, rot_y=12, nome='guarda_dir')
    # Cabeçote metálico de crimpagem 8P8C
    ms.caixa('chapa', 0.044, 0.024, 0.078, -0.092, 0.006, -0.052, bevel=0.003, rot=(6, 0, 4), nome='cabecote_alicate')
    ms.caixa('cavidade', 0.018, 0.016, 0.022, -0.092, 0.012, -0.056, bevel=0.001, rot=(6, 0, 4), nome='matriz_8p8c')
    ms.caixa('amarelo_crimp', 0.026, 0.014, 0.024, -0.092, 0.010, -0.026, bevel=0.002, rot=(6, 0, 4), nome='guia_decapador')
    ms.cilindro('aco_lab', 0.007, 0.028, -0.092, 0.005, -0.038, seg=10, nome='pivo_alicate')

    # 2. Testador de cabo de rede com módulo remoto (no centro, x ~ 0.01, altura até 0.05 m)
    ms.caixa('bege_proj', 0.064, 0.046, 0.112, -0.002, 0.0, -0.008, bevel=0.005, seg=2, rot_y=-4, nome='testador_master')
    ms.caixa('preto', 0.008, 0.038, 0.102, 0.033, 0.004, -0.008, bevel=0.001, rot_y=-4, nome='trilho_testador')
    ms.caixa('bege_proj', 0.036, 0.044, 0.108, 0.055, 0.0, -0.004, bevel=0.005, seg=2, rot_y=-4, nome='testador_remoto')
    # Painel de LEDs e portas RJ45 do testador
    ms.caixa('preto', 0.046, 0.003, 0.078, -0.002, 0.045, -0.006, bevel=0.001, rot_y=-4, nome='visor_master')
    ms.caixa('preto', 0.022, 0.003, 0.074, 0.055, 0.043, -0.002, bevel=0.001, rot_y=-4, nome='visor_remoto')
    for i in range(8):
        cor_led = 'led' if i in (1, 2) else 'amarelo_crimp'
        ms.caixa(cor_led, 0.006, 0.002, 0.004, -0.012, 0.047, -0.034 + i * 0.008, bevel=0.0005, nome='led_master')
        ms.caixa(cor_led, 0.005, 0.002, 0.004, 0.055, 0.045, -0.030 + i * 0.008, bevel=0.0005, nome='led_remoto')
    ms.caixa('preto', 0.012, 0.005, 0.016, 0.012, 0.046, 0.022, bevel=0.001, nome='chave_testador')
    ms.caixa('cavidade', 0.018, 0.016, 0.006, -0.002, 0.022, 0.046, bevel=0.001, nome='porta_rj45_master')
    ms.caixa('cavidade', 0.018, 0.016, 0.006, 0.055, 0.022, 0.048, bevel=0.001, nome='porta_rj45_remoto')

    # 3. Saquinho de conectores RJ45 + conectores soltos (à direita, x ~ +0.11)
    ms.caixa('plastico_saco', 0.076, 0.016, 0.096, 0.110, 0.0, -0.018, bevel=0.006, seg=2, rot_y=10, nome='saquinho_rj45')
    ms.caixa('vermelho_ferr', 0.074, 0.003, 0.004, 0.112, 0.015, 0.024, bevel=0.0005, rot_y=10, nome='fecho_ziplock')
    for dx, dz, ang in [(-0.016, -0.032, 15), (0.012, -0.028, -20), (-0.010, -0.005, 35), (0.014, 0.002, -10)]:
        conector_rj45(0.110 + dx, 0.014, -0.018 + dz, rot_y=ang, com_boot=False)
    # Dois conectores RJ45 com boot azul fora do saquinho, prontos para crimpar
    conector_rj45(0.095, 0.0, 0.062, rot_y=-28, com_boot=True)
    conector_rj45(0.128, 0.0, 0.054, rot_y=18, com_boot=True)


# ---------- 6. Caixa de bobina de cabo de rede aberta (0,36 x 0,36 x 0,20 m) ----------

def caixa_cabo_rede():
    # Corpo principal da caixa de papelão azul/cinza (0.35 x 0.34 x 0.18 m)
    ms.caixa('caixa_cabo', 0.348, 0.336, 0.174, 0, 0.0, -0.010, bevel=0.004, seg=2, nome='corpo_caixa_cabo')
    lab.painel('frente_caixa_cabo', 0.340, 0.326, 0, 0.005, 0.078, 'arte_frente_caixa')
    # Abas superiores semi-abertas e alça de mão no topo (chegando a 0.36 m de altura e largura)
    ms.caixa('papelao_cinza', 0.358, 0.024, 0.086, 0, 0.334, -0.050, bevel=0.002, rot=(-12, 0, 0), nome='aba_topo_tras')
    ms.caixa('caixa_cabo', 0.358, 0.022, 0.078, 0, 0.332, 0.036, bevel=0.002, rot=(16, 0, 0), nome='aba_topo_frente')
    ms.caixa('cavidade', 0.095, 0.012, 0.028, 0, 0.332, -0.010, bevel=0.002, nome='rasgo_alca_topo')
    # Bocal dispensador redondo aberto na frente (+Z) e rolo interno visível
    ms.tubo('papelao_cinza', (0, 0.168, 0.072), (0, 0.168, 0.082), 0.054, seg=20, nome='anel_bocal')
    ms.tubo('cavidade', (0, 0.168, 0.065), (0, 0.168, 0.083), 0.044, seg=20, nome='fundo_bocal')
    for r_bob in (0.028, 0.036):
        ms.toro('cabo_azul_rede', r_bob, 0.005, 0, 0.168, 0.066, rot=(90, 0, 0), seg=16, seg_r=6, nome='bobina_interna')
    # Ponta do cabo de rede azul saindo pelo bocal e descendo até a base na frente (+Z)
    pontos_cabo = [
        (0.0, 0.168, 0.068),
        (0.008, 0.162, 0.090),
        (0.035, 0.118, 0.088),
        (0.072, 0.052, 0.082),
        (0.105, 0.008, 0.074),
        (0.138, 0.006, 0.058),
    ]
    ms.curva_tubo('cabo_azul_rede', pontos_cabo, 0.0048, seg=8, nome='ponta_cabo_saindo')
    # Fios internos coloridos dos 4 pares trançados na ponta decapada
    for cor_fio, dy, dz in [
        ('cabo_azul_rede', 0.003, 0.004),
        ('fio_laranja', 0.005, -0.003),
        ('fio_verde', 0.001, 0.006),
        ('fio_marrom', 0.002, -0.005),
    ]:
        ms.tubo(cor_fio, (0.138, 0.006, 0.058), (0.156, 0.006 + dy, 0.052 + dz), 0.0014, seg=6, nome='par_trancado')


# ---------- 7. Patch cord azul enrolado e amarrado (0,25 x 0,05 x 0,25 m) ----------

def patch_cord_enrolado():
    # 5 voltas de cabo de rede azul Cat5e com variação orgânica de raio e altura
    for volta in range(5):
        pts = []
        r_base = 0.088 + (volta % 3) * 0.011
        y_base = 0.007 + volta * 0.0065
        desloc_x = 0.004 * math.sin(volta * 1.7)
        desloc_z = 0.004 * math.cos(volta * 1.3)
        for k in range(16):
            ang = 2 * math.pi * k / 16 + volta * 0.35
            r = r_base + 0.004 * math.sin(3 * ang + volta)
            y = y_base + 0.0035 * math.cos(2 * ang - volta)
            pts.append((desloc_x + r * math.cos(ang), y, desloc_z + r * math.sin(ang)))
        pts.append(pts[0])
        ms.curva_tubo('cabo_azul_rede', pts, 0.0044, seg=6, nome=f'volta_cabo_{volta}')
    # Duas abraçadeiras pretas amarrando o rolo em lados opostos
    for sx in (-1, 1):
        ms.toro('preto', 0.020, 0.0032, sx * 0.096, 0.022, 0.0, rot=(90, 0, 0), seg=14, seg_r=6, nome='amarrilho_preto')
    # Duas pontas saindo do rolo com os dois conectores RJ45 bem visíveis no topo/frente
    ms.curva_tubo(
        'cabo_azul_rede',
        [(0.078, 0.028, 0.055), (0.055, 0.036, 0.082), (0.022, 0.038, 0.088)],
        0.0044, seg=6, nome='ponta_patch_1',
    )
    conector_rj45(0.004, 0.032, 0.090, rot_y=-82, com_boot=True)

    ms.curva_tubo(
        'cabo_azul_rede',
        [(-0.075, 0.030, -0.045), (-0.048, 0.038, -0.015), (-0.018, 0.039, 0.022)],
        0.0044, seg=6, nome='ponta_patch_2',
    )
    conector_rj45(-0.005, 0.034, 0.040, rot_y=18, com_boot=True)


# ---------- 8. HD SATA de 3,5" avulso (0,10 x 0,026 x 0,147 m) ----------

def hd_sata_avulso():
    # Chassi metálico fundido preto/grafite com laterais usinadas (0,10 x 0,022 x 0,147 m)
    ms.caixa('chapa', 0.100, 0.022, 0.147, 0, 0.001, 0, bevel=0.002, seg=2, nome='chassi_hd')
    # Placa lógica verde-escura (PCB) na base inferior
    ms.caixa('verde_pcb', 0.088, 0.002, 0.096, 0, 0.0, 0.018, bevel=0.0005, nome='pcb_hd')
    # Filetes laterais de alumínio usinado e 6 furos de montagem lateral
    for sx in (-1, 1):
        ms.caixa('aluminio', 0.003, 0.006, 0.144, sx * 0.049, 0.003, 0, bevel=0.0006, nome='trilho_usinado')
        for z_furo in (-0.052, 0.008, 0.056):
            ms.tubo('cavidade', (sx * 0.048, 0.009, z_furo), (sx * 0.0505, 0.009, z_furo), 0.0022, seg=8, nome='rosca_lateral')
    # Tampa superior de alumínio escovado (y = 0.022..0.0258)
    ms.caixa('aluminio', 0.095, 0.0036, 0.142, 0, 0.022, 0, bevel=0.0015, nome='tampa_superior_hd')
    ms.cilindro('aco_lab', 0.015, 0.001, 0, 0.025, -0.022, seg=18, nome='eixo_motor_spindle')
    # 6 parafusos Torx nas bordas da tampa superior
    for sx in (-1, 1):
        for sz in (-0.062, 0.0, 0.062):
            ms.cilindro('aco_lab', 0.0026, 0.0008, sx * 0.041, 0.0254, sz, seg=8, nome='parafuso_torx')
    # Etiqueta genérica sem marca no topo
    horizontal('etiqueta_hd', 0.076, 0.096, 0, 0.0259, 0.008, 'etiqueta_topo_hd')
    # Interface SATA de dados (7 pinos) e energia (15 pinos) na frente (+Z)
    ms.caixa('cavidade', 0.074, 0.011, 0.008, -0.004, 0.003, 0.070, bevel=0.001, nome='baia_conectores_sata')
    ms.caixa('preto', 0.016, 0.005, 0.006, -0.026, 0.006, 0.071, bevel=0.0005, nome='sata_dados')
    ms.caixa('ouro_sata', 0.013, 0.0015, 0.005, -0.026, 0.0078, 0.0715, bevel=0.0003, nome='pinos_sata_dados')
    ms.caixa('preto', 0.030, 0.005, 0.006, 0.004, 0.006, 0.071, bevel=0.0005, nome='sata_energia')
    ms.caixa('ouro_sata', 0.026, 0.0015, 0.005, 0.004, 0.0078, 0.0715, bevel=0.0003, nome='pinos_sata_energia')
    ms.caixa('aco_lab', 0.010, 0.004, 0.004, 0.027, 0.006, 0.071, bevel=0.0004, nome='pinos_jumper')


CONSTRUIR = {
    'ponto_acesso_teto': ponto_acesso_teto,
    'projetor_teto': projetor_teto,
    'tela_projecao': tela_projecao,
    'caixa_ferramentas': caixa_ferramentas,
    'kit_crimpagem': kit_crimpagem,
    'caixa_cabo_rede': caixa_cabo_rede,
    'patch_cord_enrolado': patch_cord_enrolado,
    'hd_sata_avulso': hd_sata_avulso,
}


def limitar_triangulos(o, maximo):
    tri = sum(len(p.vertices) - 2 for p in o.data.polygons)
    if tri >= maximo:
        ms._ativar(o)
        mod = o.modifiers.new('Limite_Triangulos', 'DECIMATE')
        mod.ratio = max(0.05, (maximo - 120) / tri)
        bpy.ops.object.modifier_apply(modifier=mod.name)


def executar(a):
    inicio = time.time()
    cfg = json.loads(a.config.read_text())['pecas'][a.peca]
    bpy.ops.wm.read_factory_settings(use_empty=True)
    ms.PARTES.clear()
    ms.MATERIAIS.clear()
    lab.FONTES.clear()
    ms.RNG.seed(cfg['semente_geometria'])
    configurar_materiais_chamados()

    if a.entrada:
        ms.CONFIG_MATERIAL['ia'].update(riscos=0.22, manchas=0.35, sujeira=0.25, forca_borda=0.45)
        o = lab.importar_trellis(a.entrada, a.giro)
    else:
        CONSTRUIR[a.peca]()
        for parte in ms.PARTES:
            if parte.name in bpy.context.scene.objects and parte.type == 'MESH':
                for u in list(parte.data.uv_layers):
                    if u.name != 'UV_original':
                        parte.data.uv_layers.remove(u)
                if 'UV_original' not in parte.data.uv_layers:
                    parte.data.uv_layers.new(name='UV_original')
        o = ms.juntar()

    max_tri = cfg.get('triangulos_maximo', 2000)
    limitar_triangulos(o, max_tri)
    ajuste = ms.ajustar_ao_alvo(o, cfg['alvo_m_LxAxP'])

    if not o.data.uv_layers:
        o.data.uv_layers.new(name='UV_original')
    uv = o.data.uv_layers.new(name='UV_bake')
    o.data.uv_layers.active = uv
    uv.active_render = True

    ms.suavizar(o)
    ms.desdobrar(o)
    ms.configurar_cycles(True, 32)

    especiais = {
        i: slot.material.name.split('.')[0]
        for i, slot in enumerate(o.material_slots)
        if slot.material.name.split('.')[0] in ('led',)
    }
    faces_especiais = {p.index: especiais[p.material_index] for p in o.data.polygons if p.material_index in especiais}

    img = lab.assar(o, cfg['textura_px'], a.peca)
    for camada in [u for u in list(o.data.uv_layers) if u.name != 'UV_bake']:
        o.data.uv_layers.remove(camada)

    ms.material_final(o, img, 0.68, a.peca)
    for face in o.data.polygons:
        face.material_index = 0

    for chave in sorted(set(faces_especiais.values())):
        anterior = bpy.data.materials.get(chave)
        if anterior:
            anterior.name = chave + '_fonte'
        m = bpy.data.materials.new(chave)
        m.use_nodes = True
        pr = m.node_tree.nodes.get('Principled BSDF')
        pr.inputs['Metallic'].default_value = 0.0
        pr.inputs['Base Color'].default_value = (0.04, 0.58, 0.10, 1.0)
        pr.inputs['Roughness'].default_value = 0.35
        pr.inputs['Emission Color'].default_value = (0.04, 0.52, 0.08, 1.0)
        pr.inputs['Emission Strength'].default_value = 0.65
        indice = len(o.data.materials)
        o.data.materials.append(m)
        for p in o.data.polygons:
            if faces_especiais.get(p.index) == chave:
                p.material_index = indice

    bpy.context.view_layer.update()
    tri = sum(len(f.vertices) - 2 for f in o.data.polygons)
    assert 0 < tri <= max_tri, f'{a.peca}: {tri} triângulos excede {max_tri}'

    a.saida.mkdir(parents=True, exist_ok=True)
    a.previas.mkdir(parents=True, exist_ok=True)
    o.name = a.peca
    mb.exportar_glb(o, a.saida / f'{a.peca}.glb')

    cam = ms.preparar_estudio(o, True, 48, 800)
    ms.renderizar(cam, o, a.peca, a.previas)

    dados = dict(
        peca=a.peca,
        triangulos=tri,
        triangulos_maximo=max_tri,
        alvo_LxAxP=cfg['alvo_m_LxAxP'],
        medidas_LxAxP=[round(o.dimensions.x, 6), round(o.dimensions.z, 6), round(o.dimensions.y, 6)],
        ajuste=ajuste,
        textura_px=cfg['textura_px'],
        metallic=0,
        entrada_trellis=str(a.entrada) if a.entrada else None,
        giro=a.giro,
        segundos=round(time.time() - inicio, 2),
        bake='Cycles OptiX, cor + Bevel/AO/manchas/riscos, 32 amostras',
    )
    (a.previas / f'{a.peca}_dados.json').write_text(json.dumps(dados, indent=2, ensure_ascii=False))
    print('CHAMADOS_OK', json.dumps(dados), flush=True)


if __name__ == '__main__':
    p = argparse.ArgumentParser()
    p.add_argument('peca')
    p.add_argument('--config', type=Path, default=P / 'chamados_lab.json')
    p.add_argument('--entrada', type=Path)
    p.add_argument('--giro', type=float, default=0)
    p.add_argument('--saida', type=Path, default=P / 'saida_chamados/modelos')
    p.add_argument('--previas', type=Path, default=P / 'saida_chamados/previas')
    executar(p.parse_args(sys.argv[sys.argv.index('--') + 1:]))
