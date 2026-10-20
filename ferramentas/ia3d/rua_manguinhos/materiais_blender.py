"""Materiais próprios CC0: seis conjuntos PBR periódicos, sem imagens externas.

Chamado por arquitetura_blender.py. Coordenadas físicas das texturas em ESCALAS.
PNG normal em OpenGL (+Y); ORM: oclusão, rugosidade, metalicidade.
"""
from pathlib import Path
import math
import time
import datetime as dt
import struct
import zlib
import bpy
import numpy as np

ESCALAS = {'alvenaria_bloco':3.60, 'reboco_pintado':2., 'concreto':2.,
           'metal_pintado':1., 'asfalto':4., 'ceramica_fachada':1.2}
MEDICOES={}

CORES = {'alvenaria_bloco':(.710,.396,.247), 'reboco_pintado':(.71,.66,.53),
         'concreto':(.52,.52,.48), 'metal_pintado':(.19,.37,.28),
         'asfalto':(.145,.153,.155), 'ceramica_fachada':(.66,.72,.66)}


def salvar_png(caminho, pixels):
    """Escrita sem transformação de cor: arrays em sRGB ou dados lineares."""
    p = np.uint8(np.clip(pixels,0,1)*255+.5)
    h,w,c = p.shape
    def bloco(tipo,dados):
        return struct.pack('>I',len(dados))+tipo+dados+struct.pack('>I',zlib.crc32(tipo+dados)&0xffffffff)
    bruto = b''.join(b'\0'+linha.tobytes() for linha in p[::-1])
    caminho.write_bytes(b'\x89PNG\r\n\x1a\n'+bloco(b'IHDR',struct.pack('>IIBBBBB',w,h,8,2 if c==3 else 6,0,0,0))+bloco(b'IDAT',zlib.compress(bruto,6))+bloco(b'IEND',b''))


def ruido_periodico(n,rng,faixa=(1,9),ondas=20):
    yy,xx=np.mgrid[:n,:n].astype(np.float32)/n
    campo=np.zeros((n,n),np.float32)
    for _ in range(ondas):
        a,b=rng.integers(-faixa[1],faixa[1]+1,size=2)
        if abs(a)+abs(b)<faixa[0]: a=faixa[0]
        campo+=np.cos(2*math.pi*(xx*a+yy*b)+rng.uniform(0,math.tau))/math.sqrt(ondas)
    return campo


def gerar_conjuntos(pasta,refazer=False):
    pasta=Path(pasta); pasta.mkdir(parents=True,exist_ok=True)
    for indice,chave in enumerate(ESCALAS):
        nomes=[pasta/f'rua_{chave}_{tipo}.png' for tipo in ('albedo','normal','orm')]
        if all(p.exists() for p in nomes) and not refazer: continue
        inicio=dt.datetime.now(dt.timezone.utc).isoformat();relogio=time.monotonic()
        n=1024; rng=np.random.default_rng(20102026+indice)
        yy,xx=np.mgrid[:n,:n].astype(np.float32)/n
        nuvem=ruido_periodico(n,rng)
        fino=rng.normal(0,1,(n,n)).astype(np.float32)
        cor=np.broadcast_to(np.array(CORES[chave]),(n,n,3)).copy()
        cor*=np.clip(1+nuvem[:,:,None]*.028+fino[:,:,None]*.018,.70,1.2)
        altura=fino*.00015; rug=np.ones((n,n),np.float32)*.82
        if chave=='alvenaria_bloco':
            # Argamassa nominal de 1 cm com transbordo irregular na face.
            linha=(yy*18).astype(int);u=(xx*12+(linha%2)*.5)%1;v=yy*18%1
            col=((xx*12+(linha%2)*.5).astype(int))%12
            irregular=.0030*nuvem+.0009*fino
            junta=np.minimum(np.minimum(u,1-u)*.30,np.minimum(v,1-v)*.20)+irregular
            tijolo=np.clip((junta-.0085)/.005,0,1)
            paleta=np.linspace(.88,1.12,216);rng.shuffle(paleta);paleta=paleta.reshape(18,12)
            queimado=rng.random((18,12))<.10
            paleta*=np.where(queimado,rng.uniform(.70,.79,(18,12)),1)
            tons=rng.uniform(-.018,.018,(18,12,3))
            cor=np.broadcast_to(np.array(CORES[chave]),(n,n,3)).copy()
            cor*=paleta[linha%18,col,None];cor+=tons[linha%18,col]
            # Barro envelhecido: mistura mineral cinza reduz o laranja sob sol quente.
            cinza=np.sum(cor*np.array((.2126,.7152,.0722)),axis=2)
            cor=cor*.73+cinza[:,:,None]*.27
            cor*=.92*(1+nuvem[:,:,None]*.030+fino[:,:,None]*.018)
            mortar=np.array((.37,.385,.365))*(1+nuvem[:,:,None]*.07+fino[:,:,None]*.025)
            centro=rng.uniform(.15,.85,(18,12));esp=rng.uniform(.014,.055,(18,12));compr=rng.uniform(.18,.85,(18,12))
            derrame=np.exp(-((u-centro[linha%18,col])/esp[linha%18,col])**2)*np.clip((compr[linha%18,col]-(1-v))/compr[linha%18,col],0,1)
            derrame*=((linha*13+col*17)%7==0)
            argamassa=np.maximum(1-tijolo,derrame*.95)
            cor=cor*(1-argamassa[:,:,None])+mortar*argamassa[:,:,None]
            lascado=((linha*19+col*7)%13==0)
            lasca=np.clip((.12**2-((u-.93)**2+(v-.12)**2)+nuvem*.002)*140,0,1)*lascado
            cor*=1-lasca[:,:,None]*.58
            ranhura=(np.cos(xx*2*math.pi*300)>.55)*.0006
            altura+=tijolo*.014+ranhura*tijolo+nuvem*.00055-lasca*.012+derrame*.005
            rug=.88+.09*argamassa+fino*.016
        elif chave=='reboco_pintado':
            microporos=(fino<-1.5)
            cor*=1-microporos[:,:,None]*.07
            altura+=nuvem*.000035+microporos*-.0006
            rug=.86+nuvem*.035+fino*.02
        elif chave=='concreto':
            graos=(fino>1.4)
            cor*=1+graos[:,:,None]*.12+nuvem[:,:,None]*.035
            altura+=graos*.0005+nuvem*.00004
            rug=.89+nuvem*.025
        elif chave=='metal_pintado':
            ferrugem=np.clip((nuvem-1.0)*.5,0,.8)*(fino>.1)
            cor=cor*(1-ferrugem[:,:,None])+np.array((.34,.17,.075))*ferrugem[:,:,None]
            altura+=ferrugem*.0007
            rug=.59+nuvem*.07+ferrugem*.28
        elif chave=='asfalto':
            # Pedras em posições aleatórias, com repetição periódica só na borda.
            pedra=np.zeros((n,n),np.float32);tons=np.zeros_like(pedra)
            for _ in range(14500):
                cx,cy=rng.uniform(0,n,2);raio=rng.uniform(1.2,4.2);aspecto=rng.uniform(.60,1.15)
                ix=np.arange(math.floor(cx-raio-1),math.ceil(cx+raio+1));iy=np.arange(math.floor(cy-raio-1),math.ceil(cy+raio+1))
                dx=(ix[None,:]-cx)/raio;dy=(iy[:,None]-cy)/(raio*aspecto)
                perfil=np.clip((1-dx*dx-dy*dy)*3,0,1)
                grade=np.ix_(iy%n,ix%n);anterior=pedra[grade];nova=perfil>anterior
                tons[grade]=np.where(nova,perfil*rng.uniform(-.13,.85),tons[grade]);pedra[grade]=np.maximum(anterior,perfil)
            cor*=1+tons[:,:,None]+fino[:,:,None]*.045+nuvem[:,:,None]*.035
            altura+=pedra*.0018+fino*.0004+nuvem*.00005
            fissura=(np.abs(ruido_periodico(n,rng,(2,7),8))<.012)&(nuvem>.2)
            cor*=1-fissura[:,:,None]*.20;altura-=fissura*.001
            rug=.94+nuvem*.015-pedra*.035
        elif chave=='ceramica_fachada':
            u=xx*8%1; v=yy*8%1
            junta=np.clip(np.minimum(np.minimum(u,1-u),np.minimum(v,1-v))/.018,0,1)
            cor=cor*junta[:,:,None]+np.array((.48,.46,.40))*(1-junta[:,:,None])
            altura+=junta*.0018
            rug=.46*junta+.88*(1-junta)+nuvem*.02
        dy=(np.roll(altura,-1,axis=0)-np.roll(altura,1,axis=0))/(2*ESCALAS[chave]/n)
        dx=(np.roll(altura,-1,axis=1)-np.roll(altura,1,axis=1))/(2*ESCALAS[chave]/n)
        normal=np.stack((-dx,-dy,np.ones_like(dx)),axis=-1)
        normal/=np.linalg.norm(normal,axis=-1,keepdims=True)
        orm=np.stack((np.ones_like(rug),np.clip(rug,.35,.98),np.zeros_like(rug)),axis=-1)
        salvar_png(nomes[0],cor); salvar_png(nomes[1],normal*.5+.5); salvar_png(nomes[2],orm)
        MEDICOES[chave]=dict(inicio=inicio,fim=dt.datetime.now(dt.timezone.utc).isoformat(),tempo_s=round(time.monotonic()-relogio,3),vram_pico_gib=0,processamento='NumPy CPU, sem uso de GPU',seed=20102026+indice,status='produzido_aguardando_revisao')
        print('MATERIAL_TILEAVEL',chave,n,ESCALAS[chave],MEDICOES[chave]['tempo_s'],flush=True)


_CACHE={}

def imagem(caminho,dados=False):
    chave=(str(caminho),dados)
    if chave not in _CACHE:
        im=bpy.data.images.load(str(caminho),check_existing=True)
        if dados: im.colorspace_settings.name='Non-Color'
        _CACHE[chave]=im
    return _CACHE[chave]


def material(pasta,chave,tom=(1,1,1),nome=None,desgaste=True,rugosidade=None,metalico=0.):
    nome=nome or chave+'_'+str(tom)
    mat=bpy.data.materials.new(nome);mat.use_nodes=True
    nos=mat.node_tree.nodes; lig=mat.node_tree.links
    bs=nos.get('Principled BSDF'); bs.inputs['Metallic'].default_value=metalico
    bs.inputs['Roughness'].default_value=.8 if rugosidade is None else rugosidade
    uv=nos.new('ShaderNodeUVMap');uv.uv_map='Mundo'
    tex=[]
    for tipo in ('albedo','normal','orm'):
        t=nos.new('ShaderNodeTexImage');t.image=imagem(Path(pasta)/f'rua_{chave}_{tipo}.png',tipo!='albedo')
        lig.new(uv.outputs[0],t.inputs['Vector']);tex.append(t)
    mult=nos.new('ShaderNodeMixRGB');mult.blend_type='MULTIPLY';mult.inputs[0].default_value=1
    mult.inputs[2].default_value=(*tom,1);lig.new(tex[0].outputs['Color'],mult.inputs[1])
    saida=mult.outputs[0]
    # Umidade contida no rodapé, poeira vertical e pequenas diferenças de pintura.
    if desgaste:
        geo=nos.new('ShaderNodeNewGeometry');sep=nos.new('ShaderNodeSeparateXYZ');lig.new(geo.outputs['Position'],sep.inputs[0])
        ruido=nos.new('ShaderNodeTexNoise');ruido.inputs['Scale'].default_value=3.8;ruido.inputs['Detail'].default_value=3
        escala=nos.new('ShaderNodeVectorMath');escala.operation='MULTIPLY';escala.inputs[1].default_value=(2.,2.,.13)
        lig.new(geo.outputs['Position'],escala.inputs[0]);lig.new(escala.outputs[0],ruido.inputs[0])
        soma=nos.new('ShaderNodeMath');soma.operation='MULTIPLY_ADD';soma.inputs[1].default_value=.75;soma.inputs[2].default_value=.20
        lig.new(ruido.outputs['Fac'],soma.inputs[0])
        baixo=nos.new('ShaderNodeMapRange');baixo.inputs['From Min'].default_value=.05;baixo.inputs['From Max'].default_value=.55
        baixo.inputs['To Min'].default_value=.20;baixo.inputs['To Max'].default_value=0
        lig.new(sep.outputs['Z'],baixo.inputs['Value'])
        mascara=nos.new('ShaderNodeMath');mascara.operation='MULTIPLY';lig.new(soma.outputs[0],mascara.inputs[0]);lig.new(baixo.outputs[0],mascara.inputs[1])
        mix=nos.new('ShaderNodeMixRGB');mix.blend_type='MULTIPLY';mix.inputs[2].default_value=(.32,.34,.25,1)
        lig.new(mascara.outputs[0],mix.inputs[0]);lig.new(saida,mix.inputs[1]);saida=mix.outputs[0]
    lig.new(saida,bs.inputs['Base Color'])
    seporm=nos.new('ShaderNodeSeparateColor');lig.new(tex[2].outputs[0],seporm.inputs[0])
    if rugosidade is None: lig.new(seporm.outputs['Green'],bs.inputs['Roughness'])
    norm=nos.new('ShaderNodeNormalMap');norm.uv_map='Mundo';norm.inputs['Strength'].default_value=1.0 if chave=='alvenaria_bloco' else .75
    lig.new(tex[1].outputs[0],norm.inputs['Color']);lig.new(norm.outputs[0],bs.inputs['Normal'])
    if nome=='chapisco':
        geo=nos.new('ShaderNodeNewGeometry');grao=nos.new('ShaderNodeTexNoise')
        grao.inputs['Scale'].default_value=45;grao.inputs['Detail'].default_value=2.;grao.inputs['Roughness'].default_value=.8
        lig.new(geo.outputs['Position'],grao.inputs['Vector'])
        cor_grao=nos.new('ShaderNodeMixRGB');cor_grao.blend_type='MULTIPLY';cor_grao.inputs[0].default_value=.12;cor_grao.inputs[1].default_value=(.235,.245,.225,1)
        lig.new(grao.outputs['Fac'],cor_grao.inputs[2]);lig.new(cor_grao.outputs[0],bs.inputs['Base Color'])
        relevo=nos.new('ShaderNodeBump');relevo.inputs['Distance'].default_value=.005;relevo.inputs['Strength'].default_value=1
        pedra=nos.new('ShaderNodeTexVoronoi');pedra.inputs['Scale'].default_value=58
        lig.new(geo.outputs['Position'],pedra.inputs['Vector'])
        inverter=nos.new('ShaderNodeMath');inverter.operation='SUBTRACT';inverter.inputs[0].default_value=1;lig.new(pedra.outputs['Distance'],inverter.inputs[1])
        afiar=nos.new('ShaderNodeMath');afiar.operation='POWER';afiar.inputs[1].default_value=2.2;lig.new(inverter.outputs[0],afiar.inputs[0])
        lig.new(afiar.outputs[0],relevo.inputs['Height']);lig.new(relevo.outputs[0],bs.inputs['Normal']);bs.inputs['Roughness'].default_value=.97
    mat['metalico']=metalico
    return mat
