"""Escreve os títulos dos pôsteres com Pillow sobre a arte do FLUX (sem texto) e prepara o quadro.

python3 ferramentas/ia3d/compor_cartazes.py ENTRADA_DIR SAIDA_DIR
Fonte: DejaVu Sans Condensed Bold (licença livre Bitstream Vera/DejaVu).
"""
import sys
from pathlib import Path
from PIL import Image, ImageDraw, ImageFont

FONTE = '/usr/share/fonts/truetype/dejavu/DejaVuSansCondensed-Bold.ttf'
ESCOLHAS = {'poster_ponto_de_equilibrio': 17103200, 'poster_el_efecto': 17103302, 'quadro_modernista': 17103400}


def centrado(d, texto, y, largura, tam, cor, contorno=None, espaco=0):
    f = ImageFont.truetype(FONTE, tam)
    w = d.textlength(texto, font=f) + espaco * (len(texto) - 1)
    x = (largura - w) / 2
    if espaco:
        for ch in texto:
            d.text((x, y), ch, font=f, fill=cor, stroke_width=contorno[1] if contorno else 0, stroke_fill=contorno[0] if contorno else None)
            x += d.textlength(ch, font=f) + espaco
    else:
        d.text((x, y), texto, font=f, fill=cor, stroke_width=contorno[1] if contorno else 0, stroke_fill=contorno[0] if contorno else None)


if __name__ == '__main__':
    ent, sai = Path(sys.argv[1]), Path(sys.argv[2])
    sai.mkdir(parents=True, exist_ok=True)
    for nome, seed in ESCOLHAS.items():
        im = Image.open(ent / nome / f'candidata_{seed}.png').convert('RGB')
        im = im.resize((im.width * 2, im.height * 2), Image.LANCZOS)
        d = ImageDraw.Draw(im)
        w, h = im.size
        if nome == 'poster_ponto_de_equilibrio':
            centrado(d, 'PONTO DE', int(h * 0.03), w, 190, (24, 110, 50), ((255, 200, 20), 8))
            centrado(d, 'EQUILÍBRIO', int(h * 0.03) + 200, w, 190, (24, 110, 50), ((255, 200, 20), 8))
            centrado(d, 'REGGAE DO RIO  |  AO VIVO', int(h * 0.92), w, 60, (200, 40, 30))
        elif nome == 'poster_el_efecto':
            d.rectangle((0, int(h * 0.04), w, int(h * 0.04) + 270), fill=(15, 15, 15))
            centrado(d, 'EL EFECTO', int(h * 0.04) + 15, w, 250, (235, 55, 40))
            d.rectangle((0, int(h * 0.93), w, h), fill=(15, 15, 15))
            centrado(d, 'ROCK DO RIO  |  AO VIVO', int(h * 0.945), w, 60, (240, 235, 215))
        im.save(sai / f'{nome}.png')
