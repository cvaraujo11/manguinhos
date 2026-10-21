"""Kit arquitetônico da Rua de Manguinhos, obra própria CC0.

blender -b --python-exit-code 1 --python ferramentas/ia3d/rua_manguinhos/arquitetura_blender.py -- [--somente ID] [--previas]
Eixos Blender: X largura, Y profundidade, Z altura; frente -Y → +Z no glTF.
Nenhum download, IA, fonte externa ou alteração na cena principal.
"""
import argparse
import datetime as dt
import json
import math
import os
from pathlib import Path
import random
import struct
import subprocess
import sys
import tempfile
import threading
import time

import bpy
import numpy as np
from mathutils import Vector

sys.path.insert(0,str(Path(__file__).resolve().parent))
import materiais_blender as mb
sys.path.insert(0,str(Path(__file__).resolve().parents[1]))
from finalizar_blender import configurar_cycles_gpu

REPO=Path(__file__).resolve().parents[3]
MODELOS=REPO/'game/assets/modelos/ia/rua_manguinhos'
TEXTURAS=REPO/'game/assets/texturas/rua_manguinhos'
PREVIAS=REPO/'ferramentas/ia3d/previas/rua_manguinhos'
MANIFESTO=Path(__file__).with_name('manifesto_B.json')
RECURSOS=Path.home()/'rua_poc/recursos.jsonl'
RELATORIOS=Path.home()/'rua_poc/relatorios'
ORDEM=['rua_pavimento_trecho','rua_pavimento_trecho_b','rua_casa_a',
       'rua_casa_c_comercio','rua_casa_b','rua_muro_modulo','rua_muro_modulo_b',
       'rua_muro_pilar','rua_portao_social','rua_portao_garagem','rua_poste',
       'rua_caixa_dagua','rua_laje_ferros','rua_laje_varal','rua_laje_antena','rua_muro_modulo_c','rua_muro_modulo_d','rua_muro_pilar_b']
OBJ=[]; COL=[]; M={}; RNG=random.Random(20102026)
ALVO_ATUAL=''
PICO=0.


def agora(): return dt.datetime.now(dt.timezone.utc).isoformat()


def registrar_recurso(inicio,fim,status,erro=None,arquivos=None):
    linha=dict(agente='B',tarefa=ALVO_ATUAL,gpu=0,pid=os.getpid(),inicio=inicio,fim=fim,
               vram_pico_gib=PICO,arquivos=arquivos or [],status=status,erro=erro)
    RECURSOS.parent.mkdir(exist_ok=True)
    with RECURSOS.open('a') as f: f.write(json.dumps(linha,ensure_ascii=False)+'\n')


def medir_vram():
    global PICO
    try:
        r=subprocess.run(['nvidia-smi','--query-compute-apps=pid,used_memory','--format=csv,noheader,nounits'],capture_output=True,text=True)
        for linha in r.stdout.splitlines():
            pid,mem=linha.split(',')
            if int(pid)==os.getpid(): PICO=max(PICO,float(mem)/1024)
    except (ValueError,OSError): pass


def selecionar(objs):
    bpy.ops.object.select_all(action='DESELECT')
    for obj in objs: obj.select_set(True)
    if objs: bpy.context.view_layer.objects.active=objs[0]


def finalizar(obj,nome,mat=None,colisao=False,bisel=0):
    obj.name=nome
    selecionar([obj]);bpy.ops.object.transform_apply(location=False,rotation=False,scale=True)
    if bisel:
        mod=obj.modifiers.new('Quinas de uso','BEVEL');mod.width=bisel;mod.segments=1
        bpy.ops.object.modifier_apply(modifier=mod.name)
        # Polígonos planos mantêm quinas legíveis, sem sombrear paredes como almofadas.
    if mat: obj.data.materials.append(mat)
    if colisao:
        obj.hide_render=True;COL.append(obj)
    else: OBJ.append(obj)
    return obj


def caixa(nome,pos,tam,mat='concreto',bisel=0,colisao=False):
    bpy.ops.mesh.primitive_cube_add(size=1,location=pos)
    o=bpy.context.object;o.dimensions=tam
    return finalizar(o,nome,None if colisao else M[mat],colisao,bisel)


def col(nome,pos,tam): return caixa(nome+'-colonly',pos,tam,colisao=True)


def cilindro(nome,pos,raio,altura,mat='ferro',vertices=12,raio2=None):
    bpy.ops.mesh.primitive_cone_add(vertices=vertices,radius1=raio,radius2=raio if raio2 is None else raio2,depth=altura,location=pos)
    o=finalizar(bpy.context.object,nome,M[mat])
    for p in o.data.polygons: p.use_smooth=len(p.vertices)==4
    return o


def tubo(nome,pontos,raio=.008,mat='ferro',lados=6):
    """Tubo poligonal, junções estáveis; custo conhecido para fios e vergalhão."""
    verts=[];faces=[]
    for i,p in enumerate(pontos):
        direcao=Vector(pontos[min(i+1,len(pontos)-1)])-Vector(pontos[max(i-1,0)])
        direcao.normalize(); eixo=direcao.cross(Vector((0,1,0)))
        if eixo.length<.01: eixo=direcao.cross(Vector((1,0,0)))
        eixo.normalize(); outro=direcao.cross(eixo).normalized()
        for j in range(lados):
            v=Vector(p)+raio*(math.cos(j*math.tau/lados)*eixo+math.sin(j*math.tau/lados)*outro)
            verts.append(v)
    for i in range(len(pontos)-1):
        for j in range(lados):faces.append((i*lados+j,i*lados+(j+1)%lados,(i+1)*lados+(j+1)%lados,(i+1)*lados+j))
    faces.append(tuple(reversed(range(lados))));faces.append(tuple((len(pontos)-1)*lados+j for j in range(lados)))
    return malha(nome,verts,faces,mat)


def malha(nome,verts,faces,mat):
    mesh=bpy.data.meshes.new(nome);mesh.from_pydata(verts,[],faces);mesh.update()
    o=bpy.data.objects.new(nome,mesh);bpy.context.collection.objects.link(o)
    return finalizar(o,nome,M[mat])


# Desenho vetorial próprio: trajetórias em uma grade 0,64 × 1, sem fonte externa.
LETRAS={
 'A':[[(0,0),(.32,1),(.64,0)],[(.14,.40),(.50,.40)]],
 'B':[[(0,0),(0,1),(.43,1),(.64,.82),(.64,.66),(.43,.52),(0,.52)],[(.43,.52),(.64,.35),(.64,.18),(.43,0),(0,0)]],
 'C':[[(.64,.85),(.48,1),(.17,1),(0,.80),(0,.20),(.17,0),(.48,0),(.64,.15)]],
 'D':[[(0,0),(0,1),(.40,1),(.64,.76),(.64,.24),(.40,0),(0,0)]],
 'E':[[(.64,1),(0,1),(0,0),(.64,0)],[(0,.52),(.50,.52)]],
 'G':[[(.64,.83),(.48,1),(.17,1),(0,.80),(0,.20),(.17,0),(.64,0),(.64,.46),(.37,.46)]],
 'I':[[(.08,1),(.56,1)],[(.32,1),(.32,0)],[(.08,0),(.56,0)]],
 'L':[[(0,1),(0,0),(.64,0)]],
 'M':[[(0,0),(0,1),(.32,.48),(.64,1),(.64,0)]],
 'O':[[(.16,0),(0,.20),(0,.80),(.16,1),(.48,1),(.64,.80),(.64,.20),(.48,0),(.16,0)]],
 'R':[[(0,0),(0,1),(.44,1),(.64,.80),(.64,.66),(.44,.50),(0,.50)],[(.32,.50),(.64,0)]],
 '0':[[(.16,0),(0,.20),(0,.80),(.16,1),(.48,1),(.64,.80),(.64,.20),(.48,0),(.16,0)]],
 '1':[[(.12,.78),(.34,1),(.34,0)],[(.12,0),(.57,0)]],
 '2':[[(0,.83),(.16,1),(.48,1),(.64,.80),(.64,.64),(0,0),(.64,0)]],
 '3':[[(0,1),(.48,1),(.64,.83),(.64,.67),(.43,.50),(.64,.32),(.64,.17),(.48,0),(0,0)],[(.20,.50),(.43,.50)]],
 '4':[[(.52,0),(.52,1),(0,.30),(.64,.30)]],
 '5':[[(.64,1),(0,1),(0,.54),(.46,.54),(.64,.37),(.64,.18),(.46,0),(0,0)]],
 '6':[[(.60,.88),(.46,1),(.16,1),(0,.80),(0,.18),(.17,0),(.47,0),(.64,.18),(.64,.38),(.47,.55),(0,.55)]],
 '7':[[(0,1),(.64,1),(.18,0)]],
 '8':[[(.16,.51),(0,.66),(0,.84),(.16,1),(.48,1),(.64,.84),(.64,.66),(.48,.51),(.16,.51),(0,.34),(0,.16),(.16,0),(.48,0),(.64,.16),(.64,.34),(.48,.51)]],
 '9':[[(.04,.12),(.18,0),(.48,0),(.64,.20),(.64,.82),(.47,1),(.17,1),(0,.82),(0,.62),(.17,.45),(.64,.45)]],
 ',':[[(.30,.05),(.22,-.16)]],'.':[[(.29,.02),(.32,.02)]]}


def texto(nome,corpo,pos,tamanho,mat='creme',extrusao=.0005):
    """Letras pintadas por traços vetoriais autorais; geometria sem fonte embarcada."""
    largura=sum(.46 if c==' ' else .84 for c in corpo)*tamanho
    xx=pos[0]-largura/2;verts=[];faces=[];esp=tamanho*.065
    for c in corpo.upper():
        if c==' ':xx+=tamanho*.46;continue
        for linha in LETRAS.get(c,[]):
            for p0,p1 in zip(linha,linha[1:]):
                a=Vector((p0[0],p0[1]));b=Vector((p1[0],p1[1]));v=(b-a).normalized();n=Vector((-v.y,v.x))*esp/2
                pts=[a*tamanho+n,b*tamanho+n,b*tamanho-n,a*tamanho-n]
                inicio=len(verts)
                verts.extend([(xx+p.x,pos[1]-.0003,pos[2]+p.y-tamanho*.5) for p in pts])
                faces.append(tuple(inicio+i for i in range(3,-1,-1)))
        xx+=tamanho*.84
    return malha(nome,verts,faces,mat)


def materiais():
    global M
    M={}
    def m(nome,tipo,tom=(1,1,1),**kw):M[nome]=mb.material(TEXTURAS,tipo,tom,nome=nome,**kw)
    m('concreto','concreto');m('concreto_claro','concreto',(1.25,1.23,1.18));m('sarjeta','concreto',(.78,.80,.78))
    m('asfalto','asfalto');m('remendo','asfalto',(.18,.20,.22));m('asfalto_velho','asfalto',(3.2,3.0,2.6));m('bloco','alvenaria_bloco')
    m('reboco_a','reboco_pintado',(1.07,1.09,1.06));m('reboco_b','reboco_pintado',(.68,.87,.87))
    m('reboco_c','reboco_pintado',(1.05,.91,.69));m('reboco_rosa','reboco_pintado',(.96,.72,.69))
    m('argamassa','concreto',(.55,.59,.57),rugosidade=.96);m('chapisco','concreto');m('reboco_cru','concreto',(1.12,1.10,.96));m('creme','reboco_pintado',(1.33,1.38,1.40))
    m('verde','metal_pintado');m('verde_claro','metal_pintado',(1.25,1.15,1.07));m('ferro','metal_pintado',(.19,.19,.22),rugosidade=.86)
    m('tampa_ferro','concreto',(.26,.27,.27),rugosidade=.82,desgaste=False)
    m('ferrugem','metal_pintado',(1.50,.48,.20),rugosidade=.93)
    m('aluminio','concreto',(1.45,1.44,1.50),rugosidade=.46,desgaste=False)
    m('azul','reboco_pintado',(.12,.66,2.35),rugosidade=.57,desgaste=False)
    m('azul_claro','reboco_pintado',(.17,.74,2.50),rugosidade=.63,desgaste=False)
    m('escuro','metal_pintado',(.08,.10,.12),rugosidade=.82)
    m('vidro','metal_pintado',(.20,.38,.42),rugosidade=.26,desgaste=False)
    m('amarelo','reboco_pintado',(1.31,1.10,.22));m('toldo','reboco_pintado',(.36,.64,.40),rugosidade=.90,desgaste=False)
    m('telha','alvenaria_bloco',(1.05,.91,.75));m('ceramica','ceramica_fachada')
    m('roupa_azul','reboco_pintado',(.46,.74,1.10),desgaste=False);m('roupa_crua','reboco_pintado',(1.10,1.09,1.05),desgaste=False)
    m('roupa_terra','reboco_pintado',(1.10,.47,.32),desgaste=False)


def parede_fachada(largura,y,z0,z1,aberturas,mat):
    """Painéis fecham só onde há alvenaria, com espessura real nos vãos."""
    xs=sorted(set([-largura/2,largura/2]+[v for a in aberturas for v in (a[0]-a[1]/2,a[0]+a[1]/2)]))
    zs=sorted(set([z0,z1]+[v for a in aberturas for v in (a[2],a[3]) if z0<v<z1]))
    for i,(a,b) in enumerate(zip(xs,xs[1:])):
        for j,(c,d) in enumerate(zip(zs,zs[1:])):
            x=(a+b)/2;z=(c+d)/2
            if any(abs(x-v[0])<v[1]/2-.0001 and v[2]<z<v[3] for v in aberturas):continue
            caixa(f'Alvenaria_{i}_{j}',(x,y,z),(b-a,.20,d-c),mat)


def requadro(x,y,z,w,h,mat='creme'):
    for dx in (-w/2-.035,w/2+.035):caixa('Requadro_vertical',(x+dx,y-.025,z+h/2),(.07,.25,h+.10),mat,.006)
    caixa('Verga',(x,y-.025,z+h+.035),(w+.14,.25,.07),mat,.006)
    caixa('Peitoril_pingadeira',(x,y-.085,z-.035),(w+.22,.38,.07),'concreto_claro',.007)
    caixa('Sulco_pingadeira',(x,y-.275,z-.051),(w+.17,.012,.010),'escuro')


def janela(x,y,z,w=1.3,h=1.15,grade=True):
    requadro(x,y,z,w,h)
    caixa('Sombra_do_vão',(x,y+.065,z+h/2),(w,.035,h),'escuro')
    for dx in (-w/4,w/4):
        caixa('Vidro_azul_sombreado',(x+dx,y+.015,z+h/2),(w/2-.045,.018,h-.06),'vidro')
    for dx in (-w/2,0,w/2):caixa('Montante_janela',(x+dx,y-.015,z+h/2),(.034,.055,h),'aluminio')
    for dz in (0,h):caixa('Trilho_janela',(x,y-.015,z+dz),(w,.06,.035),'aluminio')
    if grade:
        for dx in (-w/2-.025,w/2+.025):caixa('Grade_moldura',(x+dx,y-.20,z+h/2),(.025,.026,h+.07),'verde')
        for dz in (.07,h/2,h-.07):caixa('Travessa_grade',(x,y-.20,z+dz),(w,.026,.022),'verde')
        n=round(w/.14)
        for i in range(n+1):caixa('Barra_grade',(x-w/2+i*w/n,y-.20,z+h/2),(.016,.020,h),'verde')
    # Estuque descascado localizado sob o peitoril, sem placas de sujeira aplicadas.
    # Escorrimento e desgaste são calculados na máscara de bake por asset.


def porta(x,y,z=.08,w=.88,h=2.10,mat='verde'):
    requadro(x,y,z,w,h)
    caixa('Porta_social_recuada',(x,y+.055,z+h/2),(w,.055,h),mat,.007)
    for dx in (-.28,-.14,0,.14,.28):caixa('Friso_porta',(x+dx,y+.024,z+h/2),(.012,.010,h-.12),mat)
    cilindro('Fechadura',(x+.30,y-.015,z+.98),.018,.025,'aluminio',10).rotation_euler.x=math.pi/2
    caixa('Macaneta',(x+.26,y-.037,z+.98),(.11,.02,.018),'aluminio',.004)
    caixa('Soleira_degrau',(x,y-.16,z-min(z,.08)/2),(w+.24,.50,min(z,.08)),'concreto_claro',.008)


def detalhes_fachada(largura,y,altura):
    x=largura/2-.38
    caixa('Medidor_caixa',(x,y-.10,1.48),(.28,.19,.41),'concreto_claro',.012)
    caixa('Medidor_visor',(x,y-.202,1.51),(.18,.016,.17),'vidro',.006)
    cilindro('Disco_medidor',(x,y-.22,1.52),.052,.012,'creme',16).rotation_euler.x=math.pi/2
    tubo('Eletroduto_entrada',[(x,y-.10,1.70),(x,y-.10,altura-.25),(x-.15,y-.10,altura-.25)],.017,'escuro',6)
    tubo('Cabo_entrada',[(x-.15,y-.10,altura-.25),(x-.18,y-.12,altura-.08),(x-.36,y-.12,altura-.10)],.006,'ferro',5)
    tubo('Cano_descida',[( -largura/2+.17,y-.12,altura-.20),(-largura/2+.17,y-.12,.25),(-largura/2+.28,y-.19,.17)],.032,'concreto_claro',8)
    for z in (.5,2.,altura-.5):caixa('Abracadeira_cano',(-largura/2+.17,y-.12,z),(.10,.09,.025),'ferro')
    caixa('Correio',(x-.12,y-.13,.96),(.37,.19,.25),'verde',.008)
    caixa('Fenda_correio',(x-.12,y-.235,1.02),(.24,.006,.016),'escuro')
    caixa('Placa_numero',(-largura/2+.55,y-.122,1.85),(.40,.025,.21),'ceramica',.004)
    # A numeração variável por lote é desenhada na integração D.
    # Saída de água e ralo do quintal.
    cilindro('Saida_agua',(x-.05,y-.12,.20),.035,.08,'escuro',10).rotation_euler.x=math.pi/2


def paredes_laterais(largura,frente,fundo,altura,mat):
    for x in (-largura/2+.10,largura/2-.10):
        caixa('Parede_lateral',(x,(frente+fundo)/2,altura/2),(.20,fundo-frente,altura),mat)
        col('Parede_lateral',(x,(frente+fundo)/2,altura/2),(.20,fundo-frente,altura))
    caixa('Parede_fundos',(0,fundo-.10,altura/2),(largura,.20,altura),mat)
    col('Fundos',(0,fundo-.10,altura/2),(largura,.20,altura))


def laje(largura,frente,fundo,z,parapeito=.38,mat='concreto'):
    caixa('Laje_com_balanco',(0,(frente+fundo)/2,z),(largura+.10,fundo-frente+.10,.16),'concreto',.008)
    caixa('Friso_pingadeira_laje',(0,frente-.054,z-.055),(largura,.018,.025),'escuro')
    if parapeito:
        for x in (-largura/2+.08,largura/2-.08):
            caixa('Platibanda_lateral',(x,(frente+fundo)/2,z+.08+parapeito/2),(.16,fundo-frente,parapeito),mat)
        caixa('Platibanda_frontal',(0,frente+.08,z+.08+parapeito/2),(largura,.16,parapeito),mat)
        caixa('Capa_platibanda',(0,frente+.08,z+.08+parapeito+.025),(largura+.04,.23,.05),'concreto_claro',.006)


def pavimento(variacao=False):
    import arq_volumes as v
    v.pavimento(sys.modules[__name__],variacao)


def casa_a():
    import arq_volumes as v
    v.casa_a(sys.modules[__name__])


def sacada(x,y,z,w):
    caixa('Laje_sacada',(x,y-.38,z-.10),(w+.16,.90,.16),'concreto_claro',.006)
    for zz in (.10,.92):caixa('Travessa_sacada',(x,y-.83,z+zz),(w,.032,.032),'verde')
    for xx in (x-w/2,x+w/2):
        caixa('Montante_sacada',(xx,y-.83,z+.48),(.035,.035,.96),'verde')
        for zz in (.10,.92):caixa('Guarda_lateral',(xx,y-.43,z+zz),(.028,.80,.028),'verde')
    for i in range(round(w/.14)+1):
        xx=x-w/2+i*w/round(w/.14)
        caixa('Barra_guarda_sacada',(xx,y-.83,z+.49),(.014,.018,.84),'verde')


def toldo(x,y,z,w):
    # Lona com flecha entre apoios, faixas estreitas em tecido sem marca.
    for i in range(18):
        x0=x-w/2+i*w/18;x1=x0+w/18
        verts=[]
        for yy,zz in [(y,z),(y-.34,z-.04),(y-.70,z-.08),(y-.92,z-.12)]:
            verts.extend([(x0,yy,zz-.012),(x1,yy,zz-.012)])
        malha('Lona_costurada',verts,[(0,2,3,1),(2,4,5,3),(4,6,7,5)],'toldo' if i%3 else 'creme')
        caixa('Saia_toldo',(x0+w/36,y-.92,z-.205),(w/18,.008,.17),'toldo' if i%3 else 'creme')
    for dx in (-w/2,w/2):tubo('Apoio_toldo',[(x+dx,y,z-.60),(x+dx,y-.92,z-.12),(x+dx,y,z)],.014,'ferro')
    tubo('Barra_frontal_toldo',[(x-w/2,y-.92,z-.12),(x+w/2,y-.92,z-.12)],.018,'ferro')


def casa_c():
    import arq_volumes as v
    w=6.90;f=-2.3944;b=3.50
    paredes_laterais(w,f,b,5.97,'reboco_c')
    ab=[(-.85,3.78,.08,2.55),(2.38,.88,.08,2.18)]
    parede_fachada(w,f,0,2.90,ab,'reboco_c')
    caixa('Piso_loja',(0,.46,.04),(w,6.08,.08),'ceramica')
    caixa('Fundo_interior_loja',(-.85,f+1.7,1.35),(3.78,.12,2.55),'reboco_a')
    caixa('Balcao_mercearia',(-.85,f+.65,.59),(3.45,.54,1.02),'reboco_rosa',.01)
    caixa('Tampo_balcao',(-.85,f+.65,1.12),(3.52,.62,.07),'concreto_claro',.008)
    # Meia porta em madeira pintada, guarda a leitura de comércio aberto.
    caixa('Meia_porta',(-.85,f+.08,.51),(3.70,.065,.86),'verde',.006)
    for i in range(11):caixa('Lambri_meia_porta',(-2.52+i*.33,f+.042,.51),(.012,.014,.83),'verde_claro')
    for x in (-2.78,1.08):caixa('Trilho_porta_enrolar',(x,f-.08,1.32),(.065,.09,2.63),'ferro')
    from arq_final import comercio_aberto
    comercio_aberto(sys.modules[__name__],f)
    porta(2.38,f)
    laje(w,f-.10,b,2.98,0)
    caixa('Letreiro_base',(-.83,f-.145,2.72),(3.80,.045,.40),'amarelo',.003)
    texto('Letreiro_ficticio','MERCEARIA DO LARGO',(-.83,f-.174,2.73),.245,'verde',.0002)
    toldo(-.85,f-.12,2.59,4.03)
    ab2=[(-.93,1.65,3.10,5.25),(2.08,1.12,4.18,5.36)]
    parede_fachada(w,f,3.06,5.97,ab2,'reboco_rosa')
    porta(-.93,f,3.10,1.65,2.15,'creme');janela(2.08,f,4.18,1.12,1.18)
    sacada(-.93,f,3.10,2.82)
    laje(w,f-.25,b,6.05,.32,'reboco_rosa')
    v.ar_condicionado(sys.modules[__name__],2.08,f,3.60)
    v.entrada(sys.modules[__name__],w,f,2.89)
    v.rufo(sys.modules[__name__],w,f-.25,6.485)
    detalhes_fachada(w,f,2.89)
    col('Frente_loja',(0,f+.04,1.44),(w,.20,2.88));col('Frente_moradia',(0,f+.04,4.54),(w,.20,2.92))


def ferros(pos=(0,0,0),altura=.95):
    x,y,z=pos
    for dx in (-.07,.07):
        for dy in (-.07,.07):
            tubo('Vergalhao_espera',[(x+dx,y+dy,z),(x+dx,y+dy,z+altura*.80),(x+dx+.012,y+dy,z+altura)],.0065,'ferrugem',5)
    for zz in (.12*altura,.40*altura,.70*altura):
        tubo('Estribo',[(x-.08,y-.08,z+zz),(x+.08,y-.08,z+zz),(x+.08,y+.08,z+zz),(x-.08,y+.08,z+zz),(x-.08,y-.08,z+zz)],.003,'ferro',4)


def roupa(x,y,z,w,h,mat,angulo=0):
    verts=[]
    for j in range(6):
        for i in range(7):
            xx=-w/2+w*i/6;zz=-h*j/5
            yy=.025*math.sin(i*math.pi*1.3)+.035*(j/5)**2
            verts.append((x+xx,y+yy,z+zz))
    faces=[]
    for j in range(5):
        for i in range(6):
            a=j*7+i;faces.append((a,a+7,a+8,a+1))
    malha('Roupa_no_varal',verts,faces,mat)
    for dx in (-w*.39,w*.39):caixa('Pregador',(x+dx,y-.006,z+.018),(.024,.012,.065),'creme')


def varal(pos=(0,0,0)):
    x,y,z=pos
    for dx in (-1.25,1.25):
        tubo('Poste_varal',[(x+dx,y,z),(x+dx,y,z+1.75)],.018,'ferro',6)
        tubo('Travessa_varal',[(x+dx,y-.38,z+1.72),(x+dx,y+.38,z+1.72)],.012,'ferro',6)
    for dy in (-.30,.30):
        tubo('Corda_varal',[(x-1.25,y+dy,z+1.72),(x,y+dy,z+1.64),(x+1.25,y+dy,z+1.72)],.003,'creme',4)
    roupa(x-.64,y-.30,z+1.68,.52,.77,'roupa_azul')
    roupa(x+.02,y-.30,z+1.65,.46,.66,'roupa_crua')
    roupa(x+.65,y+.30,z+1.68,.50,.83,'roupa_terra')


def caixa_dagua(pos=(0,0,0),incluir_base=True):
    x,y,z=pos
    if incluir_base:caixa('Base_caixa_dagua',(x,y,z+.055),(1.50,1.50,.11),'concreto',.008)
    cilindro('Reservatorio_polietileno',(x,y,z+.555),.59,.89,'azul',32,raio2=.69)
    for zz,rr in ((.20,.60),(.38,.625),(.60,.65),(.84,.68)):
        cilindro('Nervura_reservatorio',(x,y,z+zz),rr,.025,'azul',32)
    cilindro('Borda_tampa',(x,y,z+1.01),.72,.06,'azul',32)
    cilindro('Tampa',(x,y,z+1.065),.69,.05,'azul_claro',32,raio2=.59)
    cilindro('Pega_tampa',(x,y,z+1.105),.067,.030,'azul',16)
    tubo('Cano_saida_caixa',[(x+.59,y,z+.25),(x+.73,y,z+.25),(x+.73,y,z+.06)],.020,'concreto_claro',8)


def casa_b():
    import arq_volumes as v
    v.casa_b(sys.modules[__name__])


def muro(variacao=False):
    import arq_volumes as v
    v.muro(sys.modules[__name__],variacao)


def pilar():
    caixa('Pilar',(0,0,1.00),(.26,.26,2.00),'reboco_a',.006)
    caixa('Capa_pilar',(0,0,2.025),(.30,.30,.05),'concreto_claro',.004)
    col('Pilar',(0,0,1.025),(.30,.30,2.05))


def portao_social():
    for x in (-.477,.477):caixa('Montante_portao',(x,0,1.05),(.046,.06,2.10),'verde',.003)
    for z in (.025,.72,2.075):caixa('Travessa_portao',(0,0,z),(.95,.06,.05),'verde',.003)
    caixa('Chapa_inferior',(0,.005,.375),(.91,.025,.65),'verde')
    for x in (-.35,-.235,-.117,0,.117,.235,.35):
        caixa('Barra_portao',(x,0,1.39),(.020,.025,1.31),'verde',.002)
        for z in (.74,2.04):caixa('Ferrugem_solda',(x,-.014,z),(.026,.003,.023),'ferrugem')
    caixa('Caixa_fechadura',(.37,-.014,1.04),(.12,.06,.18),'verde_claro',.003)
    caixa('Puxador',(.37,-.052,1.08),(.018,.026,.15),'aluminio',.003)
    for z in (.22,1.85):
        cilindro('Dobradiça',(-.475,0,z),.028,.10,'ferro',10)
    col('Portao_social',(0,0,1.05),(1,.12,2.10))


def portao_garagem():
    for x in (-1.47,1.47):caixa('Quadro_lateral',(x,0,1.10),(.06,.07,2.20),'verde_claro',.004)
    for z in (.03,2.17):caixa('Quadro_horizontal',(0,0,z),(3,.07,.06),'verde_claro',.004)
    # Chapa ondulada em seção trapezoidal, geometria contínua, não barras opacas.
    verts=[];nz=24
    for i in range(49):
        x=-1.43+i*2.86/48
        for j in range(nz+1):
            z=.06+j*2.08/nz;yy=(.014 if i%2 else -.014)
            for cx,cz,rx,rz in [(-.8,.8,.25,.30),(.4,1.55,.32,.19),(1.0,.47,.18,.30)]:
                yy+=.024*math.exp(-((x-cx)/rx)**2-((z-cz)/rz)**2)
            verts.append((x,yy,z))
    faces=[]
    for i in range(48):
        for j in range(nz):
            k=i*(nz+1)+j;faces.append((k,k+nz+1,k+nz+2,k+1))
    malha('Lambri_amassado',verts,faces,'verde_claro')
    caixa('Trilho_correr',(0,0,.025),(3,.10,.035),'ferro')
    for x in (-1.13,1.13):cilindro('Roldana',(x,.028,.065),.045,.04,'ferro',12).rotation_euler.x=math.pi/2
    caixa('Puxador_garagem',(1.11,-.0425,1.07),(.025,.035,.22),'ferro',.004)
    col('Portao_garagem',(0,0,1.10),(3,.12,2.20))


def poste():
    # Duplo T: alma e mesas afiladas; travessas vazadas preservam silhueta real.
    def afilado(nome,x,y,z,h,l0,l1,p):
        vs=[(x+sx*larg/2,y+sy*p/2,zz) for zz,larg in ((z,l0),(z+h,l1)) for sx,sy in ((-1,-1),(1,-1),(1,1),(-1,1))]
        return malha(nome,vs,[(0,3,2,1),(4,5,6,7),(0,1,5,4),(1,2,6,5),(2,3,7,6),(3,0,4,7)],'concreto_claro')
    afilado('Alma_poste',0,0,0,9.5,.40,.25,.085)
    for sinal in (-1,1):
        vs=[(sinal*(larg/2-.035)+sx*.035,sy*prof/2,z) for z,larg,prof in ((0,.40,.32),(9.5,.25,.22)) for sx,sy in ((-1,-1),(1,-1),(1,1),(-1,1))]
        malha('Mesa_duplo_T',vs,[(0,3,2,1),(4,5,6,7),(0,1,5,4),(1,2,6,5),(2,3,7,6),(3,0,4,7)],'concreto_claro')
    for z in (1,2,3,4,5,6,7,8):caixa('Travessa_duplo_T',(0,0,z),(.20,.25,.085),'concreto')
    caixa('Cruzeta',(0,0,8.55),(.9,.13,.12),'concreto',.006)
    for x in (-.38,0,.38):
        cilindro('Pino_isolador',(x,0,8.73),.020,.26,'ferro',8)
        for z in (8.67,8.75,8.83):cilindro('Disco_isolador',(x,0,z),.070,.045,'ceramica',12)
    tubo('Braco_luminaria',[(0,-.14,7.5),(0,-.46,8.04),(0,-1.20,8.36),(0,-1.295,8.36)],.032,'aluminio',8)
    caixa('Luminaria_publica',(0,-1.295,8.32),(.32,.56,.13),'aluminio',.035)
    caixa('Difusor_luminaria',(0,-1.295,8.244),(.25,.46,.018),'creme',.01)
    for z in (5.70,6.10):
        caixa('Suporte_cabos_baixos',(.15,.15,z),(.18,.15,.07),'ferro')
        cilindro('Isolador_baixo',(.18,.18,z+.08),.045,.12,'ceramica',10)
    tubo('Descida_aterramento',[(.17,.03,.06),(.17,.03,6.1)],.008,'ferro',5)
    caixa('Placa_numero_poste',(0,-.177,2.31),(.18,.025,.30),'creme',.004)
    texto('Numero_poste_ficticio','042',(0,-.195,2.31),.065,'ferro')
    col('Poste',(0,0,4.75),(.40,.34,9.5))


def laje_ferros():
    for x in (-.40,.40):ferros((x,0,0),1.0)


def limpar():
    global OBJ,COL
    bpy.ops.object.select_all(action='SELECT');bpy.ops.object.delete(use_global=False)
    OBJ=[];COL=[]
    for datablock in list(bpy.data.materials):
        if datablock.users==0:bpy.data.materials.remove(datablock)


def uv_mundo(obj):
    """Projeção por face em metros. O bake usa uma segunda UV exclusiva."""
    for camada in list(obj.data.uv_layers):obj.data.uv_layers.remove(camada)
    uv=obj.data.uv_layers.new(name='Mundo')
    for p in obj.data.polygons:
        mat=obj.data.materials[p.material_index]
        chave=next((k for k in mb.ESCALAS if any(k in n.image.name for n in mat.node_tree.nodes if n.type=='TEX_IMAGE' and n.image)), 'concreto')
        escala=mb.ESCALAS[chave]
        eixo=max(range(3),key=lambda i:abs(p.normal[i]))
        for li in p.loop_indices:
            co=obj.matrix_world@obj.data.vertices[obj.data.loops[li].vertex_index].co
            if eixo==0:u,v=co.y,co.z
            elif eixo==1:u,v=co.x,co.z
            else:u,v=co.x,co.y
            if 'bloco_peca' in obj:
                cx,cy,cz=obj['bloco_peca']
                # Peça física: a junta vem da geometria, não cruza sua face no mapa.
                fu=(co.y-cy)/.09+.5 if eixo==0 else (co.x-cx)/.29+.5
                fv=(co.y-cy)/.09+.5 if eixo==2 else (co.z-cz)/.19+.5
                linha=int(abs(cx*37+cz*19))%18;coluna=int(abs(cx*23+cz*11))%12
                uv.data[li].uv=((coluna+.06+fu*.88-(linha%2)*.5)/12,(linha+.07+fv*.86)/18)
            else:uv.data[li].uv=(u/escala,v/escala)


def juntar_e_centrar(nome):
    selecionar(OBJ);bpy.ops.object.transform_apply(location=False,rotation=True,scale=True)
    for o in OBJ:uv_mundo(o)
    selecionar(OBJ);bpy.ops.object.join();o=bpy.context.object;o.name=nome
    selecionar([o]);bpy.ops.object.transform_apply(location=True,rotation=True,scale=True)
    # Centro horizontal dos limites visuais: origem do centro da base real, sem escala.
    coords=np.array([v.co[:] for v in o.data.vertices]+[list(c.matrix_world@v.co) for c in COL for v in c.data.vertices]);baixo=coords.min(axis=0);alto=coords.max(axis=0)
    desloc=Vector(((baixo[0]+alto[0])/2,(baixo[1]+alto[1])/2,baixo[2]))
    # Rodada 3 mantém o deslocamento exato do kit integrado, inclusive arredondamento.
    from arq_volumes import DESLOCAMENTOS_INTEGRADOS
    if nome in DESLOCAMENTOS_INTEGRADOS:desloc=Vector(DESLOCAMENTOS_INTEGRADOS[nome])
    for v in o.data.vertices:v.co-=desloc
    for c in COL:c.location-=desloc
    selecionar([o]);mod=o.modifiers.new('Triangulacao_final','TRIANGULATE');bpy.ops.object.modifier_apply(modifier=mod.name)
    o['frente']='+Z no glTF';o['unidade']='metro'
    return o,desloc


def mascara_desgaste(obj,nome,desloc):
    from arq_desgaste import aplicar
    aplicar(obj,nome,desloc)


def nova_imagem(nome,res,dados=False):
    img=bpy.data.images.new(nome,width=res,height=res,alpha=False)
    if dados:img.colorspace_settings.name='Non-Color'
    return img


def imagem_alvo(obj,img):
    for mat in obj.data.materials:
        nt=mat.node_tree; no=nt.nodes.new('ShaderNodeTexImage');no.name='Alvo_temporario_bake';no.image=img
        nt.nodes.active=no


def limpar_alvos(obj):
    for mat in obj.data.materials:
        for n in list(mat.node_tree.nodes):
            if n.name.startswith('Alvo_temporario_bake'):mat.node_tree.nodes.remove(n)


def priorizar_uv_fachada(obj):
    """Reserva mais texels à face vista da rua, preservando ilhas e vãos."""
    uv=obj.data.uv_layers.active.data;poligonos=obj.data.polygons
    pais=list(range(len(poligonos)))
    def raiz(i):
        while pais[i]!=i:pais[i]=pais[pais[i]];i=pais[i]
        return i
    vistos={}
    for p in poligonos:
        for li in p.loop_indices:
            co=uv[li].uv;chave=(obj.data.loops[li].vertex_index,round(co.x,6),round(co.y,6))
            if chave in vistos:pais[raiz(p.index)]=raiz(vistos[chave])
            else:vistos[chave]=p.index
    grupos={}
    for p in poligonos:grupos.setdefault(raiz(p.index),[]).append(p)
    frente=min(v.co.y for v in obj.data.vertices)+1.35
    for ilha in grupos.values():
        area=sum(p.area for p in ilha)
        area_frontal=sum(p.area for p in ilha if p.normal.y<-.60 and p.center.y<frente)
        area_chapisco=sum(p.area for p in ilha if 'chapisco' in obj.data.materials[p.material_index].name)
        if area_frontal<area*.5 and area_chapisco<area*.5:continue
        loops=[li for p in ilha for li in p.loop_indices]
        centro=sum((uv[li].uv.copy() for li in loops),Vector((0,0)))/len(loops)
        for li in loops:uv[li].uv=centro+(uv[li].uv-centro)*2.2
    bpy.ops.object.mode_set(mode='EDIT');bpy.ops.mesh.select_all(action='SELECT')
    bpy.ops.uv.pack_islands(rotate=True,scale=True,margin_method='SCALED',margin=.0035)
    bpy.ops.object.mode_set(mode='OBJECT')


def bake(obj,nome,res):
    cena=bpy.context.scene;selecionar([obj])
    atlas=obj.data.uv_layers.new(name='Atlas');obj.data.uv_layers.active=atlas;atlas.active_render=True
    bpy.ops.object.mode_set(mode='EDIT');bpy.ops.mesh.select_all(action='SELECT')
    bpy.ops.uv.smart_project(angle_limit=math.radians(66),island_margin=.0035,area_weight=.35,correct_aspect=True,scale_to_bounds=True)
    bpy.ops.object.mode_set(mode='OBJECT')
    if nome in ('rua_casa_a','rua_casa_b','rua_casa_c_comercio'):priorizar_uv_fachada(obj)
    cena.render.bake.margin=6;cena.render.bake.use_clear=True
    cena.cycles.samples=12
    imagens={};ligacoes=[]
    # Cor de origem é emitida: luz de prévia não fica pintada no material.
    for mat in obj.data.materials:
        ns=mat.node_tree.nodes;ls=mat.node_tree.links;bs=ns.get('Principled BSDF');out=ns.get('Material Output')
        emi=ns.new('ShaderNodeEmission');emi.name='Emissao_para_bake'
        entrada=bs.inputs['Base Color'];origem=entrada.links[0].from_socket if entrada.is_linked else None
        if origem:ls.new(origem,emi.inputs['Color'])
        else:emi.inputs['Color'].default_value=entrada.default_value
        ls.new(emi.outputs[0],out.inputs['Surface']);ligacoes.append((mat,bs,out,emi))
    im=nova_imagem(nome+'_albedo',res);imagem_alvo(obj,im)
    bpy.ops.object.bake(type='EMIT');limpar_alvos(obj);imagens['albedo']=im
    for mat,bs,out,emi in ligacoes:
        entrada=bs.inputs['Roughness'];ls=mat.node_tree.links
        for link in list(emi.inputs['Color'].links):ls.remove(link)
        if entrada.is_linked:ls.new(entrada.links[0].from_socket,emi.inputs['Color'])
        else:
            r=entrada.default_value;emi.inputs['Color'].default_value=(r,r,r,1)
    im=nova_imagem(nome+'_rugosidade',res,True);imagem_alvo(obj,im)
    bpy.ops.object.bake(type='EMIT');limpar_alvos(obj);imagens['rugosidade']=im
    for mat,bs,out,emi in ligacoes:
        mat.node_tree.links.new(bs.outputs[0],out.inputs['Surface']);mat.node_tree.nodes.remove(emi)
    im=nova_imagem(nome+'_normal',res,True);imagem_alvo(obj,im)
    cena.render.bake.normal_space='TANGENT';bpy.ops.object.bake(type='NORMAL');limpar_alvos(obj);imagens['normal']=im
    # AO de contato com alcance físico curto: evita granulado em interiores.
    ao_mat=bpy.data.materials.new(nome+'_AO_temporario');ao_mat.use_nodes=True
    ns=ao_mat.node_tree.nodes;ls=ao_mat.node_tree.links
    ao=ns.new('ShaderNodeAmbientOcclusion');ao.samples=64;ao.only_local=True;ao.inputs['Distance'].default_value=.35
    emi=ns.new('ShaderNodeEmission');ls.new(ao.outputs['Color'],emi.inputs['Color']);ls.new(emi.outputs[0],ns.get('Material Output').inputs['Surface'])
    obj.data.materials.clear();obj.data.materials.append(ao_mat)
    for p in obj.data.polygons:p.material_index=0
    im=nova_imagem(nome+'_ao',res,True);imagem_alvo(obj,im)
    cena.cycles.samples=32
    bpy.ops.object.bake(type='EMIT');limpar_alvos(obj);imagens['ao']=im
    medir_vram()
    a=np.empty(res*res*4,np.float32);r=np.empty_like(a)
    imagens['ao'].pixels.foreach_get(a);imagens['rugosidade'].pixels.foreach_get(r)
    ao=a.reshape(res,res,4)[:,:,0]
    # Filtro de 1 px, menor que a dilatação de 6 px das ilhas.
    for eixo in (0,1):ao=(np.roll(ao,1,axis=eixo)+2*ao+np.roll(ao,-1,axis=eixo))*.25
    orm=np.ones((res*res,4),np.float32);orm[:,0]=ao.ravel();orm[:,1]=r[::4];orm[:,2]=0
    im=nova_imagem(nome+'_orm',res,True);im.pixels.foreach_set(orm.ravel());im.update();imagens['orm']=im
    # Leve AO também na cor para cavidades continuarem legíveis sem SSAO.
    cor=np.empty_like(a);imagens['albedo'].pixels.foreach_get(cor)
    cor=cor.reshape(-1,4);cor[:,:3]*=(.80+.20*orm[:,0,None])
    imagens['albedo'].pixels.foreach_set(cor.ravel());imagens['albedo'].update()
    # Arquivos intermediários temporários; os três mapas finais são embutidos no GLB.
    temp=Path(tempfile.mkdtemp(prefix='rua-B-atlas-'))
    for chave in ('albedo','normal','orm'):
        im=imagens[chave];im.filepath_raw=str(temp/(nome+'_'+chave+'.png'));im.file_format='PNG';im.save();im.pack()
    mat=bpy.data.materials.new(nome+'_PBR_atlas');mat.use_nodes=True;nt=mat.node_tree
    bs=nt.nodes.get('Principled BSDF');bs.inputs['Metallic'].default_value=0.;bs.inputs['Roughness'].default_value=1.
    uv=nt.nodes.new('ShaderNodeUVMap');uv.uv_map='Atlas'
    nos={}
    for chave in ('albedo','normal','orm'):
        t=nt.nodes.new('ShaderNodeTexImage');t.image=imagens[chave];nt.links.new(uv.outputs[0],t.inputs['Vector']);nos[chave]=t
    nt.links.new(nos['albedo'].outputs['Color'],bs.inputs['Base Color'])
    sep=nt.nodes.new('ShaderNodeSeparateColor');nt.links.new(nos['orm'].outputs['Color'],sep.inputs[0]);nt.links.new(sep.outputs['Green'],bs.inputs['Roughness']);nt.links.new(sep.outputs['Blue'],bs.inputs['Metallic'])
    normal=nt.nodes.new('ShaderNodeNormalMap');normal.uv_map='Atlas'
    nt.links.new(nos['normal'].outputs['Color'],normal.inputs['Color']);nt.links.new(normal.outputs[0],bs.inputs['Normal'])
    grupo=bpy.data.node_groups.get('glTF Material Output')
    if grupo is None:
        from io_scene_gltf2.blender.com.material_helpers import create_settings_group
        grupo=create_settings_group('glTF Material Output')
    g=nt.nodes.new('ShaderNodeGroup');g.node_tree=grupo;nt.links.new(sep.outputs['Red'],g.inputs['Occlusion'])
    obj.data.materials.clear();obj.data.materials.append(mat)
    for p in obj.data.polygons:p.material_index=0
    # Mantém UV física como segundo canal para integração; UV0 sempre o atlas sem sobreposição.
    dados_uv={}
    for camada in obj.data.uv_layers:
        dados=np.empty(len(camada.data)*2,np.float32);camada.data.foreach_get('uv',dados);dados_uv[camada.name]=dados
    for camada in list(obj.data.uv_layers):obj.data.uv_layers.remove(camada)
    for chave in ('Atlas','Mundo'):
        camada=obj.data.uv_layers.new(name=chave);camada.data.foreach_set('uv',dados_uv[chave])
    obj.data.uv_layers.active_index=0;obj.data.uv_layers[0].active_render=True
    return imagens,temp


def corrigir_metalicidade(caminho):
    """Exportador omite valor glTF padrão; explicita fatores para auditoria."""
    bruto=caminho.read_bytes();cursor=12;blocos=[]
    while cursor<len(bruto):
        n,t=struct.unpack_from('<II',bruto,cursor);dados=bruto[cursor+8:cursor+8+n];cursor+=8+n
        if t==0x4E4F534A:
            doc=json.loads(dados)
            for mat in doc.get('materials',[]):
                pbr=mat.setdefault('pbrMetallicRoughness',{});pbr['metallicFactor']=0.;pbr.setdefault('roughnessFactor',1.)
            dados=json.dumps(doc,separators=(',',':'),ensure_ascii=False).encode();dados+=b' '*((-len(dados))%4)
        blocos.append(struct.pack('<II',len(dados),t)+dados)
    corpo=b''.join(blocos);caminho.write_bytes(struct.pack('<III',0x46546c67,2,len(corpo)+12)+corpo)


def exportar(obj,nome):
    for c in COL:
        c.name=c.name.replace('-colonly','').replace('.','_')+'-colonly'
        c.data.materials.clear();c.data.materials.append(obj.data.materials[0])
        for camada in list(c.data.uv_layers):c.data.uv_layers.remove(camada)
        c.data.uv_layers.new(name='Atlas')
        for p in c.data.polygons:p.material_index=0
    selecionar([obj]+COL)
    # Colisão é invisível só durante render. Precisa estar visível para o exportador.
    for c in COL:c.hide_render=False
    bpy.ops.export_scene.gltf(filepath=str(MODELOS/(nome+'.glb')),export_format='GLB',use_selection=True,
        export_apply=True,export_yup=True,export_materials='EXPORT',export_image_format='AUTO',export_texcoords=True,
        export_normals=True,export_tangents=True,export_extras=True,
        export_vertex_color='NAME',export_vertex_color_name='Desgaste',export_all_vertex_colors=False)
    for c in COL:c.hide_render=True
    corrigir_metalicidade(MODELOS/(nome+'.glb'))


def apontar(obj,alvo):obj.rotation_euler=(Vector(alvo)-obj.location).to_track_quat('-Z','Y').to_euler()


def luz_previa():
    cena=bpy.context.scene;cena.cycles.samples=48;cena.cycles.use_denoising=True
    cena.render.resolution_x=1100;cena.render.resolution_y=950;cena.render.resolution_percentage=100
    cena.render.image_settings.file_format='PNG';cena.view_settings.view_transform='AgX';cena.view_settings.exposure=.25
    cena.world=bpy.data.worlds.new('Ceu_tarde');cena.world.use_nodes=True
    nos=cena.world.node_tree.nodes;lig=cena.world.node_tree.links
    sky=nos.new('ShaderNodeTexSky');sky.sky_type='HOSEK_WILKIE';sky.sun_direction=Vector((-.46,-.62,.64)).normalized();sky.turbidity=2.4;sky.sun_elevation=math.radians(24);sky.sun_rotation=math.radians(130)
    sky.sun_disc=False;sky.altitude=.02;sky.air_density=1.2;sky.aerosol_density=1.3
    mix=nos.new('ShaderNodeMixRGB');mix.blend_type='MIX';mix.inputs[0].default_value=.85
    lig.new(sky.outputs[0],mix.inputs[1]);mix.inputs[2].default_value=(.42,.59,.85,1)
    lig.new(mix.outputs[0],nos.get('Background').inputs['Color']);nos.get('Background').inputs['Strength'].default_value=.55
    bpy.ops.object.light_add(type='SUN',location=(-8,-12,8));sun=bpy.context.object
    sun.name='Sol_quente_fim_tarde';sun.data.energy=3.5;sun.data.angle=math.radians(.9);sun.data.color=(1.,.86,.70)
    apontar(sun,(1,1,0))
    bpy.ops.mesh.primitive_plane_add(size=300,location=(0,0,-.008));piso=bpy.context.object;piso.name='Apenas_previa_chao'
    mat=bpy.data.materials.new('Chao_previa');mat.diffuse_color=(.23,.22,.19,1);mat.use_nodes=True
    mat.node_tree.nodes.get('Principled BSDF').inputs['Base Color'].default_value=(.23,.22,.19,1)
    mat.node_tree.nodes.get('Principled BSDF').inputs['Roughness'].default_value=.9;piso.data.materials.append(mat)
    bpy.ops.object.camera_add();camera=bpy.context.object;cena.camera=camera;camera.data.lens=52
    return camera,piso,sun


def previas(obj,nome):
    cena=bpy.context.scene;cam,piso,sun=luz_previa()
    d=obj.dimensions;h=d.z;s=max(d);centro=Vector((0,0,h*.46))
    cam.data.type='ORTHO';cam.data.ortho_scale=max(h,d.x)*1.30
    vistas=[('frente',(0,-s*2,max(h*.80,s*.50)),(0,0,h*.49)),
            ('tres_quartos',(s*1.35,-s*1.8,max(h*.90,s*.70)),(0,0,h*.43))]
    if 'pavimento' in nome:
        cam.data.ortho_scale=12.8
        vistas=[('frente',(0,-13,14),(0,0,0)),('tres_quartos',(10,-12,11),(0,0,0))]
    for vista,pos,alvo in vistas:
        cam.location=pos;apontar(cam,alvo)
        inv=cam.rotation_euler.to_matrix().transposed()
        pts=[inv@(obj.matrix_world@Vector(v)-Vector(alvo)) for v in obj.bound_box]
        largura=max(p.x for p in pts)-min(p.x for p in pts);altura=max(p.y for p in pts)-min(p.y for p in pts)
        cam.data.ortho_scale=max(largura,altura*cena.render.resolution_x/cena.render.resolution_y)*1.18
        cena.render.filepath=str(PREVIAS/f'{nome}_{vista}.png');bpy.ops.render.render(write_still=True);medir_vram()
    cam.data.ortho_scale=2.35 if 'casa' in nome else min(2.2,max(.9,s*.55))
    if 'casa' in nome:
        y=min(v.co.y for v in obj.data.vertices);alvo=Vector((d.x*.20,y,1.35));cam.location=alvo+Vector((1.1,-3.2,.7))
    elif 'pavimento' in nome:alvo=Vector((1.9,-2.8,.08));cam.location=alvo+Vector((1.2,-1.8,2.4))
    elif nome=='rua_poste':alvo=Vector((0,-.2,8.6));cam.location=alvo+Vector((1.2,-3.,.6))
    else:alvo=Vector((0,-d.y*.5,h*.48));cam.location=alvo+Vector((s*.8,-s*1.9,s*.55))
    apontar(cam,alvo);cena.render.filepath=str(PREVIAS/f'{nome}_close.png');bpy.ops.render.render(write_still=True);medir_vram()
    for o in (cam,piso,sun):bpy.data.objects.remove(o,do_unlink=True)
    if 'casa' in nome:
        from arq_revisao import olho
        olho(obj,nome)
    elif 'pavimento' in nome:
        from arq_revisao import piso5m
        piso5m(obj,nome)


NOTAS={
 'rua_pavimento_trecho':'X de -4 a 4; pista z=-3 a 3 com sarjetas 0,30 m incluídas; calçadas 1,80 m e topo y=0,15. Pista sem espessura para conciliar base na origem e pista em y=0.',
 'rua_pavimento_trecho_b':'Mesmo encaixe; remendo e boca de lobo com grelha sobre a sarjeta norte; não há buraco na colisão.',
 'rua_casa_a':'Sobrado com andar superior recuado 0,88 m (mais 0,40 m nesta rodada) e 0,25 m nas laterais, bloco de face 19×29 cm nas fachadas superiores, ferros em um canto da platibanda, grades horizontais superiores, empena térrea em chapisco, ar de janela e laje frontal projetada 0,30 m. Portão social é asset separado.',
 'rua_casa_c_comercio':'Mercearia do Largo é nome fictício. Texto vetorial convertido em malha; porta de enrolar recolhida, meia porta, balcão, prateleiras e toldo costurado. Colisão fecha o interior cenográfico.',
 'rua_casa_b':'Casa térrea azul dessaturado com rodapé cerâmico, empenas cruas, meia parede inacabada com oito furos nos blocos de topo, ar de janela, rufo e ferros. Caixa dágua e varal entregues separadamente para montagem sobre a laje, pois instalá-los violaria a altura de 3,60 m do inventário.',
 'rua_poste':'Fixações glTF antes da centralização horizontal: cruzeta y=8,85 (x=-0,38/0/0,38), telecom y=5,78 e 6,18; braço público lado +Z. Consultar deslocamento_origem_blender_m para coordenadas exatas.',
 'rua_laje_ferros':'Dois feixes de quatro barras com estribos; pronto para instanciar na laje.',
 'rua_laje_varal':'Varal com dois suportes, duas cordas, três peças de tecido modeladas em ondas e seis pregadores.',
 'rua_laje_antena':'Antena de televisão genérica, sem marca; instalação cenográfica separada.'}


def catalogo_materiais(anteriores):
    por_id={m['id']:m for m in anteriores};lista=[]
    for i,(chave,escala) in enumerate(mb.ESCALAS.items()):
        item=dict(por_id.get('rua_'+chave,{}))
        item.update(id='rua_'+chave,arquivos=[str((TEXTURAS/f'rua_{chave}_{t}.png').relative_to(REPO)) for t in ('albedo','normal','orm')],
            resolucao=[1024,1024],periodo_m=escala,orm='R=oclusão (1 no tile), G=rugosidade, B=metalicidade (0)',normal='OpenGL +Y',
            metodo='procedural',justificativa_metodo='Ruído multiescala periódico, juntas e agregados em escala física, sem iluminação na cor.',
            seed=20102026+i,prompts=[],licenca='CC0-1.0 (obra própria do projeto)',aprovacao_tecnica='pendente',aprovacao_visual='pendente')
        if chave in mb.MEDICOES:
            medicao=mb.MEDICOES[chave];historico=item.setdefault('tentativas',[])
            if not any(t.get('inicio')==medicao['inicio'] for t in historico):historico.append(dict(medicao))
            item.update(tempo_s=medicao['tempo_s'],vram_pico_gib=0,processamento='CPU NumPy')
        lista.append(item)
    return lista


def salvar_catalogo_materiais():
    doc=json.loads(MANIFESTO.read_text()) if MANIFESTO.exists() else dict(agente='B',versao=1,assets=[])
    doc['materiais_tileaveis']=catalogo_materiais(doc.get('materiais_tileaveis',[]))
    MANIFESTO.write_text(json.dumps(doc,indent=2,ensure_ascii=False)+'\n')


def atualizar_manifesto(entrada):
    doc=json.loads(MANIFESTO.read_text()) if MANIFESTO.exists() else dict(agente='B',versao=1,assets=[],materiais_tileaveis=[])
    doc['assets']=[a for a in doc['assets'] if a['id']!=entrada['id']]+[entrada]
    doc['materiais_tileaveis']=catalogo_materiais(doc.get('materiais_tileaveis',[]))
    doc['comando']='CUDA_VISIBLE_DEVICES=0 HF_HUB_OFFLINE=1 blender -b --python-exit-code 1 --python ferramentas/ia3d/rua_manguinhos/arquitetura_blender.py -- --previas'
    MANIFESTO.write_text(json.dumps(doc,indent=2,ensure_ascii=False)+'\n')


def antena():
    tubo('Mastro_antena',[(0,0,0),(0,0,1.65)],.018,'aluminio',8)
    tubo('Espinha_antena',[(0,-.60,1.62),(0,.60,1.62)],.012,'aluminio',6)
    for i in range(6):
        y=-.50+i*.20;larg=.35+i*.07
        tubo('Elemento_antena',[(-larg,y,1.62),(larg,y,1.62)],.007,'aluminio',6)
    tubo('Cabo_antena',[(.015,.01,0),(.015,.01,1.50),(.015,-.2,1.6)],.004,'ferro',5)
    caixa('Base_antena',(0,0,.025),(.22,.22,.05),'concreto')


FUNCOES={'rua_pavimento_trecho':lambda:pavimento(False),'rua_pavimento_trecho_b':lambda:pavimento(True),
 'rua_casa_a':casa_a,'rua_casa_c_comercio':casa_c,'rua_casa_b':casa_b,
 'rua_muro_modulo':lambda:muro(False),'rua_muro_modulo_b':lambda:muro(True),'rua_muro_modulo_c':lambda:muro(2),'rua_muro_modulo_d':lambda:muro(3),'rua_muro_pilar':pilar,'rua_muro_pilar_b':pilar,
 'rua_portao_social':portao_social,'rua_portao_garagem':portao_garagem,'rua_poste':poste,
 'rua_caixa_dagua':caixa_dagua,'rua_laje_ferros':laje_ferros,'rua_laje_varal':varal,'rua_laje_antena':antena}


def construir(nome,com_previas):
    global ALVO_ATUAL,PICO,RNG
    ALVO_ATUAL=nome;PICO=0;RNG=random.Random(20102026+ORDEM.index(nome));inicio=agora();t=time.monotonic()
    entrada=dict(id=nome,arquivo=str((MODELOS/(nome+'.glb')).relative_to(REPO)),metodo='procedural',
        justificativa_metodo='Arquitetura rígida com vãos, espessuras e medidas controladas. Procedural evita fusões em grades e garante reprodução sem rede.',
        prompts=[],seeds=[20102026+ORDEM.index(nome)],tentativas=[dict(inicio=inicio,status='em_execucao',metodo='procedural')],
        licencas=['CC0-1.0 (obra própria do projeto)'],aprovacao_tecnica='pendente',aprovacao_visual='pendente')
    if MANIFESTO.exists():
        anterior=next((a for a in json.loads(MANIFESTO.read_text()).get('assets',[]) if a['id']==nome),None)
        if anterior:
            historico=anterior.get('tentativas',[])
            for tentativa in historico:
                if tentativa.get('status')=='produzido_aguardando_revisao':
                    tentativa['status']='substituida_na_revisao_local'
                    tentativa['motivo']='Revisão de textura, enquadramento, UVs, tangentes ou medidas; consultar relatório B.'
            entrada['tentativas']=historico+entrada['tentativas']
    atualizar_manifesto(entrada);registrar_recurso(inicio,None,'em_execucao')
    try:
        limpar();materiais();FUNCOES[nome]();obj,desloc=juntar_e_centrar(nome)
        res=2048 if nome in ('rua_casa_a','rua_casa_b','rua_casa_c_comercio') else 1024
        obj.data.calc_loop_triangles();tri=len(obj.data.loop_triangles)+sum(len(c.data.polygons)*2 for c in COL)
        assert tri<10000, f'Orçamento excedido: {tri}'
        from arq_final import finalizar_muro,preparar_calcada,finalizar_calcada
        metricos=nome.startswith('rua_muro_modulo')
        calcada=preparar_calcada(obj) if 'pavimento' in nome else []
        if metricos:
            finalizar_muro(obj,nome,desloc,TEXTURAS);imagens={};temp=None
        else:
            mascara_desgaste(obj,nome,desloc);imagens,temp=bake(obj,nome,res)
            if calcada:finalizar_calcada(obj,nome,calcada,desloc,TEXTURAS)
        exportar(obj,nome)
        if com_previas:previas(obj,nome)
        medir_vram();fim=agora();dim_visual=obj.dimensions.copy()
        pontos=np.array([list(obj.matrix_world@v.co) for v in obj.data.vertices]+[list(c.matrix_world@v.co) for c in COL for v in c.data.vertices])
        dim=Vector(pontos.max(axis=0)-pontos.min(axis=0))
        entrada.update(medidas_lap_m=[round(dim.x,4),round(dim.z,4),round(dim.y,4)],medidas_visuais_lap_m=[round(dim_visual.x,4),round(dim_visual.z,4),round(dim_visual.y,4)],triangulos=tri,
            materiais=[dict(nome=obj.data.materials[0].name,metallic=0,roughness='ORM G variável',oclusao='ORM R, AO Cycles',normal='tangente OpenGL, Cycles')],
            texturas=[dict(nome=nome+'_'+k,resolucao=[res,res],embutida=True) for k in ('albedo','normal','orm')],
            justificativa_resolucao='Atlas 2048 para preservar detalhes da fachada, grades, peitoris, cerâmica e inscrições em primeira pessoa; área secundária recebe menor densidade de UV.' if res==2048 else 'Atlas 1024 conforme contrato.',
            bake=dict(metodo='Cycles GPU OptiX: emissão albedo e rugosidade, normal tangente com microrelevo, AO; atlas UV exclusivo, fachadas e chapisco das casas com prioridade de densidade 2,2×',amostras=12,ao_amostras=64,ao_amostras_cycles=32,ao_distancia_m=.35,ao_filtro_px=1,margem_px=6),
            colisao=[c.name for c in COL],deslocamento_origem_blender_m=list(desloc),
            tempo_s=round(time.monotonic()-t,2),vram_pico_gib=round(PICO,3),fim=fim,
            notas=NOTAS.get(nome,''),verificacao_local=dict(triangulos_abaixo_10000=tri<10000,escala=[1,1,1],frente='+Z',bake_finalizado=True,previas_geradas=com_previas))
        if nome in ('rua_casa_a','rua_casa_b','rua_casa_c_comercio'):
            w,f={'rua_casa_a':(5.90,-3.04),'rua_casa_b':(4.90,-3.04),'rua_casa_c_comercio':(6.90,-2.3944)}[nome]
            x=-w/2+.55-desloc.x;h=1.85-desloc.z
            entrada['numeracao_por_lote']=dict(inscricao_fixa_removida=True,centro_placa_local_m=[x,h,-(f-.122-desloc.y)],
                superficie_frontal_local_m=[x,h,-(f-.1345-desloc.y)],texto_sugerido_local_m=[x,h,-(f-.140-desloc.y)],
                normal_local=[0,0,1],dimensoes_placa_lap_m=[.40,.21,.025],responsavel='D, inscrição variável por lote')
        if metricos:
            entrada['triangulos_visuais']=tri-12
            entrada['texturas']=[dict(nome=f'rua_detalhe_{chave}_{tipo}',resolucao=[1024,1024],embutida=True) for chave in ('bloco','reboco','concreto') for tipo in ('albedo','normal','orm')]
            entrada['bake']=dict(metodo='Normal e ORM procedurais em tile métrico de 1,20 m; máscara ampla assada em COLOR_0',uv='UV0 repetida intencionalmente; nenhum bake em atlas')
            entrada['materiais']=[dict(nome=mat.name,metallic=0,roughness='ORM G variável',periodo_m=1.20) for mat in obj.data.materials]
        if calcada:
            entrada['calcada']=dict(metodo='UV0 métrica nas placas de calçada, COLOR_0 para desgaste amplo; UV0 de atlas no resto',periodo_m=1.20,resolucao=[1024,1024])
            entrada['texturas'] += [dict(nome=f'rua_detalhe_concreto_{tipo}',resolucao=[1024,1024],embutida=True) for tipo in ('albedo','normal','orm')]
        if nome=='rua_poste':
            entrada['centro_fuste_base_m']=[-desloc.x,0,desloc.y]
            entrada['pontos_fixacao_m']={'energia':[[x-desloc.x,8.85-desloc.z,desloc.y] for x in (-.38,0,.38)],'telecom':[[.18-desloc.x,h-desloc.z,desloc.y-.18] for h in (5.78,6.18)]}
        if nome=='rua_casa_b':
            entrada['complementos_sugeridos']=[dict(id='rua_caixa_dagua',posicao_local_m=[-1.35,2.98,-1.8]),dict(id='rua_laje_varal',posicao_local_m=[.65,2.98,.60])]
            entrada['altura_conjunto_complementado_m']=4.73
        entrada['tentativas'][-1].update(status='produzido_aguardando_revisao',fim=fim)
        atualizar_manifesto(entrada);registrar_recurso(inicio,fim,'concluido',arquivos=[entrada['arquivo']])
        print('ASSET_CONCLUIDO',nome,entrada['medidas_lap_m'],tri,entrada['tempo_s'],flush=True)
        # Remove só os PNGs intermediários criados nesta chamada.
        if temp is not None:
            for p in temp.iterdir():p.unlink()
            temp.rmdir()
    except Exception as erro:
        entrada['tentativas'][-1].update(status='erro',erro=str(erro),fim=agora());atualizar_manifesto(entrada)
        registrar_recurso(inicio,agora(),'erro',str(erro));raise


def montar_painel():
    """Vista em escala real; asset alto ao fundo, sem redimensionar peças."""
    global OBJ,COL
    limpar();materiais()
    locais={'rua_pavimento_trecho':(-8,-10,0),'rua_pavimento_trecho_b':(1,-10,0),
        'rua_casa_a':(-8,3,0),'rua_casa_c_comercio':(0,3,0),'rua_casa_b':(8,3,0),
        'rua_muro_modulo':(-10,-3,0),'rua_muro_modulo_b':(-7.7,-3,0),'rua_muro_modulo_c':(-10,-6,0),'rua_muro_modulo_d':(-7.7,-6,0),'rua_muro_pilar_b':(-6.2,-6,0),'rua_muro_pilar':(-6.2,-3,0),
        'rua_portao_social':(-5.3,-3,0),'rua_portao_garagem':(-2.7,-3,0),
        'rua_caixa_dagua':(0,-3,0),'rua_laje_ferros':(1.7,-3,0),'rua_laje_varal':(4.0,-3,0),'rua_laje_antena':(6.4,-3,0),'rua_poste':(11,4,0)}
    for nome in ORDEM:
        caminho=MODELOS/(nome+'.glb')
        if not caminho.exists():continue
        anteriores=set(bpy.data.objects);bpy.ops.import_scene.gltf(filepath=str(caminho))
        novos=set(bpy.data.objects)-anteriores
        for o in novos:
            if '-colonly' in o.name or '-convcolonly' in o.name:o.hide_render=True
        for o in novos:
            if o.parent is None:o.location+=Vector(locais[nome])
    # Silhueta humana de referência: base 0, topo 1,65 m.
    x,y,z=8.0,-4.0,0
    caixa('Referencia_165_tronco',(x,y,.99),(.36,.18,.48),'escuro',.035)
    for dx in (-.105,.105):tubo('Referencia_perna',[(x+dx,y,.06),(x+dx,y,.78)],.063,'escuro',8)
    for dx in (-.235,.235):tubo('Referencia_braco',[(x+dx*.84,y,1.19),(x+dx,y,.75)],.045,'escuro',8)
    cilindro('Referencia_pescoco',(x,y,1.30),.052,.20,'escuro',12)
    for dx in (-.105,.105):caixa('Referencia_pe',(x+dx,y-.04,.035),(.13,.25,.07),'escuro',.012)
    cilindro('Referencia_cabeca',(x,y,1.50),.105,.30,'escuro',16,raio2=.085)
    texto('Legenda_escala','1,65 m',(x,-4.2,.20),.18,'creme')
    cam,piso,sun=luz_previa();cena=bpy.context.scene;cena.render.resolution_x=2600;cena.render.resolution_y=1600
    cam.data.type='ORTHO';cam.data.ortho_scale=36;cam.location=(23,-34,25);apontar(cam,(0,-1.5,2.0))
    cena.render.filepath=str(PREVIAS/'painel_B.png');bpy.ops.render.render(write_still=True);medir_vram()
    print('PAINEL_CONCLUIDO',flush=True)


def painel():
    global ALVO_ATUAL,PICO
    ALVO_ATUAL='painel_B';PICO=0;inicio=agora();registrar_recurso(inicio,None,'em_execucao')
    doc=json.loads(MANIFESTO.read_text()) if MANIFESTO.exists() else {}
    tentativa=dict(inicio=inicio,status='em_execucao',metodo='Cycles GPU, mesma escala métrica para todas as peças')
    try:
        montar_painel();medir_vram();fim=agora();tentativa.update(fim=fim,status='produzido_aguardando_revisao',vram_pico_gib=PICO)
        registrar_recurso(inicio,fim,'concluido',arquivos=[str(PREVIAS/'painel_B.png')])
    except Exception as erro:
        tentativa.update(fim=agora(),status='erro',erro=str(erro));registrar_recurso(inicio,agora(),'erro',str(erro));raise
    finally:
        painel_info=doc.setdefault('painel_B',dict(tentativas=[],aprovacao_visual='pendente'))
        painel_info['tentativas'].append(tentativa);MANIFESTO.write_text(json.dumps(doc,indent=2,ensure_ascii=False)+'\n')


def licencas():
    (MODELOS/'LICENCAS_B.md').write_text('''# Arquitetura procedural — Rua de Manguinhos\n\nTodos os GLBs do agente B (`rua_casa_*`, `rua_pavimento_*`, `rua_muro_*`, `rua_portao_*`, `rua_poste`, `rua_caixa_dagua`, `rua_laje_*`) e todos os materiais tileáveis `rua_` em `assets/texturas/rua_manguinhos` são obras próprias do projeto, disponibilizadas sob CC0 1.0 Universal.\n\nGeometria e texturas são calculadas pelos scripts `arquitetura_blender.py`, `materiais_blender.py` e módulos `arq_volumes.py`, `arq_desgaste.py` e `arq_final.py`. Não foram utilizadas imagens externas, geração por IA, marcas ou logotipos. Nome comercial fictício: Mercearia do Largo. Letras e números são malhas de traços vetoriais autorais definidos no gerador; nenhuma fonte externa é utilizada.\n\nOs seis conjuntos são PNG 1024: `rua_{alvenaria_bloco,reboco_pintado,concreto,metal_pintado,asfalto,ceramica_fachada}_{albedo,normal,orm}.png`. Albedo sRGB; normal e ORM em dados lineares. Normal OpenGL +Y; ORM R=AO, G=roughness, B=metallic. Períodos físicos em metros no manifesto.\n\nGLBs com bake têm atlas individuais 1024, exceto as três casas (2048 para a área de fachada e legibilidade dos detalhes, conforme exceção do contrato). Normais, rugosidade e AO são assados em Cycles, não dependem de shaders de Blender no Godot. A cor incorpora 20% do AO para leitura sem SSAO. Superfícies metálicas pintadas/oxidadas usam metallic=0 explícito.\n\nAcabamento final: os quatro muros usam mapas `rua_detalhe_{bloco,reboco,concreto}_{albedo,normal,orm}.png`, 1024 px por período de 1,20 m, UV métrica repetida e máscara ampla de desgaste em COLOR_0. As placas de calçada usam o mesmo concreto detalhado, mantendo atlas no resto do pavimento. Os mapas adicionais também são procedurais e CC0. Plaquetas das casas permanecem vazias; a numeração por lote cabe à integração.\n\nAprovação técnica e visual: pendente, a cargo do orquestrador.\n''',encoding='utf-8')


def main():
    ap=argparse.ArgumentParser(description=__doc__);ap.add_argument('--somente',choices=ORDEM,nargs='+');ap.add_argument('--previas',action='store_true')
    ap.add_argument('--apenas-materiais',action='store_true');ap.add_argument('--apenas-painel',action='store_true');ap.add_argument('--refazer-materiais',action='store_true')
    args=ap.parse_args(sys.argv[sys.argv.index('--')+1:] if '--' in sys.argv else [])
    for pasta in (MODELOS,TEXTURAS,PREVIAS,RELATORIOS):pasta.mkdir(parents=True,exist_ok=True)
    configurar_cycles_gpu(bpy.context.scene,48)
    mb.gerar_conjuntos(TEXTURAS,args.refazer_materiais)
    from arq_final import gerar_detalhes
    gerar_detalhes(TEXTURAS)
    salvar_catalogo_materiais();licencas()
    if args.apenas_materiais:return
    parar=threading.Event()
    def monitorar():
        while not parar.wait(.5):medir_vram()
    monitor=threading.Thread(target=monitorar,daemon=True);monitor.start()
    try:
        if args.apenas_painel:painel();return
        for nome in args.somente or ORDEM:construir(nome,args.previas)
        if not args.somente and args.previas:painel()
    finally:
        parar.set();monitor.join(timeout=5)


if __name__=='__main__':main()
