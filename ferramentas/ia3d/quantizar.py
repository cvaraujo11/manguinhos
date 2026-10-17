"""Quantiza uma textura para até 12 cores, sem dithering e sem alterar resolução."""
import sys
from PIL import Image, ImageFilter
import numpy as np

if __name__ == '__main__':
    imagem = Image.open(sys.argv[1]).convert('RGB')
    acentos='--acentos' in sys.argv[3:]
    if len(sys.argv)>3 and not acentos:
        # Correção artística opcional para material monocolor conhecido.
        imagem = Image.new('RGB',imagem.size,sys.argv[3])
    # Filtro mediano reduz ruído de textura antes de construir a paleta.
    if acentos:
        pixels=np.asarray(imagem)
        maior=pixels.max(axis=2).astype(float)
        menor=pixels.min(axis=2).astype(float)
        vivos=pixels[((maior-menor)/np.maximum(maior,1)>0.35)&(maior>25)]
        if len(vivos):
            base=imagem.quantize(colors=9,method=Image.Quantize.MEDIANCUT,dither=Image.Dither.NONE)
            destaque=Image.fromarray(vivos.reshape(-1,1,3)).quantize(colors=3,method=Image.Quantize.MEDIANCUT,dither=Image.Dither.NONE)
            paleta=Image.new('P',(1,1))
            cores=base.getpalette()[:27]+destaque.getpalette()[:9]
            paleta.putpalette(cores+cores[:3]*(256-len(cores)//3))
            imagem=imagem.quantize(palette=paleta,dither=Image.Dither.NONE).convert('RGB')
        else:
            imagem=imagem.quantize(colors=12,method=Image.Quantize.MEDIANCUT,dither=Image.Dither.NONE).convert('RGB')
    else:
        imagem=imagem.filter(ImageFilter.MedianFilter(3)).quantize(colors=12,
            method=Image.Quantize.MEDIANCUT,dither=Image.Dither.NONE).convert('RGB')
    assert len(imagem.getcolors(13) or []) in range(1,13)
    imagem.save(sys.argv[2])
