"""Texturas geométricas próprias para o pavilhão; não usa fotografias de referência como textura."""
from pathlib import Path
import math
from PIL import Image, ImageDraw

saida=Path(__file__).resolve().parents[1]/'game/assets/telecentro'
saida.mkdir(parents=True,exist_ok=True)

img=Image.new('RGB',(512,512),'#D7C7A5');d=ImageDraw.Draw(img)
for cx in range(0,513,128):
    for cy in range(0,513,128):
        estrela=[(cx+math.cos(i*math.pi/8-math.pi/2)*(58 if i%2==0 else 25),cy+math.sin(i*math.pi/8-math.pi/2)*(58 if i%2==0 else 25)) for i in range(16)]
        d.polygon(estrela,fill='#356579',outline='#EFE7D1',width=3)
        d.rectangle((cx-10,cy-10,cx+10,cy+10),fill='#B96945',outline='#EEE2C4',width=2)
for i in range(0,513,8):
    d.line((i,0,i,512),fill='#B9AC91',width=1)
    d.line((0,i,512,i),fill='#B9AC91',width=1)
img.save(saida/'mosaico.png')

img=Image.new('RGB',(512,512),'#C6AE91');d=ImageDraw.Draw(img)
for linha in range(8):
    for coluna in range(-1,5):
        x=coluna*128+(64 if linha%2 else 0);y=linha*64
        tom=(168+(linha*7+coluna*3)%20,82+(linha*3+coluna*5)%17,54+(linha+coluna*2)%14)
        d.rectangle((x+3,y+3,x+125,y+61),fill=tom)
        d.line((x+4,y+60,x+124,y+60),fill='#8E4D38',width=2)
img.save(saida/'tijolo.png')
print(saida)
