"""Acrescenta rótulos às folhas preservando a escala dos objetos renderizados."""
import json
from pathlib import Path
from PIL import Image,ImageDraw,ImageFont
P=Path(__file__).resolve().parent/'previas/colegio'
F='/usr/share/fonts/truetype/dejavu/DejaVuSansCondensed-Bold.ttf'
font=ImageFont.truetype(F,25)
meta=json.loads((P/'folha_posicoes.json').read_text());c=meta['camera']
im=Image.open(P/'todas_pecas_mesma_escala.png').convert('RGB');d=ImageDraw.Draw(im)
for n,pos in meta['posicoes'].items():
    px=(pos['x_m']-c['centro_x_m'])*c['largura_px']/c['ortho_scale_m']+im.width/2
    py=im.height/2-(pos['base_y_m']-c['centro_y_m'])*c['largura_px']/c['ortho_scale_m']+25
    label=n.replace('_',' ');label+=' (referência)' if n=='gabinete_preto_antigo' else ''
    if n=='gabinete_preto_antigo':label='gabinete lab. · referência'
    w=d.textlength(label,font=font);d.rectangle((px-w/2-8,py-3,px+w/2+8,py+33),fill=(237,237,231));d.text((px-w/2,py),label,font=font,fill=(24,42,46))
d.text((30,25),'COLÉGIO IMPERIAL · 10 PEÇAS + GABINETE DO LABORATÓRIO · ESCALA COMUM EM METROS',font=font,fill=(24,42,46))
im.save(P/'todas_pecas_mesma_escala_rotulada.jpg',quality=95)
for n in ['poster_banda_reggae','poster_banda_punk','bandeira_clube']:
    im=Image.open(P/f'comparacao_{n}.png').convert('RGB');novo=Image.new('RGB',(im.width,im.height+65),(237,237,231));novo.paste(im,(0,65));d=ImageDraw.Draw(novo)
    d.text((40,18),'ANTIGO · referência restrita',font=font,fill=(24,42,46));d.text((im.width//2+40,18),'NOVO · próprio, nome fictício',font=font,fill=(24,42,46));novo.save(P/f'comparacao_{n}_rotulada.jpg',quality=95)
print('PREVIAS_ROTULADAS_OK')
