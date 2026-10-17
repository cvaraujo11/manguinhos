"""Converte prévias para JPEG e monta a folha de detalhes e a legenda da escala comum."""
from pathlib import Path
import json
from PIL import Image, ImageDraw, ImageFont

PASTA = Path(__file__).resolve().parent
PREVIAS = PASTA/'previas/grafica'
NOMES = ['Balcão de atendimento', 'Multifuncional laser', 'Guilhotina de papel', 'Encadernadora', 'Plastificadora', 'Estante de resmas', 'Maquininha', 'Banqueta alta', 'Cartaz de preços', 'Samambaia']
FONT = '/usr/share/fonts/truetype/dejavu/DejaVuSans.ttf'


def font(n): return ImageFont.truetype(FONT, n)


if __name__ == '__main__':
    cfg = json.loads((PASTA/'grafica.json').read_text())['pecas']
    for p in PREVIAS.glob('*.png'):
        if p.stem == 'todas_pecas': continue
        Image.open(p).convert('RGB').save(p.with_suffix('.jpg'), quality=90, subsampling=0)
        p.unlink()
    im = Image.open(PREVIAS/'todas_pecas.png').convert('RGB')
    folha = Image.new('RGB', (2800, 1270), (246, 245, 239)); folha.paste(im, (0, 0))
    d = ImageDraw.Draw(folha)
    pos = json.loads((PREVIAS/'folha_posicoes.json').read_text())
    for i, (nome, c) in enumerate(cfg.items()):
        x = 1400+pos['centros_x_m'][nome]/pos['ortho_scale']*2800
        d.text((int(x)-10, 940), str(i+1), font=font(28), fill=(35, 40, 40))
        lx = 45+(i%4)*690; ly=1020+(i//4)*65
        d.text((lx,ly), f'{i+1}. {NOMES[i]}',font=font(25),fill=(35,40,40))
    d.text((40,20), 'MANGUINHOS · GRÁFICA RÁPIDA · peças lado a lado, mesma escala',font=font(30),fill=(35,40,40))
    folha.save(PREVIAS/'todas_pecas.jpg', quality=92, subsampling=0)
    (PREVIAS/'todas_pecas.png').unlink()
    detalhe = Image.new('RGB',(1500,2280),(246,245,239)); d=ImageDraw.Draw(detalhe)
    d.text((25,18),'Gráfica · detalhes (enquadramento individual)',font=font(29),fill=(35,40,40))
    for i,(nome,c) in enumerate(cfg.items()):
        x=(i%3)*500; y=70+(i//3)*550
        vista='alta' if nome in ['guilhotina_papel','encadernadora_espiral','plastificadora','maquininha_cartao'] else 'tres_quartos'
        mini=Image.open(PREVIAS/f'{nome}_{vista}.jpg').resize((490,490))
        detalhe.paste(mini,(x+5,y))
        d.text((x+15,y+490),NOMES[i],font=font(22),fill=(35,40,40))
        medidas=' × '.join(f'{m:.2f}'.replace('.',',') for m in c['alvo_m_LxAxP'])+' m'
        if nome=='cartaz_precos':medidas='0,42 × 0,60 m · chapa de 2 mm'
        d.text((x+15,y+518),medidas,font=font(18),fill=(70,70,65))
    detalhe.save(PREVIAS/'detalhes.jpg',quality=91,subsampling=0)
