"""Compõe evidências finais de B sem novos renders."""
from pathlib import Path
from PIL import Image,ImageDraw,ImageFont
P=Path(__file__).resolve().parents[1]/'previas/rua_manguinhos'


def painel():
    rows=[
      (430,[(f'rua_muro_modulo{s}_frente.png',f'Muro {n}: 764 tri visuais') for s,n in (('','A'),('_b','B'),('_c','C'),('_d','D'))]),
      (790,[('rua_muro_modulo_antes_final_1m.png','Muro a 1 m / antes'),('rua_muro_modulo_final_1m.png','Muro a 1 m / depois; mesma camera')]),
      (790,[('rua_pavimento_trecho_b_antes_final_1m.png','Calcada a 1 m / antes'),('rua_pavimento_trecho_b_final_1m.png','Calcada a 1 m / depois; mesma camera')]),
      (790,[('rua_muro_pilar_final_par_variacoes.png','Pilares A/B: manchas em posicoes diferentes'),('rua_casa_c_comercio_final_enrolar.png','Porta recolhida / vista sob o toldo')]),
      (790,[('rua_casa_c_comercio_antes_final_comercio.png','Mercadorias / antes'),('rua_casa_c_comercio_final_comercio.png','Mercadorias / depois; mesma camera')]),
      (570,[(f'rua_casa_{s}_final_frente.png',f'Casa {s}: plaqueta vazia') for s in ('a','b','c_comercio')])]
    im=Image.new('RGB',(1800,80+sum(h for h,_ in rows)),(29,30,30));d=ImageDraw.Draw(im)
    try:font=ImageFont.load_default(size=19)
    except TypeError:font=ImageFont.load_default()
    d.text((18,14),'AGENTE B / FINAL | muros: 3896 -> 764 tri visuais (-80,4%) | aprovacao pendente',font=font,fill='white')
    y=80
    for h,cells in rows:
        w=1800//len(cells)
        for i,(arq,rotulo) in enumerate(cells):
            p=Image.open(P/arq).convert('RGB');p.thumbnail((w-12,h-44))
            im.paste(p,(i*w+(w-p.width)//2,y+36+(h-44-p.height)//2));d.text((i*w+10,y+7),rotulo,font=font,fill=(238,231,217))
        y+=h
    im.save(P/'painel_B_final.png');print('PAINEL_B_FINAL',im.size)


if __name__=='__main__':painel()
