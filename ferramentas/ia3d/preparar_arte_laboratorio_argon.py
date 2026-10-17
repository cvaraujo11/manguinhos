"""Gera a arte do quadro branco do laboratório (Colégio Imperial) e texturas auxiliares.

Superfície útil do quadro: 1,156 × 0,856 m (1156 × 856 mm).
Canvas métrico interno: 2312 × 1712 px (2 px = 1 mm real), garantindo:
- traços de 4 a 6 mm reais = 8 a 12 px no canvas métrico;
- ausência de distorção de aspecto quando mapeado na superfície 1,156 × 0,856 m;
- caligrafia de professor/técnico com perturbação contínua de mão livre e variação de tinta.
"""
import argparse
import math
from pathlib import Path
import random
import shutil
import numpy as np
from PIL import Image, ImageDraw, ImageFilter, ImageFont

PASTA_SCRIPT = Path(__file__).resolve().parent

# Escala métrica exata da superfície interna do quadro (1156 mm x 856 mm a 2 px/mm)
W_MM, H_MM = 1156, 856
PX_POR_MM = 2.0
W_CANVAS = int(W_MM * PX_POR_MM)  # 2312
H_CANVAS = int(H_MM * PX_POR_MM)  # 1712


def mm(val):
    """Converte milímetros reais da superfície do quadro para pixels do canvas métrico."""
    return max(1, int(round(val * PX_POR_MM)))


def carregar_fonte(negrito=True, mono=False, tamanho=48):
    candidatas = []
    if mono and negrito:
        candidatas += [
            Path('/usr/share/fonts/truetype/dejavu/DejaVuSansMono-Bold.ttf'),
            Path('/usr/share/fonts/truetype/noto/NotoSansMono-Bold.ttf'),
            Path('/usr/share/fonts/truetype/freefont/FreeMonoBold.ttf'),
        ]
    if negrito:
        candidatas += [
            Path('/usr/share/fonts/truetype/dejavu/DejaVuSans-Bold.ttf'),
            Path('/usr/share/fonts/truetype/liberation/LiberationSans-Bold.ttf'),
            Path('/usr/share/fonts/truetype/liberation2/LiberationSans-Bold.ttf'),
        ]
    candidatas += [
        Path('/usr/share/fonts/truetype/dejavu/DejaVuSans.ttf'),
        Path('/usr/share/fonts/truetype/liberation2/LiberationSans-Regular.ttf'),
    ]
    for p in candidatas:
        if p.exists():
            return ImageFont.truetype(str(p), tamanho)
    return ImageFont.load_default()


def pontos_curva_mao(p0, p1, rng, curvatura=3.2, passos=18):
    """Gera uma polilinha orgânica entre p0 e p1 simulando traço manual no quadro."""
    x0, y0 = p0
    x1, y1 = p1
    dx, dy = x1 - x0, y1 - y0
    comp = math.hypot(dx, dy)
    if comp < 1e-3:
        return [p0, p1]
    nx, ny = -dy / comp, dx / comp
    arco = rng.uniform(-curvatura, curvatura) * min(1.0, comp / 260.0)
    fase = rng.uniform(0, math.tau)
    freq = rng.uniform(1.2, 2.3)
    amp2 = rng.uniform(-1.5, 1.5) * min(1.0, comp / 180.0)
    pts = []
    for i in range(passos + 1):
        t = i / passos
        env = math.sin(math.pi * t)
        osc = arco * env + amp2 * math.sin(freq * math.pi * t + fase) * env
        px = x0 + dx * t + nx * osc + rng.uniform(-0.4, 0.4)
        py = y0 + dy * t + ny * osc + rng.uniform(-0.4, 0.4)
        pts.append((px, py))
    return pts


def traco_mao(draw, p0, p1, cor, esp_mm, rng, curvatura=2.8):
    """Desenha um traço de marcador de espessura esp_mm (4 a 6 mm) com pontas arredondadas."""
    w = mm(esp_mm)
    pts = pontos_curva_mao(p0, p1, rng, curvatura=curvatura)
    draw.line(pts, fill=cor, width=w, joint='curve')
    r = w / 2.0
    for px, py in (pts[0], pts[-1]):
        draw.ellipse((px - r, py - r, px + r, py + r), fill=cor)


def caixa_mao(draw, box, cor, esp_mm, rng, overshoot_mm=1.6):
    """Desenha um retângulo feito à mão (4 traços com leve transpasse nos cantos)."""
    x0, y0, x1, y1 = box
    ov = mm(overshoot_mm)
    traco_mao(draw, (x0 - rng.uniform(0, ov), y0 + rng.uniform(-1.5, 1.5)),
              (x1 + rng.uniform(0, ov), y0 + rng.uniform(-1.5, 1.5)), cor, esp_mm, rng, curvatura=2.2)
    traco_mao(draw, (x1 + rng.uniform(-1.5, 1.5), y0 - rng.uniform(0, ov)),
              (x1 + rng.uniform(-1.5, 1.5), y1 + rng.uniform(0, ov)), cor, esp_mm, rng, curvatura=2.2)
    traco_mao(draw, (x1 + rng.uniform(0, ov), y1 + rng.uniform(-1.5, 1.5)),
              (x0 - rng.uniform(0, ov), y1 + rng.uniform(-1.5, 1.5)), cor, esp_mm, rng, curvatura=2.2)
    traco_mao(draw, (x0 + rng.uniform(-1.5, 1.5), y1 + rng.uniform(0, ov)),
              (x0 + rng.uniform(-1.5, 1.5), y0 - rng.uniform(0, ov)), cor, esp_mm, rng, curvatura=2.2)


def elipse_mao(draw, box, cor, esp_mm, rng, passos=36):
    """Desenha uma elipse/círculo à mão livre com fechamento orgânico."""
    x0, y0, x1, y1 = box
    cx, cy = (x0 + x1) / 2.0, (y0 + y1) / 2.0
    rx, ry = (x1 - x0) / 2.0, (y1 - y0) / 2.0
    w = mm(esp_mm)
    ang0 = rng.uniform(-0.3, 0.3)
    fase = rng.uniform(0, math.tau)
    pts = []
    for i in range(passos + 3):
        t = i / passos
        a = ang0 + t * math.tau * 1.03
        dr = 1.0 + 0.03 * math.sin(2 * a + fase) + 0.018 * math.cos(3 * a - fase)
        px = cx + rx * dr * math.cos(a) + rng.uniform(-0.5, 0.5)
        py = cy + ry * dr * math.sin(a) + rng.uniform(-0.5, 0.5)
        pts.append((px, py))
    draw.line(pts, fill=cor, width=w, joint='curve')


def seta_mao(draw, p0, p1, cor, esp_mm, rng, tam_ponta_mm=13.5, curvatura=2.4):
    """Desenha uma seta feita à mão com ponta em V aberta."""
    traco_mao(draw, p0, p1, cor, esp_mm, rng, curvatura=curvatura)
    x0, y0 = p0
    x1, y1 = p1
    ang = math.atan2(y1 - y0, x1 - x0)
    comp = mm(tam_ponta_mm)
    for delta in (2.58, -2.58):
        a = ang + delta + rng.uniform(-0.06, 0.06)
        px = x1 + comp * math.cos(a)
        py = y1 + comp * math.sin(a)
        traco_mao(draw, (x1, y1), (px, py), cor, esp_mm, rng, curvatura=1.2)


def renderizar_bloco_texto(texto, altura_mm, cor, esp_mm, rng, mono=False, inclinacao_graus=0.0, max_largura_px=None):
    """Renderiza uma string em estilo letra bastão de professor num Image RGBA recortado.

    Se max_largura_px for informado, ajusta o corpo da fonte ANTES de rasterizar,
    mantendo a espessura física da haste (esp_mm de 4 a 6 mm reais) intacta.
    """
    tam_px = int(round(altura_mm * PX_POR_MM * 1.15))
    alvo_px = esp_mm * PX_POR_MM

    for _ in range(6):
        fonte = carregar_fonte(negrito=True, mono=mono, tamanho=tam_px)
        haste_natural = tam_px * 0.165
        stroke_px = max(0, int(round((alvo_px - haste_natural) * 0.52)))
        larg_previa = fonte.getlength(texto) + len([c for c in texto if c != ' ']) * (stroke_px * 1.08)
        if not max_largura_px or larg_previa <= max_largura_px * 0.96 or tam_px <= 28:
            break
        fator = (max_largura_px * 0.94) / float(larg_previa)
        tam_px = max(28, int(round(tam_px * fator)))

    larg_est = int(fonte.getlength(texto) * 1.4 + len(texto) * (stroke_px * 2 + 10) + 120)
    alt_est = int(tam_px * 2.3 + stroke_px * 4 + 80)
    buf = Image.new('RGBA', (larg_est, alt_est), (0, 0, 0, 0))

    cursor_x = 40.0
    base_y = alt_est * 0.32
    incl_rad = math.radians(inclinacao_graus)

    for ch in texto:
        if ch == ' ':
            cursor_x += tam_px * rng.uniform(0.28, 0.34)
            continue
        bbox = fonte.getbbox(ch, stroke_width=stroke_px)
        cw = max(1, bbox[2] - bbox[0])
        ch_h = max(1, bbox[3] - bbox[1])
        pad = stroke_px * 2 + 14
        bloco = Image.new('RGBA', (cw + pad * 2, ch_h + pad * 2), (0, 0, 0, 0))
        bd = ImageDraw.Draw(bloco)
        bd.text((pad - bbox[0], pad - bbox[1]), ch, font=fonte, fill=cor,
                stroke_width=stroke_px, stroke_fill=cor)

        ang = rng.uniform(-2.1, 2.1) + inclinacao_graus
        bloco_rot = bloco.rotate(ang, resample=Image.Resampling.BICUBIC, expand=False)

        jitter_y = rng.uniform(-1.6, 1.6) + (cursor_x - 40.0) * math.tan(incl_rad)
        jitter_x = rng.uniform(-0.7, 0.7)
        dest_x = int(round(cursor_x - pad + jitter_x))
        dest_y = int(round(base_y + bbox[1] - pad + jitter_y))
        buf.alpha_composite(bloco_rot, (dest_x, dest_y))

        avanco = fonte.getlength(ch) + stroke_px * 1.05
        cursor_x += avanco * rng.uniform(0.96, 1.03)

    crop_box = buf.getbbox()
    if not crop_box:
        return Image.new('RGBA', (1, 1), (0, 0, 0, 0))
    return buf.crop(crop_box)


def colar_texto(camada, pos, texto, altura_mm, cor, esp_mm, rng, mono=False,
                inclinacao_graus=0.0, alinhar='esq', max_largura_px=None):
    """Cola texto medido em `pos`=(x, y) com alinhamento 'esq', 'centro' ou 'dir'."""
    bloco = renderizar_bloco_texto(
        texto, altura_mm, cor, esp_mm, rng,
        mono=mono, inclinacao_graus=inclinacao_graus, max_largura_px=max_largura_px
    )
    x, y = pos
    if alinhar == 'centro':
        x = int(round(x - bloco.width / 2.0))
    elif alinhar == 'dir':
        x = int(round(x - bloco.width))
    else:
        x = int(round(x))
    y = int(round(y))
    camada.alpha_composite(bloco, (x, y))
    return (x, y, x + bloco.width, y + bloco.height)


def deformar_e_texturizar_marcador(camada, semente=17105006):
    """Aplica ondulação de mão livre contínua e textura de tinta de pincel de quadro branco."""
    arr = np.array(camada, dtype=np.float32)
    h, w, _ = arr.shape
    rng = np.random.default_rng(semente)

    # 1. Campo de deslocamento suave 2D (oscilação natural do pulso no quadro)
    yy, xx = np.mgrid[0:h, 0:w].astype(np.float32)
    dx = (1.6 * np.sin(xx / 44.0 + yy / 95.0 + 0.7) +
          1.0 * np.cos(yy / 30.0 - xx / 115.0 + 1.9))
    dy = (1.7 * np.cos(xx / 58.0 - yy / 82.0 + 1.2) +
          1.1 * np.sin(yy / 36.0 + xx / 78.0 + 2.5))

    map_x = np.clip(np.rint(xx + dx).astype(np.int32), 0, w - 1)
    map_y = np.clip(np.rint(yy + dy).astype(np.int32), 0, h - 1)
    deformado = arr[map_y, map_x]

    # 2. Variação sutil de pressão/tinta do marcador (estrias de feltro e borda de solvente)
    alfa = deformado[:, :, 3] / 255.0
    mascarado = alfa > 0.05
    if mascarado.any():
        feltro = (0.94 + 0.06 * np.sin(yy * 0.42 + xx * 0.07) +
                  rng.normal(0.0, 0.022, (h, w)).astype(np.float32))
        feltro = np.clip(feltro, 0.86, 1.03)
        deformado[:, :, 3] = np.clip(deformado[:, :, 3] * feltro, 0, 255)
        borda_traco = (alfa > 0.15) & (alfa < 0.85)
        deformado[borda_traco, :3] *= 0.88

    return Image.fromarray(deformado.astype(np.uint8), mode='RGBA')


def desenhar_icone_roteador(draw, cx, cy, cor_azul, cor_preto, cor_verm, rng):
    """Desenha um modem/roteador com 2 antenas e LEDs à mão livre."""
    bx0, by0, bx1, by1 = cx - 145, cy - 36, cx + 145, cy + 40
    caixa_mao(draw, (bx0, by0, bx1, by1), cor_azul, 5.0, rng)
    traco_mao(draw, (cx - 90, by0), (cx - 118, by0 - 78), cor_preto, 4.8, rng, curvatura=1.8)
    traco_mao(draw, (cx + 90, by0), (cx + 118, by0 - 78), cor_preto, 4.8, rng, curvatura=1.8)
    for sx in (-1, 1):
        ax, ay = cx + sx * 118, by0 - 78
        traco_mao(draw, (ax + sx * 16, ay - 14), (ax + sx * 24, ay + 12), cor_azul, 4.0, rng, curvatura=3.5)
    for i, px in enumerate(range(cx - 88, cx + 75, 44)):
        cor_led = cor_verm if i == 0 else cor_azul
        r = mm(4.2)
        draw.ellipse((px - r, cy + 2 - r, px + r, cy + 2 + r), fill=cor_led)


def desenhar_icone_switch(draw, box, cor_azul, cor_preto, cor_verm, rng):
    """Desenha as portas do switch 24p com destaque vermelho na porta 1 (uplink)."""
    x0, y0, x1, y1 = box
    py = y1 - 54
    p1_box = (x0 + 36, py - 22, x0 + 82, py + 18)
    caixa_mao(draw, p1_box, cor_verm, 4.6, rng, overshoot_mm=1.0)
    for i in range(6):
        px = x0 + 114 + i * 62
        if px + 38 < x1 - 24:
            caixa_mao(draw, (px, py - 16, px + 36, py + 15), cor_preto, 4.0, rng, overshoot_mm=0.8)


def desenhar_mini_pcs(draw, x0, y0, qtd, cor_preto, rng):
    """Desenha pequenos monitores esquemáticos representando uma fileira de PCs."""
    for i in range(qtd):
        px = x0 + i * 64
        caixa_mao(draw, (px, y0, px + 44, y0 + 34), cor_preto, 4.0, rng, overshoot_mm=0.7)
        traco_mao(draw, (px + 22, y0 + 34), (px + 22, y0 + 48), cor_preto, 4.0, rng, curvatura=0.8)
        traco_mao(draw, (px + 9, y0 + 48), (px + 35, y0 + 48), cor_preto, 4.0, rng, curvatura=0.8)


def gerar_quadro_png(destino: Path):
    rng_np = np.random.default_rng(17105006)
    rng = random.Random(17105006)

    # 1. Base de laminado branco de quadro escolar com gradiente sutil e granulado
    yy, xx = np.mgrid[0:H_CANVAS, 0:W_CANVAS].astype(np.float32)
    unx = (xx / W_CANVAS - 0.5) * 2.0
    uny = (yy / H_CANVAS - 0.5) * 2.0
    vinheta = 1.0 - 0.04 * (unx ** 2 * 0.65 + uny ** 2 * 0.85)
    # Variação suave de alvura por passadas antigas de pano/álcool (sem criar listras duras)
    nuvem_pano = (
        0.012 * np.sin(xx / 210.0 + yy / 340.0) +
        0.008 * np.cos(yy / 145.0 - xx / 420.0)
    )
    base_rgb = np.array([240.0, 242.0, 237.0], dtype=np.float32)
    fundo = base_rgb[None, None, :] * (vinheta + nuvem_pano)[:, :, None]
    fundo += rng_np.normal(0.0, 1.0, (H_CANVAS, W_CANVAS, 1)).astype(np.float32)
    im = Image.fromarray(np.clip(fundo, 0, 255).astype(np.uint8), mode='RGB').convert('RGBA')

    # 2. Resíduos de marcador apagado ao fundo (fantasma de aula anterior, discreto)
    residuo = Image.new('RGBA', (W_CANVAS, H_CANVAS), (0, 0, 0, 0))
    dr = ImageDraw.Draw(residuo)

    # Sombras difusas onde havia diagramas antigos apagados
    for mx, my, rx, ry, cor_m in [
        (460, 440, 290, 110, (55, 90, 140, 11)),
        (1220, 410, 310, 110, (60, 70, 85, 10)),
        (520, 1120, 340, 100, (55, 90, 140, 11)),
        (1450, 1120, 320, 95, (140, 65, 60, 9)),
    ]:
        dr.ellipse((mx - rx, my - ry, mx + rx, my + ry), fill=cor_m)

    cor_fantasma_az = (38, 76, 132, 26)
    cor_fantasma_pr = (52, 58, 66, 22)
    colar_texto(residuo, (700, 355), '11111111.11111111.11111111.00000000', 17,
                cor_fantasma_az, 3.2, rng, mono=True, inclinacao_graus=-1.1, max_largura_px=860)
    colar_texto(residuo, (720, 412), '2^8 - 2 = 254 HOSTS  (CLASSE C)', 17,
                cor_fantasma_pr, 3.2, rng, mono=True, inclinacao_graus=-0.8, max_largura_px=760)
    colar_texto(residuo, (690, 1045), 'OSI: FISICA -> ENLACE -> REDE -> TRANSPORTE', 16,
                cor_fantasma_az, 3.0, rng, inclinacao_graus=0.4, max_largura_px=880)

    # Caixas e setas apagadas da aula anterior
    for bx, by, bw, bh in [(680, 340, 420, 135), (1180, 345, 390, 130), (220, 1065, 380, 95)]:
        dr.rounded_rectangle((bx, by, bx + bw, by + bh), radius=12, outline=cor_fantasma_az, width=5)
    for _ in range(45):
        rx0 = rng.randrange(110, W_CANVAS - 220)
        ry0 = rng.randrange(130, H_CANVAS - 140)
        dr.line((rx0, ry0, rx0 + rng.randrange(45, 180), ry0 + rng.randrange(-16, 17)),
                fill=(42, 62, 92, rng.randrange(8, 19)), width=rng.randrange(3, 6))

    residuo = residuo.filter(ImageFilter.GaussianBlur(7.5))
    im = Image.alpha_composite(im, residuo)

    # 3. Camada principal de marcador vivo (traços de 4 a 6 mm reais)
    marcador = Image.new('RGBA', (W_CANVAS, H_CANVAS), (0, 0, 0, 0))
    dm = ImageDraw.Draw(marcador)

    PRETO = (18, 22, 28, 252)
    AZUL = (12, 54, 144, 250)
    VERMELHO = (186, 22, 20, 252)

    # --- FAIXA 1: CABEÇALHO ---
    b_tit = colar_texto(marcador, (88, 52), 'LAB. INFORMÁTICA', 46, PRETO, 5.5, rng,
                        inclinacao_graus=-0.3, max_largura_px=1060)
    colar_texto(marcador, (b_tit[2] + 34, 72), '· COLÉGIO IMPERIAL', 30, AZUL, 4.5, rng,
                inclinacao_graus=-0.2, max_largura_px=680)

    # Data 17/10 em caixa no canto superior direito
    caixa_mao(dm, (1910, 44, 2225, 166), AZUL, 4.8, rng, overshoot_mm=2.0)
    colar_texto(marcador, (2067, 62), '17/10', 42, PRETO, 5.3, rng,
                inclinacao_graus=0.5, alinhar='centro', max_largura_px=275)

    # Linha divisória longa do cabeçalho (traço de 5.2 mm)
    traco_mao(dm, (84, 182), (2225, 178), AZUL, 5.2, rng, curvatura=2.6)

    # Subcabeçalho: Faixa de IP e Máscara (medidos para não colidirem)
    b_rede = colar_texto(marcador, (88, 206), 'FAIXA: 192.168.10.0/24', 36, AZUL, 5.0, rng,
                         mono=True, max_largura_px=1050)
    traco_mao(dm, (b_rede[0] + 220, b_rede[3] + 8), (b_rede[2], b_rede[3] + 6), AZUL, 4.5, rng, curvatura=1.8)

    colar_texto(marcador, (2220, 210), 'MÁSC.: 255.255.255.0', 33, PRETO, 4.7, rng,
                mono=True, alinhar='dir', max_largura_px=960)

    # --- FAIXA 2: DIAGRAMA DE REDE (MODEM/ROTEADOR -> SWITCH -> FILEIRAS DE PCs) ---

    # Bloco 1: MODEM / ROTEADOR (x = 84..664, centro x = 374)
    elipse_mao(dm, (174, 328, 574, 436), AZUL, 4.5, rng)
    colar_texto(marcador, (374, 356), 'WAN / INTERNET', 25, AZUL, 4.3, rng,
                alinhar='centro', max_largura_px=340)
    seta_mao(dm, (374, 440), (374, 524), PRETO, 5.0, rng, tam_ponta_mm=13.0)

    rx0, ry0, rx1, ry1 = 84, 530, 664, 1085
    rcx = (rx0 + rx1) // 2
    caixa_mao(dm, (rx0, ry0, rx1, ry1), AZUL, 5.4, rng, overshoot_mm=2.4)
    desenhar_icone_roteador(dm, rcx, 668, AZUL, PRETO, VERMELHO, rng)

    colar_texto(marcador, (rcx, 742), 'MODEM / ROTEADOR', 30, PRETO, 4.7, rng,
                alinhar='centro', max_largura_px=530)
    colar_texto(marcador, (rcx, 816), '(GATEWAY)', 28, AZUL, 4.4, rng,
                alinhar='centro', max_largura_px=420)

    # IP do Gateway em destaque com sublinhado vermelho (detalhe vermelho 1)
    b_gw = colar_texto(marcador, (rcx, 908), 'GW: 192.168.10.1', 35, PRETO, 5.2, rng,
                       mono=True, alinhar='centro', max_largura_px=535)
    traco_mao(dm, (b_gw[0] - 6, b_gw[3] + 10), (b_gw[2] + 6, b_gw[3] + 8), VERMELHO, 5.2, rng, curvatura=1.8)
    colar_texto(marcador, (rcx, 1002), 'DNS: 192.168.10.1', 24, AZUL, 4.2, rng,
                mono=True, alinhar='centro', max_largura_px=480)

    # Seta Roteador -> Switch (x = 676..888)
    seta_mao(dm, (676, 775), (888, 775), PRETO, 5.6, rng, tam_ponta_mm=15.0)
    colar_texto(marcador, (782, 704), 'UPLINK', 25, AZUL, 4.3, rng,
                alinhar='centro', max_largura_px=185)
    colar_texto(marcador, (782, 798), 'PORTA 1', 24, VERMELHO, 4.3, rng,
                alinhar='centro', max_largura_px=190)

    # Bloco 2: SWITCH 24p (x = 900..1450, centro x = 1175)
    sx0, sy0, sx1, sy1 = 900, 545, 1450, 975
    scx = (sx0 + sx1) // 2
    caixa_mao(dm, (sx0, sy0, sx1, sy1), AZUL, 5.6, rng, overshoot_mm=2.4)
    colar_texto(marcador, (scx, 582), 'SWITCH 24p', 40, PRETO, 5.4, rng,
                alinhar='centro', max_largura_px=495)
    colar_texto(marcador, (scx, 678), '(BANCADA FUNDO)', 27, AZUL, 4.4, rng,
                alinhar='centro', max_largura_px=495)
    colar_texto(marcador, (sx0 + 34, 835), 'P1=GW', 23, VERMELHO, 4.2, rng, max_largura_px=160)
    desenhar_icone_switch(dm, (sx0, sy0, sx1, sy1), AZUL, PRETO, VERMELHO, rng)

    # Setas Switch -> 3 Fileiras de PCs (x = 1462..1648)
    seta_mao(dm, (1462, 660), (1648, 465), AZUL, 5.2, rng, tam_ponta_mm=14.5)
    seta_mao(dm, (1462, 760), (1648, 760), AZUL, 5.2, rng, tam_ponta_mm=14.5)
    seta_mao(dm, (1462, 860), (1648, 1050), AZUL, 5.2, rng, tam_ponta_mm=14.5)

    # Bloco 3: 3 FILEIRAS DE PCs (x = 1660..2228, largura = 568 px)
    fileiras = [
        (335, 585, 'FILEIRA 1 (PC 01–06)', 'IP: .101 a .106'),
        (635, 885, 'FILEIRA 2 (PC 07–12)', 'IP: .107 a .112'),
        (935, 1185, 'FILEIRA 3 (PC 13–18)', 'IP: .113 a .118'),
    ]
    for fy0, fy1, titulo_f, faixa_f in fileiras:
        fx0, fx1 = 1660, 2228
        caixa_mao(dm, (fx0, fy0, fx1, fy1), AZUL, 4.8, rng, overshoot_mm=2.0)
        colar_texto(marcador, (fx0 + 24, fy0 + 20), titulo_f, 29, PRETO, 4.8, rng,
                    max_largura_px=520)
        colar_texto(marcador, (fx0 + 24, fy0 + 88), faixa_f, 32, AZUL, 5.0, rng,
                    mono=True, max_largura_px=490)
        desenhar_mini_pcs(dm, fx0 + 360, fy0 + 174, 3, PRETO, rng)

    # --- FAIXA 3: RODAPÉ ESQUERDO (COMANDOS/TESTE) E DIREITO (AVISO EM VERMELHO) ---
    traco_mao(dm, (84, 1195), (945, 1192), PRETO, 4.6, rng, curvatura=2.2)
    colar_texto(marcador, (88, 1226), 'TESTE DE REDE:', 31, PRETO, 4.7, rng, max_largura_px=840)
    colar_texto(marcador, (88, 1312), '> ping 192.168.10.1', 34, AZUL, 4.9, rng,
                mono=True, max_largura_px=860)
    colar_texto(marcador, (88, 1402), 'GATEWAY: 192.168.10.1', 29, PRETO, 4.5, rng,
                mono=True, max_largura_px=860)
    colar_texto(marcador, (88, 1486), 'DHCP: .100 até .199', 29, AZUL, 4.5, rng,
                mono=True, max_largura_px=860)

    # Caixa de aviso em VERMELHO ("NÃO DESLIGAR O SWITCH")
    ax0, ay0, ax1, ay1 = 1005, 1235, 2226, 1625
    caixa_mao(dm, (ax0, ay0, ax1, ay1), VERMELHO, 5.8, rng, overshoot_mm=2.8)
    caixa_mao(dm, (ax0 + 15, ay0 + 15, ax1 - 15, ay1 - 15), VERMELHO, 4.3, rng, overshoot_mm=1.2)

    # Seta vermelha ligando o aviso diretamente ao Switch
    seta_mao(dm, (1175, 1222), (1175, 990), VERMELHO, 5.4, rng, tam_ponta_mm=15.5, curvatura=2.2)

    # Triângulo/exclamação de alerta à esquerda dentro da caixa de aviso
    tx_c, ty_top, ty_bot = 1105, 1295, 1555
    traco_mao(dm, (tx_c, ty_top), (tx_c - 62, ty_bot), VERMELHO, 5.0, rng, curvatura=1.4)
    traco_mao(dm, (tx_c, ty_top), (tx_c + 62, ty_bot), VERMELHO, 5.0, rng, curvatura=1.4)
    traco_mao(dm, (tx_c - 62, ty_bot), (tx_c + 62, ty_bot), VERMELHO, 5.0, rng, curvatura=1.4)
    traco_mao(dm, (tx_c, ty_top + 78), (tx_c, ty_bot - 58), VERMELHO, 5.4, rng, curvatura=1.0)
    r_exc = mm(4.2)
    dm.ellipse((tx_c - r_exc, ty_bot - 26 - r_exc, tx_c + r_exc, ty_bot - 26 + r_exc), fill=VERMELHO)

    acx = (1195 + ax1 - 24) // 2
    colar_texto(marcador, (acx, 1272), 'NÃO DESLIGAR', 46, VERMELHO, 5.6, rng,
                inclinacao_graus=-0.4, alinhar='centro', max_largura_px=960)
    colar_texto(marcador, (acx, 1384), 'O SWITCH!', 48, VERMELHO, 5.8, rng,
                inclinacao_graus=-0.2, alinhar='centro', max_largura_px=960)
    colar_texto(marcador, (acx, 1508), 'CHAMADOS EM ANDAMENTO', 27, PRETO, 4.5, rng,
                alinhar='centro', max_largura_px=960)

    # 4. Aplica deformação contínua de mão livre e textura de marcador
    marcador = deformar_e_texturizar_marcador(marcador, semente=17105006)
    im = Image.alpha_composite(im, marcador)

    # 5. Converte para 1024x1024 (com supersampling LANCZOS) para o UV_original [0,1]x[0,1]
    final = im.convert('RGB').resize((1024, 1024), resample=Image.Resampling.LANCZOS)
    destino.parent.mkdir(parents=True, exist_ok=True)
    final.save(destino)
    return final


def gerar_etiqueta_png(destino: Path):
    rr = random.Random(17105006)
    etiqueta = Image.new('RGB', (1024, 512), (208, 208, 184))
    d = ImageDraw.Draw(etiqueta)
    fonte_nome = next((p for p in [
        Path('/usr/share/fonts/truetype/dejavu/DejaVuSans.ttf'),
        Path('/usr/share/fonts/truetype/liberation2/LiberationSans-Regular.ttf')
    ] if p.exists()), None)
    font = lambda n: ImageFont.truetype(str(fonte_nome), n) if fonte_nome else ImageFont.load_default()
    d.rectangle((10, 10, 1013, 501), outline=(72, 75, 70), width=6)
    d.text((55, 35), 'COLÉGIO IMPERIAL', font=font(76), fill=(39, 43, 41))
    d.text((55, 147), 'PATRIMÔNIO  CI-0482', font=font(63), fill=(46, 48, 44))
    for i in range(110):
        x = 65 + i * 8
        d.line((x, 280, x, 430), fill=(46, 47, 44), width=rr.choice([1, 2, 3, 5]))
    destino.parent.mkdir(parents=True, exist_ok=True)
    etiqueta.resize((1024, 1024)).save(destino)


def gerar(seed_formica=17104702, raiz=Path('/content'), so_quadro=False):
    pasta = Path(raiz) / 'texturas_laboratorio'
    pasta.mkdir(parents=True, exist_ok=True)
    if not so_quadro:
        fonte = Path(raiz) / f'ia3d/laboratorio/formica_cinza/{seed_formica}.png'
        if fonte.exists():
            from preparar_texturas_sede import preparar
            preparar(fonte, pasta)
            (pasta / f'{seed_formica}.png').rename(pasta / 'formica_cinza.png')
        else:
            local_formica = PASTA_SCRIPT / 'entradas/laboratorio/formica_cinza.png'
            if local_formica.exists() and not (pasta / 'formica_cinza.png').exists():
                shutil.copy2(local_formica, pasta / 'formica_cinza.png')
    gerar_quadro_png(pasta / 'quadro.png')
    gerar_etiqueta_png(pasta / 'etiqueta.png')
    print('ARTE_ARGON_OK', seed_formica, str(pasta / 'quadro.png'), flush=True)


if __name__ == '__main__':
    p = argparse.ArgumentParser()
    p.add_argument('seed_formica', nargs='?', type=int, default=17104702)
    p.add_argument('--raiz', type=Path, default=Path('/content'))
    p.add_argument('--so-quadro', action='store_true')
    args = p.parse_args()
    gerar(args.seed_formica, args.raiz, args.so_quadro)
