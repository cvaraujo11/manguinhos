"""Arte própria em Pillow: preços, instruções e embalagens genéricas, sem marcas."""
from pathlib import Path
import random
from PIL import Image, ImageDraw, ImageFont

PASTA = Path('/content/texturas_grafica')
FONTES = [Path('/content/AdwaitaSans-Regular.ttf'),
    Path('/usr/share/fonts/truetype/dejavu/DejaVuSans.ttf')]
FONTES += [p/'game/fontes/AdwaitaSans-Regular.ttf' for p in Path(__file__).resolve().parents]
FONTE = next((str(p) for p in FONTES if p.exists()), None)


def fonte(n):
    assert FONTE, 'Envie game/fontes/AdwaitaSans-Regular.ttf para /content'
    return ImageFont.truetype(FONTE, n)


def criar():
    PASTA.mkdir(parents=True, exist_ok=True)
    im = Image.new('RGB', (1024, 1024), '#e9e4d1'); d = ImageDraw.Draw(im)
    d.rectangle((40, 40, 984, 984), outline='#27364b', width=7)
    d.rectangle((40, 40, 984, 220), fill='#27364b')
    d.text((512, 130), 'GRÁFICA RÁPIDA', font=fonte(71), anchor='mm', fill='white')
    for y, texto, tamanho in [(310, 'XEROX 0,25', 86), (460, 'IMPRESSÃO', 72),
                                (550, 'COLORIDA 1,50', 76), (730, 'PLASTIFICAÇÃO', 68)]:
        d.text((512, y), texto, font=fonte(tamanho), anchor='mm', fill='#233348')
    d.line((90, 640, 934, 640), fill='#9b3431', width=5)
    d.text((512, 884), 'CÓPIAS · ENCADERNAÇÃO', font=fonte(47), anchor='mm', fill='#233348')
    im.save(PASTA/'cartaz.png')
    im = Image.new('RGB', (1024, 1024), '#f4f0e3'); d=ImageDraw.Draw(im)
    d.rectangle((30,30,994,994), outline='#627166', width=12)
    d.rectangle((30,30,994,310), fill='#315947')
    d.text((512,175),'PAPEL A4',font=fonte(145),anchor='mm',fill='white')
    d.text((512,510),'500 FOLHAS',font=fonte(102),anchor='mm',fill='#315947')
    d.text((512,710),'75 g/m²',font=fonte(110),anchor='mm',fill='#315947')
    d.text((512,900),'210 × 297 mm',font=fonte(70),anchor='mm',fill='#315947')
    im.save(PASTA/'resma.png')
    im=Image.new('RGB',(1024,1024),'#dad8ca');d=ImageDraw.Draw(im)
    d.text((512,160),'CORTE / A4',font=fonte(90),anchor='mm',fill='#313837')
    for i in range(11):
        t=140+i*72
        d.line((100,t,930,t),fill='#70766f',width=2)
        d.line((100+i*76,120,100+i*76,930),fill='#70766f',width=2)
    d.rectangle((100,120,930,930),outline='#303e36',width=6)
    im.save(PASTA/'grade.png')
    im=Image.new('RGB',(1024,1024),'#edf0e2');d=ImageDraw.Draw(im)
    d.text((512,140),'VALOR',font=fonte(105),anchor='mm',fill='#233e37')
    d.text((512,470),'R$ 0,00',font=fonte(175),anchor='mm',fill='#233e37')
    d.text((512,820),'INSIRA O CARTÃO',font=fonte(70),anchor='mm',fill='#233e37')
    im.save(PASTA/'visor.png')
    im=Image.new('RGB',(1024,1024),'#c4d4b4');d=ImageDraw.Draw(im)
    for y,txt,tam in [(180,'PRONTA',160),(470,'A4 / 100%',115),(790,'CÓPIAS: 01',115)]:
        d.text((512,y),txt,font=fonte(tam),anchor='mm',fill='#263e34')
    im.save(PASTA/'visor_impressora.png')
    im=Image.new('RGB',(1024,1024),'#eee8d8');d=ImageDraw.Draw(im)
    d.text((512,200),'IMPRESSÃO',font=fonte(110),anchor='mm',fill='#4b514b')
    d.text((512,440),'A4 / 75 g',font=fonte(95),anchor='mm',fill='#4b514b')
    d.text((512,720),'FRENTE ↑',font=fonte(120),anchor='mm',fill='#4b514b')
    im.save(PASTA/'etiqueta.png')


if __name__ == '__main__':
    criar()
