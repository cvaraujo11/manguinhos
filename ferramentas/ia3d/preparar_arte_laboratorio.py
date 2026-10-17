"""Textura FLUX sem gradiente + arte própria do quadro e etiqueta de patrimônio."""
from pathlib import Path
import json
import random
import sys
import numpy as np
from PIL import Image, ImageDraw, ImageFilter, ImageFont
from preparar_texturas_sede import preparar

RAIZ = Path('/content')


def gerar(seed_formica):
    pasta = RAIZ/'texturas_laboratorio'; pasta.mkdir(exist_ok=True)
    fonte = RAIZ/f'ia3d/laboratorio/formica_cinza/{seed_formica}.png'
    preparar(fonte, pasta)
    (pasta/f'{seed_formica}.png').rename(pasta/'formica_cinza.png')
    rng = np.random.default_rng(17105006)
    ruido = rng.normal(0, 0.7, (1024, 1024, 1))
    a = np.clip(np.full((1024, 1024, 3), [231, 233, 226])+ruido, 0, 255).astype('uint8')
    im = Image.fromarray(a).convert('RGBA')
    vestigios = Image.new('RGBA', im.size); d = ImageDraw.Draw(vestigios)
    # Resíduo de uma aula de redes apagada, sem depender de letras produzidas por IA.
    for x, y, w, h in [(95, 150, 160, 100), (415, 125, 175, 110), (720, 155, 160, 100), (440, 470, 155, 100)]:
        d.rounded_rectangle((x, y, x+w, y+h), radius=8, outline=(28, 63, 104, 30), width=4)
    for pontos in [[(255, 200), (415, 180)], [(590, 180), (720, 205)], [(505, 235), (505, 470)]]:
        d.line(pontos, fill=(25, 55, 91, 30), width=4)
    d.ellipse((465, 325, 545, 390), outline=(32, 77, 118, 24), width=4)
    rr = random.Random(17105006)
    for _ in range(100):
        x, y = rr.randrange(55, 950), rr.randrange(90, 900)
        d.line((x, y, min(990, x+rr.randrange(20, 135)), y+rr.randrange(-8, 9)),
               fill=(35, 42, 53, rr.randrange(3, 12)), width=rr.randrange(1, 3))
    vestigios = vestigios.filter(ImageFilter.GaussianBlur(1.4))
    im = Image.alpha_composite(im, vestigios)
    # Rastro largo de apagador: diferença sutil de branco, sem sujeira exagerada.
    pano = Image.new('RGBA', im.size); p = ImageDraw.Draw(pano)
    for i in range(11):
        y = 125+i*65
        p.line((80, y, 940, y-15), fill=(248, 246, 235, 13), width=35)
    im = Image.alpha_composite(im, pano.filter(ImageFilter.GaussianBlur(5))).convert('RGB')
    im.save(pasta/'quadro.png')
    etiqueta = Image.new('RGB', (1024, 512), (208, 208, 184)); d = ImageDraw.Draw(etiqueta)
    fonte_nome = next((p for p in [Path('/usr/share/fonts/truetype/dejavu/DejaVuSans.ttf'),
                                 Path('/usr/share/fonts/truetype/liberation2/LiberationSans-Regular.ttf')] if p.exists()), None)
    font = lambda n: ImageFont.truetype(str(fonte_nome), n) if fonte_nome else ImageFont.load_default()
    d.rectangle((10, 10, 1013, 501), outline=(72, 75, 70), width=6)
    d.text((55, 35), 'COLÉGIO IMPERIAL', font=font(76), fill=(39, 43, 41))
    d.text((55, 147), 'PATRIMÔNIO  CI-0482', font=font(63), fill=(46, 48, 44))
    for i in range(110):
        x = 65+i*8
        d.line((x, 280, x, 430), fill=(46, 47, 44), width=rr.choice([1, 2, 3, 5]))
    etiqueta.resize((1024, 1024)).save(pasta/'etiqueta.png')
    print('ARTE_OK', seed_formica)


if __name__ == '__main__': gerar(int(sys.argv[1]))
