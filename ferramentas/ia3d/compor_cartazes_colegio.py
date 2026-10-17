"""Composição própria em Pillow; nomes editáveis sem voltar ao FLUX.
Na VM: --raiz /content; local: --raiz /tmp/ia3d-colegio-bruto.
"""
import argparse,json,math,random
from pathlib import Path
from PIL import Image,ImageDraw,ImageFont,ImageFilter,ImageEnhance
import numpy as np


def fonte(p,t):
    for f in [p/'AdwaitaSans-Regular.ttf',Path('/usr/share/fonts/truetype/dejavu/DejaVuSansCondensed-Bold.ttf')]:
        if f.exists():return ImageFont.truetype(str(f),t)
    raise FileNotFoundError('Fonte livre não encontrada')


def central(d,s,y,w,t,cor,p):
    f=fonte(p,t)
    while d.textlength(s,font=f)>w*.9:t-=1;f=fonte(p,t)
    d.text(((w-d.textlength(s,font=f))/2,y),s,font=f,fill=cor,stroke_width=1)


def quebrar_nome(nome):
    palavras=nome.upper().split()
    if len(palavras)<2:return [nome.upper()]
    i=min(range(1,len(palavras)),key=lambda i:max(len(' '.join(palavras[:i])),len(' '.join(palavras[i:]))))
    return [' '.join(palavras[:i]),' '.join(palavras[i:])]


def compor(p,so_escola=False):
    cfg=json.loads((p/'colegio.json').read_text());nomes=json.loads((p/'nomes_ficticios.json').read_text())
    saida=p/'texturas_colegio';saida.mkdir(exist_ok=True,parents=True)
    for n,entrada in ([] if so_escola else cfg['flux'].items()):
        seed=entrada['escolha']['seed']
        im=Image.open(p/'ia3d/colegio'/n/f'{seed}.png').convert('RGB')
        if n.startswith('poster'):
            w,h=1434,2048
            if n.endswith('punk'):
                # Reservar a área editorial antes de encaixar a arte: o punho
                # não pode ser cortado pela faixa do título.
                original=im;fator=(h-390-225)/original.height
                arte=original.resize((round(original.width*fator),h-390-225),Image.Resampling.LANCZOS)
                im=Image.new('RGB',(w,h),original.getpixel((0,0)))
                im.paste(arte,((w-arte.width)//2,390))
            else:im=im.resize((w,h),Image.Resampling.LANCZOS)
            d=ImageDraw.Draw(im);reggae=n.endswith('reggae')
            fundo=(237,219,152) if reggae else (24,29,30);tinta=(20,78,46) if reggae else (244,218,180)
            d.rectangle((0,0,w,390),fill=fundo);d.rectangle((0,h-225,w,h),fill=fundo)
            for i,linha in enumerate(quebrar_nome(nomes[n]['nome'])):central(d,linha,30+i*160,w,156,tinta,p)
            central(d,nomes[n]['genero'],h-203,w,62,tinta,p)
            central(d,nomes[n]['evento'],h-102,w,58,tinta,p)
            # Vincos localizados e fita; permanecem na textura ao renomear.
            d.line([(w-175,h-1),(w-1,h-175)],fill=(178,163,125),width=5)
            d.line([(w-165,h-1),(w-1,h-165)],fill=(246,234,202),width=3)
            overlay=Image.new('RGBA',im.size);od=ImageDraw.Draw(overlay)
            for x in [70,w-240]:
                od.polygon([(x,17),(x+170,22),(x+165,90),(x-5,85)],fill=(210,190,124,116))
                od.line([(x+12,35),(x+150,39)],fill=(255,248,208,90),width=2)
            im=Image.alpha_composite(im.convert('RGBA'),overlay).convert('RGB')
        else:
            w,h=2048,1436;im=im.resize((w,h),Image.Resampling.LANCZOS)
            im=Image.blend(Image.new('RGB',im.size,(123,191,221)),im,.58)
            d=ImageDraw.Draw(im)
            # Emblema próprio: mosaico hexagonal com três arcos de rio; sem estrela,
            # monograma, bola, escudo heráldico ou desenho de clube existente.
            cx,cy=w//2,h//2;hexag=[(cx+int(310*math.cos(a*math.pi/3)),cy+int(310*math.sin(a*math.pi/3))) for a in range(6)]
            d.polygon(hexag,fill=(242,242,222),outline=(39,113,153),width=15)
            for k in range(3):d.arc((cx-220,cy-185+k*75,cx+220,cy+110+k*75),0,180,fill=(54,145,186),width=23)
            central(d,quebrar_nome(nomes[n]['nome'])[0],62,w,102,(20,73,106),p)
            central(d,quebrar_nome(nomes[n]['nome'])[1],h-238,w,164,(20,73,106),p)
            d.rectangle((24,24,w-25,h-25),outline=(225,231,220),width=6)
        rng=np.random.default_rng(17107100)
        a=np.asarray(im).astype(np.float32);a+=rng.normal(0,1.4,a.shape[:2])[...,None]
        Image.fromarray(np.clip(a,0,255).astype('uint8')).save(saida/f'{n}.png')
    # Veios de madeira próprios, sem fotografia nem IA.
    rng=np.random.default_rng(17107101);y,x=np.mgrid[:1024,:1024]
    v=1.8*(np.sin(x*.032+np.sin(y*.007)*.9)+.5*np.sin(x*.009+y*.002))
    v+=.7*np.sin(x*.44+np.sin(y*.009)*3)+rng.normal(0,.35,(1024,1024))
    a=np.stack([72+v*2.0,44+v*1.3,26+v*.8],axis=-1)
    tex=p/'texturas_laboratorio';tex.mkdir(exist_ok=True)
    Image.fromarray(np.uint8(np.clip(a,0,255))).save(tex/'madeira_colegio.png')
    # Fórmica bege: riscos curtos e localizados, sem inscrições.
    im=Image.new('RGB',(1024,1024),(211,199,169));d=ImageDraw.Draw(im)
    rr=random.Random(17107103)
    for _ in range(36):
        x,y=rr.randrange(80,940),rr.randrange(80,940)
        dx,dy=rr.randrange(8,62),rr.randrange(-14,15)
        d.line((x,y,x+dx,y+dy),fill=rr.choice([(168,156,127),(188,176,147),(229,219,193)]),width=rr.choice([1,2,2]))
    im.save(tex/'formica_colegio.png')
    # Giz apagado: fantasmas de conteúdo e passadas largas de apagador.
    im=Image.new('RGB',(2048,1024),(30,69,53));d=ImageDraw.Draw(im)
    rr=random.Random(17107102)
    for j in range(65):
        x=rr.randrange(50,1930);y=rr.randrange(50,960)
        d.line((x,y,min(2010,x+rr.randrange(50,210)),y+rr.randrange(-14,14)),fill=(42+rr.randrange(18),81+rr.randrange(15),65+rr.randrange(16)),width=rr.randrange(4,23))
    im=im.filter(ImageFilter.GaussianBlur(9));d=ImageDraw.Draw(im)
    for s,x,y in [('Colégio Imperial',110,75),('REDES · LABORATÓRIO',110,160),('IP → máscara → gateway',190,365),('Aula prática',1360,770)]:d.text((x,y),s,font=fonte(p,51),fill=(90,113,94))
    im=Image.blend(im,im.filter(ImageFilter.GaussianBlur(3)),.6)
    im.save(saida/'quadro.png')
    # Painel 8 × 4 azulejos: 150 mm, padrão geométrico criado aqui.
    im=Image.new('RGB',(1024,512),(207,205,189));d=ImageDraw.Draw(im)
    for j in range(4):
        for i in range(8):
            x,y=i*128,j*128;d.rectangle((x+2,y+2,x+125,y+125),fill=(229,230,215))
            cor=(41,99,142);d.polygon([(x+64,y+22),(x+106,y+64),(x+64,y+106),(x+22,y+64)],outline=cor,width=6)
            d.ellipse((x+52,y+52,x+76,y+76),fill=cor)
            for yy in [10,115]:d.line((x+8,y+yy,x+119,y+yy),fill=(97,142,170),width=3)
            if (i,j) in [(2,2),(7,0)]:d.line([(x+100,y+3),(x+91,y+43),(x+101,y+65)],fill=(157,163,154),width=1)
    im.save(saida/'azulejo.png')
    im=Image.new('RGB',(512,160),(214,208,180));d=ImageDraw.Draw(im)
    central(d,'PATRIMÔNIO',12,512,39,(40,45,44),p);central(d,'COLÉGIO IMPERIAL · 00482',77,512,27,(40,45,44),p);im.save(saida/'etiqueta.png')
    print('COMPOSICAO_COLEGIO_OK',flush=True)

if __name__=='__main__':
    ap=argparse.ArgumentParser();ap.add_argument('--raiz',type=Path,default=Path('/content'));ap.add_argument('--so-escola',action='store_true');a=ap.parse_args();compor(a.raiz,a.so_escola)
