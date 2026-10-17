"""Texturas procedurais das peças de parede: mapa do RJ (IBGE) e bandeira do Botafogo.

python3 ferramentas/ia3d/gerar_arte_procedural.py SAIDA_DIR
Entrada: /tmp/ia3d-quarto-bruto/rj_estado.geojson e rj_municipios.geojson (API de malhas do IBGE).
Fonte dos dados: IBGE, Malha Municipal/Estadual (servicodados.ibge.gov.br/api/v3/malhas), uso livre com citação da fonte.
Bandeira: 9 listras (5 pretas, 4 brancas), formato oficial 128 x 90 cm, quadrado preto 56 x 40 cm no canto
superior esquerdo com a Estrela Solitária (fonte: Wikipédia, "Botafogo de Futebol e Regatas").
"""
import json
import math
import sys
from pathlib import Path
from PIL import Image, ImageDraw, ImageFont

BRUTO = Path('/tmp/ia3d-quarto-bruto')
FONTE_NEGRITO = '/usr/share/fonts/truetype/dejavu/DejaVuSerif-Bold.ttf'
FONTE_SANS = '/usr/share/fonts/truetype/dejavu/DejaVuSans.ttf'


def aneis(geojson):
    for f in geojson['features']:
        g = f['geometry']
        pols = g['coordinates'] if g['type'] == 'MultiPolygon' else [g['coordinates']]
        for p in pols:
            for anel in p:
                yield anel


def mapa(saida, largura=2100, altura=1500):
    estado = json.loads((BRUTO / 'rj_estado.geojson').read_text())
    muni = json.loads((BRUTO / 'rj_municipios.geojson').read_text())
    pts = [p for a in aneis(estado) for p in a]
    lon0, lon1 = min(p[0] for p in pts), max(p[0] for p in pts)
    lat0, lat1 = min(p[1] for p in pts), max(p[1] for p in pts)
    fator_lon = math.cos(math.radians((lat0 + lat1) / 2))
    larg_g, alt_g = (lon1 - lon0) * fator_lon, lat1 - lat0
    area_x, area_y, area_w, area_h = 90, 330, largura - 180, altura - 420
    esc = min(area_w / larg_g, area_h / alt_g)
    ox = area_x + (area_w - larg_g * esc) / 2
    oy = area_y + (area_h - alt_g * esc) / 2

    def proj(p):
        return (ox + (p[0] - lon0) * fator_lon * esc, oy + (lat1 - p[1]) * esc)

    im = Image.new('RGB', (largura, altura), (243, 234, 213))
    d = ImageDraw.Draw(im)
    d.rectangle((24, 24, largura - 25, altura - 25), outline=(120, 95, 60), width=6)
    for a in aneis(estado):
        d.polygon([proj(p) for p in a], fill=(122, 168, 120))
    for a in aneis(muni):
        d.line([proj(p) for p in a], fill=(86, 128, 90), width=2, joint='curve')
    for a in aneis(estado):
        d.line([proj(p) for p in a] + [proj(a[0])], fill=(40, 70, 50), width=7, joint='curve')
    cx, cy = proj((-43.2096, -22.9035))  # cidade do Rio de Janeiro (aprox.)
    d.ellipse((cx - 17, cy - 17, cx + 17, cy + 17), fill=(200, 40, 40), outline=(255, 255, 255), width=4)
    d.text((cx + 28, cy - 4), 'Rio de Janeiro', font=ImageFont.truetype(FONTE_SANS, 44), fill=(120, 20, 20))
    titulo = ImageFont.truetype(FONTE_NEGRITO, 150)
    w = d.textlength('RIO DE JANEIRO', font=titulo)
    d.text(((largura - w) / 2, 80), 'RIO DE JANEIRO', font=titulo, fill=(40, 70, 50))
    d.text((60, altura - 90), 'Fonte: IBGE, malhas territoriais (API de Malhas v3)', font=ImageFont.truetype(FONTE_SANS, 30), fill=(110, 95, 70))
    im.save(saida)


def estrela(d, cx, cy, r_ext, cor):
    r_int = r_ext * 0.382
    pts = []
    for i in range(10):
        r = r_ext if i % 2 == 0 else r_int
        a = -math.pi / 2 + i * math.pi / 5
        pts.append((cx + r * math.cos(a), cy + r * math.sin(a)))
    d.polygon(pts, fill=cor)


def bandeira(saida, largura=2560, altura=1800):
    im = Image.new('RGB', (largura, altura), 'white')
    d = ImageDraw.Draw(im)
    h = altura / 9
    for i in range(0, 9, 2):  # listras 1,3,5,7,9 pretas
        d.rectangle((0, round(i * h), largura, round((i + 1) * h)), fill=(10, 10, 10))
    cw, ch = largura * 56 / 128, altura * 40 / 90
    d.rectangle((0, 0, cw, ch), fill=(10, 10, 10))
    estrela(d, cw / 2, ch / 2 + ch * 0.02, ch * 0.36, (255, 255, 255))
    im.save(saida)


if __name__ == '__main__':
    pasta = Path(sys.argv[1])
    pasta.mkdir(parents=True, exist_ok=True)
    mapa(pasta / 'mapa_estado_rj.png')
    bandeira(pasta / 'bandeira_botafogo.png')
