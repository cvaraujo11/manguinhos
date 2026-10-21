"""Assets urbanos C. Blender Z alto/-Y frente; glTF Y alto/+Z frente.

Execução: python3 ferramentas/ia3d/rua_manguinhos/urbanos_recursos.py --somente rua_arvore_calcada
Texturas e intermediários ficam em entradas; GLB incorpora os mapas finais.
"""
import argparse
import json
import math
from pathlib import Path
import random
import struct
import sys
import time
import bpy
import bmesh
import numpy as np
from mathutils import Vector

REPO = Path(__file__).resolve().parents[3]
sys.path.insert(0,str(REPO/'ferramentas/ia3d'))
import finalizar_blender as fb
SAIDA=REPO/'game/assets/modelos/ia/rua_manguinhos'
ENTRADAS=REPO/'ferramentas/ia3d/entradas/rua_manguinhos'
PREVIAS=REPO/'ferramentas/ia3d/previas/rua_manguinhos'
MANIFESTO=Path(__file__).with_name('manifesto_C.json')
OBJETOS=[]
COLISOES=[]


def limpar():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    OBJETOS.clear(); COLISOES.clear()
    random.seed(20102603)


def malha(nome,vertices,faces,mat,uv=None,suave=False):
    dados=bpy.data.meshes.new(nome)
    dados.from_pydata(vertices,[],faces); dados.update()
    obj=bpy.data.objects.new(nome,dados); bpy.context.collection.objects.link(obj)
    if mat: dados.materials.append(mat)
    if uv:
        camada=dados.uv_layers.new(name='UVMap')
        for p in dados.polygons:
            for i in p.loop_indices: camada.data[i].uv=uv[dados.loops[i].vertex_index]
    for p in dados.polygons:p.use_smooth=suave
    OBJETOS.append(obj)
    return obj


def finalizar_obj(obj,nome,mat,bisel=0):
    obj.name=nome
    bpy.ops.object.select_all(action='DESELECT');obj.select_set(True)
    bpy.context.view_layer.objects.active=obj
    bpy.ops.object.transform_apply(location=False,rotation=False,scale=True)
    if bisel:
        mod=obj.modifiers.new('Bordas de uso','BEVEL');mod.width=bisel;mod.segments=1 if bisel<.004 else 2
        bpy.ops.object.modifier_apply(modifier=mod.name)
        normais_ponderadas(obj)
    if mat:obj.data.materials.append(mat)
    OBJETOS.append(obj)
    return obj


def normais_ponderadas(obj):
    for p in obj.data.polygons:p.use_smooth=True
    mod=obj.modifiers.new('Normais_da_superficie_moldada','WEIGHTED_NORMAL');mod.keep_sharp=True;mod.weight=50
    bpy.context.view_layer.objects.active=obj
    bpy.ops.object.modifier_apply(modifier=mod.name)


def caixa(nome,pos,tam,mat,bisel=.005):
    bpy.ops.mesh.primitive_cube_add(size=1,location=pos)
    obj=bpy.context.object;obj.dimensions=tam
    return finalizar_obj(obj,nome,mat,bisel)


def cilindro(nome,pos,raio,altura,mat,raio2=None,n=20):
    bpy.ops.mesh.primitive_cone_add(vertices=n,radius1=raio,radius2=raio if raio2 is None else raio2,depth=altura,location=pos)
    obj=finalizar_obj(bpy.context.object,nome,mat)
    for p in obj.data.polygons:p.use_smooth=len(p.vertices)==4
    return obj


def tubo(nome,pontos,raios,mat,n=9):
    vertices=[];faces=[];uv=[]
    eixo_anterior=None
    for j,(p,r) in enumerate(zip(pontos,raios)):
        p=Vector(p)
        direcao=Vector(pontos[min(j+1,len(pontos)-1)])-Vector(pontos[max(0,j-1)])
        if direcao.length<.0001:direcao=Vector((0,0,1))
        direcao.normalize()
        if eixo_anterior is None:
            referencia=Vector((0,1,0)) if abs(direcao.y)<.9 else Vector((1,0,0))
            lateral=referencia.cross(direcao).normalized()
        else:
            lateral=(eixo_anterior-direcao*eixo_anterior.dot(direcao)).normalized()
        vertical=direcao.cross(lateral).normalized();eixo_anterior=lateral
        for k in range(n):
            a=k*2*math.pi/n
            vertices.append(p+lateral*r*math.cos(a)+vertical*r*math.sin(a))
            uv.append((k/n,j/max(1,len(pontos)-1)))
    for j in range(len(pontos)-1):
        for k in range(n):
            faces.append((j*n+k,j*n+(k+1)%n,(j+1)*n+(k+1)%n,(j+1)*n+k))
    faces.extend([tuple(range(n-1,-1,-1)),tuple((len(pontos)-1)*n+k for k in range(n))])
    return malha(nome,vertices,faces,mat,uv,True)


def lathe(nome,perfil,mat,n=48):
    v=[];uv=[];f=[]
    for j,(raio,z) in enumerate(perfil):
        for k in range(n+1):
            a=k*2*math.pi/n
            v.append((raio*math.cos(a),raio*math.sin(a),z));uv.append((k/n,j/(len(perfil)-1)))
    for j in range(len(perfil)-1):
        for k in range(n):
            p=j*(n+1)+k;f.append((p,p+1,p+n+2,p+n+1))
    return malha(nome,v,f,mat,uv,True)


def textura(nome,arquivo,rough=.8,normal=None,alfa=False,cor=(1,1,1,1)):
    mat=bpy.data.materials.new(nome);mat.use_nodes=True
    ns=mat.node_tree.nodes;ls=mat.node_tree.links;bs=ns.get('Principled BSDF')
    bs.inputs['Metallic'].default_value=0;bs.inputs['Roughness'].default_value=rough
    bs.inputs['Base Color'].default_value=cor
    im=ns.new('ShaderNodeTexImage');im.image=bpy.data.images.load(str(ENTRADAS/arquivo),check_existing=True);im.image.pack()
    ls.new(im.outputs['Color'],bs.inputs['Base Color'])
    if normal:
        no=ns.new('ShaderNodeTexImage');no.image=bpy.data.images.load(str(ENTRADAS/normal),check_existing=True);no.image.colorspace_settings.name='Non-Color';no.image.pack()
        mapa=ns.new('ShaderNodeNormalMap');ls.new(no.outputs['Color'],mapa.inputs['Color']);ls.new(mapa.outputs['Normal'],bs.inputs['Normal'])
    if alfa:
        ls.new(im.outputs['Alpha'],bs.inputs['Alpha']);mat.surface_render_method='DITHERED';mat.use_backface_culling=False
    return mat


def superficie(nome,cor,rough=.7,escala=40,tipo='plastico'):
    """Shader de produção; todo nó procedural é assado antes da exportação."""
    mat=bpy.data.materials.new(nome);mat.use_nodes=True
    ns=mat.node_tree.nodes;ls=mat.node_tree.links;bs=ns.get('Principled BSDF')
    bs.inputs['Metallic'].default_value=0;bs.inputs['Roughness'].default_value=rough
    geo=ns.new('ShaderNodeNewGeometry')
    ruido=ns.new('ShaderNodeTexNoise');ruido.inputs['Scale'].default_value=escala;ruido.inputs['Detail'].default_value=3
    ls.new(geo.outputs['Position'],ruido.inputs['Vector'])
    rampa=ns.new('ShaderNodeValToRGB');rampa.color_ramp.elements[0].position=.15;rampa.color_ramp.elements[1].position=.85
    for el,fator in zip(rampa.color_ramp.elements,(.93,1.05) if tipo=='plastico' else (.77,1.12)):
        el.color=(*(min(1,v*fator) for v in cor),1)
    ls.new(ruido.outputs['Fac'],rampa.inputs[0])
    ao=ns.new('ShaderNodeAmbientOcclusion');ao.inputs['Distance'].default_value=.065;ao.samples=8
    mix=ns.new('ShaderNodeMixRGB');mix.blend_type='MULTIPLY';mix.inputs[0].default_value=.28
    ls.new(rampa.outputs['Color'],mix.inputs[1]);ls.new(ao.outputs['Color'],mix.inputs[2])
    # Sujeira discreta no pé, sem sugerir abandono.
    separar=ns.new('ShaderNodeSeparateXYZ');ls.new(geo.outputs['Position'],separar.inputs[0])
    pe=ns.new('ShaderNodeMapRange');pe.inputs['From Min'].default_value=.02;pe.inputs['From Max'].default_value=.23
    pe.inputs['To Min'].default_value=.68;pe.inputs['To Max'].default_value=1
    ls.new(separar.outputs['Z'],pe.inputs['Value'])
    sujeira=ns.new('ShaderNodeMixRGB');sujeira.blend_type='MULTIPLY';sujeira.inputs[0].default_value=.65
    ls.new(mix.outputs[0],sujeira.inputs[1]);ls.new(pe.outputs[0],sujeira.inputs[2])
    # Bevel fornece o desgaste localizado nas quinas para o bake.
    bevel=ns.new('ShaderNodeBevel');bevel.inputs['Radius'].default_value=.003 if tipo=='plastico' else .001;bevel.samples=3
    produto=ns.new('ShaderNodeVectorMath');produto.operation='DOT_PRODUCT'
    ls.new(bevel.outputs['Normal'],produto.inputs[0]);ls.new(geo.outputs['Normal'],produto.inputs[1])
    borda=ns.new('ShaderNodeMath');borda.operation='SUBTRACT';borda.inputs[0].default_value=1;ls.new(produto.outputs['Value'],borda.inputs[1])
    gasto=ns.new('ShaderNodeMixRGB');gasto.inputs[2].default_value=(*(min(1,c*1.30+.025) for c in cor),1)
    ls.new(borda.outputs[0],gasto.inputs[0]);ls.new(sujeira.outputs[0],gasto.inputs[1])
    if tipo=='plastico':
        escala_risco=ns.new('ShaderNodeVectorMath');escala_risco.operation='MULTIPLY'
        escala_risco.inputs[1].default_value=(150,18,110);ls.new(geo.outputs['Position'],escala_risco.inputs[0])
        riscos=ns.new('ShaderNodeTexNoise');riscos.inputs['Scale'].default_value=1;riscos.inputs['Detail'].default_value=2
        ls.new(escala_risco.outputs[0],riscos.inputs[0])
        limiar=ns.new('ShaderNodeMath');limiar.operation='GREATER_THAN';limiar.inputs[1].default_value=.78;ls.new(riscos.outputs['Fac'],limiar.inputs[0])
        intensidade=ns.new('ShaderNodeMath');intensidade.operation='MULTIPLY';intensidade.inputs[1].default_value=.22;ls.new(limiar.outputs[0],intensidade.inputs[0])
        marcas=ns.new('ShaderNodeMixRGB');marcas.inputs[2].default_value=(*(min(1,c*1.25+.03) for c in cor),1)
        ls.new(intensidade.outputs[0],marcas.inputs[0]);ls.new(gasto.outputs[0],marcas.inputs[1]);ls.new(marcas.outputs[0],bs.inputs['Base Color'])
    else:ls.new(gasto.outputs[0],bs.inputs['Base Color'])
    fino=ns.new('ShaderNodeTexNoise');fino.inputs['Scale'].default_value=850 if tipo=='plastico' else 250;fino.inputs['Detail'].default_value=2
    ls.new(geo.outputs['Position'],fino.inputs[0])
    bump=ns.new('ShaderNodeBump');bump.inputs['Strength'].default_value=.22;bump.inputs['Distance'].default_value=.0002 if tipo=='plastico' else .0012
    ls.new(fino.outputs['Fac'],bump.inputs['Height']);ls.new(bevel.outputs[0],bump.inputs['Normal']);ls.new(bump.outputs[0],bs.inputs['Normal'])
    mapa=ns.new('ShaderNodeMapRange');mapa.inputs['From Min'].default_value=0;mapa.inputs['From Max'].default_value=1
    mapa.inputs['To Min'].default_value=max(.1,rough-.12);mapa.inputs['To Max'].default_value=min(1,rough+.12)
    ls.new(ruido.outputs[0],mapa.inputs['Value']);ls.new(mapa.outputs[0],bs.inputs['Roughness'])
    return mat


def juntar(objetos,nome):
    bpy.ops.object.select_all(action='DESELECT')
    for o in objetos:o.select_set(True)
    bpy.context.view_layer.objects.active=objetos[0]
    if len(objetos)>1:bpy.ops.object.join()
    obj=bpy.context.object;obj.name=nome
    bpy.ops.object.transform_apply(location=True,rotation=True,scale=True)
    return obj


def desgaste_material(mat,tipo):
    """Máscaras métricas de sais, barro, riscos e escorrimento, assadas no atlas."""
    ns=mat.node_tree.nodes;ls=mat.node_tree.links;bs=next(n for n in ns if n.type=='BSDF_PRINCIPLED')
    geo=ns.new('ShaderNodeNewGeometry');sep=ns.new('ShaderNodeSeparateXYZ');ls.new(geo.outputs['Position'],sep.inputs[0])
    def ruido(escalas):
        vetor=ns.new('ShaderNodeVectorMath');vetor.operation='MULTIPLY';vetor.inputs[1].default_value=escalas;ls.new(geo.outputs['Position'],vetor.inputs[0])
        no=ns.new('ShaderNodeTexNoise');no.inputs['Scale'].default_value=1;no.inputs['Detail'].default_value=3
        ls.new(vetor.outputs[0],no.inputs[0]);return no.outputs['Fac']
    def conta(op,a,b):
        no=ns.new('ShaderNodeMath');no.operation=op
        for i,valor in enumerate((a,b)):
            if isinstance(valor,(int,float)):no.inputs[i].default_value=valor
            else:ls.new(valor,no.inputs[i])
        return no.outputs[0]
    def faixa(z0,z1,v0=1,v1=0):
        no=ns.new('ShaderNodeMapRange');no.clamp=True;no.inputs['From Min'].default_value=z0;no.inputs['From Max'].default_value=z1
        no.inputs['To Min'].default_value=v0;no.inputs['To Max'].default_value=v1;ls.new(sep.outputs['Z'],no.inputs[0]);return no.outputs[0]
    def misturar(mascara,cor):
        anterior=bs.inputs['Base Color'].links[0].from_socket
        mix=ns.new('ShaderNodeMixRGB');mix.inputs[2].default_value=(*cor,1)
        ls.new(mascara,mix.inputs[0]);ls.new(anterior,mix.inputs[1]);ls.new(mix.outputs[0],bs.inputs['Base Color'])
    if tipo=='vaso':
        manchas=ruido((41,41,67));fino=ruido((230,230,230))
        gradiente=ns.new('ShaderNodeMapRange');gradiente.clamp=True;gradiente.inputs['From Min'].default_value=.34;gradiente.inputs['From Max'].default_value=.70
        ls.new(manchas,gradiente.inputs[0]);sais=gradiente.outputs[0]
        banda=conta('MULTIPLY',faixa(.045,.17),faixa(.012,.045,0,1))
        # Depósitos separados por setores de barro descoberto, sem anel contínuo.
        setores=conta('GREATER_THAN',ruido((12,12,3)),.53)
        banda=conta('MULTIPLY',banda,setores)
        misturar(conta('MULTIPLY',conta('MULTIPLY',sais,banda),.78),(.64,.62,.54))
        misturar(conta('MULTIPLY',conta('GREATER_THAN',fino,.66),conta('MULTIPLY',banda,.24)),(.78,.74,.64))
        borda=conta('MULTIPLY',faixa(.24,.257,0,1),conta('MULTIPLY',manchas,.90))
        misturar(borda,(.065,.040,.018))
    else:
        if tipo=='bar':
            for no in ns:
                if no.type=='BUMP':
                    for ligacao in list(no.inputs['Normal'].links):ls.remove(ligacao)
        baixo=.19 if tipo=='bar' else .28
        manchas=ruido((17,17,26))
        barro=conta('MULTIPLY',faixa(.025,baixo),conta('MULTIPLY',manchas,1.4))
        misturar(barro,(.07,.049,.023))
        riscos=conta('GREATER_THAN',ruido((215,11,100)),.68)
        misturar(conta('MULTIPLY',riscos,.48),(.37,.35,.29) if tipo=='bar' else (.26,.29,.21))
        gastos=conta('GREATER_THAN',ruido((49,49,71)),.71)
        misturar(conta('MULTIPLY',gastos,.18),(.66,.63,.52))
        if tipo=='conteiner':
            listras=conta('GREATER_THAN',ruido((39,39,3.5)),.61)
            localizado=conta('GREATER_THAN',ruido((7,7,8)),.52)
            mascara=conta('MULTIPLY',conta('MULTIPLY',listras,faixa(.28,.92,0,1)),.14)
            mascara=conta('MULTIPLY',mascara,localizado)
            misturar(mascara,(.055,.049,.022))
    mat['desgaste_rodada2']=tipo


def assar(obj,nome):
    """UVs exclusivas no atlas; assa cor, rugosidade e normal geométrica."""
    bpy.ops.object.select_all(action='DESELECT');obj.select_set(True);bpy.context.view_layer.objects.active=obj
    bpy.ops.object.mode_set(mode='EDIT');bpy.ops.mesh.select_all(action='SELECT')
    bpy.ops.uv.smart_project(angle_limit=1.15,island_margin=.008,area_weight=.5)
    bpy.ops.object.mode_set(mode='OBJECT')
    cena=bpy.context.scene;fb.configurar_cycles_gpu(cena,amostras=8)
    cena.render.bake.margin=8;cena.render.bake.use_clear=True
    mats=list(obj.data.materials);originais=[]
    for mat in mats:
        ns=mat.node_tree.nodes;bs=next(n for n in ns if n.type=='BSDF_PRINCIPLED');out=next(n for n in ns if n.type=='OUTPUT_MATERIAL')
        originais.append((mat,bs,out))
    mapas={}
    for canal in ('albedo','rugosidade','normal'):
        im=bpy.data.images.new(nome+'_'+canal,width=1024,height=1024,alpha=False)
        if canal!='albedo':im.colorspace_settings.name='Non-Color'
        for mat,bs,out in originais:
            ns=mat.node_tree.nodes;ls=mat.node_tree.links
            alvo=ns.new('ShaderNodeTexImage');alvo.image=im
            for no in ns:no.select=False
            alvo.select=True;ns.active=alvo
            if canal=='normal':ls.new(bs.outputs[0],out.inputs[0])
            else:
                emissao=ns.new('ShaderNodeEmission')
                entrada=bs.inputs['Base Color' if canal=='albedo' else 'Roughness']
                if entrada.is_linked:ls.new(entrada.links[0].from_socket,emissao.inputs[0])
                else:
                    valor=entrada.default_value
                    emissao.inputs[0].default_value=valor if canal=='albedo' else (valor,valor,valor,1)
                ls.new(emissao.outputs[0],out.inputs[0])
        bpy.ops.object.bake(type='NORMAL' if canal=='normal' else 'EMIT')
        im.filepath_raw=str(ENTRADAS/(nome+'_'+canal+'.png'));im.file_format='PNG';im.save();im.pack();mapas[canal]=im
    final=bpy.data.materials.new(nome+'_PBR_assado');final.use_nodes=True
    ns=final.node_tree.nodes;ls=final.node_tree.links;bs=ns.get('Principled BSDF')
    bs.inputs['Metallic'].default_value=0;bs.inputs['Roughness'].default_value=.75
    for canal in ('albedo','rugosidade','normal'):
        no=ns.new('ShaderNodeTexImage');no.image=mapas[canal]
        if canal=='albedo':ls.new(no.outputs['Color'],bs.inputs['Base Color'])
        elif canal=='rugosidade':ls.new(no.outputs['Color'],bs.inputs['Roughness'])
        else:
            normal=ns.new('ShaderNodeNormalMap');ls.new(no.outputs[0],normal.inputs['Color']);ls.new(normal.outputs[0],bs.inputs['Normal'])
    obj.data.materials.clear();obj.data.materials.append(final)
    for p in obj.data.polygons:p.material_index=0
    print('BAKE_OK',nome,flush=True)


def arvore():
    casca=textura('Casca_oiti_adulto_fissurada','rua_arvore_calcada_casca_albedo.png',.95,'rua_arvore_calcada_casca_normal.png')
    terra=superficie('Terra_canteiro',(.065,.042,.023),.97,120,'terra')
    cimento=superficie('Calcada_erguida_concreto',(.30,.29,.26),.94,35,'concreto')
    tronco=[(0,0,.04),(.035,-.015,.25),(-.035,.015,.85),(.035,.02,1.40),(.10,.04,2.03),(.12,.05,2.58)]
    tubo('Tronco_adulto_diametro_32cm',tronco,[.225,.19,.165,.16,.15,.115],casca,14)
    for i in range(8):
        ang=i*math.tau/8+.19;alcance=.45 if i%3 else .62
        pontos=[(.03,.01,.14)]+[(r*math.cos(ang),r*math.sin(ang),z) for r,z in
                [(.20,.125),(.32,.105),(alcance*.85,.065),(alcance,.038),(alcance+.018,.032)]]
        tubo('Raiz_arredondada_espessa',pontos,[.115,.105,.078,.050,.026,.015],casca,12)
    for pontos,raios in [
        ([(.04,.02,2.46),(-.35,.09,2.83),(-.87,.18,3.24),(-1.40,.22,3.65)],[.142,.12,.083,.033]),
        ([(.08,.04,2.50),(.42,-.12,2.89),(.94,-.34,3.35),(1.48,-.43,3.86)],[.133,.11,.079,.029]),
        ([(.10,.05,2.55),(.11,.44,3.03),(.03,.98,3.61),(.23,1.40,4.11)],[.12,.096,.066,.027]),
        ([(.06,.02,2.53),(-.14,-.47,3.07),(-.28,-1.04,3.70)],[.10,.072,.024])]:
        ramo=tubo('Bifurcacao_acima_passagem',pontos,raios,casca,10)
        assert min(v.co.z for v in ramo.data.vertices)>=2.3
    grupos=[((-1.36,-.35,3.60),(.80,.86,.77)),((-.10,-1.08,3.70),(.92,.82,.79)),
            ((1.30,-.51,3.91),(.82,.83,.78)),((-1.09,.84,4.01),(.90,.92,.86)),
            ((.18,1.15,4.17),(.90,.86,.76)),((1.31,.74,4.03),(.83,.85,.75)),
            ((-.16,.08,4.78),(1.14,.98,.62))]
    for i,(origem,raios) in enumerate(grupos):
        base=Vector((.10,.04,2.48));ponta=Vector(origem);ponta.z-=.18
        meio=base.lerp(ponta,.55);meio.z+=.15
        ramo=tubo('Ramo_aberto_sob_copa',[base,meio,ponta],[.075,.049,.014],casca,8)
        assert min(v.co.z for v in ramo.data.vertices)>=2.3
        for lado in (-1,1):
            ponta2=ponta+Vector((lado*.44,(-1 if i%2 else 1)*.30,.22))
            tubo('Ramo_fino_sustenta_massa',[meio.lerp(ponta,.6),ponta2],[.027,.006],casca,6)
    inicio=len(OBJETOS)
    cilindro('Solo_canteiro',(0,0,.033),.37,.062,terra,n=24)
    for lado in (-1,1):
        caixa('Borda_canteiro',(lado*.385,0,.04),(.03,.8,.08),cimento,.007)
        borda=caixa('Borda_levantada_raiz',(0,lado*.385,.05),(.74,.035,.09),cimento,.007)
        borda.rotation_euler.y=lado*.075
    # Fragmentos de passeio levantados sobre a raiz, sem substituir o módulo de pavimento.
    for pos,tam,ang in [((.50,-.32,.053),(.27,.25,.045),-.14),((-.43,.38,.046),(.26,.22,.04),.105)]:
        placa=caixa('Calcada_levantada_pela_raiz',pos,tam,cimento,.004);placa.rotation_euler.y=ang
    base=juntar(OBJETOS[inicio:],'Canteiro_passeio_e_terra');assar(base,'rua_arvore_calcada_canteiro')
    folhas=textura('Folhagem_oiti_alpha_scissor','rua_arvore_calcada_ramo_albedo.png',.66,'rua_arvore_calcada_ramo_normal.png',alfa=True)
    vertices=[];faces=[];uv=[];centro=Vector((0,0,4.0))
    for i in range(1320):
        a=random.random()*math.tau;c=random.uniform(-1,1);s=math.sqrt(1-c*c);r=random.random()**.40
        origem,raios=grupos[i%len(grupos)]
        p=Vector(origem)+Vector((math.cos(a)*s*raios[0]*r,math.sin(a)*s*raios[1]*r,c*raios[2]*r))
        # Duas clareiras atravessam o volume; recortes laterais separam as massas.
        if ((p.x+.44)/.38)**2+((p.y+.23)/.46)**2<1 and p.z<4.55:continue
        if ((p.x-.61)/.36)**2+((p.y-.42)/.40)**2<1 and p.z<4.73:continue
        if p.x<-1.80 and abs(p.y+.03)<.25:continue
        normal=Vector((p.x*.38,p.y*.38,(p.z-3.8)*1.8+.38)).normalized()
        normal=(normal+Vector((random.uniform(-.55,.55),random.uniform(-.55,.55),random.uniform(-.3,.45)))).normalized()
        q=normal.to_track_quat('Z','Y');rot=random.random()*math.tau
        eixo=q@Vector((math.cos(rot),math.sin(rot),0));vertical=normal.cross(eixo).normalized()
        w=random.uniform(.46,.67);h=random.uniform(.44,.65);k=len(vertices)
        for x,y,z in [(-.5,-.5,0),(.5,-.5,0),(-.5,0,.08),(.5,0,.08),(-.5,.5,0),(.5,.5,0)]:
            vertices.append(p+eixo*x*w+vertical*y*h+normal*z*w)
            variante=i%4;uv.append(((x+.5)*.498+(variante%2)*.5+.001,(y+.5)*.498+(variante//2)*.5+.001))
        faces.extend([(k,k+1,k+3,k+2),(k+2,k+3,k+5,k+4)])
    # Envelope definido nos vértices: sem escala de nó. Massas e galhos foram refeitos acima.
    dados=np.array(vertices);mn=dados.min(axis=0);mx=dados.max(axis=0)
    piso=min(limites(o)[0].z for o in bpy.context.scene.objects if o.type=='MESH')
    for p in vertices:
        p.x=(p.x-(mn[0]+mx[0])/2)*4.8/(mx[0]-mn[0])
        p.y=(p.y-(mn[1]+mx[1])/2)*4.8/(mx[1]-mn[1])
        p.z=piso+2.36+(p.z-mn[2])*(5.6-2.36)/(mx[2]-mn[2])
    assert min(v.z-piso for v in vertices)>=2.3
    print('PASSAGEM_C_OK copa_min_m=2.36 galhos_min_m>=2.3 envelope_lap_m=4.8,5.6,4.8',flush=True)
    copa=malha('Copa_adulta_larga_achatada_com_clareiras',vertices,faces,folhas,uv,True)
    normais=[]
    for v in copa.data.vertices:
        n=v.co-centro;n.x*=.5;n.y*=.5;n.z*=1.8;normais.append(tuple(n.normalized()))
    copa.data.normals_split_custom_set_from_vertices(normais)
    obj=juntar([o for o in bpy.context.scene.objects if o.type=='MESH'],'rua_arvore_calcada')
    COLISOES.extend([('tronco-colonly',(.02,.02,1.2),(.34,.34,2.4)),('canteiro-colonly',(0,0,.045),(.8,.8,.09))])
    return obj


def vaso():
    barro=superficie('Terracota_porosa',(.39,.145,.065),.91,65,'barro')
    desgaste_material(barro,'vaso')
    terra=superficie('Terra_vaso',(.052,.035,.018),.98,200,'terra')
    lathe('Vaso_barro_aro_e_parede',[(0,.007),(.112,.007),(.118,.018),(.121,.045),(.149,.238),(.152,.252),(.149,.267),(.135,.267),(.131,.249),(.107,.04),(0,.04)],barro)
    cilindro('Terra_visivel',(0,0,.233),.13,.014,terra,n=32)
    pote=juntar(OBJETOS[:],'Vaso_e_terra');assar(pote,'rua_vaso_espada_barro')
    folha=textura('Espada_listras_FLUX_preservadas','rua_vaso_espada_folha_albedo.png',.64)
    folha.use_backface_culling=False
    for i in range(13):
        a=i*2.399;h=random.uniform(.33,.62);abertura=random.uniform(.08,.18)
        if i==0:h=.665;abertura=.04
        largura_max=random.uniform(.045,.062)
        vertices=[];faces=[];uv=[]
        for j in range(13):
            t=j/12;largura=math.sin(math.pi*(.08+.92*t))**.65*largura_max
            if j==12:largura=.0004
            centro=Vector((math.cos(a)*(.025+abertura*t*t),math.sin(a)*(.025+abertura*t*t),.235+h*t))
            lateral=Vector((-math.sin(a),math.cos(a),0));relevo=Vector((math.cos(a),math.sin(a),0))
            for k in (-1,0,1):
                vertices.append(centro+lateral*k*largura/2+relevo*(1-abs(k))*.006*math.sin(t*math.pi));uv.append(((k+1)/2,t))
        for j in range(12):
            for k in range(2):
                q=j*3+k;faces.append((q,q+1,q+4,q+3))
        malha('Folha_espada_inteira',vertices,faces,folha,uv,True)
    return juntar([o for o in bpy.context.scene.objects if o.type=='MESH'],'rua_vaso_espada')


def conteiner():
    verde=superficie('PEAD_verde_desbotado',(.055,.185,.115),.69,38)
    desgaste_material(verde,'conteiner')
    clara=superficie('PEAD_tampa_desbotada_sol',(.115,.255,.17),.79,38)
    desgaste_material(clara,'conteiner')
    preto=superficie('Borracha_rodas',(.018,.021,.02),.91,140)
    cinza=superficie('Eixo_fosco',(.12,.13,.12),.76,60)
    # Corpo afunilado de recipiente injetado; tampa separada com sobreposição.
    v=[]
    for z,w,d,y in [(.13,.415,.43,0),(.22,.45,.48,0),(.96,.55,.59,-.025),(1.0,.555,.60,-.025)]:
        v.extend([(-w/2,y-d/2,z),(w/2,y-d/2,z),(w/2,y+d/2,z),(-w/2,y+d/2,z)])
    # O fundo inclina para liberar as rodas; os apoios dianteiros tocam o piso.
    v[0]=(v[0][0],v[0][1],.022);v[1]=(v[1][0],v[1][1],.022)
    f=[(3,2,1,0)]
    for j in range(3):
        for k in range(4):f.append((j*4+k,j*4+(k+1)%4,(j+1)*4+(k+1)%4,(j+1)*4+k))
    f.append((12,13,14,15))
    obj=malha('Corpo_afunilado',v,f,verde)
    bpy.context.view_layer.objects.active=obj;obj.select_set(True)
    mod=obj.modifiers.new('Cantos_moldados','BEVEL');mod.width=.027;mod.segments=3;bpy.ops.object.modifier_apply(modifier=mod.name)
    normais_ponderadas(obj)
    caixa('Aro_superior',(0,-.02,.985),(.58,.645,.035),verde,.012)
    tampa=caixa('Tampa_fechada',(0,-.035,1.023),(.58,.66,.055),clara,.022)
    caixa('Painel_tampa',(0,-.052,1.053),(.40,.46,.025),clara,.012)
    for x in (-.16,.16):caixa('Apoio_dianteiro',(x,-.186,.019),(.075,.075,.038),verde,.009)
    caixa('Pega_frontal_tampa',(0,-.362,1.016),(.21,.035,.024),clara,.009)
    for x in (-.205,.205):
        tubo('Reforco_lateral',[(x,.24,.26),(x,.27,.73),(x,.27,.96)],[.012]*3,verde,6)
        cilindro('Dobradiça',(x,.294,1.015),.022,.075,verde,n=12).rotation_euler.y=math.pi/2
    tubo('Puxador_traseiro',[(-.23,.30,.92),(-.23,.345,.965),(.23,.345,.965),(.23,.30,.92)],[.018]*4,verde,8)
    eixo=cilindro('Eixo_rodas',(0,.225,.10),.016,.52,cinza,n=12);eixo.rotation_euler.y=math.pi/2
    for x in (-.255,.255):
        roda=cilindro('Pneu',(x,.225,.10),.10,.064,preto,n=28);roda.rotation_euler.y=math.pi/2
        centro=cilindro('Calota',(x+(.034 if x>0 else -.034),.225,.10),.045,.012,cinza,n=20);centro.rotation_euler.y=math.pi/2
        for j in range(8):
            a=j*math.tau/8
            p=(x+(.042 if x>0 else -.042),.225+math.sin(a)*.029,.10+math.cos(a)*.029)
            cilindro('Rebaixo_calota',p,.003,.005,preto,n=6).rotation_euler.y=math.pi/2
    COLISOES.append(('conteiner-colonly',(0,.005,.535),(.58,.71,1.07)))
    return juntar(OBJETOS[:],'rua_conteiner_lixo')


def casca_retangular(nome,largura,profundidade,z,esp,mat):
    caixa(nome,(0,0,z),(largura,profundidade,esp),mat,.015)


def viga_moldada(nome,pontos,larguras,espessuras,mat):
    vertices=[];faces=[]
    for j,p in enumerate(pontos):
        direcao=Vector(pontos[min(j+1,len(pontos)-1)])-Vector(pontos[max(0,j-1)])
        q=direcao.to_track_quat('Z','Y')
        for x,y in ((-1,-1),(1,-1),(1,1),(-1,1)):
            vertices.append(Vector(p)+q@Vector((x*larguras[j]/2,y*espessuras[j]/2,0)))
    for j in range(len(pontos)-1):
        for k in range(4):faces.append((j*4+k,j*4+(k+1)%4,(j+1)*4+(k+1)%4,(j+1)*4+k))
    faces.extend([(3,2,1,0),tuple((len(pontos)-1)*4+k for k in range(4))])
    obj=malha(nome,vertices,faces,mat,suave=False)
    bpy.ops.object.select_all(action='DESELECT');obj.select_set(True);bpy.context.view_layer.objects.active=obj
    mod=obj.modifiers.new('Quinas_do_molde','BEVEL');mod.width=.003;mod.segments=1
    bpy.ops.object.modifier_apply(modifier=mod.name)
    normais_ponderadas(obj)
    return obj


def braco_monobloco(lado,mat):
    pontos=[(lado*.19,-.17,.43),(lado*.22,-.18,.55),(lado*.245,-.16,.625),
            (lado*.25,-.06,.655),(lado*.248,.065,.663),(lado*.23,.17,.652),(lado*.217,.205,.63)]
    larguras=[.040,.043,.048,.057,.057,.052,.047]
    v=[];f=[];n=8
    anterior=Vector((1,0,0))
    for j,p in enumerate(pontos):
        t=(Vector(pontos[min(j+1,len(pontos)-1)])-Vector(pontos[max(j-1,0)])).normalized()
        u=anterior-t*anterior.dot(t)
        if u.length<.01:u=Vector((1,0,0))
        u.normalize();vv=t.cross(u).normalized();anterior=u
        for k in range(n):
            ang=k*math.tau/n
            v.append(Vector(p)+u*math.cos(ang)*larguras[j]/2+vv*math.sin(ang)*.013)
    for j in range(len(pontos)-1):
        for k in range(n):f.append((j*n+k,j*n+(k+1)%n,(j+1)*n+(k+1)%n,(j+1)*n+k))
    f.extend([tuple(range(n-1,-1,-1)),tuple((len(pontos)-1)*n+k for k in range(n))])
    return malha('Braco_continuo_arredondado_monobloco',v,f,mat,suave=True)


def cadeira(centro,angulo,mat):
    comeco=len(OBJETOS)
    # Assento largo de canto arredondado, casca côncava; nenhum sarrafo ou travessa de madeira.
    v=[];f=[];n=16
    for nivel in (0,1):
        for anel in (0,1,2):
            r=(.03,.56,1)[anel]
            for i in range(n):
                a=i*math.tau/n
                x=math.copysign(abs(math.cos(a))**.48,math.cos(a))*.218*r
                y=math.copysign(abs(math.sin(a))**.48,math.sin(a))*.218*r-.025
                z=.438+.016*r*r-.024*nivel
                v.append((x,y,z))
    for lado in (0,1):
        for j in range(2):
            for k in range(n):
                q=lado*3*n+j*n+k;qn=lado*3*n+j*n+(k+1)%n
                face=(q,qn,qn+n,q+n)
                f.append(face if lado else tuple(reversed(face)))
        f.append(tuple(lado*3*n+k for k in (range(n-1,-1,-1) if lado else range(n))))
    for k in range(n):f.append((2*n+k,5*n+k,5*n+(k+1)%n,2*n+(k+1)%n))
    malha('Assento_casca_monobloco',v,f,mat,suave=True)
    for x in (-1,1):
        for y in (-1,1):
            viga_moldada('Perna_aberta_afunilada_monobloco',[(x*.242,y*.235,.008),(x*.202,y*.19,.25),(x*.177,y*.165,.445)],
                         [.030,.044,.076],[.034,.037,.052],mat)
        braco_monobloco(x,mat)
    # Encosto envolve o corpo: raio de 29 cm, bordas avançadas e rasgos com extremidades curvas.
    xs=[-.235,-.147,-.093,-.027,.027,.093,.147,.235]
    zs=[.44,.535,.55,.557,.575,.795,.813,.82,.875]
    vertices=[];frente=[];faces=[]
    for tras in (0,1):
        for z in zs:
            t=(z-.44)/.435
            for k,x in enumerate(xs):
                if k in (1,2,3,4,5,6) and .55<=z<=.82:
                    c=(-.12,0,.12)[(k-1)//2]
                    largura=.027
                    if z<.575:largura=math.sqrt(max(.000049,.027**2-(z-.577)**2))
                    elif z>.795:largura=math.sqrt(max(.000049,.027**2-(z-.793)**2))
                    x=c+(-1 if k%2 else 1)*largura
                curva=math.sqrt(max(.001,.29**2-x*x))-math.sqrt(.29**2-.235**2)
                y=.165+.055*t+curva*(.2+.8*t)
                zz=z-.055*(abs(x)/.235)**2*t**3
                vertices.append((x,y+tras*.022,zz))
    m=len(vertices)//2
    for j in range(len(zs)-1):
        for k in range(len(xs)-1):
            meio=(zs[j]+zs[j+1])/2
            if k in (1,3,5) and .55<meio<.82:continue
            q=j*len(xs)+k;frente.append((q,q+len(xs),q+len(xs)+1,q+1))
    faces.extend(frente);faces.extend(tuple(i+m for i in reversed(f)) for f in frente)
    bordas={}
    for face in frente:
        for aa,bb in zip(face,face[1:]+face[:1]):bordas.setdefault(tuple(sorted((aa,bb))),[]).append((aa,bb))
    for pares in bordas.values():
        if len(pares)==1:
            aa,bb=pares[0];faces.append((aa,bb,bb+m,aa+m))
    encosto=malha('Encosto_curvo_envolvente_rasgos_arredondados',vertices,faces,mat,suave=True)
    bpy.ops.object.select_all(action='DESELECT');encosto.select_set(True);bpy.context.view_layer.objects.active=encosto
    # Os rasgos já têm extremidades curvas; evita bevel nas faces estreitas dos terminais.
    for o in OBJETOS[comeco:]:o.location=Vector(centro);o.rotation_euler.z=angulo


def bar():
    branco=superficie('Polipropileno_branco_monobloco',(.77,.78,.74),.56,65)
    desgaste_material(branco,'bar')
    tampo=caixa('Mesa_tampo_monobloco',(0,0,.734),(.72,.72,.054),branco,.027)
    # Moldura inferior e quatro pernas de plástico afuniladas, com engaste largo.
    for lado in (-1,1):
        caixa('Rebordo_inferior_injetado',(lado*.321,0,.695),(.028,.64,.045),branco,.010)
        caixa('Rebordo_inferior_injetado',(0,lado*.321,.695),(.61,.028,.045),branco,.010)
    for x in (-1,1):
        for y in (-1,1):
            viga_moldada('Mesa_perna_plastica',[(x*.31,y*.31,.008),(x*.275,y*.275,.36),(x*.25,y*.25,.72)],[.038,.050,.083],[.040,.045,.075],branco)
    for j in range(4):
        a=j*math.pi/2;cadeira((-math.sin(a)*.53,math.cos(a)*.53,0),a,branco)
    COLISOES.append(('mesa-colonly',(0,0,.38),(.72,.72,.76)))
    for j in range(4):
        a=j*math.pi/2;COLISOES.append((f'cadeira_{j+1}-colonly',(-math.sin(a)*.53,math.cos(a)*.53,.43),(.47,.47,.86)))
    obj=juntar(OBJETOS[:],'rua_conjunto_bar')
    bm=bmesh.new();bm.from_mesh(obj.data);bmesh.ops.recalc_face_normals(bm,faces=list(bm.faces));bm.to_mesh(obj.data);bm.free()
    obj.data.update()
    return obj


def engradados():
    musgo=superficie('Polipropileno_verde_gasto',(.085,.20,.13),.79,70);desgaste_material(musgo,'engradado')
    ocre=superficie('Polipropileno_ocre_desbotado',(.43,.31,.10),.78,75);desgaste_material(ocre,'engradado')
    for j in range(3):
        comeco=len(OBJETOS);z=.015+j*.292;mat=ocre if j==1 else musgo
        for altura in (.025,.075,.235,.275):
            bisel=.0035 if altura in (.025,.275) else 0
            for lado in (-1,1):
                caixa('Aro_engradado_arredondado',(lado*.302,0,z+altura),(.022,.44,.023),mat,bisel)
                caixa('Aro_engradado_arredondado',(0,lado*.209,z+altura),(.59,.022,.023),mat,bisel)
        for lado in (-1,1):
            for x in np.linspace(-.29,.29,7):caixa('Nervura_lateral',(float(x),lado*.208,z+.15),(.014,.02,.235),mat,0)
            for y in np.linspace(-.193,.193,5):
                if abs(y)<.05:
                    caixa('Nervura_sob_alca',(lado*.30,float(y),z+.105),(.02,.014,.145),mat,0)
                else:caixa('Nervura_cabeceira',(lado*.30,float(y),z+.15),(.02,.014,.235),mat,0)
        for x in (-.29,.29):
            for y in (-.20,.20):caixa('Canto_moldado_engradado',(x,y,z+.15),(.035,.035,.28),mat,.0035)
        for x in np.linspace(-.25,.25,5):caixa('Grade_fundo',(float(x),0,z+.02),(.018,.39,.022),mat,0)
        for y in (-.12,0,.12):caixa('Grade_fundo',(0,y,z+.02),(.56,.018,.022),mat,0)
        if j==1:
            for o in OBJETOS[comeco:]:
                x,y=o.location.x,o.location.y
                o.location.x=x*math.cos(.065)-y*math.sin(.065);o.location.y=x*math.sin(.065)+y*math.cos(.065);o.rotation_euler.z=.065
    caixas=juntar(OBJETOS[:],'Engradados_plastico_gasto');assar(caixas,'rua_engradados')
    vidro=textura('Garrafa_ambar_escuro_opaco','rua_engradados_vidro_marrom_albedo.png',.64)
    bs=vidro.node_tree.nodes.get('Principled BSDF');bs.inputs['IOR'].default_value=1.47
    bs.inputs['Coat Weight'].default_value=0;bs.inputs['Coat Roughness'].default_value=.5
    bs.inputs['Transmission Weight'].default_value=0
    for x in (-.19,0,.19):
        for y in (-.125,0,.125):
            # Fundo em n-gon, sem anel de raio zero; gargalo com aro e interior fechado.
            perfil=[(.032,0),(.037,.015),(.038,.155),(.034,.185),(.016,.21),(.014,.272),(.019,.277),(.019,.290),(.012,.290),(.012,.272)]
            v=[(r*math.cos(k*math.tau/8),r*math.sin(k*math.tau/8),z) for r,z in perfil for k in range(8)]
            uv=[(k/8,j/(len(perfil)-1)) for j in range(len(perfil)) for k in range(8)]
            f=[(j*8+k,j*8+(k+1)%8,(j+1)*8+(k+1)%8,(j+1)*8+k) for j in range(len(perfil)-1) for k in range(8)]
            f+=[tuple(range(7,-1,-1)),tuple((len(perfil)-1)*8+k for k in range(8))]
            garrafa=malha('Garrafa_ambar_sem_rotulo',v,f,vidro,uv,True)
            garrafa.location=(x,y,.619)
    COLISOES.append(('engradados-colonly',(0,0,.45),(.66,.47,.90)))
    return juntar([o for o in bpy.context.scene.objects if o.type=='MESH'],'rua_engradados')


def remover_degenerados(obj):
    """Triangulação estável e remoção somente de faces com área dupla ≤ 1e-9 m²."""
    bm=bmesh.new();bm.from_mesh(obj.data)
    bmesh.ops.triangulate(bm,faces=list(bm.faces),quad_method='FIXED',ngon_method='EAR_CLIP')
    ruins=[f for f in bm.faces if (f.verts[1].co-f.verts[0].co).cross(f.verts[2].co-f.verts[0].co).length<=1e-9]
    quantidade=len(ruins)
    bmesh.ops.delete(bm,geom=ruins,context='FACES_ONLY')
    bm.to_mesh(obj.data);bm.free();obj.data.update()
    print('DEGENERADOS_REMOVIDOS',obj.name,quantidade,flush=True)
    obj['degenerados_removidos']=quantidade


def mato(variante=0):
    mat=textura('Mato_folhas_fibrosas','rua_touceira_mato_folha_albedo.png',.91)
    mat.use_backface_culling=False
    seco=textura('Folhas_secas_palha','rua_touceira_mato_seco_albedo.png',.95);seco.use_backface_culling=False
    random.seed(20102605+variante)
    v=[];f=[];uv=[]
    secos=[]
    for i in range(62):
        a=random.random()*math.tau;r=random.uniform(0,.16)
        x=math.cos(a)*r;y=math.sin(a)*r
        h=random.uniform(.07,.29);queda=random.uniform(.07,.19)
        seca=i%4==0
        if seca:h*=.65;queda*=1.3
        direcao=Vector((math.cos(a),math.sin(a),0));lado=Vector((-math.sin(a),math.cos(a),0))
        inicio=len(v)
        for j in range(6):
            t=j/5;p=Vector((x,y,0))+direcao*queda*t*t+Vector((0,0,h*(t-.18*t*t)))
            w=(1-t)*random.uniform(.004,.011)+.0002
            for k in (-1,1):v.append(p+lado*k*w);uv.append(((k+1)/2,t))
        for j in range(5):
            q=inicio+j*2;f.append((q,q+1,q+3,q+2));secos.append(seca)
    obj=malha('rua_touceira_mato'+('_b' if variante else ''),v,f,mat,uv,True)
    obj.data.materials.append(seco)
    for p,seca in zip(obj.data.polygons,secos):p.material_index=int(seca)
    return obj


def corrigir_glb(caminho,colisoes):
    """Explicita PBR, alfa MASK e caixas de colisão sem material extra."""
    bruto=caminho.read_bytes();tam,tipo=struct.unpack_from('<II',bruto,12)
    doc=json.loads(bruto[20:20+tam]);cursor=20+tam
    n,t=struct.unpack_from('<II',bruto,cursor);binario=bytearray(bruto[cursor+8:cursor+8+n])
    for mat in doc.get('materials',[]):
        pbr=mat.setdefault('pbrMetallicRoughness',{});pbr['metallicFactor']=0.0
        if 'metallicRoughnessTexture' in pbr:pbr['roughnessFactor']=1.0
        else:pbr.setdefault('roughnessFactor',1.0)
        if 'alpha_scissor' in mat.get('name',''):
            mat['alphaMode']='MASK';mat['alphaCutoff']=.5;mat['doubleSided']=True
    def dados(arr,tipo,componentes):
        while len(binario)%4:binario.extend(b'\0')
        offset=len(binario);binario.extend(arr.tobytes())
        view=len(doc['bufferViews']);doc['bufferViews'].append({'buffer':0,'byteOffset':offset,'byteLength':arr.nbytes})
        indice=len(doc['accessors']);a={'bufferView':view,'componentType':tipo,'count':len(arr),'type':componentes}
        if componentes=='VEC3':a.update(min=arr.min(axis=0).tolist(),max=arr.max(axis=0).tolist())
        doc['accessors'].append(a);return indice
    for nome,pos,tamanho in colisoes:
        # Coordenadas Blender -> Godot/glTF.
        p=np.array([(pos[0]+x*tamanho[0]/2,pos[2]+z*tamanho[2]/2,-pos[1]-y*tamanho[1]/2) for z in (-1,1) for y in (-1,1) for x in (-1,1)],dtype='<f4')
        indices=np.array([0,2,1,1,2,3,4,5,6,5,7,6,0,1,4,1,5,4,2,6,3,3,6,7,0,4,2,2,4,6,1,3,5,3,7,5],dtype='<u2').reshape(-1,1)
        acc=dados(p,5126,'VEC3');ind=dados(indices,5123,'SCALAR')
        mesh=len(doc['meshes']);doc['meshes'].append({'name':nome,'primitives':[{'attributes':{'POSITION':acc},'indices':ind,'material':0}]})
        no=len(doc['nodes']);doc['nodes'].append({'name':nome,'mesh':mesh})
        doc['scenes'][doc.get('scene',0)]['nodes'].append(no)
    doc['buffers'][0]['byteLength']=len(binario)
    bloco=json.dumps(doc,ensure_ascii=False,separators=(',',':')).encode()
    bloco+=b' '*((-len(bloco))%4);binario+=b'\0'*((-len(binario))%4)
    total=12+8+len(bloco)+8+len(binario)
    caminho.write_bytes(struct.pack('<III',0x46546c67,2,total)+struct.pack('<II',len(bloco),0x4e4f534a)+bloco+struct.pack('<II',len(binario),0x004e4942)+binario)


def limites(obj):
    p=[obj.matrix_world@Vector(v) for v in obj.bound_box]
    return Vector([min(v[k] for v in p) for k in range(3)]),Vector([max(v[k] for v in p) for k in range(3)])


def centralizar(obj):
    bpy.context.view_layer.update();mn,mx=limites(obj)
    centro=Vector(((mn.x+mx.x)/2,(mn.y+mx.y)/2,mn.z))
    for v in obj.data.vertices:v.co-=centro
    for i,(nome,pos,tam) in enumerate(COLISOES):
        p=Vector(pos)-centro
        p.z=max(p.z,tam[2]/2)
        COLISOES[i]=(nome,tuple(p),tam)
    obj.data.update();bpy.context.view_layer.update()


def luz_externa(camera,obj):
    cena=bpy.context.scene
    for o in list(cena.objects):
        if o.type=='LIGHT':bpy.data.objects.remove(o,do_unlink=True)
    ns=cena.world.node_tree.nodes;ls=cena.world.node_tree.links
    ns.clear();out=ns.new('ShaderNodeOutputWorld');bg=ns.new('ShaderNodeBackground');sky=ns.new('ShaderNodeTexSky')
    sky.sky_type='SINGLE_SCATTERING';sky.sun_elevation=math.radians(23);sky.sun_rotation=math.radians(225);sky.sun_disc=False
    bg.inputs['Strength'].default_value=.23;ls.new(sky.outputs[0],bg.inputs[0]);ls.new(bg.outputs[0],out.inputs[0])
    bpy.ops.object.light_add(type='SUN',location=(-3,-4,8));sol=bpy.context.object
    sol.rotation_euler=(math.radians(48),math.radians(-25),math.radians(-35));sol.data.energy=2.5;sol.data.color=(1,.83,.61);sol.data.angle=.009
    cena.cycles.samples=24;cena.render.resolution_x=cena.render.resolution_y=900
    cena.render.image_settings.color_mode='RGB'


def previas(obj,nome):
    fb.CYCLES=True;fb.PREVIAS=PREVIAS
    camera=fb.estudio(obj);luz_externa(camera,obj)
    # O helper mantém o mesmo enquadramento de frente e três quartos das outras levas.
    fb.renderizar(camera,obj,nome,'externa')
    for vista in ('frente','tres_quartos'):
        (PREVIAS/f'{nome}_externa_{vista}.png').replace(PREVIAS/f'{nome}_{vista}.png')
    tamanho=max(obj.dimensions);h=obj.dimensions.z
    if 1.05*h<.76*tamanho:
        # Em peças largas, os raios inferiores da câmera ortográfica precisam nascer acima do piso.
        camera.location=(0,-4*tamanho,.95*tamanho);fb.apontar(camera,(0,0,h*.48))
        bpy.context.scene.render.filepath=str(PREVIAS/f'{nome}_frente.png');bpy.ops.render.render(write_still=True)
    if nome=='rua_arvore_calcada':alvo=(.0,-.45,4.1);escala=3.0
    elif nome=='rua_conjunto_bar':alvo=(.0,-.05,.55);escala=1.05
    else:alvo=(0,0,h*.55);escala=max(.28,tamanho*.68)
    camera.data.ortho_scale=escala;camera.location=Vector(alvo)+Vector((1.4,-2.0,1.0))*tamanho
    fb.apontar(camera,alvo);bpy.context.scene.render.filepath=str(PREVIAS/f'{nome}_close.png');bpy.ops.render.render(write_still=True)


METODOS={
    'rua_arvore_calcada':('hibrido','Oiti adulto: tronco de 32 cm, galhos acima de 2,3 m, copa larga em massas com clareiras no envelope revisado 4,8 × 5,6 × 4,8 m; raízes espessas arredondadas, casca fissurada e cartões alfa.'),
    'rua_vaso_espada':('hibrido','Tentativa TRELLIS 1 preservada e reprovada pelo orquestrador. Geometria final procedural; folhas inteiras com listras retificadas da imagem FLUX original; vaso lathe e terra PBR assados.'),
    'rua_conteiner_lixo':('procedural','PEAD afunilado, tampa e puxador moldados, rodas/eixo; UV exclusivo e desgaste assado.'),
    'rua_conjunto_bar':('procedural','Mesa monobloco e quatro cadeiras brancas, casca envolvente com rasgos arredondados, braços contínuos e pernas abertas afuniladas; desgaste assado.'),
    'rua_engradados':('procedural','Três caixas gastas: bisel nos aros externos e cantos, nervuras simples; nove garrafas com fundo fechado sem polos degenerados e gargalos de oito lados. Âmbar escuro opaco e rugoso, sem transmissão.'),
    'rua_touceira_mato':('procedural','62 lâminas curvas de alturas variadas, 16 secas amareladas; textura fibrosa própria e distribuição esparsa.'),
    'rua_touceira_mato_b':('procedural','Segunda distribuição de 62 lâminas, 16 secas, seed diferente; altura menor e textura fibrosa própria.'),
}


def manifesto_atualizar(nome,obj,tempo):
    doc=json.loads(MANIFESTO.read_text()) if MANIFESTO.exists() else {'agente':'C','assets':[]}
    mn,mx=limites(obj);dim=mx-mn
    tris=sum(len(p.vertices)-2 for p in obj.data.polygons)+12*len(COLISOES)
    dados=dict(id=nome,arquivo=f'game/assets/modelos/ia/rua_manguinhos/{nome}.glb',metodo=METODOS[nome][0],
        justificativa_metodo=METODOS[nome][1],medidas_lap_m=[round(dim.x,4),round(dim.z,4),round(dim.y,4)],triangulos=tris,
        materiais=[m.name for m in obj.data.materials],texturas=[{'nome':im.name,'resolucao':list(im.size)} for im in bpy.data.images if im.type=='IMAGE' and im.size[0]>0 and im.name!='Render Result'],
        prompts=[],seeds=[20102603],tentativas=[],licencas=['Obra própria — CC0 1.0'],tempo_s=round(tempo,2),vram='Medição nvidia-smi em ~/rua_poc/recursos.jsonl; inclui contexto Cycles.',
        colisoes=[{'nome':n,'centro_blender':list(p),'dimensoes_blender':list(t)} for n,p,t in COLISOES],
        aprovacao_tecnica='pendente',aprovacao_visual='pendente',
        observacoes='Frente +Z, Y alto, metros, escala raiz 1; sem variante quantizada. Revisão C não é aprovação do orquestrador.')
    antigo=next((a for a in doc['assets'] if a['id']==nome),{})
    for chave in ('tentativas','historico_revisoes','prompts','licencas','parecer_orquestrador_rodada1','rodada'):
        if chave in antigo:dados[chave]=antigo[chave]
    if nome=='rua_vaso_espada':
        for k in ('prompts','tentativas','licencas'):dados[k]=antigo.get(k,[])
        dados['seeds']=[19102601,81000,20102603]
    doc['assets']=[a for a in doc['assets'] if a['id']!=nome]+[dados]
    doc['assets'].sort(key=lambda a:a['id']);MANIFESTO.write_text(json.dumps(doc,ensure_ascii=False,indent=2)+'\n')


def painel(final=False):
    limpar();fb.CYCLES=True;fb.PREVIAS=PREVIAS
    posicoes=[('rua_arvore_calcada',(-2.5,1.2,0)),('rua_conjunto_bar',(1.35,.6,0)),('rua_conteiner_lixo',(-.1,-.6,0)),
              ('rua_vaso_espada',(-1.1,-1.2,0)),('rua_engradados',(2.7,-.7,0)),('rua_touceira_mato',(-3,-.7,0)),('rua_touceira_mato_b',(-2.2,-.9,0))]
    for nome,pos in posicoes:
        antes=set(bpy.context.scene.objects);bpy.ops.import_scene.gltf(filepath=str(SAIDA/f'{nome}.glb'))
        novos=set(bpy.context.scene.objects)-antes
        for o in list(novos):
            if o.name.endswith(('-colonly','-convcolonly')):
                novos.remove(o)
                bpy.data.objects.remove(o,do_unlink=True)
        for o in novos:
            if o.name in bpy.context.scene.objects and o.parent is None:o.location+=Vector(pos)
    silhueta=superficie('Silhueta_humana_165m',(.07,.075,.072),.95)
    # Referência proporcional simples, exclusivamente na prancha.
    for x in (-.08,.08):tubo('Pernas_escala',[(.4+x,-1.5,0),(.4+x,-1.5,.82)],[.055,.075],silhueta,10)
    tubo('Torso_escala',[(.4,-1.5,.78),(.4,-1.5,1.36)],[.13,.16],silhueta,12)
    bpy.ops.mesh.primitive_uv_sphere_add(segments=16,ring_count=8,radius=.125,location=(.4,-1.5,1.525));cab=bpy.context.object;cab.data.materials.append(silhueta)
    for lado in (-1,1):tubo('Braco_escala',[(.4+lado*.16,-1.5,1.32),(.4+lado*.22,-1.5,.91)],[.045,.035],silhueta,8)
    caixa('Proxy_enquadramento',(0,0,3.25),(8,5,6.5),None,0);proxy=OBJETOS[-1];proxy.hide_render=True
    camera=fb.estudio(proxy);luz_externa(camera,proxy)
    cena=bpy.context.scene;cena.render.resolution_x=1800;cena.render.resolution_y=1500;cena.cycles.samples=48
    camera.data.ortho_scale=11.2;camera.location=(10,-16,9);fb.apontar(camera,(-.6,0,2.8))
    cena.render.filepath=str(PREVIAS/('painel_C_final.png' if final else 'painel_C.png'));bpy.ops.render.render(write_still=True)
    print('PAINEL_C_OK',flush=True)


def distancias_arvore():
    limpar();fb.CYCLES=True;fb.PREVIAS=PREVIAS
    bpy.ops.import_scene.gltf(filepath=str(SAIDA/'rua_arvore_calcada.glb'))
    for o in list(bpy.context.scene.objects):
        if o.name.endswith(('-colonly','-convcolonly')):bpy.data.objects.remove(o,do_unlink=True)
    obj=juntar([o for o in bpy.context.scene.objects if o.type=='MESH'],'Arvore_final_importada')
    camera=fb.estudio(obj);luz_externa(camera,obj)
    camera.data.type='PERSP';cena=bpy.context.scene;cena.render.resolution_x=1200;cena.render.resolution_y=1000;cena.cycles.samples=48
    for distancia,lente,alvo,sufixo in [(10,40,(0,0,3.1),'10m'),(3,24,(0,0,3.6),'3m')]:
        camera.location=(0,-distancia,1.65);camera.data.lens=lente;fb.apontar(camera,alvo)
        cena.render.filepath=str(PREVIAS/f'rua_arvore_calcada_{sufixo}.png');bpy.ops.render.render(write_still=True)
    camera.data.type='ORTHO';camera.data.ortho_scale=1.3;camera.location=(1.5,-2,1.2);fb.apontar(camera,(0,0,.45))
    cena.render.resolution_x=cena.render.resolution_y=1000
    cena.render.filepath=str(PREVIAS/'rua_arvore_calcada_raiz.png');bpy.ops.render.render(write_still=True)
    print('ARVORE_DISTANCIAS_C_OK',flush=True)


def previas_importadas(nome):
    limpar();bpy.ops.import_scene.gltf(filepath=str(SAIDA/f'{nome}.glb'))
    for o in list(bpy.context.scene.objects):
        if o.name.endswith(('-colonly','-convcolonly')):bpy.data.objects.remove(o,do_unlink=True)
    obj=juntar([o for o in bpy.context.scene.objects if o.type=='MESH'],nome)
    previas(obj,nome)
    print('PREVIAS_GLB_C_OK',nome,flush=True)


def comparacao_rodada2():
    antiga=ENTRADAS/'rodada1_preservada'
    dados_antes=json.loads((antiga/'manifesto_C.json').read_text())
    dados_depois=json.loads(MANIFESTO.read_text())
    for nome in METODOS:
        anterior=next(a for a in dados_antes['assets'] if a['id']==nome)['medidas_lap_m']
        atual=next(a for a in dados_depois['assets'] if a['id']==nome)['medidas_lap_m']
        tamanho=max(*anterior,*atual);altura=max(anterior[1],atual[1])
        for lado,pasta in [('antes',antiga),('depois',SAIDA)]:
            limpar();bpy.ops.import_scene.gltf(filepath=str(pasta/f'{nome}.glb'))
            for o in list(bpy.context.scene.objects):
                if o.name.endswith(('-colonly','-convcolonly')):bpy.data.objects.remove(o,do_unlink=True)
            obj=juntar([o for o in bpy.context.scene.objects if o.type=='MESH'],nome)
            fb.CYCLES=True;camera=fb.estudio(obj);luz_externa(camera,obj)
            cena=bpy.context.scene;cena.render.resolution_x=900;cena.render.resolution_y=720;cena.cycles.samples=32
            camera.data.ortho_scale=tamanho*1.43;camera.location=(tamanho*2.8,-tamanho*4,altura*2.1)
            fb.apontar(camera,(0,0,altura*.48))
            cena.render.filepath=str(ENTRADAS/f'{nome}_rodada2_comparacao_{lado}.png');bpy.ops.render.render(write_still=True)
    print('COMPARACOES_RODADA2_C_OK',flush=True)


def executar(nome,sem_previas=False):
    inicio=time.monotonic();limpar()
    funcoes={'rua_arvore_calcada':arvore,'rua_vaso_espada':vaso,'rua_conteiner_lixo':conteiner,'rua_conjunto_bar':bar,
             'rua_engradados':engradados,'rua_touceira_mato':mato,'rua_touceira_mato_b':lambda:mato(1)}
    obj=funcoes[nome]()
    if nome in ('rua_conjunto_bar','rua_engradados'):remover_degenerados(obj)
    triangulos=sum(len(p.vertices)-2 for p in obj.data.polygons)+12*len(COLISOES)
    assert triangulos<10000,(nome,triangulos,'excede contrato incluindo colisão')
    if nome=='rua_engradados':assert triangulos<=5000,(nome,triangulos)
    if nome in ('rua_conteiner_lixo','rua_conjunto_bar'):assar(obj,nome)
    centralizar(obj)
    fb.exportar(obj,SAIDA/f'{nome}.glb');corrigir_glb(SAIDA/f'{nome}.glb',COLISOES)
    manifesto_atualizar(nome,obj,time.monotonic()-inicio)
    if not sem_previas:previas(obj,nome)
    doc=json.loads(MANIFESTO.read_text())
    for a in doc['assets']:
        if a['id']==nome:a['tempo_total_com_previas_s']=round(time.monotonic()-inicio,2)
    MANIFESTO.write_text(json.dumps(doc,ensure_ascii=False,indent=2)+'\n')
    print('ASSET_C_OK',nome,'tempo_s',round(time.monotonic()-inicio,1),flush=True)


if __name__=='__main__':
    ap=argparse.ArgumentParser();ap.add_argument('--somente',nargs='+');ap.add_argument('--sem-previas',action='store_true');ap.add_argument('--painel',action='store_true');ap.add_argument('--painel-final',action='store_true');ap.add_argument('--conferir-pbr',action='store_true');ap.add_argument('--distancias-arvore',action='store_true');ap.add_argument('--revisar-previas',action='store_true');ap.add_argument('--comparacao-rodada2',action='store_true')
    args=ap.parse_args(sys.argv[sys.argv.index('--')+1:])
    for pasta in (SAIDA,ENTRADAS,PREVIAS):pasta.mkdir(parents=True,exist_ok=True)
    if args.comparacao_rodada2:
        comparacao_rodada2()
        if args.painel:painel()
        if args.distancias_arvore:distancias_arvore()
    elif args.conferir_pbr:
        for nome in METODOS:corrigir_glb(SAIDA/f'{nome}.glb',[])
        print('PBR_EXPLICITO_OK',flush=True)
    elif args.painel or args.painel_final:
        painel(args.painel_final)
        if args.distancias_arvore:distancias_arvore()
    elif args.distancias_arvore:distancias_arvore()
    elif args.revisar_previas:
        for nome in args.somente or METODOS.keys():previas_importadas(nome)
    else:
        for nome in args.somente or METODOS.keys():executar(nome,args.sem_previas)
