"""Prepara as texturas do FLUX para o bake: recorte, remoção do gradiente de iluminação e emenda sem costura.

python3 ferramentas/ia3d/preparar_texturas_sede.py ENTRADA_DIR SAIDA_DIR
Cada PNG vira 1024 x 1024 repetível (mistura com a própria imagem deslocada de meia largura).
"""
import sys
from pathlib import Path

import numpy as np
from PIL import Image, ImageFilter

# Recorte (esquerda, topo, direita, base) em fração; evita parafusos, bordas e vincos que apareceriam repetidos.
RECORTES = {
    'aco_cinza': (0.18, 0.1, 0.82, 0.72),
    'papelao': (0.02, 0.02, 0.46, 0.46),
}


def achatar(a, raio):
    """Divide pela média desfocada: tira o brilho que varia suavemente (vinheta, luz de estúdio)."""
    im = Image.fromarray(np.clip(a, 0, 255).astype(np.uint8))
    desfoque = np.asarray(im.filter(ImageFilter.GaussianBlur(raio)), dtype=np.float32) + 1.0
    return np.clip(a * (a.mean(axis=(0, 1)) / desfoque), 0, 255)


def repetivel(a):
    h, w = a.shape[:2]
    mx = np.sin(np.pi * (np.arange(w) + 0.5) / w)[None, :, None]
    b = a * mx + np.roll(a, w // 2, axis=1) * (1 - mx)
    my = np.sin(np.pi * (np.arange(h) + 0.5) / h)[:, None, None]
    return b * my + np.roll(b, h // 2, axis=0) * (1 - my)


def preparar(origem, destino):
    nome = origem.stem
    im = Image.open(origem).convert('RGB')
    w, h = im.size
    if nome in RECORTES:
        l, t, r, b = RECORTES[nome]
        im = im.crop((int(l * w), int(t * h), int(r * w), int(b * h)))
    im = im.resize((1024, 1024), Image.LANCZOS)
    a = achatar(np.asarray(im, dtype=np.float32), 120)
    Image.fromarray(np.clip(repetivel(a), 0, 255).astype(np.uint8)).save(destino / f'{nome}.png')


if __name__ == '__main__':
    entrada, saida = Path(sys.argv[1]), Path(sys.argv[2])
    saida.mkdir(parents=True, exist_ok=True)
    for arq in sorted(entrada.glob('*.png')):
        preparar(arq, saida)
        print('TEXTURA', arq.stem)
