"""Compõe comparações da rodada 2, renderizadas com escala/câmera/luz idênticas por par."""
from pathlib import Path
from PIL import Image, ImageDraw, ImageFont

REPO=Path(__file__).resolve().parents[3]
ENTRADAS=REPO/'ferramentas/ia3d/entradas/rua_manguinhos'
PREVIAS=REPO/'ferramentas/ia3d/previas/rua_manguinhos'


def compor():
    ordem=['rua_arvore_calcada','rua_conjunto_bar','rua_vaso_espada','rua_touceira_mato','rua_engradados','rua_conteiner_lixo']
    largura=600;altura=480;linha=altura+36
    tela=Image.new('RGB',(largura*4,linha*3+98),(236,234,225));d=ImageDraw.Draw(tela)
    caminho_fonte=REPO/'game/fontes/AdwaitaSans-Regular.ttf'
    fonte=ImageFont.truetype(str(caminho_fonte),23);titulo=ImageFont.truetype(str(caminho_fonte),31)
    d.text((18,12),'Rua de Manguinhos / C / Rodada 1 e rodada 2',font=titulo,fill=(25,31,27))
    for j,nome in enumerate(ordem):
        y=58+(j//2)*linha;xbase=(j%2)*largura*2
        for i,lado in enumerate(('antes','depois')):
            x=xbase+i*largura
            im=Image.open(ENTRADAS/f'{nome}_rodada2_comparacao_{lado}.png').convert('RGB').resize((largura,altura),Image.Resampling.LANCZOS)
            tela.paste(im,(x,y+36));d.text((x+8,y+6),nome+' / '+lado.upper(),font=fonte,fill=(25,31,27))
    d.text((18,58+3*linha+8),'Mesma escala, câmera e luz em cada par. Versões novas: aprovação do orquestrador pendente.',font=fonte,fill=(25,31,27))
    saida=PREVIAS/'painel_C_antes_depois.png';tela.save(saida)
    print('PAINEL_C_ANTES_DEPOIS_OK',saida)


if __name__=='__main__':compor()
