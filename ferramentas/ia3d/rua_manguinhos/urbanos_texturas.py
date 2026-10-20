"""Texturas autorais 1024; preserva a referência FLUX já recebida, sem rede."""
from pathlib import Path
import math
import numpy as np
from PIL import Image, ImageDraw, ImageFilter

PASTA = Path(__file__).resolve().parents[1] / 'entradas/rua_manguinhos'


def ramo():
    rng = np.random.default_rng(20102603)
    n = 1024
    fundo = Image.new('RGBA', (n, n), (52, 74, 25, 0))
    mapa_normal=np.zeros((n,n,4),dtype=np.uint8);mapa_normal[:,:,:]=(128,128,255,0)
    desenho = ImageDraw.Draw(fundo)
    desenho.line([(510, 980), (494, 750), (535, 475), (490, 120)], fill=(91, 93, 39, 255), width=9)
    for i in range(12):
        lado = -1 if i % 2 else 1
        y = 880-i*63
        origem = np.array([510+13*math.sin(y/160), y])
        ponta = origem + np.array([lado*rng.uniform(210, 360), -rng.uniform(90, 175)])
        vetor = ponta-origem
        comprimento = np.linalg.norm(vetor)
        eixo = vetor/comprimento
        normal = np.array([-eixo[1], eixo[0]])
        yy, xx = np.mgrid[:n, :n]
        vx, vy = xx-origem[0], yy-origem[1]
        t = (vx*eixo[0]+vy*eixo[1])/comprimento
        s = (vx*normal[0]+vy*normal[1])/comprimento
        perfil = .22*np.maximum(0, np.sin(np.clip(t, 0, 1)*np.pi))**.80
        mascara = (t > 0) & (t < 1) & (abs(s) < perfil)
        grao = rng.normal(0, 1.6, (n, n))
        luz = (s/np.maximum(perfil, .001))*9+np.sin(t*8)*3+grao
        nervura = np.exp(-abs(s)*160)*13
        veias = (np.cos((t*16-abs(s)*11)*np.pi*2) > .965)*2.8
        cor = np.zeros((n, n, 4), dtype=np.uint8)
        base = np.array([76, 104, 37])+rng.integers(-8, 9, 3)
        for k in range(3):
            cor[:, :, k] = np.clip(base[k]+luz+nervura+veias, 0, 255)
        cor[:, :, 3] = mascara.astype(np.uint8)*255
        fundo.alpha_composite(Image.fromarray(cor))
        dobra=np.clip(s/np.maximum(perfil,.001),-1,1)*.42
        nx=normal[0]*dobra+eixo[0]*(t-.5)*.09
        ny=-normal[1]*dobra-eixo[1]*(t-.5)*.09
        nz=np.ones_like(nx)
        normal_folha=np.stack((nx,ny,nz),axis=-1)
        normal_folha/=np.linalg.norm(normal_folha,axis=-1,keepdims=True)
        mapa_normal[mascara,:3]=np.uint8((normal_folha[mascara]*.5+.5)*255)
        mapa_normal[mascara,3]=255
    # Folha terminal evita uma ponta artificialmente vazia no cartão.
    atlas = Image.new('RGBA',(1024,1024),(52,74,25,0))
    atlas_normal=Image.new('RGB',(1024,1024),(128,128,255))
    for i,tom in enumerate(((1,1,1),(.86,.94,.82),(1.08,1.03,.83),(.95,1.02,.91))):
        mini=fundo.resize((512,512),Image.Resampling.LANCZOS)
        if i%2:mini=mini.transpose(Image.Transpose.FLIP_LEFT_RIGHT)
        a=np.asarray(mini).copy()
        a[:,:,:3]=np.uint8(np.clip(a[:,:,:3].astype(float)*np.array(tom),0,255))
        atlas.paste(Image.fromarray(a),((i%2)*512,(i//2)*512))
        normal_mini=Image.fromarray(mapa_normal[:,:,:3]).resize((512,512),Image.Resampling.LANCZOS)
        if i%2:
            normal_mini=normal_mini.transpose(Image.Transpose.FLIP_LEFT_RIGHT)
            nn=np.asarray(normal_mini).copy();nn[:,:,0]=255-nn[:,:,0];normal_mini=Image.fromarray(nn)
        atlas_normal.paste(normal_mini,((i%2)*512,(i//2)*512))
    atlas.save(PASTA/'rua_arvore_calcada_ramo_albedo.png')
    atlas_normal.save(PASTA/'rua_arvore_calcada_ramo_normal.png')


def espada():
    original = Image.open(PASTA/'rua_vaso_espada_flux_tentativa1_s19102601.png').convert('RGB')
    # Faixa central da folha frontal: retificação preserva as listras reais da candidata.
    recorte = np.asarray(original.crop((503, 210, 535, 420)).resize((880, 512), Image.Resampling.LANCZOS)).copy()
    recorte = np.concatenate((recorte,recorte),axis=0)
    rgba = np.ones((1024, 1024, 4), dtype=np.uint8)*255
    rgba[:, :, :3] = (154, 164, 65)
    rgba[:, 72:952, :3] = recorte
    # Nervura marginal estreita, sem recortar o contorno da geometria.
    rgba[:, 60:72, :3] = (98, 119, 41)
    rgba[:, 952:964, :3] = (98, 119, 41)
    Image.fromarray(rgba[::-1].copy()).save(PASTA/'rua_vaso_espada_folha_albedo.png')


def casca_e_mato():
    rng = np.random.default_rng(20102604)
    n = 1024
    yy, xx = np.mgrid[:n, :n]
    grande = np.asarray(Image.fromarray(rng.integers(0, 255, (24, 48), dtype=np.uint8)).resize((n, n), Image.Resampling.BICUBIC), dtype=float)/255
    fissuras=Image.new('L',(n,n),0);d=ImageDraw.Draw(fissuras)
    caminhos=[]
    for i in range(38):
        x=float(i*n/38+rng.uniform(-12,12));pontos=[]
        for y in range(-30,n+35,32):
            x+=rng.uniform(-9,9);pontos.append((int(x),y))
        caminhos.append(pontos);d.line(pontos,fill=int(rng.integers(175,255)),width=int(rng.integers(2,6)))
    for i in range(110):
        x=int(rng.integers(0,n));y=int(rng.integers(0,n))
        d.line([(x,y),(x+int(rng.integers(12,30)),y+int(rng.integers(-8,9)))],fill=190,width=2)
    f=np.asarray(fissuras.filter(ImageFilter.GaussianBlur(.9)),dtype=float)/255
    h=np.clip(.55+grande*.22-f*.44+rng.normal(0,.013,(n,n)),0,1)
    rgb=np.clip(np.array([66,58,46])[None,None,:]+((grande-.5)*33-f*40+rng.normal(0,2,(n,n)))[:,:,None],0,255).astype(np.uint8)
    Image.fromarray(rgb).save(PASTA/'rua_arvore_calcada_casca_albedo.png')
    dy,dx=np.gradient(h);normais=np.stack((-dx*7,-dy*7,np.ones_like(h)),axis=-1)
    normais/=np.linalg.norm(normais,axis=-1,keepdims=True)
    Image.fromarray(np.uint8((normais*.5+.5)*255)).save(PASTA/'rua_arvore_calcada_casca_normal.png')
    cor = np.empty((n,n,3), dtype=np.uint8)
    base = (np.sin(xx*.17)*5+np.sin(xx*.043)*9+rng.normal(0, 2, (n,n)))
    for k,b in enumerate((68,91,32)):
        cor[:,:,k] = np.uint8(np.clip(b+base+(yy/n)*13,0,255))
    Image.fromarray(cor).save(PASTA/'rua_touceira_mato_folha_albedo.png')
    seca=np.empty_like(cor)
    for k,b in enumerate((153,127,66)):seca[:,:,k]=np.uint8(np.clip(b+base*.8+(yy/n)*15,0,255))
    Image.fromarray(seca).save(PASTA/'rua_touceira_mato_seco_albedo.png')


if __name__ == '__main__':
    PASTA.mkdir(parents=True, exist_ok=True)
    ramo()
    espada()
    casca_e_mato()
    rng=np.random.default_rng(20102622)
    pixels=np.ones((1024,1024,3))*np.array([91,43,13])
    pixels+=rng.normal(0,.7,(1024,1024,1))
    Image.fromarray(np.uint8(np.clip(pixels,0,255))).save(PASTA/'rua_engradados_vidro_marrom_albedo.png')
    print('TEXTURAS_C_OK: ramo alfa, casca albedo/normal, folha FLUX retificada e mato; 1024 px')
