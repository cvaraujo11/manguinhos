"""Gráfica de Manguinhos: primitivas, bake e exportador reutilizados do laboratório."""
import argparse
import json
import math
from pathlib import Path
import sys
import time
import bpy
import bmesh
from mathutils import Vector

sys.path.insert(0, str(Path(__file__).resolve().parent))
import laboratorio_blender as lab
from laboratorio_blender import ms, mb

P = Path('/content')
SHADER_BASE = ms.montar_shader


def shader_grafica(mat, chave, pasta_tex, imagem_bake):
    alvo = SHADER_BASE(mat, chave, pasta_tex, imagem_bake)
    # O balcão também precisa de marcas locais, não riscos atravessando o MDF.
    for n in mat.node_tree.nodes:
        if n.bl_idname == 'ShaderNodeTexNoise' and abs(n.inputs['Scale'].default_value-3.2)<.01:
            n.inputs['Scale'].default_value=18
        if n.bl_idname == 'ShaderNodeBevel':
            n.inputs['Radius'].default_value=.006
    if chave == 'formica_g':
        nt=mat.node_tree
        coord=nt.nodes.new('ShaderNodeTexCoord').outputs['Object']
        xyz=nt.nodes.new('ShaderNodeSeparateXYZ');nt.links.new(coord,xyz.inputs[0])
        bordas=[]
        for eixo,inicio,fim in [('X',.765,.795),('Y',.27,.298)]:
            ab=nt.nodes.new('ShaderNodeMath');ab.operation='ABSOLUTE'
            nt.links.new(xyz.outputs[eixo],ab.inputs[0])
            bordas.append(ms._rampa(nt,ab.outputs[0],inicio,fim))
        maior=nt.nodes.new('ShaderNodeMath');maior.operation='MAXIMUM'
        for i,b in enumerate(bordas):nt.links.new(b,maior.inputs[i])
        lascas=ms._rampa(nt,ms._ruido(nt,coord,72,5,.65,w=13),.59,.70)
        mask=nt.nodes.new('ShaderNodeMath');mask.operation='MULTIPLY'
        nt.links.new(maior.outputs[0],mask.inputs[0]);nt.links.new(lascas,mask.inputs[1])
        pr=next(n for n in nt.nodes if n.bl_idname=='ShaderNodeBsdfPrincipled')
        cor=pr.inputs['Base Color'].links[0].from_socket
        nt.links.new(ms._misturar(nt,cor,(.32,.19,.085),mask.outputs[0]),pr.inputs['Base Color'])
        nt.nodes.active=alvo
    return alvo


ms.montar_shader = shader_grafica


def materiais():
    lab.configurar_materiais()
    c = lab.material_cfg
    ms.CONFIG_MATERIAL.update({
        'mdf_g': c((.22,.13,.075),(.52,.32,.15),riscos=.28,manchas=.28,forca_borda=1.3),
        'formica_g': c((.48,.49,.45),(.40,.25,.12),riscos=.45,manchas=.4,forca_borda=1.5),
        'bege_g': c((.62,.57,.43),(.72,.67,.52),riscos=.25,manchas=.35,sujeira=.25,forca_borda=.55),
        'cinza_g': c((.23,.25,.24),(.40,.42,.38),riscos=.35,manchas=.3),
        'verde_g': c((.035,.18,.13),(.28,.31,.20),ferrugem=.2),
        'papel_g': c((.87,.84,.74),(.91,.88,.8),riscos=0,manchas=.12,sujeira=.08,forca_borda=.15),
        'caixa_g': c((.43,.28,.14),(.65,.47,.26),riscos=.1,manchas=.25),
        'resma_g': c((.78,.78,.68),riscos=0,manchas=.1,sujeira=.06,forca_borda=.1),
        'cartaz_g': c((.8,.8,.7),riscos=.08,manchas=.16,sujeira=.1,forca_borda=.15),
        'grade_g': c((.55,.55,.5),riscos=.4,manchas=.3),
        'visor_g': c((.15,.3,.2),riscos=.03,manchas=.04,sujeira=.02,forca_borda=0),
        'visor_impressora_g': c((.15,.3,.2),riscos=.03,manchas=.04,sujeira=.02,forca_borda=0),
        'vermelho_g': c((.28,.025,.018),(.5,.12,.06)),
        'folha_clara': c((.065,.25,.024),riscos=0,manchas=.08,sujeira=0,forca_borda=0),
        'folha_escura': c((.025,.15,.012),riscos=0,manchas=.08,sujeira=0,forca_borda=0),
        'raquis': c((.12,.23,.035),riscos=0,manchas=.05,sujeira=0,forca_borda=0),
        'estofado_g': c((.14,.022,.025),(.32,.16,.13),riscos=.1,manchas=.5,sujeira=.2),
    })
    for chave, arq in [('resma_g','resma'),('cartaz_g','cartaz'),('grade_g','grade'),('visor_g','visor')]:
        lab.FONTES[chave] = P/f'texturas_grafica/{arq}.png'
    lab.FONTES['visor_impressora_g']=P/'texturas_grafica/visor_impressora.png'


def caixa(chave,w,h,d,x,y,z,**kw):
    return ms.caixa(chave,w,h,d,x,y,z,**kw)


def horizontal(chave,w,d,x,y,z,nome):
    o=ms._objeto(nome,[ms.G(x-w/2,y,z+d/2),ms.G(x+w/2,y,z+d/2),
                       ms.G(x+w/2,y,z-d/2),ms.G(x-w/2,y,z-d/2)],[(0,1,2,3)],chave)
    uv=o.data.uv_layers.new(name='UV_original')
    for l,t in zip(uv.data,[(0,0),(1,0),(1,1),(0,1)]): l.uv=t
    ms.PARTES.append(o)
    return o


def papeis(x,y,z,w=.21,d=.297,quant=5):
    for i in range(quant):
        caixa('papel_g',w,.0007,d,x+ms.RNG.uniform(-.008,.008),y+i*.001,z+ms.RNG.uniform(-.008,.008),
              bevel=0,rot_y=ms.RNG.uniform(-4,4),nome='folha_solteira')


def pes(w,d,h=.012):
    for x in [-w/2+.025,w/2-.025]:
        for z in [-d/2+.025,d/2-.025]:
            ms.cilindro('borracha_lab',.012,h,x,0,z,seg=8,nome='pe_borracha')


def balcao():
    caixa('preto',1.50,.075,.50,0,0,0,bevel=.003,nome='rodape')
    caixa('mdf_g',1.56,.92,.018,0,.075,.265,bevel=.002,nome='painel_frente')
    for x in [-.77,.77]: caixa('mdf_g',.024,.94,.54,x,.075,0,nome='lateral')
    caixa('formica_g',1.60,.035,.60,0,.995,0,bevel=.003,nome='tampo_formica')
    for x in [-.52,0,.52]:
        caixa('mdf_g',.505,.59,.018,x,.12,-.265,nome='porta_atendente')
        caixa('mdf_g',.505,.18,.021,x,.73,-.265,nome='gaveta')
        ms.tubo('preto',(x-.065,.81,-.28),(x+.065,.81,-.28),.005,seg=8,nome='puxador')
    for x in [-.78,.78]: caixa('preto',.013,.91,.005,x,.085,.278,bevel=0,nome='fita_borda')
    # Papel e formulário dentro do envelope, sem ocupar o posto do cliente.
    papeis(-.47,1.03,-.05,quant=12)
    caixa('papel_g',.22,.008,.30,.45,1.03,-.05,bevel=.001,nome='bloco_pedidos')
    ms.tubo('azul',(.38,1.041,.08),(.50,1.041,.08),.003,seg=8,nome='caneta')


def impressora():
    pes(.51,.49)
    caixa('bege_g',.52,.29,.47,0,.012,-.012,bevel=.015,seg=2,nome='carcaca_laser')
    caixa('cinza_g',.50,.07,.45,0,.302,-.01,bevel=.009,nome='separador_saida')
    caixa('cavidade',.37,.075,.12,-.03,.315,.19,bevel=.003,nome='boca_saida')
    caixa('bege_g',.44,.012,.17,-.025,.308,.18,nome='bandeja_saida')
    papeis(-.025,.322,.18,w=.21,d=.15,quant=3)
    caixa('bege_g',.55,.058,.49,0,.398,-.015,bevel=.009,seg=2,nome='scanner')
    caixa('preto',.49,.006,.425,0,.457,-.015,bevel=.003,nome='junta_tampa')
    caixa('bege_g',.52,.036,.45,0,.464,-.025,bevel=.008,seg=2,nome='tampa_scanner')
    caixa('bege_g',.32,.055,.30,-.035,.50,-.04,bevel=.012,seg=2,nome='alimentador_automatico')
    caixa('cinza_g',.29,.012,.27,-.035,.555,-.04,bevel=.004,nome='entrada_originais')
    caixa('bege_g',.30,.032,.12,-.035,.568,-.12,bevel=.005,nome='guia_adf')
    papeis(-.035,.57,-.02,w=.21,d=.15,quant=3)
    caixa('bege_g',.22,.045,.11,.155,.429,.25,bevel=.007,nome='console')
    horizontal('visor_impressora_g',.086,.042,.105,.475,.25,'visor_lcd')
    for i in range(3):
        for j in range(3): caixa('cinza_g',.011,.003,.011,.18+i*.018,.475,.23+j*.018,bevel=.002,nome='tecla')
    ms.cilindro('led',.009,.003,.23,.475,.285,seg=12,nome='iniciar')
    caixa('bege_g',.46,.10,.015,0,.035,.232,bevel=.004,nome='gaveta_papel')
    caixa('cavidade',.14,.012,.005,0,.105,.242,bevel=.002,nome='puxador_gaveta')
    for i in range(13): caixa('cavidade',.0015,.003,.17,.261,.15+i*.007,-.02,bevel=0,nome='ventilacao')
    for x in [-.22,.22]: lab.parafuso(x,.27,.225)


def guilhotina():
    pes(.42,.37,h=.008)
    caixa('verde_g',.45,.025,.40,0,.008,0,bevel=.004,nome='base_guilhotina')
    horizontal('grade_g',.38,.35,-.025,.0332,0,'mesa_quadriculada')
    caixa('aco_lab',.016,.012,.37,.207,.033,0,bevel=.001,nome='lamina_fixa')
    caixa('aluminio',.37,.017,.012,-.025,.034,-.17,nome='regua_batente')
    ms.barra('aco_lab',(.208,.055,-.17),(.208,.173,.16),.015,.005,nome='lamina_movel')
    ms.tubo('preto',(.208,.168,.15),(.208,.192,.195),.009,seg=12,nome='cabo_alavanca')
    ms.tubo('aco_lab',(.19,.05,-.17),(.223,.05,-.17),.012,seg=12,nome='pivo')
    for x in [-.13,.05]: lab.parafuso(x,.043,-.17)
    papeis(-.04,.035,.015,w=.21,d=.25,quant=3)


def encadernadora():
    pes(.40,.32,h=.008)
    caixa('cinza_g',.42,.043,.35,0,.008,0,bevel=.009,seg=2,nome='base_encadernadora')
    caixa('bege_g',.38,.057,.11,0,.051,-.09,bevel=.007,nome='cabecote_puncao')
    caixa('cavidade',.33,.005,.004,0,.054,-.027,bevel=0,nome='entrada_folhas')
    for i in range(22):
        x=-.158+i*.015
        caixa('aco_lab',.004,.012,.019,x,.106,-.09,bevel=.0005,nome='dente_espiral')
    for x in [-.19,.19]:
        ms.barra('preto',(x,.065,-.10),(x,.137,.12),.011,.008,nome='braco_alavanca')
    ms.tubo('preto',(-.19,.14,.12),(.19,.14,.12),.010,seg=12,nome='pegador')
    caixa('aluminio',.34,.003,.016,0,.052,.03,nome='regua_formato')
    papeis(-.02,.054,.09,w=.21,d=.13,quant=3)


def plastificadora():
    pes(.38,.13,h=.008)
    caixa('cinza_g',.40,.075,.15,0,.008,0,bevel=.020,seg=3,nome='carcaca_plastificadora')
    caixa('cavidade',.34,.006,.003,0,.035,.0755,bevel=.002,nome='entrada_filme')
    caixa('preto',.34,.004,.018,0,.03,.065,bevel=.001,nome='rolete')
    caixa('cavidade',.34,.005,.003,0,.035,-.0755,bevel=.001,nome='saida_filme')
    ms.cilindro('led',.003,.001,-.145,.084,.02,seg=10,nome='led_pronto')
    ms.cilindro('vermelho_g',.003,.001,-.16,.084,.02,seg=10,nome='led_aquecendo')
    caixa('preto',.015,.004,.025,.155,.083,0,bevel=.002,nome='chave')
    caixa('bege_g',.12,.005,.035,-.02,.084,0,bevel=.002,nome='instrucoes')
    # Saliência de ajuste traseira determina os 10 cm solicitados.
    caixa('preto',.04,.014,.023,.15,.086,-.047,bevel=.003,nome='liberar_rolo')


def estante():
    for x in [-.435,.435]:
        for z in [-.185,.185]:
            caixa('cinza_g',.027,1.80,.025,x,0,z,bevel=.001,nome='montante_aco')
            for y in [.08+i*.12 for i in range(14)]:
                caixa('cavidade',.008,.005,.001,x,y,z+.013,bevel=0,nome='furo_regulagem')
    for andar,y in enumerate([.08,.42,.76,1.10,1.47]):
        caixa('cinza_g',.89,.025,.40,0,y,0,bevel=.001,nome='prateleira')
        caixa('cinza_g',.87,.035,.006,0,y-.025,.195,bevel=.001,nome='saia_prateleira')
        if andar in [0,3]:
            for x in [-.225,.225]:
                caixa('caixa_g',.36,.23,.31,x,y+.025,0,bevel=.004,nome='caixa_papel')
                caixa('bege_g',.035,.001,.31,x,y+.256,0,bevel=0,nome='fita_embalagem')
                lab.painel('resma_g',.18,.12,x,y+.09,.156,'rotulo_caixa')
        else:
            for coluna,x in enumerate([-.28,0,.28]):
                for i in range(3+(coluna+andar)%2):
                    yy=y+.025+i*.05
                    caixa('papel_g',.22,.048,.30,x,yy,0,bevel=.001,nome='resma_papel')
                    lab.painel('resma_g',.214,.043,x,yy+.002,.151,'embalagem_resma')
            if andar==4: papeis(-.23,y+.23,0,quant=8)
    # Cruzeta traseira de chapa, típica de estante de parafusar.
    for s in [-1,1]: ms.barra('aco_lab',(s*.42,.12,-.19),(-s*.42,1.72,-.19),.014,.002,nome='cruzeta')


def maquininha():
    caixa('preto',.08,.032,.17,0,0,0,bevel=.009,seg=3,nome='carcaca_terminal')
    caixa('cinza_g',.074,.007,.11,0,.031,-.021,bevel=.003,nome='painel_teclado')
    horizontal('visor_g',.053,.046,0,.0385,-.043,'visor')
    for i in range(3):
        for j in range(4):
            chave='vermelho_g' if j==3 and i==0 else ('led' if j==3 and i==2 else 'bege_g')
            caixa(chave,.014,.002,.010,-.021+i*.021,.038,-.003+j*.015,bevel=.001,nome='tecla')
    caixa('cavidade',.049,.002,.001,0,.013,.085,bevel=.0004,nome='entrada_cartao')
    caixa('cavidade',.001,.003,.09,.0398,.026,.005,bevel=.0004,nome='leitor_lateral')


def banqueta():
    ms.cilindro('estofado_g',.195,.070,0,.68,0,r2=.19,seg=48,bevel=.008,nome='assento_estofado')
    ms.cilindro('preto',.186,.014,0,.669,0,seg=32,nome='fundo_assento')
    estrutura_banqueta()


def estrutura_banqueta():
    for sx in [-1,1]:
        for sz in [-1,1]:
            ms.tubo('chapa',(sx*.18,.012,sz*.18),(sx*.12,.72,sz*.12),.012,seg=10,nome='perna')
            ms.cilindro('borracha_lab',.014,.017,sx*.18,0,sz*.18,seg=10,nome='ponteira')
        ms.tubo('chapa',(sx*.16,.25,-.16),(sx*.16,.25,.16),.008,seg=8,nome='apoio_lateral')
        ms.tubo('chapa',(-.16,.25,sx*.16),(.16,.25,sx*.16),.008,seg=8,nome='apoio_pes')


def corrigir_banqueta(o):
    """Preserva a parte macia do TRELLIS e troca as pernas duplicadas por quatro tubos."""
    z0,z1=ms.limites(o)[2];corte=z0+(z1-z0)*.86
    bm=bmesh.new();bm.from_mesh(o.data)
    bmesh.ops.delete(bm,geom=[v for v in bm.verts if v.co.z<corte],context='VERTS')
    bordas=[e for e in bm.edges if e.is_boundary]
    if bordas:bmesh.ops.holes_fill(bm,edges=bordas,sides=0)
    bmesh.ops.recalc_face_normals(bm,faces=list(bm.faces))
    bm.to_mesh(o.data);bm.free();o.data.update()
    ms.ajustar_ao_alvo(o,[.40,.075,.40])
    for v in o.data.vertices:v.co.z+=.675
    ms.PARTES[:]=[o]
    ms.cilindro('preto',.186,.014,0,.67,0,seg=32,nome='chapa_sob_assento')
    estrutura_banqueta()
    return ms.juntar()


def cartaz():
    caixa('papel_g',.42,.60,.002,0,0,0,bevel=0,nome='chapa_cartaz')
    lab.painel('cartaz_g',.42,.60,0,0,.0015,'precos_pillow')


def samambaia():
    """20 frondes com 48 pinas cada, lâminas côncavas e recortes no contorno.

    Nada de losangos nem alfa: cada pina tem base larga, ombros serrados,
    ápice estreito e nervura em relevo. Folhas alternadas e planos torcidos.
    """
    ms.cilindro('preto',.045,.105,0,0,0,r2=.066,seg=32,nome='vaso_plastico')
    ms.toro('preto',.065,.004,0,.104,0,seg=32,seg_r=6,nome='borda_vaso')
    ms.cilindro('terra',.060,.003,0,.101,0,seg=24,nome='terra')
    for i in range(20):
        a=i*2.399963+ms.RNG.uniform(-.12,.12)
        r=Vector((math.cos(a),0,math.sin(a)))
        lat=Vector((-math.sin(a),0,math.cos(a)))
        jovem=i>=15
        alcance=ms.RNG.uniform(.075,.12) if jovem else ms.RNG.uniform(.15,.185)
        alto=ms.RNG.uniform(.18,.24) if jovem else ms.RNG.uniform(.13,.18)
        queda=.03 if jovem else ms.RNG.uniform(.04,.08)
        def centro(t):
            return r*(.006+alcance*t)+Vector((0,.104+alto*math.sin(t*math.pi*.72)-queda*t*t,0))
        for k in range(10):
            ms.tubo('raquis',tuple(centro(k/10)),tuple(centro((k+1)/10)),.00055*(1-k/13),seg=3,tampas=False,nome='raquis_curva')
        verts=[];faces=[]
        for k in range(24):
            for sinal in [-1,1]:
                t=.11+k*.037+(sinal+1)*.005
                c=centro(t)
                tang=(centro(min(1,t+.005))-centro(t-.005)).normalized()
                lado=(lat*sinal*.88+tang*.32).normalized()
                norm=tang.cross(lat).normalized()
                if norm.y<0: norm=-norm
                # Rotação de cada lâmina em torno da ráquis quebra a planta planar.
                norm=(norm+lat*ms.RNG.uniform(-.28,.28)).normalized()
                comp=(.018+.029*math.sin(math.pi*t)**.7)*(1-.50*t)*(1-t)**.28*ms.RNG.uniform(.88,1.12)
                larg=.0045*(1-.50*t)*ms.RNG.uniform(.9,1.2)
                # Oito pontos de contorno: pequenas incisões nos ombros da pina.
                cont=[(0,-.55),(.25,-1),(.39,-.73),(.60,-.82),(1,0),(.64,.73),(.36,.68),(.19,1)]
                base=len(verts)
                for u,v in cont:
                    pt=c+lado*(comp*u)+tang*(larg*v)+norm*(.0017*math.sin(math.pi*u)-.001*u*u)
                    verts.append(ms.G(*pt))
                verts.append(ms.G(*(c+lado*(comp*.43)+norm*.0025)))
                for j in range(8): faces.append((base+j,base+(j+1)%8,base+8))
        o=ms._objeto('pinas_lanceoladas',verts,faces,'folha_clara' if i%3 else 'folha_escura')
        ms.PARTES.append(o)


CONSTRUIR={'balcao_atendimento':balcao,'impressora_multifuncional':impressora,
    'guilhotina_papel':guilhotina,'encadernadora_espiral':encadernadora,'plastificadora':plastificadora,
    'estante_resmas':estante,'maquininha_cartao':maquininha,'cadeira_balcao':banqueta,
    'cartaz_precos':cartaz,'samambaia_vaso':samambaia}


def executar(a):
    inicio=time.time();cfg=json.loads(a.config.read_text())['pecas'][a.peca]
    bpy.ops.wm.read_factory_settings(use_empty=True)
    ms.PARTES.clear();ms.MATERIAIS.clear();lab.FONTES.clear()
    ms.RNG.seed(cfg['semente_geometria']);materiais()
    if a.entrada:
        ms.CONFIG_MATERIAL['ia'].update(riscos=.10,manchas=.35,sujeira=.12,forca_borda=.30)
        o=lab.importar_trellis(a.entrada,a.giro)
        if a.peca=='cadeira_balcao':o=corrigir_banqueta(o)
    else:
        CONSTRUIR[a.peca]();o=ms.juntar()
    ajuste=ms.ajustar_ao_alvo(o,cfg['alvo_m_LxAxP'])
    if not o.data.uv_layers:o.data.uv_layers.new(name='UV_original')
    uv=o.data.uv_layers.new(name='UV_bake');o.data.uv_layers.active=uv;uv.active_render=True
    ms.suavizar(o);ms.desdobrar(o);ms.configurar_cycles(True,32)
    img=lab.assar(o,cfg['textura_px'],a.peca)
    while len(o.data.uv_layers)>1:o.data.uv_layers.remove(o.data.uv_layers['UV_original'])
    ms.material_final(o,img,.72,a.peca)
    for face in o.data.polygons:face.material_index=0
    bpy.context.view_layer.update()
    tri=sum(len(f.vertices)-2 for f in o.data.polygons);assert tri<10000,tri
    a.saida.mkdir(parents=True,exist_ok=True);a.previas.mkdir(parents=True,exist_ok=True)
    o.name=a.peca;mb.exportar_glb(o,a.saida/f'{a.peca}.glb')
    cam=ms.preparar_estudio(o,True,48,800);ms.renderizar(cam,o,a.peca,a.previas)
    dados=dict(peca=a.peca,triangulos=tri,alvo_LxAxP=cfg['alvo_m_LxAxP'],
        medidas_LxAxP=[round(o.dimensions.x,6),round(o.dimensions.z,6),round(o.dimensions.y,6)],
        ajuste=ajuste,textura_px=cfg['textura_px'],metallic=0,entrada_trellis=str(a.entrada) if a.entrada else None,
        giro=a.giro,segundos=round(time.time()-inicio,2),bake='Cycles OptiX cor, Bevel/AO/manchas/riscos; 32 amostras')
    (a.previas/f'{a.peca}_dados.json').write_text(json.dumps(dados,indent=2,ensure_ascii=False))
    print('GRAFICA_OK',json.dumps(dados),flush=True)


if __name__=='__main__':
    p=argparse.ArgumentParser();p.add_argument('peca')
    p.add_argument('--config',type=Path,default=P/'grafica.json');p.add_argument('--entrada',type=Path)
    p.add_argument('--giro',type=float,default=0)
    p.add_argument('--saida',type=Path,default=P/'saida_grafica/modelos')
    p.add_argument('--previas',type=Path,default=P/'saida_grafica/previas')
    executar(p.parse_args(sys.argv[sys.argv.index('--')+1:]))
