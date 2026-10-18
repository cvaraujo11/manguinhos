"""Constrói os assets rígidos da casa, com atlas 1024 e componentes separados.

blender -b --python ferramentas/ia3d/construir_casa_blender.py -- [--somente NOME]
Eixos Blender: frente -Y, altura Z; exportação glTF: frente +Z, altura Y.
"""
import argparse
import json
import math
from pathlib import Path
import sys
import time
import bpy
import numpy as np
from mathutils import Vector

REPO = Path(__file__).resolve().parents[2]
CFG = json.loads(Path(__file__).with_name('casa.json').read_text())
SAIDA = REPO / CFG['destino']
PREVIAS = REPO / 'ferramentas/ia3d/previas/casa'
OBJS = []
MATS = {}
ATLAS = None


def atlas():
    """Atlas próprio: esmalte, madeira, tecido estampado, crochê e concreto."""
    cores = [(0.87,.86,.80),(.48,.50,.50),(.045,.05,.05),(.025,.19,.53),
             (.16,.075,.035),(.68,.61,.46),(.35,.20,.12),(.79,.74,.60),
             (.48,.47,.43),(.20,.33,.18),(.84,.67,.22),(.61,.11,.08),
             (.55,.67,.68),(.025,.065,.09),(.88,.72,.12),(.27,.14,.07)]
    rng = np.random.default_rng(18102026)
    pixels = np.ones((1024,1024,4), dtype=np.float32)
    yy,xx = np.mgrid[:256,:256]
    for i, cor in enumerate(cores):
        ruido = rng.normal(0,.006,(256,256))
        if i in (4,15): ruido += .025*np.sin(yy*.25+np.sin(xx*.025)*3)
        if i in (5,7): ruido += .025*((xx%6<2)^(yy%6<2))
        if i == 8: ruido += rng.normal(0,.025,(256,256))
        if i == 6:
            flor = (((xx%48-24)**2+(yy%48-24)**2)<55)
            ruido += flor*.14
        tile = np.clip(np.array(cor)[None,None,:] + ruido[:,:,None],0,1)
        if i == 7:
            furos = ((xx%16-8)**2+(yy%16-8)**2)<7
            tile[furos] *= .60
        y,x = divmod(i,4)
        pixels[y*256:(y+1)*256,x*256:(x+1)*256,:3] = tile
    img = bpy.data.images.new('Casa_atlas_1024',width=1024,height=1024)
    img.pixels.foreach_set(pixels.ravel())
    img.filepath_raw = str(SAIDA/'casa_atlas.png')
    img.file_format = 'PNG'
    img.save()
    img.pack()
    return img


def material(tile):
    if tile in MATS: return MATS[tile]
    mat = bpy.data.materials.new(f'Casa_superficie_{tile}')
    mat.use_nodes = True
    bs = mat.node_tree.nodes.get('Principled BSDF')
    bs.inputs['Metallic'].default_value = 0
    bs.inputs['Roughness'].default_value = .13 if tile in (12,13) else .78
    tex = mat.node_tree.nodes.new('ShaderNodeTexImage')
    tex.image = ATLAS
    mat.node_tree.links.new(tex.outputs['Color'],bs.inputs['Base Color'])
    MATS[tile] = mat
    return mat


def terminar(obj,nome,tile):
    obj.name = nome
    bpy.context.view_layer.objects.active = obj
    obj.select_set(True)
    bpy.ops.object.transform_apply(location=False,rotation=False,scale=True)
    for mod in list(obj.modifiers): bpy.ops.object.modifier_apply(modifier=mod.name)
    if not obj.data.uv_layers:
        bpy.ops.object.mode_set(mode='EDIT')
        bpy.ops.mesh.select_all(action='SELECT')
        bpy.ops.uv.smart_project(island_margin=.02)
        bpy.ops.object.mode_set(mode='OBJECT')
    # Cada superfície usa a região própria do atlas; 2 pixels de margem.
    row,col = divmod(tile,4)
    for loop in obj.data.uv_layers.active.data:
        loop.uv = ((col*256+2+loop.uv.x*252)/1024,(row*256+2+loop.uv.y*252)/1024)
    obj.data.materials.clear()
    obj.data.materials.append(material(tile))
    OBJS.append(obj)
    return obj


def caixa(nome,pos,tam,tile=0,bisel=.008):
    bpy.ops.object.select_all(action='DESELECT')
    bpy.ops.mesh.primitive_cube_add(size=1,location=pos)
    obj = bpy.context.object
    obj.dimensions = tam
    bpy.ops.object.transform_apply(location=False,rotation=False,scale=True)
    if bisel:
        mod=obj.modifiers.new('Arestas suaves','BEVEL'); mod.width=bisel; mod.segments=2
    return terminar(obj,nome,tile)


def cilindro(nome,pos,raio,altura,tile=0,vertices=24,raio2=None):
    bpy.ops.object.select_all(action='DESELECT')
    bpy.ops.mesh.primitive_cone_add(vertices=vertices,radius1=raio,radius2=raio if raio2 is None else raio2,
                                   depth=altura,location=pos)
    return terminar(bpy.context.object,nome,tile)


def anel(nome,pos,raio,esp,tile=0):
    bpy.ops.object.select_all(action='DESELECT')
    bpy.ops.mesh.primitive_torus_add(major_radius=raio,minor_radius=esp,major_segments=24,minor_segments=6,location=pos)
    return terminar(bpy.context.object,nome,tile)


def fio(nome,pontos,raio=.007,tile=2):
    curva=bpy.data.curves.new(nome,'CURVE'); curva.dimensions='3D'; curva.bevel_depth=raio; curva.bevel_resolution=0
    spline=curva.splines.new('POLY'); spline.points.add(len(pontos)-1)
    for p,v in zip(spline.points,pontos): p.co=(*v,1)
    obj=bpy.data.objects.new(nome,curva); bpy.context.collection.objects.link(obj)
    bpy.ops.object.select_all(action='DESELECT');obj.select_set(True);bpy.context.view_layer.objects.active=obj
    bpy.ops.object.convert(target='MESH')
    return terminar(obj,nome,tile)


def geladeira():
    caixa('Corpo', (0,.02,.78),(.60,.60,1.50),0,.035)
    caixa('Porta_unica',(0,-.307,.79),(.58,.045,1.44),0,.025)
    caixa('Borracha_porta',(0,-.29,.79),(.585,.015,1.45),2,.012)
    caixa('Puxador',(.22,-.36,.98),(.025,.035,.32),0,.01)
    for x in (-.23,.23):
        for y in (-.24,.24): caixa('Pe', (x,y,.025),(.065,.065,.05),2,.006)
    for i,(x,z) in enumerate([(-.15,1.16),(.07,1.32),(-.08,.90)]):
        caixa(f'Ima_disk_gas_{i}',(x,-.335,z),(.10,.007,.07),14 if i!=1 else 11,.002)
    # Etiqueta sem telefone real; tipografia é geometria, não texto inventado pela IA.
    bpy.ops.object.text_add(location=(-.193,-.341,1.165),rotation=(math.pi/2,0,0))
    obj=bpy.context.object;obj.data.body='GAS';obj.data.size=.027;obj.data.extrude=.0002
    bpy.ops.object.convert(target='MESH');terminar(bpy.context.object,'Texto_ima_GAS',2)


def fogao():
    x=-.22
    caixa('Fogao_corpo',(x,0,.44),(.58,.58,.82),0,.025)
    caixa('Mesa_esmaltada',(x,0,.865),(.60,.60,.035),0,.008)
    caixa('Porta_forno',(x,-.305,.40),(.52,.028,.47),0,.015)
    caixa('Vidro_forno',(x,-.324,.42),(.39,.009,.29),13,.012)
    caixa('Puxador_forno',(x,-.352,.65),(.42,.025,.025),2,.01)
    for dx in (-.14,.14):
        for y in (-.14,.14):
            cilindro('Queimador',(x+dx,y,.895),.058,.014,2,16)
            for e in (0,1):
                caixa('Grade_boca',(x+dx,y,.911),(.20,.012,.014) if e==0 else (.012,.20,.014),2,.002)
    for dx in (-.20,-.10,0,.10,.20):
        knob=cilindro('Botao',(x+dx,-.315,.77),.021,.018,2,12);knob.rotation_euler.x=math.pi/2
    cilindro('Botijao_P13',(.35,.04,.28),.17,.45,1,32,raio2=.155)
    cilindro('Capa_croche',(.35,.04,.28),.176,.39,7,32,raio2=.158)
    anel('Base_botijao',(.35,.04,.05),.135,.018,1)
    cilindro('Valvula',(.35,.04,.54),.03,.08,1,12)
    anel('Alca_botijao',(.35,.04,.55),.09,.012,1)
    fio('Mangueira',[(.35,.04,.56),(.24,.16,.58),(.12,.23,.42),(.02,.23,.30)],.009,10)


def sofa():
    # Reserva procedural; usada apenas se TRELLIS não produzir uma peça aprovada.
    caixa('Base', (0,0,.25),(1.45,.74,.30),6,.06)
    for x in (-.32,.32):
        caixa('Assento',(x,-.08,.46),(.62,.58,.18),6,.07)
        enc=caixa('Encosto',(x,.24,.65),(.62,.19,.43),6,.065);enc.rotation_euler.x=.10
    for x in (-.66,.66): caixa('Braco',(x,-.02,.49),(.18,.78,.43),6,.07)
    for x in (-.58,.58):
        for y in (-.28,.28): caixa('Pe',(x,y,.07),(.075,.075,.14),4,.01)
    caixa('Manta_encosto',(.33,.14,.80),(.47,.23,.035),7,.012)
    caixa('Manta_caida',(.33,.035,.68),(.47,.025,.24),7,.012)


def rack():
    for z in (.08,.28,.48): caixa('Prateleira',(0,0,z),(1.10,.48,.035),4,.006)
    for x in (-.53,.53): caixa('Lateral',(x,0,.28),(.035,.48,.40),4,.006)
    caixa('Fundo',(0,.225,.28),(1.10,.025,.40),4,.003)
    caixa('Divisoria',(.12,0,.28),(.025,.44,.38),4,.003)
    caixa('TV_CRT_corpo',(0,0,.79),(.62,.48,.56),1,.055)
    caixa('TV_moldura',(0,-.252,.80),(.58,.045,.47),2,.035)
    caixa('TV_tela_curva',(0,-.28,.82),(.47,.03,.35),13,.045)
    for x in (-.14,-.09):
        b=cilindro('TV_botao',(x,-.28,.57),.012,.012,2,12);b.rotation_euler.x=math.pi/2
    caixa('DVD_antigo',(-.22,-.02,.14),(.38,.32,.065),1,.008)


def chuveiro():
    cilindro('Cabeca_chuveiro',(0,-.04,.23),.14,.13,0,32,raio2=.11)
    cilindro('Crivo',(0,-.04,.155),.135,.015,1,32)
    for x in (-.075,-.025,.025,.075):
        for y in (-.09,-.04,.01): cilindro('Furo_crivo',(x,y,.145),.004,.002,2,6)
    fio('Cano',[(0,.14,.45),(0,.14,.30),(0,-.04,.30)],.018,0)
    fio('Fio_isolado',[(.075,.14,.46),(.09,.06,.40),(.065,.02,.32)],.006,0)
    fio('Fita_preta',[(.087,.075,.41),(.083,.06,.39)],.011,2)
    fio('Mangueirinha',[(.07,-.02,.20),(.16,.01,.04),(.12,.05,.01)],.005,0)


def lavatorio():
    cilindro('Coluna',(0,0,.37),.085,.72,0,24,raio2=.07)
    # Cuba vazada: fundo e bordas, sem sólido tampando o vão.
    caixa('Cuba_fundo',(0,-.015,.74),(.38,.30,.04),0,.025)
    for x in (-.21,.21): caixa('Cuba_borda_lateral',(x,0,.79),(.055,.39,.10),0,.02)
    for y in (-.18,.18): caixa('Cuba_borda',(0,y,.79),(.43,.055,.10),0,.02)
    cilindro('Ralo',(0,-.02,.764),.022,.003,1,16)
    fio('Torneira',[(0,.14,.84),(0,.14,.96),(0,.02,.96),(0,.02,.92)],.012,1)
    caixa('Armarinho',(0,.105,1.43),(.45,.12,.56),0,.035)
    espelho=cilindro('Espelho_oval',(0,.035,1.44),1,.012,12,32)
    espelho.scale=(.17,.23,1);espelho.rotation_euler.x=math.pi/2
    caixa('Prateleira_armario',(0,-.01,1.16),(.46,.21,.03),0,.01)


def tanque():
    for x in (-.39,.39): caixa('Pe_concreto',(x,.02,.32),(.13,.40,.64),8,.012)
    caixa('Fundo_cubas',(0,0,.65),(1.10,.58,.08),8,.015)
    for x in (-.52,0,.52): caixa('Parede_cuba',(x,0,.75),(.055,.58,.21),8,.012)
    for y in (-.26,.26): caixa('Borda_cuba',(0,y,.75),(1.10,.065,.21),8,.012)
    for x in (-.26,.26):
        placa=caixa('Esfregador_inclinado',(x,.12,.74),(.43,.23,.035),8,.004);placa.rotation_euler.x=.43
        for i in range(7):
            r=caixa('Friso_esfregador',(x,.035+i*.025,.71+i*.012),(.40,.012,.012),8,.003)
        cilindro('Ralo',(x,-.11,.692),.02,.004,2,16)
    caixa('Sabao_em_barra',(.32,-.26,.875),(.13,.06,.035),10,.01)


def tanquinho():
    cilindro('Corpo_redondo',(0,0,.42),.25,.78,0,32,raio2=.24)
    cilindro('Base',(0,0,.06),.252,.10,1,32)
    cilindro('Tampa',(0,-.01,.835),.245,.045,3,32)
    caixa('Painel_timer',(0,.19,.85),(.34,.12,.065),0,.018)
    cilindro('Timer',(0,.19,.89),.035,.025,2,16)
    for a in range(12):
        t=a*math.tau/12
        caixa('Friso_corpo',(.244*math.cos(t),.244*math.sin(t),.40),(.012,.012,.58),0,.004)
    fio('Mangueira_dreno',[(.22,.13,.13),(.28,.16,.08),(.28,.25,.025),(.14,.27,.025)],.017,1)


def caixa_dagua():
    caixa('Base_concreto',(0,0,.08),(1.55,1.55,.16),8,.015)
    cilindro('Reservatorio_1000L',(0,0,.60),.59,.88,3,48,raio2=.70)
    for z in (.24,.42,.60,.78,.94):
        r=.59+(z-.16)/.88*.11
        anel('Nervura',(0,0,z),r,.017,3)
    cilindro('Tampa',(0,0,1.055),.72,.06,3,48,raio2=.68)
    cilindro('Tampa_centro',(0,0,1.095),.15,.025,3,24)


def quadro():
    for x in (-.09,.09): caixa('Canaleta',(x,.025,.55),(.045,.04,1.10),0,.004)
    caixa('Caixa_embutir',(0,0,1.32),(.38,.10,.43),0,.012)
    caixa('Fundo_disjuntores',(0,-.056,1.32),(.33,.012,.37),1,.003)
    for z in (1.23,1.40):
        caixa('Trilho_DIN',(0,-.07,z),(.32,.015,.025),1,.001)
        for x in (-.12,-.072,-.024,.024,.072,.12):
            caixa('Disjuntor',(x,-.082,z),(.043,.035,.12),0,.004)
            caixa('Alavanca',(x,-.108,z),(.022,.018,.035),2,.002)
    tampa=caixa('Tampa_aberta',(.24,0,1.32),(.12,.015,.43),0,.008)
    tampa.rotation_euler.z=-.7


FUNCOES=dict(zip([p['nome'] for p in CFG['pecas']],
                 [geladeira,fogao,sofa,rack,chuveiro,lavatorio,tanque,tanquinho,caixa_dagua,quadro]))


def normalizar(peca):
    bpy.context.view_layer.update()
    pontos=[obj.matrix_world@Vector(v) for obj in OBJS for v in obj.bound_box]
    lo=Vector([min(v[i] for v in pontos) for i in range(3)])
    hi=Vector([max(v[i] for v in pontos) for i in range(3)])
    alvo=Vector((peca['dimensoes_xyz_m'][0],peca['dimensoes_xyz_m'][2],peca['dimensoes_xyz_m'][1]))
    escala=Vector([alvo[i]/(hi[i]-lo[i]) for i in range(3)])
    base=Vector(((lo.x+hi.x)/2,(lo.y+hi.y)/2,lo.z))
    for obj in OBJS:
        mw=obj.matrix_world.copy()
        for v in obj.data.vertices:
            co=mw@v.co-base
            v.co=Vector([co[i]*escala[i] for i in range(3)])
        obj.location=(0,0,0);obj.rotation_euler=(0,0,0);obj.scale=(1,1,1)


def renderizar(peca):
    scene=bpy.context.scene
    scene.render.engine='CYCLES';scene.cycles.samples=24
    try:
        pref=bpy.context.preferences.addons['cycles'].preferences
        pref.compute_device_type='OPTIX';pref.get_devices()
        for dev in pref.devices: dev.use=dev.type=='OPTIX'
        scene.cycles.device='GPU'
    except Exception: scene.cycles.device='CPU'
    scene.world.color=(.65,.65,.65)
    scene.render.resolution_x=640;scene.render.resolution_y=640;scene.render.resolution_percentage=100
    scene.view_settings.view_transform='AgX'
    w,h,d=peca['dimensoes_xyz_m'];s=max(w,h,d)
    bpy.ops.mesh.primitive_plane_add(size=200,location=(0,0,-.008));chao=bpy.context.object
    mat=bpy.data.materials.new('Estudio');mat.diffuse_color=(.72,.72,.70,1);chao.data.materials.append(mat)
    bpy.ops.object.camera_add(location=(s*1.8,-s*2.4,h*.55+s*1.2))
    cam=bpy.context.object;cam.rotation_euler=(Vector((0,0,h*.5))-cam.location).to_track_quat('-Z','Y').to_euler()
    cam.data.type='ORTHO';cam.data.ortho_scale=s*1.8;scene.camera=cam
    for pos,energia,tam in [((s,-s*2,h+s*2),700*s*s,s*2),((-s*2,-s,h+s),400*s*s,s*2),((0,s*2,h+s*2),600*s*s,s*1.5)]:
        bpy.ops.object.light_add(type='AREA',location=pos);l=bpy.context.object;l.data.energy=energia;l.data.shape='DISK';l.data.size=tam
        l.rotation_euler=(Vector((0,0,h*.5))-l.location).to_track_quat('-Z','Y').to_euler()
    scene.render.filepath=str(PREVIAS/f"{peca['nome']}.png")
    bpy.ops.render.render(write_still=True)


def executar(somente):
    global ATLAS,OBJS,MATS
    SAIDA.mkdir(parents=True,exist_ok=True);PREVIAS.mkdir(parents=True,exist_ok=True)
    relatorio=[]
    for peca in CFG['pecas']:
        if somente and peca['nome']!=somente: continue
        if peca['metodo']=='trellis': continue
        inicio=time.monotonic()
        bpy.ops.object.select_all(action='SELECT');bpy.ops.object.delete(use_global=False)
        OBJS=[];MATS={};ATLAS=atlas()
        FUNCOES[peca['nome']]()
        normalizar(peca)
        tris=sum(len(o.data.polygons)+sum(len(p.vertices)-3 for p in o.data.polygons) for o in OBJS)
        if tris>10000: raise ValueError(f"{peca['nome']}: {tris} triângulos, excede teto")
        root=bpy.data.objects.new(peca['nome'],None);bpy.context.collection.objects.link(root)
        for o in OBJS:o.parent=root
        bpy.ops.object.select_all(action='DESELECT');root.select_set(True)
        for o in OBJS:o.select_set(True)
        bpy.context.view_layer.objects.active=root
        bpy.ops.export_scene.gltf(filepath=str(SAIDA/peca['arquivo']),export_format='GLB',use_selection=True,
                                  export_apply=True,export_yup=True,export_materials='EXPORT',export_image_format='AUTO')
        renderizar(peca)
        registro={'nome':peca['nome'],'metodo':'procedural','triangulos':tris,'componentes':len(OBJS),
                  'dimensoes_alvo_xyz_m':peca['dimensoes_xyz_m'],'textura_px':1024,
                  'segundos':round(time.monotonic()-inicio,2),'aprovacao_visual':'pendente'}
        relatorio.append(registro)
        (PREVIAS/'construcao.json').write_text(json.dumps(relatorio,indent=2,ensure_ascii=False))
        print('ASSET_OK',json.dumps(registro),flush=True)


if __name__=='__main__':
    parser=argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--somente')
    args=parser.parse_args(sys.argv[sys.argv.index('--')+1:] if '--' in sys.argv else [])
    executar(args.somente)
