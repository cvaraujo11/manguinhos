"""Desgaste em escala real, projetado por face e incorporado ao atlas PBR."""
import bpy
import numpy as np


def ruido(x,y,escala=1.,seed=1):
    x=x/escala;y=y/escala;ix=np.floor(x);iy=np.floor(y);fx=x-ix;fy=y-iy
    fx=fx*fx*(3-2*fx);fy=fy*fy*(3-2*fy)
    def h(a,b):return np.mod(np.sin(a*127.1+b*311.7+seed*41.3)*43758.5453,1)
    return ((h(ix,iy)*(1-fx)+h(ix+1,iy)*fx)*(1-fy)+(h(ix,iy+1)*(1-fx)+h(ix+1,iy+1)*fx)*fy)


def fractal(x,y,escala=.65,seed=1):
    return sum(ruido(x,y,escala/(2**i),seed+i*19)*peso for i,peso in enumerate((.53,.27,.13,.07)))


def campo(nome,x,z,largura,altura,frente,desloc,seed):
    n=fractal(x,z,.72,seed);f=fractal(x,z,.12,seed+12)
    cor=np.ones((*x.shape,4),np.float32);dados=np.ones_like(cor);dados[:,:,:3]=0
    cor[:,:,:3]*=(.96+.10*n)[:,:,None]
    # Ascensão capilar com borda quebrada entre 25 e 65 cm, sem faixa reta.
    limite=.33+.33*fractal(x,np.zeros_like(z),.40,seed+8)+.075*(f-.5)
    baixo=np.clip((limite-z)/.19,0,1)*(.72+.28*n)
    canto=np.exp(-((np.abs(x)-largura*.48)/.14)**2)*(.12+.40*n)
    escuro=np.clip(baixo*.82+canto,0,.90)
    ferrugem=np.zeros_like(x)
    cotas={'rua_casa_a':[2.96,5.88,6.18], 'rua_casa_b':[2.90,3.20],
           'rua_casa_c_comercio':[2.98,6.05,6.42]}.get(nome,[altura-.03])
    for j,h in enumerate(cotas):
        profundidade=h-z
        veios=fractal(x*2.5,np.zeros_like(z),.19,seed+40+j)
        alcance=.18+veios*.38
        mancha=np.clip(profundidade/.035,0,1)*np.clip((alcance-profundidade)/alcance,0,1)
        escuro=np.maximum(escuro,mancha*(.28+.32*veios))
        ferrugem=np.maximum(ferrugem,mancha*np.clip((veios-.68)*4,0,.6))
    if frente:
        janelas={'rua_casa_a':[(.88,1.10,1.35),(-1.25,4.10,1.25),(1.10,4.10,1.25)],
                 'rua_casa_b':[(.92,1.10,1.32)],'rua_casa_c_comercio':[(2.08,4.18,1.12)]}.get(nome,[])
        if 'casa' in nome:janelas.append((largura/2-.43,1.275,.30))
        for i,(cx,cz,w) in enumerate(janelas):
            cx-=desloc.x;cz-=desloc.z;d=cz-z
            faixa=np.clip((w/2+.16-np.abs(x-cx))/.13,0,1)
            veios=fractal(x*3.1,np.zeros_like(z),.23,seed+90+i)
            alcance=.45+.65*veios
            escuro=np.maximum(escuro,faixa*np.clip(d/.025,0,1)*np.clip((alcance-d)/alcance,0,1)*(.56+.40*veios))
    cor[:,:,:3]*=1-escuro[:,:,None]*np.array((.88,.84,.89))
    cor[:,:,:3]*=1-ferrugem[:,:,None]*np.array((.12,.42,.59))
    # Desbotamento no alto e placas pequenas que expõem reboco cinza.
    cor[:,:,:3]*=(1+np.clip(z/max(altura,.2),0,1)*.20*(.5+n))[:,:,None]
    rng=np.random.default_rng(seed)
    chips=np.zeros_like(x)
    detalhe=fractal(x,z,.025,seed+211)
    for i in range(17 if 'casa' in nome else 9):
        cx=rng.uniform(-largura*.49,largura*.49)
        cz=rng.uniform(.10,.62) if i%4 else rng.uniform(.65,min(altura,2.5))
        rx=rng.uniform(.018,.065);rz=rx*rng.uniform(.4,1.1)
        el=((x-cx)/rx)**2+((z-cz)/rz)**2
        placa=np.clip((1-el+(detalhe-.5)*3.6)*4,0,1)
        placa*=np.clip((detalhe-.32)*8,0,1)
        chips=np.maximum(chips,placa)
    cor[:,:,3]=chips
    dados[:,:,0]=np.maximum(escuro,chips)*.95
    dados[:,:,1]=1-chips*.7
    dados[:,:,2]=f
    if 'portao' in nome:
        solda=np.zeros_like(x);detalhe=fractal(x,z,.018,seed+222)
        cotas=(.04,2.17) if 'garagem' in nome else (.04,.72,2.075)
        for j,cota in enumerate(cotas):
            d=cota-z
            centros=(-1.36,-.90,-.24,.54,1.15,1.42) if 'garagem' in nome else (-.46,-.35,-.117,.117,.35,.46)
            for i,cx in enumerate(centros):
                alcance=.12+.23*((i*37+j*13)%11)/11
                largura=.012+.015*((i*17)%7)/7
                rastro=np.exp(-((x-cx)/largura)**2)*np.clip(d/.012,0,1)*np.clip((alcance-d)/alcance,0,1)
                solda=np.maximum(solda,rastro*.9)
        rust=np.maximum(np.clip((.24+.05*(f-.5)-z)/.20,0,1)*(.45+.55*f),solda)
        metal=np.clip((rust+(detalhe-.5)*.48-.28)*3,0,1)*np.clip((detalhe-.25)*5,0,1)
        cor[:,:,:3]=1-rust[:,:,None]*np.array((.18,.48,.58));cor[:,:,3]=metal
        dados[:,:,0]=rust;dados[:,:,1]=1-metal*.18
        if 'garagem' in nome:
            for cx,cz,rx,rz in [(-.8,.8,.25,.30),(.4,1.55,.32,.19),(1.0,.47,.18,.30)]:
                dados[:,:,1]-=.7*np.exp(-((x-cx)/rx)**2-((z-cz)/rz)**2)
    if nome=='rua_poste':
        rust=np.zeros_like(x)
        for cota in (1.,2.,3.,4.,5.,6.1,7.,8.,8.55):
            d=cota-z;veios=fractal(x*6,np.zeros_like(z),.2,seed+82)
            rust=np.maximum(rust,np.clip(d/.02,0,1)*np.clip((.5-d)/.5,0,1)*veios*.72)
        cor[:,:,:3]*=1-rust[:,:,None]*np.array((.28,.65,.76));cor[:,:,3]=0;dados[:,:,0]=np.maximum(dados[:,:,0],rust)
    return cor,dados


def campo_piso(nome,x,y,seed):
    n=fractal(x,y,.8,seed);f=fractal(x,y,.12,seed+2)
    cor=np.ones((*x.shape,4),np.float32);cor[:,:,3]=0;dados=np.zeros_like(cor);dados[:,:,3]=1;dados[:,:,1]=1
    pista=(np.abs(y)<2.7)
    oleo=(np.exp(-((y-1.35)/.29)**2)+np.exp(-((y+1.35)/.29)**2))*(.6+.4*n)*pista
    borda=np.exp(-((np.abs(y)-2.92)/.22)**2)*(.45+.45*n)
    manchas=fractal(x,y,.5,seed+13)
    escuro=np.clip(oleo*.76+borda*.55+(np.maximum(manchas-.50,0))*.6,0,.75)
    cor[:,:,:3]=(1-escuro[:,:,None]*np.array((.90,.87,.93)))*(.82+.26*n[:,:,None])
    cor[:,:,:3]*=1-borda[:,:,None]*np.array((.05,.18,.29))
    trilhas=sum(np.exp(-((y-c)/.17)**2) for c in (-2.03,-.67,.67,2.03))*pista
    cor[:,:,:3]*=(1+.65*trilhas*(.65+.35*n))[:,:,None]
    for cx,cy,rx,ry in ((-2.0,1.38,.62,.19),(1.05,-1.30,.48,.28),(.25,1.5,.26,.13)):
        mancha=np.exp(-((x-cx)/rx)**2-((y-cy)/ry)**2)*(.7+.3*f)
        cor[:,:,:3]*=1-mancha[:,:,None]*.58
    # Rede de fissuras ramificadas em coordenadas físicas; largura 3–7 mm.
    rach=np.zeros_like(x)
    rng=np.random.default_rng(seed)
    for j in range(15):
        cx=rng.uniform(-3.8,3.8);cy=rng.uniform(-4.7,4.7);ang=rng.uniform(0,6.28)
        px=cx;py=cy
        for k in range(rng.integers(3,8)):
            ang+=rng.uniform(-.65,.65);compr=rng.uniform(.12,.40)
            qx=px+np.cos(ang)*compr;qy=py+np.sin(ang)*compr
            t=np.clip(((x-px)*(qx-px)+(y-py)*(qy-py))/(compr*compr),0,1)
            dist=np.sqrt((x-px-t*(qx-px))**2+(y-py-t*(qy-py))**2)
            rach=np.maximum(rach,np.clip((.008-dist)/.005,0,1));px=qx;py=qy
    cor[:,:,:3]*=1-rach[:,:,None]*.72
    dados[:,:,0]=np.maximum(borda*.8,rach*.9);dados[:,:,1]=1-rach*.65
    return cor,dados


def aplicar(obj,nome,desloc):
    if not any(k in nome for k in ('casa','muro','pavimento','portao','poste')):return
    coords=np.array([v.co[:] for v in obj.data.vertices]);lo=coords.min(0);hi=coords.max(0)
    n=1024;seed=5000+sum(ord(c) for c in nome);piso='pavimento' in nome
    planos=[(0,1,'piso')] if piso else [(0,2,'frente'),(0,2,'fundo'),(1,2,'lateral')]
    imagens=[]
    for i,(a,b,lado) in enumerate(planos):
        x,z=np.meshgrid(np.linspace(lo[a],hi[a],n),np.linspace(lo[b],hi[b],n))
        arrays=campo_piso(nome,x,z,seed) if piso else campo(nome,x,z,hi[a]-lo[a],hi[b]-lo[b],lado=='frente',desloc,seed+i*127)
        par=[]
        for tipo,pixels in zip(('cor','dados'),arrays):
            im=bpy.data.images.new(nome+'_desgaste_'+lado+'_'+tipo,width=n,height=n,alpha=True,float_buffer=True)
            im.colorspace_settings.name='Non-Color';im.pixels.foreach_set(pixels.ravel());im.update();par.append(im)
        imagens.append(par)
    for mat in obj.data.materials:
        if not any(k in mat.name for k in ('reboco','bloco','chapisco','argamassa','concreto','ceramica','sarjeta','asfalto','remendo','verde','ferro','ferrugem')):continue
        ns=mat.node_tree.nodes;ls=mat.node_tree.links;bs=ns.get('Principled BSDF')
        geo=ns.new('ShaderNodeNewGeometry');pos=ns.new('ShaderNodeSeparateXYZ');norm=ns.new('ShaderNodeSeparateXYZ')
        ls.new(geo.outputs['Position'],pos.inputs[0]);ls.new(geo.outputs['Normal'],norm.inputs[0])
        def math(op,a,b=None):
            no=ns.new('ShaderNodeMath');no.operation=op
            for i,v in enumerate((a,b)):
                if v is None:continue
                if isinstance(v,(int,float)):no.inputs[i].default_value=v
                else:ls.new(v,no.inputs[i])
            return no.outputs[0]
        def mix(a,b,f):
            no=ns.new('ShaderNodeMixRGB')
            for i,v in ((0,f),(1,a),(2,b)):
                if isinstance(v,(int,float)):no.inputs[i].default_value=v
                elif isinstance(v,tuple):no.inputs[i].default_value=v
                else:ls.new(v,no.inputs[i])
            return no.outputs[0]
        vetores=[]
        for (a,b,lado),par in zip(planos,imagens):
            comb=ns.new('ShaderNodeCombineXYZ')
            for eixo,idx in enumerate((a,b)):
                val=math('DIVIDE',math('SUBTRACT',pos.outputs[idx],float(lo[idx])),float(hi[idx]-lo[idx]))
                ls.new(val,comb.inputs[eixo])
            ts=[]
            for im in par:
                t=ns.new('ShaderNodeTexImage');t.image=im;t.extension='EXTEND';ls.new(comb.outputs[0],t.inputs[0]);ts.append(t)
            vetores.append(ts)
        if piso:
            cores=vetores[0][0].outputs['Color'];alpha=vetores[0][0].outputs['Alpha'];data=vetores[0][1].outputs['Color']
        else:
            fundo=math('GREATER_THAN',norm.outputs['Y'],0)
            lado=math('GREATER_THAN',math('ABSOLUTE',norm.outputs['X']),math('ABSOLUTE',norm.outputs['Y']))
            cores=mix(mix(vetores[0][0].outputs['Color'],vetores[1][0].outputs['Color'],fundo),vetores[2][0].outputs['Color'],lado)
            alpha=mix(mix(vetores[0][0].outputs['Alpha'],vetores[1][0].outputs['Alpha'],fundo),vetores[2][0].outputs['Alpha'],lado)
            data=mix(mix(vetores[0][1].outputs['Color'],vetores[1][1].outputs['Color'],fundo),vetores[2][1].outputs['Color'],lado)
        if 'bloco' in mat.name:
            # Borda da laje deixa escorrimentos de até 85 cm sobre a alvenaria.
            camadas=[]
            for i,(a,b,rotulo) in enumerate(planos):
                xx,zz=np.meshgrid(np.linspace(lo[a],hi[a],n),np.linspace(lo[b],hi[b],n))
                veios=fractal(xx*2,np.zeros_like(zz),.21,seed+440+i)
                altura_laje=5.88 if nome=='rua_casa_a' else (3.57 if nome=='rua_casa_b' else 1.87)
                d=altura_laje-zz;alcance=.30+.65*veios
                marca=np.clip(d/.025,0,1)*np.clip((alcance-d)/alcance,0,1)*(.38+.42*veios)
                pix=np.ones((n,n,4),np.float32);pix[:,:,:3]=(1-marca[:,:,None]*np.array((.86,.85,.83)))/((1+np.clip(zz/max(hi[b]-lo[b],.2),0,1)*.20*(.5+fractal(xx,zz,.72,seed+i*127))))[:,:,None]
                im=bpy.data.images.new(nome+'_escorrido_bloco_'+rotulo,width=n,height=n,float_buffer=True);im.colorspace_settings.name='Non-Color';im.pixels.foreach_set(pix.ravel())
                t=ns.new('ShaderNodeTexImage');t.image=im;t.extension='EXTEND';ls.new(vetores[i][0].inputs['Vector'].links[0].from_socket,t.inputs[0]);camadas.append(t.outputs[0])
            bloco_cor=mix(mix(camadas[0],camadas[1],fundo),camadas[2],lado)
            # Usa o seletor numérico anterior; o rótulo de plano não deve substituí-lo.
        origem=bs.inputs['Base Color'].links[0].from_socket
        mult=ns.new('ShaderNodeMixRGB');mult.blend_type='MULTIPLY';mult.inputs[0].default_value=1;ls.new(origem,mult.inputs[1]);ls.new(cores,mult.inputs[2]);saida=mult.outputs[0]
        if 'bloco' in mat.name:
            mult_bloco=ns.new('ShaderNodeMixRGB');mult_bloco.blend_type='MULTIPLY';mult_bloco.inputs[0].default_value=1
            ls.new(saida,mult_bloco.inputs[1]);ls.new(bloco_cor,mult_bloco.inputs[2]);saida=mult_bloco.outputs[0]
        if ('reboco' in mat.name and 'cru' not in mat.name) or ('portao' in nome and 'verde' in mat.name):
            exposta=(.20,.205,.18,1) if 'verde' not in mat.name else (.14,.055,.025,1)
            saida=mix(saida,exposta,alpha)
        ls.new(saida,bs.inputs['Base Color'])
        sep=ns.new('ShaderNodeSeparateColor');ls.new(data,sep.inputs[0])
        rug=bs.inputs['Roughness'].links[0].from_socket if bs.inputs['Roughness'].is_linked else float(bs.inputs['Roughness'].default_value)
        # Interpolação escalar para manter rugosidade mais alta nas manchas.
        r=math('ADD',math('MULTIPLY',rug,math('SUBTRACT',1,sep.outputs['Red'])),math('MULTIPLY',sep.outputs['Red'],.98))
        ls.new(r,bs.inputs['Roughness'])
        bump=ns.new('ShaderNodeBump');bump.inputs['Distance'].default_value=.035 if 'garagem' in nome else .008;bump.inputs['Strength'].default_value=.8
        ls.new(sep.outputs['Green'],bump.inputs['Height'])
        if bs.inputs['Normal'].is_linked:ls.new(bs.inputs['Normal'].links[0].from_socket,bump.inputs['Normal'])
        ls.new(bump.outputs[0],bs.inputs['Normal'])
