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
    casca=textura('Casca_oiti', 'rua_arvore_calcada_casca_albedo.png',.91,'rua_arvore_calcada_casca_normal.png')
    terra=superficie('Terra_canteiro',(.075,.052,.026),.96,120,'terra')
    cimento=superficie('Canteiro_concreto',(.33,.32,.28),.91,32,'concreto')
    tubo('Tronco',[(0,0,.06),(.025,-.01,.35),(-.03,.02,1.15),(.04,.04,2.15),(.01,.02,2.8),(.19,.05,3.45),(.35,.08,4.1)], [.19,.145,.12,.105,.089,.062,.025],casca,12)
    for i in range(7):
        a=i*2*math.pi/7+.3
        tubo('Raiz_aparente',[(0,0,.14),(.22*math.cos(a),.22*math.sin(a),.07),(.35*math.cos(a),.35*math.sin(a),.045)], [.065,.04,.008],casca,7)
    for i in range(11):
        a=i*2.399
        z=2.4+random.random()*1.2
        ponta=Vector((math.cos(a)*random.uniform(1.20,1.65),math.sin(a)*random.uniform(1.2,1.7),random.uniform(4.35,5.25)))
        base=Vector((.03,.03,z));meio=base.lerp(ponta,.52);meio.z+=.25
        tubo('Galho_primario',[base,meio,ponta],[.075,.041,.012],casca,8)
        for k in (-1,1):
            q=ponta+Vector((math.cos(a+k*.7)*.45,math.sin(a+k*.7)*.45,.45))
            tubo('Galho_secundario',[meio.lerp(ponta,.55),q],[.027,.006],casca,6)
    limite=len(OBJETOS)
    cilindro('Solo_canteiro',(0,0,.035),.35,.065,terra,n=24)
    for s in (-1,1):
        caixa('Borda_canteiro',(s*.385,0,.045),(.03,.8,.09),cimento,.008)
        o=caixa('Borda_erguida_raiz',(0,s*.385,.047),(.74,.03,.094),cimento,.008)
        o.rotation_euler.y=s*.025
    base=juntar(OBJETOS[limite:],'Solo_e_canteiro')
    assar(base,'rua_arvore_calcada_canteiro')
    folhas=textura('Folhagem_oiti_alpha_scissor','rua_arvore_calcada_ramo_albedo.png',.64,'rua_arvore_calcada_ramo_normal.png',alfa=True)
    vertices=[];faces=[];uv=[]
    centro=Vector((0,0,4.77))
    grupos=[((-.15,.05,4.8),(1.3,1.25,1.15)),((1.05,.20,4.73),(1.0,.92,.93)),
            ((-.98,-.3,4.6),(1.0,.95,.87)),((.05,-1.0,4.57),(.98,.98,.87)),
            ((-.15,.98,4.9),(1.10,.94,.98)),((.35,.15,5.40),(.99,.96,.87)),
            ((-.8,.35,5.3),(.94,.90,.85)),((.94,-.4,5.05),(.86,.90,.86))]
    # Grupos sobrepostos acompanham os galhos e quebram o contorno esférico.
    for i in range(980):
        a=random.random()*math.tau;cost=random.uniform(-1,1);sint=math.sqrt(1-cost*cost)
        raio=random.random()**.37
        origem,raios=grupos[i%len(grupos)]
        p=Vector((math.cos(a)*sint*raios[0]*raio,math.sin(a)*sint*raios[1]*raio,cost*raios[2]*raio))+Vector(origem)
        normal=(p-centro).normalized()
        normal=(normal+Vector((random.uniform(-.5,.5),random.uniform(-.5,.5),random.uniform(-.35,.7)))).normalized()
        quat=normal.to_track_quat('Z','Y');rot=random.random()*math.tau
        eixo=quat@Vector((math.cos(rot),math.sin(rot),0));vertical=normal.cross(eixo).normalized()
        w=random.uniform(.48,.76);h=random.uniform(.48,.72)
        inicial=len(vertices)
        for x,y,z in [(-.5,-.5,0),(.5,-.5,0),(-.5,0,.1),(.5,0,.1),(-.5,.5,0),(.5,.5,0)]:
            vertices.append(p+eixo*x*w+vertical*y*h+normal*z*w)
            variante=i%4
            uv.append(((x+.5)*.498+(variante%2)*.5+.001,(y+.5)*.498+(variante//2)*.5+.001))
        faces.extend([(inicial,inicial+1,inicial+3,inicial+2),(inicial+2,inicial+3,inicial+5,inicial+4)])
    copa=malha('Copa_cartoes_normais_esfericas',vertices,faces,folhas,uv,True)
    # Custom normals suaves apontam para fora do volume, sem facetas dos cartões.
    normais=[]
    for v in copa.data.vertices:
        no=(v.co-centro);no.z*=1.25;normais.append(tuple(no.normalized()))
    copa.data.normals_split_custom_set_from_vertices(normais)
    visuais=[o for o in bpy.context.scene.objects if o.type=='MESH']
    obj=juntar(visuais,'rua_arvore_calcada')
    COLISOES.extend([('tronco-colonly',(0,0,1.2),(.28,.28,2.4)),('canteiro-colonly',(0,0,.042),(.8,.8,.084))])
    return obj


def vaso():
    barro=superficie('Terracota_porosa',(.39,.145,.065),.91,65,'barro')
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
    tampa=caixa('Tampa_fechada',(0,-.035,1.023),(.58,.66,.055),verde,.022)
    caixa('Painel_tampa',(0,-.052,1.053),(.40,.46,.025),verde,.012)
    for x in (-.16,.16):caixa('Apoio_dianteiro',(x,-.186,.019),(.075,.075,.038),verde,.009)
    caixa('Pega_frontal_tampa',(0,-.362,1.016),(.21,.035,.024),verde,.009)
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
    mod=obj.modifiers.new('Quinas_do_molde','BEVEL');mod.width=.003;mod.segments=2
    bpy.ops.object.modifier_apply(modifier=mod.name)
    normais_ponderadas(obj)
    return obj


def cadeira(centro,angulo,mat):
    comeco=len(OBJETOS)
    # Assento moldado com superfície levemente côncava e borda espessa.
    v=[];f=[]
    for nivel in (0,1):
        for j in range(5):
            y=-.22+j*.105
            for i in range(5):
                x=-.215+i*.1075
                z=.435+.018*((x/.215)**2)+.012*((y/.22)**2)-nivel*.025
                v.append((x,y,z))
    for j in range(4):
        for i in range(4):
            q=j*5+i;f.append((q,q+1,q+6,q+5));f.append((q+25,q+30,q+31,q+26))
    borda=[0,1,2,3,4,9,14,19,24,23,22,21,20,15,10,5]
    for a,b in zip(borda,borda[1:]+borda[:1]):f.append((a,a+25,b+25,b))
    malha('Cadeira_assento_concavo',v,f,mat,suave=True)
    for x in (-1,1):
        for y in (-1,1):
            viga_moldada('Cadeira_perna_moldada',[(x*.235,y*.235,.008),(x*.202,y*.19,.25),(x*.178,y*.17,.438)], [.029,.038,.060],[.040,.042,.056],mat)
        viga_moldada('Cadeira_braco_largo',[(x*.205,-.17,.45),(x*.224,-.16,.63),(x*.225,.01,.65),(x*.21,.21,.64)], [.033,.047,.047,.040],[.025,.022,.022,.025],mat)
    # Casca curva contínua com três rasgos passantes; característica do monobloco plástico.
    xs=[-.215,-.145,-.105,-.025,.025,.105,.145,.215]
    zs=[.458,.54,.62,.78,.82,.885]
    vertices=[];faces=[];frente=[]
    for tras in (0,1):
        for z in zs:
            t=(z-.458)/(.885-.458)
            for x in xs:
                y=.17+.095*t+.028*(1-(x/.215)**2)
                vertices.append((x,y+tras*.018,z-.045*(abs(x)/.215)**2*t**3))
    metade=len(vertices)//2
    for j in range(len(zs)-1):
        for k in range(len(xs)-1):
            if k in (1,3,5) and j in (1,2,3):continue
            p=j*len(xs)+k
            frente.append((p,p+len(xs),p+len(xs)+1,p+1))
    faces.extend(frente)
    faces.extend(tuple(i+metade for i in reversed(face)) for face in frente)
    arestas={}
    for face in frente:
        for a,b in zip(face,face[1:]+face[:1]):
            chave=tuple(sorted((a,b)));arestas.setdefault(chave,[]).append((a,b))
    for chave,pares in arestas.items():
        if len(pares)==1:
            a,b=pares[0];faces.append((a,b,b+metade,a+metade))
    encosto=malha('Cadeira_encosto_casca_tres_rasgos',vertices,faces,mat,suave=True)
    bpy.ops.object.select_all(action='DESELECT');encosto.select_set(True);bpy.context.view_layer.objects.active=encosto
    bevel=encosto.modifiers.new('Bordas_arredondadas_encosto','BEVEL');bevel.width=.004;bevel.segments=2;bevel.limit_method='ANGLE';bevel.angle_limit=.5
    bpy.ops.object.modifier_apply(modifier=bevel.name)
    for o in OBJETOS[comeco:]:
        o.location=Vector(centro);o.rotation_euler.z=angulo


def bar():
    branco=superficie('Plastico_marfin_desbotado',(.68,.66,.56),.71,65)
    verde=superficie('Plastico_verde_seco',(.19,.27,.19),.76,56)
    caixa('Mesa_tampo',(0,0,.737),(.70,.70,.045),branco,.02)
    # Friso da injeção e reforços inferiores visíveis à altura dos olhos.
    for lado in (-1,1):
        caixa('Mesa_saia',(lado*.315,0,.69),(.025,.63,.075),branco,.006)
        caixa('Mesa_saia',(0,lado*.315,.69),(.61,.025,.075),branco,.006)
    for x in (-1,1):
        for y in (-1,1):
            tubo('Mesa_perna',[(x*.30,y*.30,.014),(x*.265,y*.265,.35),(x*.24,y*.24,.72)],[.024,.027,.037],branco,8)
    for j in range(4):
        a=j*math.pi/2
        cadeira((-math.sin(a)*.53,math.cos(a)*.53,0),a,verde if j==2 else branco)
    COLISOES.append(('mesa-colonly',(0,0,.38),(.70,.70,.76)))
    for j in range(4):
        a=j*math.pi/2
        COLISOES.append((f'cadeira_{j+1}-colonly',(-math.sin(a)*.53,math.cos(a)*.53,.43),(.46,.46,.86)))
    return juntar(OBJETOS[:],'rua_conjunto_bar')


def engradados():
    musgo=superficie('Polipropileno_verde',(.075,.19,.125),.77,70)
    ocre=superficie('Polipropileno_ocre',(.42,.29,.075),.75,75)
    for j in range(3):
        comeco=len(OBJETOS);z=.015+j*.292;mat=ocre if j==1 else musgo
        for altura in (.025,.075,.235,.275):
            for lado in (-1,1):
                caixa('Aro_engradado',(lado*.302,0,z+altura),(.022,.44,.023),mat,.002)
                caixa('Aro_engradado',(0,lado*.209,z+altura),(.59,.022,.023),mat,.002)
        for lado in (-1,1):
            for x in np.linspace(-.29,.29,9):
                caixa('Nervura_lateral',(float(x),lado*.208,z+.15),(.014,.02,.235),mat,.0015)
            for y in np.linspace(-.193,.193,6):
                caixa('Nervura_cabeceira',(lado*.30,float(y),z+.15),(.02,.014,.235),mat,.0015)
        for x in (-.29,.29):
            for y in (-.20,.20):caixa('Canto_engradado',(x,y,z+.15),(.035,.035,.28),mat,.003)
        for x in np.linspace(-.25,.25,5):caixa('Grade_fundo',(float(x),0,z+.02),(.018,.39,.022),mat,.001)
        for y in (-.12,0,.12):caixa('Grade_fundo',(0,y,z+.02),(.56,.018,.022),mat,.001)
        # A alça está aberta entre as duas nervuras centrais da cabeceira.
        for lado in (-1,1):
            for y in (-.04,.04):
                for o in OBJETOS[comeco:]:
                    if o.name.startswith('Nervura_cabeceira') and abs(o.location.x-lado*.30)<.001 and abs(o.location.y-y)<.004:
                        o.scale.z=.68;o.location.z-=.04
        if j==1:
            for o in OBJETOS[comeco:]:
                x,y=o.location.x,o.location.y
                o.location.x=x*math.cos(.065)-y*math.sin(.065)
                o.location.y=x*math.sin(.065)+y*math.cos(.065)
                o.rotation_euler.z=.065
    COLISOES.append(('engradados-colonly',(0,0,.45),(.66,.47,.90)))
    return juntar(OBJETOS[:],'rua_engradados')


def mato(variante=0):
    mat=textura('Mato_folhas_fibrosas','rua_touceira_mato_folha_albedo.png',.91)
    mat.use_backface_culling=False
    random.seed(20102605+variante)
    v=[];f=[];uv=[]
    for i in range(74):
        a=random.random()*math.tau;r=random.uniform(0,.11)
        x=math.cos(a)*r;y=math.sin(a)*r
        h=random.uniform(.12,.42);queda=random.uniform(.07,.21)
        direcao=Vector((math.cos(a),math.sin(a),0));lado=Vector((-math.sin(a),math.cos(a),0))
        inicio=len(v)
        for j in range(6):
            t=j/5;p=Vector((x,y,0))+direcao*queda*t*t+Vector((0,0,h*(t-.18*t*t)))
            w=(1-t)*random.uniform(.004,.011)+.0002
            for k in (-1,1):v.append(p+lado*k*w);uv.append(((k+1)/2,t))
        for j in range(5):q=inicio+j*2;f.append((q,q+1,q+3,q+2))
    return malha('rua_touceira_mato'+('_b' if variante else ''),v,f,mat,uv,True)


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
    'rua_arvore_calcada':('hibrido','Tronco e raízes procedurais com casca albedo/normal; cartões com ramo alfa autoral, normais esféricas e canteiro assado. Sem reconstrução IA.'),
    'rua_vaso_espada':('hibrido','Tentativa TRELLIS 1 preservada e reprovada pelo orquestrador. Geometria final procedural; folhas inteiras com listras retificadas da imagem FLUX original; vaso lathe e terra PBR assados.'),
    'rua_conteiner_lixo':('procedural','PEAD afunilado, tampa e puxador moldados, rodas/eixo; UV exclusivo e desgaste assado.'),
    'rua_conjunto_bar':('procedural','Mesa e quatro cadeiras moldadas; pernas e vãos íntegros evitam a fusão TRELLIS. Plástico com desgaste assado.'),
    'rua_engradados':('procedural','Três caixas plásticas vazadas com nervuras, alças e fundos; sem marcas. Procedural preserva retidão e vãos.'),
    'rua_touceira_mato':('procedural','74 lâminas curvas semitransversalmente orientadas; textura fibrosa própria. Sem massa opaca ou reconstrução.'),
    'rua_touceira_mato_b':('procedural','Segunda distribuição de 74 lâminas, seed diferente; cartões curvos e textura fibrosa própria.'),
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
    for chave in ('tentativas','historico_revisoes','prompts','licencas'):
        if chave in antigo:dados[chave]=antigo[chave]
    if nome=='rua_vaso_espada':
        for k in ('prompts','tentativas','licencas'):dados[k]=antigo.get(k,[])
        dados['seeds']=[19102601,81000,20102603]
    doc['assets']=[a for a in doc['assets'] if a['id']!=nome]+[dados]
    doc['assets'].sort(key=lambda a:a['id']);MANIFESTO.write_text(json.dumps(doc,ensure_ascii=False,indent=2)+'\n')


def painel():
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
    cena.render.filepath=str(PREVIAS/'painel_C.png');bpy.ops.render.render(write_still=True)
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


def executar(nome,sem_previas=False):
    inicio=time.monotonic();limpar()
    funcoes={'rua_arvore_calcada':arvore,'rua_vaso_espada':vaso,'rua_conteiner_lixo':conteiner,'rua_conjunto_bar':bar,
             'rua_engradados':engradados,'rua_touceira_mato':mato,'rua_touceira_mato_b':lambda:mato(1)}
    obj=funcoes[nome]()
    triangulos=sum(len(p.vertices)-2 for p in obj.data.polygons)+12*len(COLISOES)
    assert triangulos<10000,(nome,triangulos,'excede contrato incluindo colisão')
    if nome in ('rua_conteiner_lixo','rua_conjunto_bar','rua_engradados'):assar(obj,nome)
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
    ap=argparse.ArgumentParser();ap.add_argument('--somente',nargs='+');ap.add_argument('--sem-previas',action='store_true');ap.add_argument('--painel',action='store_true');ap.add_argument('--conferir-pbr',action='store_true');ap.add_argument('--distancias-arvore',action='store_true');ap.add_argument('--revisar-previas',action='store_true')
    args=ap.parse_args(sys.argv[sys.argv.index('--')+1:])
    for pasta in (SAIDA,ENTRADAS,PREVIAS):pasta.mkdir(parents=True,exist_ok=True)
    if args.conferir_pbr:
        for nome in METODOS:corrigir_glb(SAIDA/f'{nome}.glb',[])
        print('PBR_EXPLICITO_OK',flush=True)
    elif args.painel:
        painel()
        if args.distancias_arvore:distancias_arvore()
    elif args.distancias_arvore:distancias_arvore()
    elif args.revisar_previas:
        for nome in args.somente or METODOS.keys():previas_importadas(nome)
    else:
        for nome in args.somente or METODOS.keys():executar(nome,args.sem_previas)
