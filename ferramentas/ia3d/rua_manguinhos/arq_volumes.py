"""Complementos arquitetônicos e pavimento da segunda revisão visual."""
import math
import numpy as np
from arq_desgaste import fractal, ruido


# Valores exatos da entrega integrada em 455f3c8.
DESLOCAMENTOS_INTEGRADOS={'rua_casa_a': [0.0, 0.04999983310699463, 0.0], 'rua_casa_b': [0.0, 0.04999983310699463, 0.0], 'rua_muro_modulo': [0.0, 0.0, 0.0], 'rua_muro_modulo_b': [0.0, 0.0, 0.0], 'rua_pavimento_trecho': [0.0, 0.0, 0.0], 'rua_pavimento_trecho_b': [0.0, 0.0, 0.0]}
DESLOCAMENTOS_INTEGRADOS.update({'rua_muro_pilar': [0.0, 0.0, 0.0], 'rua_casa_c_comercio': [0.0, 0.05000567436218262, 0.0]})


def laterais(a,w,f,b,altura,mat,z0=0,pintura=None,col_frente=None):
    # Faixa frontal pintada vira apenas 20 cm na quina.
    for x in (-w/2+.10,w/2-.10):
        if pintura:
            a.caixa('Quina_reboco_pintado',(x,f+.10,z0+altura/2),(.20,.20,altura),pintura)
            a.caixa('Empena_sem_pintura',(x,(f+.20+b)/2,z0+altura/2),(.20,b-f-.20,altura),mat)
        else:a.caixa('Empena_sem_pintura',(x,(f+b)/2,z0+altura/2),(.20,b-f,altura),mat)
        fc=f if col_frente is None else col_frente
        a.col('Parede_lateral',(x,(fc+b)/2,z0+altura/2),(.20,b-fc,altura))
    a.caixa('Parede_fundos_crua',(0,b-.10,z0+altura/2),(w,.20,altura),mat)
    a.col('Fundos',(0,b-.10,z0+altura/2),(w,.20,altura))


def entrada(a,w,y,h):
    x=w/2-.38
    a.tubo('Pe_de_galinha',[(x,y-.09,h-.40),(x,y-.09,h-.08),(x-.13,y-.09,h-.08)],.012,'ferro',6)
    for dx in (-.13,0,.13):
        a.cilindro('Isolador_entrada',(x+dx,y-.09,h-.08),.032,.08,'ceramica',8)
        a.tubo('Cabo_ramal',[(x+dx,y-.10,h-.04),(x+dx-.18,y-.16,h-.12),(x+dx-.32,y-.18,h-.02)],.004,'ferro',5)


def ar_condicionado(a,x,y,z):
    a.caixa('Caixa_ar_janela',(x,y-.17,z),(.63,.40,.38),'concreto_claro',.012)
    a.caixa('Grade_ar_janela',(x,y-.377,z),(.53,.025,.28),'escuro')
    for i in range(7):a.caixa('Aleta_ar',(x,y-.395,z-.12+i*.04),(.52,.018,.012),'aluminio')
    for dx in (-.25,.25):a.tubo('Suporte_ar',[(x+dx,y-.04,z-.20),(x+dx,y-.35,z-.20),(x+dx,y-.04,z-.48)],.012,'ferro',6)
    a.tubo('Dreno_ar',[(x+.3,y-.14,z-.16),(x+.36,y-.14,z-.43),(x+.36,y-.14,z-.70)],.009,'concreto_claro',6)


def rufo(a,w,f,z):
    a.caixa('Rufo_dobrado',(0,f-.06,z),(w-.15,.16,.025),'aluminio',.003)
    a.caixa('Dobra_rufo',(0,f-.13,z-.035),(w-.15,.025,.07),'aluminio')


def casa_a(a):
    w=5.90;f=-3.04;b=3.50;w2=5.40;f2=-2.16;f2_col=-2.56
    laterais(a,w,f,b,2.88,'chapisco',pintura='reboco_a')
    ab=[(-1.43,.88,.08,2.18),(.88,1.35,1.10,2.28)]
    a.parede_fachada(w,f,0,2.88,ab,'reboco_a');a.porta(-1.43,f);a.janela(.88,f,1.10,1.35,1.18)
    a.caixa('Piso_recuo',(0,-3.27,.04),(w,.36,.08),'ceramica')
    a.laje(w,f-.25,b,2.96,0)
    laterais(a,w2,f2,b,2.76,'bloco',3.04,col_frente=f2_col)
    ab2=[(-1.25,1.25,4.10,5.28),(1.10,1.25,4.10,5.28)]
    a.parede_fachada(w2,f2,3.04,5.80,ab2,'bloco')
    for x in (-1.25,1.10):
        a.janela(x,f2,4.10,1.25,1.18,grade=False)
        for dz in (.12,.36,.60,.84,1.08):a.caixa('Grade_horizontal_superior',(x,f2-.13,4.10+dz),(1.22,.028,.017),'ferro')
        for dx in (-.52,0,.52):a.caixa('Montante_grade_superior',(x+dx,f2-.13,4.69),(.018,.028,1.16),'ferro')
    for x in (-w2/2+.08,w2/2-.08):a.caixa('Pilar_concreto',(x,f2-.008,4.42),(.16,.22,2.76),'reboco_cru')
    # Canto sem platibanda deixa os ferros legíveis sem ultrapassar 6,30 m.
    rf=f2-.25;a.laje(w2,rf,b,5.88,0)
    a.caixa('Platibanda_esquerda',(-w2/2+.08,(rf+b)/2,6.105),(.16,b-rf,.29),'bloco')
    a.caixa('Platibanda_direita_incompleta',(w2/2-.08,(rf+.45+b)/2,6.105),(.16,b-rf-.45,.29),'bloco')
    a.caixa('Platibanda_frontal_incompleta',(-.225,rf+.08,6.105),(w2-.45,.16,.29),'bloco')
    a.caixa('Capa_platibanda_incompleta',(-.225,rf+.08,6.275),(w2-.45+.04,.23,.05),'concreto_claro',.006)
    a.ferros((w2/2-.21,rf+.23,5.96),.33)
    a.detalhes_fachada(w,f,2.90);entrada(a,w,f,2.9);ar_condicionado(a,1.1,f2,3.59)
    a.col('Frente_terreo',(0,f+.04,1.43),(w,.20,2.86));a.col('Frente_superior',(0,f2_col+.04,4.43),(w2,.20,2.80))
    a.caixa('Piso_base',(0,.15,.035),(w,6.70,.07),'concreto')


def bloco_vazado(a,x,y,z):
    # Oito furos na face de topo exposta; dimensões externas 29×19×9 cm.
    l=.29;p=.09;h=.19
    vs=[(x+sx*l/2,y+sy*p/2,z+sz*h/2) for sz in (-1,1) for sx,sy in ((-1,-1),(1,-1),(1,1),(-1,1))]
    o=a.malha('Bloco_vazado_casca',vs,[(0,3,2,1),(0,1,5,4),(1,2,6,5),(2,3,7,6),(3,0,4,7)],'bloco');o['bloco_peca']=[x,y,z]
    topo=z+h/2
    for i in range(4):
        for j in range(2):
            x0=x-l/2+i*l/4;x1=x0+l/4;y0=y-p/2+j*p/2;y1=y0+p/2
            margem=.008;cx0=x0+margem;cx1=x1-margem;cy0=y0+margem;cy1=y1-margem
            ext=[(x0,y0,topo),(x1,y0,topo),(x1,y1,topo),(x0,y1,topo)]
            interno=[(cx0,cy0,topo),(cx1,cy0,topo),(cx1,cy1,topo),(cx0,cy1,topo)]
            fundo=[(xx,yy,topo-.07) for xx,yy,_ in interno]
            vertices=ext+interno+fundo
            faces=[]
            for k in range(4):
                q=(k+1)%4;faces.extend([(k,q,q+4,k+4),(k+4,q+4,q+8,k+8)])
            o=a.malha('Oito_furos_bloco',vertices,faces,'bloco');o['bloco_peca']=[x,y,z]
            a.malha('Fundo_furos_bloco',fundo,[(0,1,2,3)],'escuro')


def casa_b(a):
    w=4.90;f=-3.04;b=3.50
    laterais(a,w,f,b,2.84,'chapisco',pintura='reboco_b')
    ab=[(-1.25,.88,.08,2.18),(.92,1.32,1.10,2.25)]
    a.parede_fachada(w,f,0,2.84,ab,'reboco_b');a.porta(-1.25,f,mat='verde_claro');a.janela(.92,f,1.10,1.32,1.15)
    for x,tam in ((-2.07,.76),(.82,3.26)):a.caixa('Rodape_ceramica',(x,f-.11,.20),(tam,.024,.40),'ceramica')
    a.caixa('Piso_base',(0,.15,.035),(w,6.70,.07),'concreto');a.laje(w,f-.25,b,2.90,0)
    # Meia parede inacabada, blocos 9×19×29 e dentes descontínuos no topo.
    for j,quant in enumerate((8,7,4)):
        for i in range(quant):
            x=-2.25+i*.30+(j%2)*.15
            if j==2:bloco_vazado(a,x,f+.12,3.075+j*.20)
            else:
                o=a.caixa('Bloco_platibanda_inacabada',(x,f+.12,3.075+j*.20),(.29,.09,.19),'bloco',.002);o['bloco_peca']=[x,f+.12,3.075+j*.20]
            if i<quant-1:a.caixa('Argamassa_junta_vertical',(x+.15,f+.12,3.075+j*.20),(.015,.099,.19),'argamassa')
        if j:a.caixa('Argamassa_assentamento',(-2.25+(j%2)*.15+(quant-1)*.15,f+.12,2.975+j*.20),(quant*.30-.01,.099,.014),'argamassa')
    for x in (-w/2+.18,w/2-.18):a.ferros((x,2.65,2.99),.61)
    a.detalhes_fachada(w,f,2.77);entrada(a,w,f,2.77);ar_condicionado(a,-1.25,f,2.51)
    rufo(a,w,2.95,3.00)
    a.col('Frente_casa',(0,f+.04,1.40),(w,.20,2.80))


def muro(a,variacao=False):
    variante=int(variacao);n=32;xs=np.linspace(-.99,.99,n+1);zeros=np.zeros_like(xs)
    # Faces do núcleo têm poucos pontos para as manchas amplas em COLOR_0.
    vx=np.linspace(-.99,.99,7);zs=(0.,.55,1.55,1.87);vs=[];fs=[]
    for lado in (-1,1):
        inicio=len(vs);vs.extend((float(x),lado*.065,float(z)) for z in zs for x in vx)
        for j in range(3):
            for i in range(6):
                k=inicio+j*7+i;f=(k,k+1,k+8,k+7);fs.append(f if lado<0 else tuple(reversed(f)))
    # Fechamentos lateral, topo e base conservam o envelope do núcleo.
    vs.extend([(-.99,-.065,0),(.99,-.065,0),(.99,.065,0),(-.99,.065,0),(-.99,-.065,1.87),(.99,-.065,1.87),(.99,.065,1.87),(-.99,.065,1.87)])
    k=len(vs)-8;fs.extend(tuple(k+i for i in f) for f in ((0,4,7,3),(1,2,6,5),(4,5,6,7),(0,3,2,1)))
    a.malha('Nucleo_muro',vs,fs,'bloco')
    for lado in (-1,1):
        seed=74+variante*137+(0 if lado<0 else 53);perfil=.75*ruido(xs,zeros,.65,seed)+.25*ruido(xs,zeros,.24,seed+11)
        if variante==0:alturas=.74+.37*perfil+.09*np.sin(xs*3.1)
        elif variante==1:alturas=.42+.58*(xs+.99)/1.98+.24*perfil-.16*np.exp(-((xs+.35)/.25)**2)
        elif variante==2:alturas=1.66+.14*perfil-.13*np.exp(-((xs-.55)/.17)**2)
        else:alturas=.15+.15*perfil+.13*np.exp(-((xs+.62)/.24)**2)
        for camada,yy,hs,mat,linhas in [('Chapisco',lado*.071,alturas+.04+.025*perfil,'reboco_cru',1),('Reboco',lado*.077,alturas,'reboco_b' if variante%2 else 'reboco_a',3)]:
            vs=[(float(x),yy,float(.012+(h-.012)*j/linhas)) for j in range(linhas+1) for x,h in zip(xs,hs)]
            fs=[]
            for j in range(linhas):
                for i in range(n):
                    k=j*(n+1)+i;f=(k,k+1,k+n+2,k+n+1);fs.append(f if lado<0 else tuple(reversed(f)))
            a.malha(camada+'_recorte_'+str(variante),vs,fs,mat)
        vs=[(float(x),lado*.071,float(h)) for x,h in zip(xs,alturas)]+[(float(x),lado*.077,float(h)) for x,h in zip(xs,alturas)]
        fs=[(i,i+1,i+n+2,i+n+1) for i in range(n)]
        if lado<0:fs=[tuple(reversed(f)) for f in fs]
        a.malha('Degrau_reboco_6mm',vs,fs,'reboco_cru')
    a.caixa('Pingadeira_muro',(0,0,1.875),(2,.20,.05),'concreto_claro',.004);a.col('Muro',(0,0,.95),(2,.18,1.90))


def pavimento(a,variacao=False):
    a.malha('Pista_asfalto',[(-4,-2.7,0),(4,-2.7,0),(4,2.7,0),(-4,2.7,0)],[(0,1,2,3)],'asfalto')
    for lado in (-1,1):
        y=lado*2.85
        a.malha('Sarjeta_concreto',[(-4,y-.15,.001),(4,y-.15,.001),(4,y+.15,.001),(-4,y+.15,.001)],[(0,1,2,3)],'sarjeta')
        a.caixa('Base_calcada',(0,lado*3.99,.065),(8,1.62,.13),'concreto');a.caixa('Base_meio_fio',(0,lado*3.09,.065),(8,.18,.13),'concreto')
        # Juntas desencontradas; placas de reposição preservam altura caminhável.
        for i in range(8):
            x0=-4+i;x1=x0+1
            j0=0 if i==0 else a.RNG.uniform(-.06,.06);j1=0 if i==7 else a.RNG.uniform(-.06,.06)
            # O limite seguinte é compartilhado para não sobrepor placas.
            if i==0:limites=[0]+[a.RNG.uniform(-.06,.06) for _ in range(7)]+[0]
            x0+=limites[i];x1+=limites[i+1]
            z=.15;y0=lado*3.18;y1=lado*4.8
            verts=[(x0+.004,y0,z),(x1-.004,y0,z),(x1-.004+(-.025 if i<7 else 0),y1,z),(x0+.004+(.025 if i>0 else 0),y1,z)]
            if lado<0:verts.reverse()
            a.malha('Placa_calcada_reposta' if i in (2,6) else 'Placa_calcada',verts,[(0,1,2,3)],'concreto' if i in (2,6) else ('concreto_claro' if i%3 else 'sarjeta'))
            # Quinas superiores quebradas, até 2 cm, sem alterar envelope do meio-fio.
            cx=-3.5+i;cy=lado*3.09
            contorno=[(-.495,-.09),(.495,-.09),(.495,.09),(-.495,.09)]
            if i in (1,4,6):contorno=[(-.495,-.09),(.46,-.09),(.495,-.055),(.495,.09),(-.495,.09),(-.495,.062),(-.475,.037),(-.495,.012)]
            verts=[(cx+xx,cy+yy,z) for z in (.13,.15) for xx,yy in contorno];k=len(contorno)
            fs=[tuple(reversed(range(k))),tuple(range(k,k*2))]+[(j,(j+1)%k,(j+1)%k+k,j+k) for j in range(k)]
            a.malha('Meio_fio_quina_lascada',verts,fs,'concreto_claro')
        a.col('Calcada',(0,lado*3.9,.075),(8,1.8,.15))
    o=a.malha('Pista-colonly',[(-4,-3,0),(4,-3,0),(4,3,0),(-4,3,0)],[(0,1,2,3)],'asfalto');a.OBJ.remove(o);a.COL.append(o);o.hide_render=True
    remendos=[(-2.8,.65,1.5,.85),(.5,-1.3,2.6,1.0)] if variacao else [(1.5,.85,1.1,.65),(-2.,-1.2,.9,.8)]
    for j,(cx,cy,w,h) in enumerate(remendos):
        vs=[]
        contorno=[(-.50,-.50),(-.17,-.53),(.22,-.47),(.50,-.50),(.48,-.25),(.53,.04),(.49,.50),(.16,.48),(-.12,.53),(-.50,.48),(-.52,.16),(-.48,-.18)]
        for u,v in contorno:
            vs.append((cx+(u+a.RNG.uniform(-.025,.025))*w,cy+(v+a.RNG.uniform(-.025,.025))*h,.002))
        a.malha('Remendo_asfalto_recortado',vs,[tuple(range(len(vs)))],'remendo' if j==0 else 'asfalto_velho')
    cx=-.45 if variacao else 2.10;cy=.15
    a.cilindro('Aro_poco_visita',(cx,cy,.002),.345,.004,'tampa_ferro',32)
    a.cilindro('Tampa_poco_visita',(cx,cy,.005),.310,.005,'tampa_ferro',32)
    for eixo in (0,1):
        for d in (-.21,-.14,-.07,0,.07,.14,.21):
            metade=math.sqrt(.285**2-d*d)
            pts=[(cx-metade,cy+d,.009),(cx+metade,cy+d,.009)] if eixo==0 else [(cx+d,cy-metade,.009),(cx+d,cy+metade,.009)]
            a.tubo('Relevo_tampa_poco',pts,.003,'tampa_ferro',4)
    for dx in (-.235,.235):
        a.cilindro('Encaixe_tampa_poco',(cx+dx,cy,.009),.018,.003,'escuro',8)
    if variacao:
        a.caixa('Boca_lobo_escura',(2.4,-2.85,.004),(.72,.27,.007),'escuro')
        for i in range(10):a.caixa('Barra_grelha',(2.07+i*.073,-2.85,.013),(.023,.27,.016),'ferro')
        for y in (-2.98,-2.72):a.caixa('Aro_grelha',(2.4,y,.013),(.77,.025,.020),'ferro')
