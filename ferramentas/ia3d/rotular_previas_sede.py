"""Converte as prévias da sede para JPEG (qualidade 88) e rotula as comparações com o Kenney.

python3 ferramentas/ia3d/rotular_previas_sede.py ferramentas/ia3d/previas/sede
Os PNG de entrada são removidos depois de convertidos. Comparação: Kenney à esquerda (escala usada em
SalaGuanabaraJr.cs), peça nova à direita (escala 1), mesma câmera.
"""
import sys
from pathlib import Path

from PIL import Image, ImageDraw, ImageFont

FONTE = '/usr/share/fonts/truetype/dejavu/DejaVuSans-Bold.ttf'


def rotular(im):
    d = ImageDraw.Draw(im)
    f = ImageFont.truetype(FONTE, 30)
    w, h = im.size
    for texto, x in (('Kenney (escala do jogo)', 24), ('peça nova (escala 1)', w // 2 + 24)):
        d.rectangle((x - 8, 14, x + d.textlength(texto, font=f) + 8, 58), fill=(30, 30, 30))
        d.text((x, 18), texto, font=f, fill=(255, 255, 255))
    return im


if __name__ == '__main__':
    pasta = Path(sys.argv[1])
    for png in sorted(pasta.glob('*.png')):
        im = Image.open(png).convert('RGB')
        if '_comparacao_' in png.name:
            im = rotular(im)
        im.save(png.with_suffix('.jpg'), quality=88, optimize=True)
        png.unlink()
        print('PREVIA', png.stem)
