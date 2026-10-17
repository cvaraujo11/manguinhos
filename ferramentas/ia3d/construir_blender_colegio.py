"""Construtores da sala; reaproveita primitivas, bake e estúdio das levas aprovadas."""
import json,math,sys,time,argparse
from pathlib import Path
import bpy,bmesh
from mathutils import Vector
sys.path.insert(0,str(Path(__file__).resolve().parent))
import laboratorio_blender as lab
from laboratorio_blender import ms,mb
P=Path('/content');FONTES=P/'texturas_colegio'


def materiais():
    lab.configurar_materiais();c=lab.material_cfg
    ms.CONFIG_MATERIAL.update({
    'formica_c':c((.67,.60,.43),(.42,.29,.13),riscos=.38,manchas=.20,sujeira=.13,forca_borda=.85,tex='formica_colegio',escala=1.65),
    'madeira_c':c((.12,.065,.027),(.34,.20,.09),riscos=.18,manchas=.16,sujeira=.16,forca_borda=.7,tex='madeira_colegio',escala=1.5),
    'borda_c':c((.028,.031,.026),(.17,.13,.08),riscos=.1,manchas=.15,sujeira=.12,forca_borda=.5),
    'azul_c':c((.025,.12,.22),(.27,.29,.27),riscos=.28,manchas=.18,sujeira=.16,ferrugem=.12),
    'compensado_c':c((.36,.20,.08),(.51,.33,.15),riscos=.28,manchas=.12,forca_borda=.7),
    'marfim_c':c((.71,.69,.55),(.57,.53,.37),riscos=.16,manchas=.26,sujeira=.12,forca_borda=.4),
    'arte_c':c((.7,.7,.7),riscos=0,manchas=.03,sujeira=.02,forca_borda=0),
    'giz_c':c((.79,.81,.73),riscos=.02,manchas=.03,sujeira=.03,forca_borda=.1),
    })
    # Uso localizado: o shader aprovado da gráfica evita riscos de um lado ao outro.
    original=ms.montar_shader
    def shader(mat,chave,pasta,img):
        alvo=original(mat,chave,pasta,img)
        for n in mat.node_tree.nodes:
            if n.bl_idname=='ShaderNodeBevel':n.inputs['Radius'].default_value=.003
            if n.bl_idname=='ShaderNodeTexNoise' and abs(n.inputs['Scale'].default_value-3.2)<.01:n.inputs['Scale'].default_value=18
        return alvo
    ms.montar_shader=shader


def caixa(k,w,h,d,x,y,z,**kw):return ms.caixa(k,w,h,d,x,y,z,**kw)

def tubo(k,a,b,r=.011,seg=8,**kw):return ms.tubo(k,a,b,r,seg=seg,**kw)

def carteira():
    caixa('compensado_c',.596,.023,.446,0,.727,0,bevel=.004,nome='miolo_tampo')
    caixa('formica_c',.60,.010,.45,0,.75,0,bevel=.004,nome='formica_bege_riscada')
    # Borracha em trechos: pequena interrupção e ponta afastada junto ao canto.
    for z in [-.222,.222]:caixa('borda_c',.592,.026,.006,0,.733,z,bevel=.001,nome='borda_borracha')
    for x in [-.297,.297]:caixa('borda_c',.006,.026,.438,x,.733,0,bevel=.001,nome='borda_lateral')
    caixa('borda_c',.070,.018,.006,.252,.735,.222,rot_y=-6,bevel=.001,nome='ponta_borracha_solta')
    for x in [-.255,.255]:
        for z in [-.17,.17]:
            tubo('azul_c',(x,.014,z),(x,.735,z),.012,nome='perna_tubular')
            ms.cilindro('borda_c',.014,.02,x,0,z,seg=8,nome='ponteira')
        tubo('azul_c',(x,.22,-.17),(x,.22,.17),.009,nome='travessa')
        tubo('azul_c',(x,.71,-.17),(x,.71,.17),.012,nome='apoio_tampo')
    tubo('azul_c',(-.255,.64,-.17),(.255,.64,-.17),.011,nome='travessa_traseira')
    # Porta-livros aberto, sem malha densa.
    for x in [-.21,-.07,.07,.21]:tubo('azul_c',(x,.57,-.16),(x,.57,.13),.004,seg=6,nome='porta_livros')
    tubo('azul_c',(-.23,.57,.13),(.23,.57,.13),.006,nome='borda_porta_livros')
    tubo('azul_c',(-.23,.57,-.16),(.23,.57,-.16),.006,nome='fundo_porta_livros')
    for x in [-1,1]:
        for z,zz in [(-.17,-.16),(.17,.13)]:
            tubo('azul_c',(x*.255,.71,z),(x*.23,.57,zz),.005,seg=6,nome='suporte_porta_livros')


def cadeira():
    caixa('compensado_c',.38,.018,.36,0,.432,.024,bevel=.01,seg=2,nome='assento_compensado')
    caixa('compensado_c',.37,.19,.018,0,.61,-.198,bevel=.009,seg=2,rot=(7,0,0),nome='encosto_compensado')
    for s in [-1,1]:
        x=s*.171
        for z in [-.199,.199]:
            tubo('azul_c',(x,.014,z),(s*.151,.433,z*.73),.010,nome='perna_tubular')
            ms.cilindro('borda_c',.013,.018,x,0,z,seg=8,nome='ponteira')
        tubo('azul_c',(s*.151,.42,-.145),(s*.151,.42,.17),.010,nome='apoio_assento')
        tubo('azul_c',(s*.151,.42,-.145),(s*.151,.77,-.212),.010,nome='suporte_encosto')
        for y in [.65,.75]:tubo('aco_lab',(s*.14,y,-.183),(s*.14,y,-.177),.003,seg=8,nome='rebite')
    tubo('azul_c',(-.158,.29,-.164),(.158,.29,-.164),.008,nome='travessa')


def quadro():
    caixa('madeira_c',2.4,1.2,.018,0,0,-.028,bevel=.001,nome='fundo')
    lab.painel('arte_c',2.30,1.10,0,.05,-.016,'giz_mal_apagado');lab.FONTES['arte_c']=FONTES/'quadro.png'
    for x in [-1.176,1.176]:caixa('madeira_c',.048,1.2,.035,x,0,-.014,bevel=.003,nome='moldura_vertical')
    for y in [0,1.152]:caixa('madeira_c',2.30,.048,.035,0,y,-.014,bevel=.003,nome='moldura_horizontal')
    caixa('madeira_c',2.19,.012,.067,0,.028,.008,bevel=.002,nome='bandeja')
    caixa('madeira_c',2.19,.018,.008,0,.028,.039,bevel=.002,nome='aba_bandeja')
    caixa('madeira_c',.13,.025,.042,.65,.04,.009,bevel=.004,nome='apagador_madeira')
    caixa('borda_c',.124,.007,.039,.65,.034,.009,bevel=.002,nome='feltro_apagador')
    for x in [-.82,-.68]:tubo('giz_c',(x,.046,.02),(x+.07,.046,.02),.004,seg=8,nome='giz')


def mesa():
    caixa('madeira_c',1.2,.038,.60,0,.722,0,bevel=.005,seg=2,nome='tampo_verniz_gasto')
    for x in [-.535,.535]:
        for z in [-.235,.235]:caixa('madeira_c',.052,.722,.052,x,0,z,bevel=.003,nome='perna_madeira')
        caixa('madeira_c',.025,.22,.47,x,.49,0,bevel=.002,nome='saia_lateral')
    caixa('madeira_c',1.07,.34,.023,0,.372,-.238,bevel=.003,nome='painel_frente')
    caixa('madeira_c',1.07,.12,.025,0,.59,.237,bevel=.002,nome='saia_gaveta')
    caixa('cavidade',.46,.105,.027,.24,.588,.251,bevel=.001,nome='folga_gaveta')
    caixa('madeira_c',.45,.095,.029,.24,.593,.254,bevel=.002,nome='gaveta')
    tubo('aco_lab',(.19,.639,.277),(.29,.639,.277),.005,seg=8,nome='puxador')
    for x in [.19,.29]:tubo('aco_lab',(x,.639,.267),(x,.639,.278),.004,nome='fixacao_puxador')


def armario():
    for x in [-.37,.37]:
        for z in [-.15,.15]:caixa('madeira_c',.07,.10,.07,x,0,z,bevel=.004,nome='pe')
    caixa('madeira_c',.90,.06,.45,0,.10,0,bevel=.005,nome='base')
    caixa('madeira_c',.90,.055,.45,0,1.845,0,bevel=.005,nome='cimalha')
    for x in [-.433,.433]:caixa('madeira_c',.034,1.685,.425,x,.16,-.008,bevel=.003,nome='lateral')
    caixa('madeira_c',.85,1.68,.018,0,.16,-.209,bevel=.001,nome='costas')
    for x in [-.214,.214]:
        caixa('madeira_c',.422,1.66,.028,x,.17,.201,bevel=.003,nome='porta')
        # Rebaixos e molduras de portas antigas.
        for y,h in [(.25,.55),(.91,.81)]:
            caixa('madeira_c',.34,h,.009,x,y,.218,bevel=.005,nome='almofada_porta')
        xx=x*.13;tubo('aco_lab',(xx,1.00,.23),(xx,1.10,.23),.006,seg=8,nome='puxador')
        for y in [.37,1.50]:caixa('aco_lab',.014,.06,.008,x+(.195 if x>0 else -.195),y,.218,bevel=.001,nome='dobradica')
    lab.painel('arte_c',.145,.045,.27,1.71,.225,'plaqueta_patrimonio');lab.FONTES['arte_c']=FONTES/'etiqueta.png'


def ventilador():
    ms.cilindro('marfim_c',.085,.032,0,.418,0,r2=.06,seg=24,nome='canopla')
    ms.cilindro('marfim_c',.012,.265,0,.16,0,seg=12,nome='haste')
    ms.cilindro('marfim_c',.105,.075,0,.087,0,r2=.085,seg=32,nome='motor')
    ms.cilindro('marfim_c',.075,.018,0,.07,0,r2=.105,seg=24,nome='tampa_motor')
    for i in range(3):
        ang=math.radians(i*120+10)
        perfil=[(.08,-.028),(.18,-.046),(.49,-.071),(.52,-.04),(.52,.036),(.49,.064),(.18,.043),(.08,.028)]
        v=[]
        for r,l in perfil:
            x=r*math.cos(ang)-l*math.sin(ang);z=r*math.sin(ang)+l*math.cos(ang)
            v.append(ms.G(x,.066+.11*l,z))
        o=ms._objeto('pa_branca_amarelada',v,[tuple(range(8))],'marfim_c');ms.PARTES.append(o)
        ms._ativar(o);mod=o.modifiers.new('espessura_pa','SOLIDIFY');mod.thickness=.006;bpy.ops.object.modifier_apply(modifier=mod.name)
        tubo('aco_lab',(.07*math.cos(ang),.091,.07*math.sin(ang)),(.19*math.cos(ang),.077,.19*math.sin(ang)),.009,nome='suporte_pa')
    # Cordão e puxador simples, dentro do envelope.
    tubo('borda_c',(.07,.11,0),(.07,.003,0),.0015,seg=5,nome='cordao')
    ms.esfera('marfim_c',.006,.07,.006,0,seg=8,aneis=4,nome='puxador_cordao')


def azulejo():
    caixa('marfim_c',1.2,.60,.01,0,0,0,bevel=0,nome='placa')
    lab.painel('arte_c',1.2,.60,0,0,.0051,'padrao_proprio');lab.FONTES['arte_c']=FONTES/'azulejo.png'


def superficie(nome,larg,alt,subdiv,func,chave):
    nx,ny=subdiv;verts=[];faces=[];uvs=[]
    for j in range(ny+1):
        for i in range(nx+1):
            u,v=i/nx,j/ny;verts.append(ms.G((u-.5)*larg,v*alt,func(u,v)));uvs.append((u,v))
    for j in range(ny):
        for i in range(nx):
            a=j*(nx+1)+i;faces.append((a,a+1,a+nx+2,a+nx+1))
    o=ms._objeto(nome,verts,faces,chave);uv=o.data.uv_layers.new(name='UV_original')
    for pol in o.data.polygons:
        for k in pol.loop_indices:uv.data[k].uv=uvs[o.data.loops[k].vertex_index]
    ms.PARTES.append(o);return o


def troca(nome):
    cfg=json.loads((P/'colegio.json').read_text())['pecas'][nome];L,H,D=cfg['alvo_m_LxAxP']
    if nome.startswith('poster'):
        superficie('papel_com_vinco',L,H,(8,12),lambda u,v:.002+(.006*max(0,(u-.8)/.2)*max(0,(.2-v)/.2)), 'arte_c')
        caixa('papel_verso',L,H,.001,0,0,0,bevel=0,nome='verso')
        for x in [-.16,.16]:caixa('fita',.05,.022,.0008,x,H-.03,.003,bevel=0,nome='fita_adesiva')
    else:
        superficie('tecido_ondulado',L,H,(40,24),lambda u,v:.028*math.sin(math.pi*u*3)*math.sin(math.pi*v)*math.cos(v*2.2+u*2),'arte_c')
        for x in [-L/2+.015,L/2-.015]:
            for y in [.015,H-.015]:tubo('ilhós',(x,y,0),(x,y,.004),.006,seg=10,nome='ilhós')
    o=ms.juntar();ms.ajustar_ao_alvo(o,[L,H,D])
    im=bpy.data.images.load(str(FONTES/f'{nome}.png'));im.pack()
    # Superfície principal usa UV inteira; acessórios usam um pixel neutro.
    for mat in o.data.materials:
        mat.use_nodes=True;nt=mat.node_tree;bs=next(n for n in nt.nodes if n.type=='BSDF_PRINCIPLED');bs.inputs['Metallic'].default_value=0;bs.inputs['Roughness'].default_value=.88
        tex=nt.nodes.new('ShaderNodeTexImage');tex.image=im
        if mat.name!='arte_c':
            xyz=nt.nodes.new('ShaderNodeCombineXYZ');xyz.inputs['X'].default_value=.01;xyz.inputs['Y'].default_value=.99;nt.links.new(xyz.outputs[0],tex.inputs['Vector'])
        nt.links.new(tex.outputs['Color'],bs.inputs['Base Color'])
    return o


CONSTRUIR={'carteira_formica':carteira,'cadeira_escolar':cadeira,'quadro_verde':quadro,'mesa_professor_madeira':mesa,'ventilador_teto':ventilador,'armario_madeira_antigo':armario,'azulejo_barrado':azulejo}

def executar(nome):
    inicio=time.time();cfg=json.loads((P/'colegio.json').read_text())['pecas'][nome]
    bpy.ops.wm.read_factory_settings(use_empty=True);ms.PARTES.clear();ms.MATERIAIS.clear();lab.FONTES.clear();ms.RNG.seed(cfg['semente_geometria']);materiais()
    if cfg['pasta']=='quarto':o=troca(nome)
    else:
        CONSTRUIR[nome]();o=ms.juntar();ms.ajustar_ao_alvo(o,cfg['alvo_m_LxAxP'])
        if not o.data.uv_layers:o.data.uv_layers.new(name='UV_original')
        uv=o.data.uv_layers.new(name='UV_bake');o.data.uv_layers.active=uv;uv.active_render=True
        ms.suavizar(o);ms.desdobrar(o);ms.configurar_cycles(True,24)
        img=lab.assar(o,cfg['textura_px'],nome)
        while len(o.data.uv_layers)>1:o.data.uv_layers.remove(o.data.uv_layers['UV_original'])
        ms.material_final(o,img,.76,nome)
        for f in o.data.polygons:f.material_index=0
    if cfg['origem']=='parede':
        for v in o.data.vertices:v.co.z-=cfg['alvo_m_LxAxP'][1]/2;v.co.y-=cfg['alvo_m_LxAxP'][2]/2
    # Recalcular normais das caixas, sem modificar a orientação da arte plana.
    bm=bmesh.new();bm.from_mesh(o.data);bmesh.ops.recalc_face_normals(bm,faces=list(bm.faces));bm.to_mesh(o.data);bm.free()
    tri=sum(len(f.vertices)-2 for f in o.data.polygons);assert tri<=cfg['limite_triangulos'],tri
    raiz=P/'saida_colegio';saida=raiz/'modelos'/cfg['pasta'];prev=raiz/'previas'
    saida.mkdir(parents=True,exist_ok=True);prev.mkdir(parents=True,exist_ok=True)
    o.name=nome;mb.exportar_glb(o,saida/f'{nome}.glb')
    # Só na prévia: apoiar a peça de parede na base para mostrar a face completa.
    if cfg['origem']=='parede':o.location.z=cfg['alvo_m_LxAxP'][1]/2
    bpy.context.view_layer.update();cam=ms.preparar_estudio(o,True,32,800);ms.renderizar(cam,o,nome,prev)
    dados={'peca':nome,'triangulos':tri,'medidas_LxAxP':[round(o.dimensions.x,6),round(o.dimensions.z,6),round(o.dimensions.y,6)],'origem':cfg['origem'],'metallic':0,'textura_px':cfg['textura_px'],'segundos':round(time.time()-inicio,2)}
    (prev/f'{nome}_dados.json').write_text(json.dumps(dados,ensure_ascii=False,indent=2));print('COLEGIO_OK',dados,flush=True)

if __name__=='__main__':executar(sys.argv[sys.argv.index('--')+1])
