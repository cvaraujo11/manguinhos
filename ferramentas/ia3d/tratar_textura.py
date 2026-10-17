"""Correções cromáticas explícitas; preserva a resolução e não quantiza."""
from PIL import Image, ImageOps
import sys
import numpy as np

if __name__=='__main__':
    imagem=Image.open(sys.argv[1]).convert('RGB')
    if sys.argv[3]=='marinho':
        luminosidade=ImageOps.autocontrast(imagem.convert('L'),cutoff=1)
        imagem=ImageOps.colorize(luminosidade,black='#0e1626',mid='#2f4a7a',
            white='#627ea4',midpoint=150)
    elif sys.argv[3]=='uniforme':
        imagem=Image.new('RGB',imagem.size,sys.argv[4])
    elif sys.argv[3]=='led':
        pixels=np.asarray(imagem,dtype=np.float32)
        maior=pixels.max(axis=2)
        menor=pixels.min(axis=2)
        mascara=((maior-menor)/np.maximum(maior,1)>0.35)&(maior>10)
        escala=np.maximum(maior,125)/np.maximum(maior,1)
        pixels[mascara]*=escala[mascara,None]
        imagem=Image.fromarray(np.clip(pixels,0,255).astype(np.uint8))
    else:
        raise ValueError('Correção cromática desconhecida')
    imagem.save(sys.argv[2])
