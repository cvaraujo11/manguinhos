"""Cópia de finalizar_blender.py para a sede (_sede): acrescenta --alvo L A P (escala por eixo até as medidas do Kenney).

Blender 5.2: normalização, variantes GLB e quatro renders por peça.

blender -b --python ferramentas/ia3d/finalizar_blender.py -- \
  /tmp/ia3d-bruto/mochila.glb mochila --altura 0.42 --giro 0
"""
import argparse
import json
import math
from pathlib import Path
import subprocess
import sys
import bpy
import bmesh
from mathutils import Vector
from mathutils.kdtree import KDTree
import numpy as np

_pais = Path(__file__).resolve().parents
REPO = _pais[2] if len(_pais) > 2 else Path('/content')
SAIDA = REPO / 'game/assets/modelos/ia'
PREVIAS = REPO / 'ferramentas/ia3d/previas'
BRUTOS = Path('/tmp/ia3d-bruto')
CYCLES = False
EIXO = 'z'
ANTENAS = 0.0
ALTURA_FINAL = 0.0
ALVO = None
ALARGAR_BASE = None


def apontar(objeto, alvo):
    objeto.rotation_euler = (Vector(alvo)-objeto.location).to_track_quat('-Z','Y').to_euler()


def contar_bordas(objeto):
    malha = bmesh.new()
    malha.from_mesh(objeto.data)
    bordas = sum(e.is_boundary for e in malha.edges)
    malha.free()
    return bordas


def apoiar_prancheta(objeto):
    """Liga o tampo preservado pela IA ao tubo mais próximo, sem deformar a cadeira."""
    adjacencias=[set() for v in objeto.data.vertices]
    for e in objeto.data.edges:
        a,b=e.vertices
        adjacencias[a].add(b)
        adjacencias[b].add(a)
    livres=set(range(len(adjacencias)))
    ilhas=[]
    while livres:
        fila=[livres.pop()]
        ilha=[]
        while fila:
            indice=fila.pop()
            ilha.append(indice)
            novas=adjacencias[indice]&livres
            livres.difference_update(novas)
            fila.extend(novas)
        ilhas.append(ilha)
    corpo=max(ilhas,key=len)
    candidatos=[]
    for ilha in ilhas:
        if ilha is corpo:
            continue
        pontos=[objeto.data.vertices[i].co for i in ilha]
        minimo=Vector([min(p[k] for p in pontos) for k in range(3)])
        maximo=Vector([max(p[k] for p in pontos) for k in range(3)])
        tamanho=maximo-minimo
        if tamanho.z<0.1 and tamanho.x*tamanho.y>0.01:
            candidatos.append((len(ilha),ilha,minimo,maximo))
    assert candidatos,'Não foi encontrada a prancheta separada'
    _,tampo,minimo,maximo=max(candidatos,key=lambda t:t[0])
    alvos=[i for i in corpo if objeto.data.vertices[i].co.z<minimo.z-0.008]
    arvore=KDTree(len(alvos))
    for i,indice in enumerate(alvos):
        arvore.insert(objeto.data.vertices[indice].co,i)
    arvore.balance()
    pares=[]
    for indice in tampo:
        p=objeto.data.vertices[indice].co
        if p.z<=minimo.z+(maximo.z-minimo.z)*0.25:
            q,_,distancia=arvore.find(p)
            pares.append((distancia,p.copy(),q.copy()))
    distancia,p,q=min(pares,key=lambda t:t[0])
    assert 0<distancia<0.2,'Distância inesperada para o suporte'
    direcao=(p-q).normalized()
    p+=direcao*0.005
    q-=direcao*0.005
    material=objeto.data.materials[0]
    imagem=next(n.image for n in material.node_tree.nodes if n.type=='TEX_IMAGE' and n.image)
    pixels=np.array(imagem.pixels[:],dtype=np.float32).reshape(-1,4)
    media=pixels[:,:3].mean(axis=1)
    cinzas=np.flatnonzero((pixels[:,:3].max(axis=1)-pixels[:,:3].min(axis=1)<0.025)&(media>0.12)&(media<0.45))
    assert len(cinzas),'A textura não contém cinza para o suporte'
    pixel=int(cinzas[len(cinzas)//2])
    uv=((pixel%imagem.size[0]+0.5)/imagem.size[0],(pixel//imagem.size[0]+0.5)/imagem.size[1])
    bpy.ops.mesh.primitive_cylinder_add(vertices=12,radius=0.008,depth=(p-q).length,location=(p+q)/2)
    suporte=bpy.context.object
    suporte.name='Suporte reparado da prancheta'
    suporte.rotation_mode='QUATERNION'
    suporte.rotation_quaternion=(p-q).to_track_quat('Z','Y')
    suporte.data.materials.append(material)
    for laco in suporte.data.uv_layers.active.data:
        laco.uv=uv
    bpy.context.view_layer.update()
    bpy.ops.object.select_all(action='DESELECT')
    objeto.select_set(True)
    suporte.select_set(True)
    bpy.context.view_layer.objects.active=objeto
    bpy.ops.object.join()
    return {'tipo':'Suporte tubular de 12 lados com UV no cinza da textura original',
        'distancia_bruta':distancia,'raio_bruto':0.008}


def restaurar_quadro(objeto,altura):
    """Retira massa traseira excedente e restaura a canaleta perdida na reconstrução."""
    material=objeto.data.materials[0]
    imagem=next(n.image for n in material.node_tree.nodes if n.type=='TEX_IMAGE' and n.image)
    pixels=np.array(imagem.pixels[:],dtype=np.float32).reshape(-1,4)
    media=pixels[:,:3].mean(axis=1)
    madeira=np.flatnonzero((pixels[:,0]>pixels[:,1]*1.05)&(pixels[:,1]>pixels[:,2]*1.05)&(media>0.15)&(media<0.85))
    assert len(madeira),'Sem cor de madeira na textura'
    pixel=int(madeira[len(madeira)//2])
    uv=((pixel%imagem.size[0]+0.5)/imagem.size[0],(pixel//imagem.size[0]+0.5)/imagem.size[1])
    frente=min(v.co.y for v in objeto.data.vertices)
    malha=bmesh.new()
    malha.from_mesh(objeto.data)
    corte=bmesh.ops.bisect_plane(malha,geom=list(malha.verts)+list(malha.edges)+list(malha.faces),
        dist=1e-6,plane_co=(0,frente+0.04*altura,0),plane_no=(0,1,0),clear_outer=True,clear_inner=False)
    bordas=[e for e in corte['geom_cut'] if isinstance(e,bmesh.types.BMEdge) and e.is_boundary]
    if bordas:
        novas=bmesh.ops.holes_fill(malha,edges=bordas,sides=0)['faces']
        camada=malha.loops.layers.uv.active
        for face in novas:
            for laco in face.loops:
                laco[camada].uv=uv
    bmesh.ops.recalc_face_normals(malha,faces=list(malha.faces))
    malha.to_mesh(objeto.data)
    malha.free()
    objeto.data.update()
    pontos=[v.co for v in objeto.data.vertices]
    xmin=min(p.x for p in pontos);xmax=max(p.x for p in pontos);zmin=min(p.z for p in pontos)
    largura=(xmax-xmin)*0.9
    centro=(xmin+xmax)/2
    t=altura*0.012
    profundidade=altura*0.06
    z=zmin+altura*0.02
    pecas=[((largura,profundidade,t),(centro,frente-profundidade/2,z)),
        ((largura,t,altura*0.025),(centro,frente-profundidade+t/2,z+altura*0.0125))]
    for lado in [-1,1]:
        pecas.append(((t,profundidade,altura*0.025),(centro+lado*(largura-t)/2,frente-profundidade/2,z+altura*0.0125)))
    novas=[]
    for tamanho,posicao in pecas:
        bpy.ops.mesh.primitive_cube_add(size=1,location=posicao)
        caixa=bpy.context.object
        caixa.scale=tamanho
        caixa.data.materials.append(material)
        for laco in caixa.data.uv_layers.active.data:
            laco.uv=uv
        novas.append(caixa)
    bpy.context.view_layer.update()
    bpy.ops.object.select_all(action='DESELECT')
    objeto.select_set(True)
    for caixa in novas:
        caixa.select_set(True)
    bpy.context.view_layer.objects.active=objeto
    bpy.ops.object.join()
    return {'traseira':'Massa excedente aparada, preservando a face e moldura da IA',
        'espessura_painel_m':altura*0.04,'profundidade_canaleta_m':profundidade,
        'canaleta':'Base, borda frontal e tampas laterais em madeira; UV na textura original'}


def acrescentar_antenas(objeto,altura_total):
    """O TRELLIS perde as antenas finas do roteador: acrescenta duas, de plástico branco, nos cantos traseiros."""
    material=next(m for m in objeto.data.materials if m is not None)
    imagem=next(n.image for n in material.node_tree.nodes if n.type=='TEX_IMAGE' and n.image)
    pixels=np.array(imagem.pixels[:],dtype=np.float32).reshape(-1,4)
    media=pixels[:,:3].mean(axis=1)
    claros=np.flatnonzero(media>=np.percentile(media,90))
    pixel=int(claros[len(claros)//2])
    uv=((pixel%imagem.size[0]+0.5)/imagem.size[0],(pixel//imagem.size[0]+0.5)/imagem.size[1])
    pontos=[v.co for v in objeto.data.vertices]
    xmin=min(p.x for p in pontos);xmax=max(p.x for p in pontos)
    ymin=min(p.y for p in pontos);ymax=max(p.y for p in pontos)
    topo=max(p.z for p in pontos)
    comprimento=altura_total-topo
    assert comprimento>0.05,'Corpo do roteador alto demais para acrescentar antenas'
    novas=[]
    for lado in (-1,1):
        x=lado*(xmax-xmin)*0.38
        y=ymax-(ymax-ymin)*0.18
        bpy.ops.mesh.primitive_cylinder_add(vertices=12,radius=0.0045,depth=comprimento,
            location=(x,y,topo-0.002+comprimento/2),rotation=(0,math.radians(lado*6),0))
        antena=bpy.context.object
        bpy.ops.mesh.primitive_uv_sphere_add(segments=12,ring_count=6,radius=0.0075,location=(x,y,topo+0.002))
        junta=bpy.context.object
        for o in (antena,junta):
            o.data.materials.append(material)
            for laco in o.data.uv_layers.active.data:
                laco.uv=uv
            novas.append(o)
    bpy.context.view_layer.update()
    bpy.ops.object.select_all(action='DESELECT')
    objeto.select_set(True)
    for o in novas:
        o.select_set(True)
    bpy.context.view_layer.objects.active=objeto
    bpy.ops.object.join()
    return {'tipo':'Duas antenas cilíndricas de 12 lados com junta esférica, UV no branco da textura','altura_total_m':altura_total}


def limpar_vaos_cadeira(objeto,altura):
    """Regulariza os três vãos do encosto que o modelo reconstruiu de forma irregular."""
    zmin=min(v.co.z for v in objeto.data.vertices)
    superiores=[v.co for v in objeto.data.vertices if v.co.z>zmin+altura*0.66]
    xmin=min(p.x for p in superiores);xmax=max(p.x for p in superiores)
    largura=xmax-xmin
    centro=(xmin+xmax)/2
    y=float(np.median([p.y for p in superiores]))
    profundidade=max(p.y for p in [v.co for v in objeto.data.vertices])-min(p.y for p in [v.co for v in objeto.data.vertices])
    for indice,deslocamento in enumerate([-0.28,0,0.28]):
        bpy.ops.mesh.primitive_cube_add(size=1,location=(centro+largura*deslocamento,y,zmin+altura*0.8))
        ferramenta=bpy.context.object
        ferramenta.data.materials.append(next(m for m in objeto.data.materials if m is not None))
        ferramenta.scale=(largura*0.18,profundidade*2,altura*0.32)
        bpy.ops.object.transform_apply(location=False,rotation=False,scale=True)
        bevel=ferramenta.modifiers.new('Cantos arredondados do vão','BEVEL')
        bevel.width=altura*0.018
        bevel.segments=3
        bpy.ops.object.modifier_apply(modifier=bevel.name)
        bpy.context.view_layer.objects.active=objeto
        objeto.select_set(True)
        ferramenta.select_set(False)
        corte=objeto.modifiers.new(f'Vão regularizado {indice+1}','BOOLEAN')
        corte.operation='DIFFERENCE'
        corte.solver='EXACT'
        corte.object=ferramenta
        bpy.ops.object.modifier_apply(modifier=corte.name)
        bpy.data.objects.remove(ferramenta,do_unlink=True)
    return 'Três vãos abertos por booleano com cantos arredondados, mantendo corpo, braços e pernas gerados por IA'


def preparar(caminho, nome, altura, giro, faces, corte_base, cor_uniforme=None,reparar_prancheta=False,azul_marinho=False,realcar_led=False,reparar_quadro=False,corrigir_vaos=False):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.gltf(filepath=str(caminho),merge_vertices=True)
    objetos = [o for o in bpy.context.scene.objects if o.type=='MESH']
    assert objetos, 'GLB sem malha'
    bpy.ops.object.select_all(action='DESELECT')
    for o in objetos:
        o.select_set(True)
    bpy.context.view_layer.objects.active = objetos[0]
    if len(objetos)>1:
        bpy.ops.object.join()
    objeto = bpy.context.object
    objeto.name = nome
    bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
    if corte_base:
        assert 0<corte_base<=0.15
        malha=bmesh.new()
        malha.from_mesh(objeto.data)
        zmin=min(v.co.z for v in malha.verts)
        zmax=max(v.co.z for v in malha.verts)
        corte=bmesh.ops.bisect_plane(malha,
            geom=list(malha.verts)+list(malha.edges)+list(malha.faces),
            dist=1e-6,plane_co=(0,0,zmin+(zmax-zmin)*corte_base),
            plane_no=(0,0,1),clear_inner=True,clear_outer=False)
        bordas=[e for e in corte['geom_cut'] if isinstance(e,bmesh.types.BMEdge) and e.is_boundary]
        if bordas:
            bmesh.ops.holes_fill(malha,edges=bordas,sides=0)
        bmesh.ops.recalc_face_normals(malha,faces=list(malha.faces))
        malha.to_mesh(objeto.data)
        malha.free()
    bordas_antes = contar_bordas(objeto)
    faces_antes = len(objeto.data.polygons)
    if faces_antes > faces:
        modificador = objeto.modifiers.new('Redução para jogo','DECIMATE')
        modificador.ratio = faces / faces_antes
        modificador.use_collapse_triangulate = True
        bpy.ops.object.modifier_apply(modifier=modificador.name)
    reparo=apoiar_prancheta(objeto) if reparar_prancheta else None
    # Garante que o teto também vale para os triângulos exportados.
    triangulador = objeto.modifiers.new('Triângulos finais','TRIANGULATE')
    bpy.ops.object.modifier_apply(modifier=triangulador.name)
    assert len(objeto.data.polygons) <= 10000
    bordas_depois = contar_bordas(objeto)
    objeto.rotation_mode='XYZ'
    objeto.rotation_euler.z = math.radians(giro)
    bpy.context.view_layer.update()
    bpy.ops.object.transform_apply(location=False,rotation=True,scale=True)
    bpy.context.view_layer.update()
    referencia = max(objeto.dimensions.x,objeto.dimensions.y) if EIXO=='xy' else objeto.dimensions.z
    fator = altura / referencia
    objeto.scale = (fator,)*3
    bpy.ops.object.transform_apply(location=False,rotation=False,scale=True)
    if ALTURA_FINAL:
        # Peças achatadas (chinelo, pilha): a escala uniforme usa a largura; a altura é ajustada à parte.
        objeto.scale = (1,1,ALTURA_FINAL/objeto.dimensions.z)
        bpy.ops.object.transform_apply(location=False,rotation=False,scale=True)
    reparo_quadro=restaurar_quadro(objeto,altura) if reparar_quadro else None
    reparo_vaos=limpar_vaos_cadeira(objeto,altura) if corrigir_vaos else None
    if reparar_quadro or corrigir_vaos:
        tri=objeto.modifiers.new('Triângulos após restaurar canaleta','TRIANGULATE')
        bpy.ops.object.modifier_apply(modifier=tri.name)
        objeto.data.update()
        bpy.context.view_layer.update()
        correcao=altura/objeto.dimensions.z
        objeto.scale=(correcao,)*3
        bpy.ops.object.transform_apply(location=False,rotation=False,scale=True)
        fator*=correcao
        bordas_depois=contar_bordas(objeto)
        assert len(objeto.data.polygons)<=10000
    coordenadas = [objeto.matrix_world @ Vector(v) for v in objeto.bound_box]
    minimo = Vector([min(v[i] for v in coordenadas) for i in range(3)])
    maximo = Vector([max(v[i] for v in coordenadas) for i in range(3)])
    deslocamento = Vector(((minimo.x+maximo.x)/2,(minimo.y+maximo.y)/2,minimo.z))
    for v in objeto.data.vertices:
        v.co -= deslocamento
    objeto.location = (0,0,0)
    objeto.data.update()
    base_alargada=None
    if ALARGAR_BASE:
        # Cabideiro: a base gerada é estreita (a escala por eixo a deformaria). Escala radial só nos 7% de baixo, com
        # transição suave até 11%, até o diâmetro pedido; o poste fino acima não muda.
        diametro=ALARGAR_BASE
        bpy.context.view_layer.update()
        h=objeto.dimensions.z
        base=[v.co for v in objeto.data.vertices if v.co.z<0.04*h]
        cx=sum(p.x for p in base)/len(base)
        cy=sum(p.y for p in base)/len(base)
        raio=max(math.hypot(p.x-cx,p.y-cy) for p in base)
        f=(diametro/2)/raio
        for v in objeto.data.vertices:
            v.co.x-=cx
            v.co.y-=cy
            t=min(max((v.co.z/h-0.07)/0.04,0.0),1.0)
            k=f+(1.0-f)*t
            v.co.x*=k
            v.co.y*=k
        objeto.data.update()
        base_alargada={'fator_radial':f,'raio_original_m':raio,'diametro_final_m':diametro}
    fatores_alvo=None
    if ALVO:
        # Escala por eixo até L (x), A (z) e P (y) do alvo; centro e base ficam em 0 porque o ajuste parte deles.
        bpy.context.view_layer.update()
        fx,fy,fz=ALVO[0]/objeto.dimensions.x,ALVO[2]/objeto.dimensions.y,ALVO[1]/objeto.dimensions.z
        for v in objeto.data.vertices:
            v.co.x*=fx
            v.co.y*=fy
            v.co.z*=fz
        objeto.data.update()
        fatores_alvo=[fx,fz,fy]
    reparo_antenas=acrescentar_antenas(objeto,ANTENAS) if ANTENAS else None
    for poligono in objeto.data.polygons:
        poligono.use_smooth = True
    imagens = []
    material_base=next(m for m in objeto.data.materials if m is not None)
    for indice,material in enumerate(objeto.data.materials):
        if material is None:
            objeto.data.materials[indice]=material_base
    for material in objeto.data.materials:
        material.use_nodes = True
        for no in material.node_tree.nodes:
            if no.type=='BSDF_PRINCIPLED':
                for ligacao in list(no.inputs['Metallic'].links):
                    material.node_tree.links.remove(ligacao)
                no.inputs['Metallic'].default_value = 0.0
                no.inputs['Roughness'].default_value = 0.85
            if no.type=='TEX_IMAGE' and no.image:
                no.image.scale(1024,1024)
                if cor_uniforme or azul_marinho or realcar_led:
                    origem=BRUTOS/f'{nome}_antes_cor.png'
                    corrigida=BRUTOS/f'{nome}_cor_corrigida.png'
                    no.image.filepath_raw=str(origem)
                    no.image.file_format='PNG'
                    no.image.save()
                    comando=['python3',str(Path(__file__).with_name('tratar_textura.py')),
                        str(origem),str(corrigida)]
                    comando.extend(['uniforme',cor_uniforme] if cor_uniforme else ['marinho'] if azul_marinho else ['led'])
                    subprocess.run(comando,check=True)
                    no.image=bpy.data.images.load(str(corrigida),check_existing=False)
                no.image.pack()
                imagens.append((no,no.image))
    assert imagens, 'Material sem textura'
    dados={'faces':len(objeto.data.polygons),
        'faces_antes':faces_antes,'bordas_abertas_antes':bordas_antes,
        'bordas_abertas_depois':bordas_depois,'giro_z_graus':giro,
        'escala_uniforme':fator,'corte_base_gerada_fracao':corte_base,
        'cor_uniforme_aplicada':cor_uniforme}
    dados['reparo_prancheta']=reparo
    dados['correcao_azul_marinho']=azul_marinho
    dados['realce_anel_colorido']=realcar_led
    dados['reparo_quadro']=reparo_quadro
    dados['reparo_antenas']=reparo_antenas
    dados['reparo_vaos_cadeira']=reparo_vaos
    dados['fatores_alvo_LxAxP']=fatores_alvo
    dados['base_alargada']=base_alargada
    return objeto,imagens,dados


def exportar(objeto,caminho):
    bpy.ops.object.select_all(action='DESELECT')
    objeto.select_set(True)
    bpy.context.view_layer.objects.active = objeto
    bpy.ops.export_scene.gltf(filepath=str(caminho),export_format='GLB',
        use_selection=True,export_apply=True,export_yup=True,
        export_image_format='AUTO',export_materials='EXPORT')


def configurar_cycles_gpu(cena,amostras=64):
    """Cycles na GPU da VM do Colab (OptiX, com CUDA de reserva) e denoise."""
    cena.render.engine = 'CYCLES'
    preferencias = bpy.context.preferences.addons['cycles'].preferences
    escolhido = None
    for tipo in ['OPTIX','CUDA']:
        try:
            preferencias.compute_device_type = tipo
            preferencias.refresh_devices()
        except Exception:
            continue
        dispositivos = [d for d in preferencias.devices if d.type == tipo]
        if dispositivos:
            for d in preferencias.devices:
                d.use = d.type == tipo
            escolhido = tipo
            break
    assert escolhido, 'Nenhuma GPU OptiX/CUDA visível ao Blender'
    cena.cycles.device = 'GPU'
    cena.cycles.samples = amostras
    cena.cycles.use_denoising = True
    print('CYCLES_GPU',escolhido,[d.name for d in preferencias.devices if d.use],flush=True)
    return escolhido


def estudio(objeto):
    cena = bpy.context.scene
    if CYCLES:
        configurar_cycles_gpu(cena)
    else:
        cena.render.engine = 'BLENDER_EEVEE'
        cena.eevee.taa_render_samples = 24
    cena.render.resolution_x = cena.render.resolution_y = 800
    cena.render.resolution_percentage = 100
    cena.render.image_settings.file_format = 'PNG'
    cena.render.film_transparent = False
    cena.world = bpy.data.worlds.new('Fundo cinza claro')
    cena.world.use_nodes = True
    cena.world.node_tree.nodes['Background'].inputs['Color'].default_value=(0.72,0.72,0.72,1)
    cena.world.node_tree.nodes['Background'].inputs['Strength'].default_value=0.65
    cena.view_settings.view_transform = 'AgX'
    h = objeto.dimensions.z
    tamanho = max(objeto.dimensions)
    bpy.ops.mesh.primitive_plane_add(size=tamanho*20000,location=(0,0,-0.002))
    piso = bpy.context.object
    piso.name = 'Piso apenas da prévia'
    material = bpy.data.materials.new('Cinza claro do estúdio')
    material.diffuse_color = (0.72,0.72,0.72,1)
    piso.data.materials.append(material)
    for posicao,energia,escala in [((-2,-3,4),180,3),((3,-1,2),90,2),((1,3,4),120,2)]:
        bpy.ops.object.light_add(type='AREA',location=tuple(v*tamanho for v in posicao))
        luz = bpy.context.object
        luz.data.energy=energia*tamanho*tamanho
        luz.data.shape='DISK'
        luz.data.size=escala*tamanho
        apontar(luz,(0,0,h/2))
    bpy.ops.object.camera_add()
    camera = bpy.context.object
    cena.camera = camera
    camera.data.type='ORTHO'
    camera.data.ortho_scale = max(h,objeto.dimensions.x,objeto.dimensions.y)*1.43
    camera.data.clip_end = tamanho*40000
    return camera


def renderizar(camera,objeto,nome,variante,retomar=False):
    h = objeto.dimensions.z
    tamanho = max(objeto.dimensions)
    for angulo,posicao in [('frente',(0,-4,1.05)),('tres_quartos',(2.8,-4,2.1))]:
        camera.location = (posicao[0]*tamanho,posicao[1]*tamanho,posicao[2]*h)
        apontar(camera,(0,0,h*0.48))
        destino=PREVIAS / f'{nome}_{variante}_{angulo}.png'
        if retomar and destino.exists():
            continue
        bpy.context.scene.render.filepath = str(destino)
        bpy.ops.render.render(write_still=True)


def executar(args):
    global SAIDA,PREVIAS,BRUTOS,CYCLES,EIXO,ALTURA_FINAL,ANTENAS,ALVO,ALARGAR_BASE
    ALVO=args.alvo
    ALARGAR_BASE=args.alargar_base
    ANTENAS=args.antenas_roteador
    EIXO=args.escala_eixo
    ALTURA_FINAL=args.altura_final
    if args.saida:
        SAIDA=args.saida
    if args.previas:
        PREVIAS=args.previas
    if args.brutos:
        BRUTOS=args.brutos
    CYCLES=args.previas_gpu
    for pasta in [SAIDA,PREVIAS,BRUTOS]:
        pasta.mkdir(parents=True,exist_ok=True)
    objeto,imagens,dados = preparar(args.entrada,args.nome,args.altura,args.giro,args.faces,args.cortar_base,args.cor_uniforme,args.reparar_prancheta,args.azul_marinho,args.realcar_led,args.reparar_quadro,args.corrigir_vaos)
    bpy.context.view_layer.update()
    dados['medidas_lap_m']=[round(objeto.dimensions.x,5),round(objeto.dimensions.z,5),round(objeto.dimensions.y,5)]
    dados['origem_blender']=[0,0,0]
    dados['textura']=[1024,1024]
    dados['metalico']=0.0
    dados['frente_blender']='-Y'
    exportar(objeto,SAIDA / f'{args.nome}.glb')
    camera = estudio(objeto)
    renderizar(camera,objeto,args.nome,'original',args.retomar_previas)
    for indice,(no,imagem) in enumerate(imagens):
        caminho = BRUTOS / f'{args.nome}_textura_{indice}.png'
        quantizada = BRUTOS / f'{args.nome}_paleta_{indice}.png'
        imagem.filepath_raw=str(caminho)
        imagem.file_format='PNG'
        imagem.save()
        comando=['python3',str(Path(__file__).with_name('quantizar.py')),str(caminho),str(quantizada)]
        if args.realcar_led:
            comando.append('--acentos')
        subprocess.run(comando,check=True)
        no.image=bpy.data.images.load(str(quantizada),check_existing=False)
        no.image.pack()
        no.interpolation='Closest'
    exportar(objeto,SAIDA / f'{args.nome}_estilizada.glb')
    renderizar(camera,objeto,args.nome,'estilizada',args.retomar_previas)
    (PREVIAS / f'{args.nome}_dados.json').write_text(json.dumps(dados,indent=2,ensure_ascii=False))
    print('FINALIZADO',args.nome,json.dumps(dados),flush=True)


if __name__=='__main__':
    analisador=argparse.ArgumentParser()
    analisador.add_argument('entrada',type=Path)
    analisador.add_argument('nome')
    analisador.add_argument('--altura',type=float,required=True)
    analisador.add_argument('--giro',type=float,default=0)
    analisador.add_argument('--saida',type=Path,help='Pasta dos GLB (padrão: game/assets/modelos/ia)')
    analisador.add_argument('--previas',type=Path,help='Pasta das prévias PNG')
    analisador.add_argument('--brutos',type=Path,help='Pasta de trabalho temporária')
    analisador.add_argument('--previas-gpu',action='store_true',help='Prévias em Cycles na GPU (VM do Colab) em vez de EEVEE')
    analisador.add_argument('--escala-eixo',choices=['z','xy'],default='z',help='z: --altura é a altura final; xy: --altura é a maior dimensão horizontal')
    analisador.add_argument('--altura-final',type=float,default=0,help='Com --escala-eixo xy: altura final em metros, ajustada só no eixo Z')
    analisador.add_argument('--antenas-roteador',type=float,default=0,help='Altura total em metros: acrescenta duas antenas ao corpo do roteador')
    analisador.add_argument('--alvo',type=float,nargs=3,metavar=('L','A','P'),help='Medidas finais em metros (largura, altura, profundidade); escala por eixo')
    analisador.add_argument('--alargar-base',type=float,default=0,help='Diâmetro final da base (m), por escala radial nos 7%% inferiores')
    analisador.add_argument('--faces',type=int,default=5500)
    analisador.add_argument('--cor-uniforme',help='Corrige material que deve ser monocolor, como plástico branco')
    analisador.add_argument('--retomar-previas',action='store_true',help='Pula PNGs existentes quando entrada e ajustes são os mesmos')
    analisador.add_argument('--reparar-prancheta',action='store_true',help='Acrescenta somente o suporte tubular entre prancheta e estrutura')
    analisador.add_argument('--azul-marinho',action='store_true',help='Recupera o azul-marinho preservando os valores de luminosidade da textura')
    analisador.add_argument('--realcar-led',action='store_true',help='Recupera o anel colorido e preserva seus acentos na paleta de 12 cores')
    analisador.add_argument('--reparar-quadro',action='store_true',help='Apara massa traseira excessiva e restaura a canaleta do quadro')
    analisador.add_argument('--corrigir-vaos',action='store_true',help='Regulariza os três vãos do encosto da cadeira monobloco')
    analisador.add_argument('--cortar-base',type=float,default=0,
        help='Fração inferior a remover apenas quando a IA gerou piso ou suporte alheio à peça; máximo 0.15')
    args=analisador.parse_args(sys.argv[sys.argv.index('--')+1:])
    executar(args)
