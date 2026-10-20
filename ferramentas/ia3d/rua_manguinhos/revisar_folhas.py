"""Folhas E com prévias existentes e comparações sem retocar os assets."""
import json
from pathlib import Path

import numpy as np
from PIL import Image, ImageDraw, ImageFont, ImageOps

RAIZ = Path(__file__).resolve().parents[3]
SAIDA = RAIZ/'docs/rua_manguinhos/qualidade'
FONT = ImageFont.truetype('/usr/share/fonts/truetype/dejavu/DejaVuSans.ttf', 19)


def folha(arquivos, destino, colunas=3, largura=500, altura=350):
    linhas = (len(arquivos)+colunas-1)//colunas
    img = Image.new('RGB', (colunas*largura, linhas*altura), '#20262c')
    d = ImageDraw.Draw(img)
    for i, (nome, arq) in enumerate(arquivos):
        x, y = i%colunas*largura, i//colunas*altura
        if arq.exists():
            thumb = ImageOps.contain(Image.open(arq).convert('RGB'), (largura-8, altura-40))
            img.paste(thumb, (x+(largura-thumb.width)//2,y+35+(altura-40-thumb.height)//2))
        d.text((x+6,y+6), nome, font=FONT, fill='white')
    img.save(destino)


def main():
    pasta = RAIZ/'ferramentas/ia3d/previas/rua_manguinhos'
    for agente in 'BC':
        assets = json.loads((RAIZ/f'ferramentas/ia3d/rua_manguinhos/manifesto_{agente}.json').read_text())['assets']
        for pagina in range(0, len(assets), 5):
            arquivos = [(a['id'].removeprefix('rua_')+' / '+vista, pasta/(a['id']+'_'+vista+'.png'))
                        for a in assets[pagina:pagina+5] for vista in ['frente','tres_quartos','close']]
            folha(arquivos,SAIDA/f'folha_{agente}_{pagina//5+1}.png')
    arquivos = [(p.stem, p) for p in sorted((SAIDA/'capturas_padrao').glob('*.png'))]
    folha(arquivos, SAIDA/'folha_cena.png', colunas=2, largura=800, altura=490)
    diffs = []
    for a in (SAIDA/'capturas').glob('*.png'):
        b=SAIDA/'capturas_padrao'/a.name
        if b.exists():
            aa,bb=np.array(Image.open(a)).astype(float),np.array(Image.open(b)).astype(float)
            diffs.append(dict(camera=a.stem, diferenca_absoluta_media=float(np.abs(aa-bb).mean()),
                              porcentagem_pixels_diferentes=float(np.any(aa!=bb,axis=2).mean()*100)))
    (SAIDA/'comparacao_agrupamento.json').write_text(json.dumps(diffs,indent=2)+'\n')
    folha([('Base da casa fornecida / 1280x720',Path.home()/'rua_poc/teste/godot/casa00000029.png'),
           ('Rua / câmera comercio / 1920x1080',SAIDA/'capturas_padrao/comercio.png')],
          SAIDA/'comparacao_casa_rua.png',colunas=2,largura=800,altura=490)
    recortes = [
        ('repeticao', 'Muro: recorte de reboco recorrente', 'olhos', (1000,420,1920,1050)),
        ('numeracao', '134 no predio / 25 no portao', 'olhos', (0,400,530,720)),
        ('colina', 'Castelo: pedestal e copas geometricas', 'horizonte', (765,465,1085,675)),
        ('transicao', 'Fim do material detalhado da pista', 'horizonte', (640,690,1150,900)),
    ]
    arquivos=[]
    for nome, titulo, origem, caixa in recortes:
        destino=SAIDA/f'recorte_{nome}.png'
        if nome == 'numeracao':
            pares = [
                ('Predio / camera comercio', Image.open(SAIDA/'capturas_padrao/comercio.png').crop((300,430,495,680))),
                ('Portao / camera olhos', Image.open(SAIDA/'capturas_padrao/olhos.png').crop((40,475,350,685))),
            ]
            par = Image.new('RGB',(760,440),'#20262c')
            d = ImageDraw.Draw(par)
            for j,(legenda,recorte) in enumerate(pares):
                d.text((j*380+6,6),legenda,font=FONT,fill='white')
                thumb=ImageOps.contain(recorte,(370,400))
                par.paste(thumb,(j*380+(380-thumb.width)//2,35))
            par.save(destino)
        else:
            Image.open(SAIDA/'capturas_padrao'/f'{origem}.png').crop(caixa).save(destino)
        arquivos.append((titulo,destino))
    folha(arquivos,SAIDA/'folha_pendencias.png',colunas=2,largura=800,altura=550)
    if (SAIDA/'extras').exists():
        folha([(p.stem,p) for p in sorted((SAIDA/'extras').glob('*.png'))],
              SAIDA/'folha_extras.png',colunas=3,largura=600,altura=390)


if __name__ == '__main__':
    main()
