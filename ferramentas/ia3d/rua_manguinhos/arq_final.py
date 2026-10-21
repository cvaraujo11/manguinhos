"""Acabamento final: materiais métricos e desgaste de baixa frequência em vértices."""
import math
from pathlib import Path
import bpy
import numpy as np
import materiais_blender as mb
from arq_desgaste import campo, campo_piso, fractal

PERIODO=1.20


def gerar_detalhes(pasta):
    """Cada mapa cobre 1,20 m: 853 texels/m, sem aumentar a resolução."""
    n=1024;yy,xx=np.mgrid[:n,:n].astype(np.float32)/n
    for i,chave in enumerate(('bloco','reboco','concreto')):
        destinos=[Path(pasta)/f'rua_detalhe_{chave}_{t}.png' for t in ('albedo','normal','orm')]
        if all(p.exists() for p in destinos):continue
        rng=np.random.default_rng(20261020+i);fino=rng.normal(0,1,(n,n)).astype(np.float32)
        nuvem=mb.ruido_periodico(n,rng,ondas=16);altura=fino*.00008
        if chave=='bloco':
            fila=(yy*6).astype(int);u=(xx*4+(fila%2)*.5)%1;v=yy*6%1;col=((xx*4+(fila%2)*.5).astype(int))%4
            junta=np.minimum(np.minimum(u,1-u)*.30,np.minimum(v,1-v)*.20)+nuvem*.0015+fino*.0004
            face=np.clip((junta-.006)/.003,0,1)
            tons=rng.uniform(.88,1.12,(6,4));tons[1,2]=.72;tons[4,0]=.78
            cor=np.broadcast_to(np.array((.710,.396,.247)),(n,n,3)).copy()*tons[fila,col,None]
            cinza=np.sum(cor*np.array((.2126,.7152,.0722)),axis=2);cor=.92*(cor*.73+cinza[:,:,None]*.27)
            cor*=1+nuvem[:,:,None]*.025+fino[:,:,None]*.015
            argamassa=np.array((.37,.385,.365))*(1+nuvem[:,:,None]*.05+fino[:,:,None]*.035)
            derrame=np.exp(-((u-.28)/.025)**2)*np.clip((.50-(1-v))/.5,0,1)*((fila*3+col)%5==0)
            face*=1-derrame*.75
            lasca=np.clip((.13**2-((u-.94)**2+(v-.10)**2)+nuvem*.001)*110,0,1)*((fila*5+col*3)%7==0)
            cor=cor*face[:,:,None]+argamassa*(1-face[:,:,None]);cor*=1-lasca[:,:,None]*.36
            altura+=face*.007+np.cos(xx*math.tau*100)*face*.00018-lasca*.006
            rug=.87+.09*(1-face)+fino*.025
        else:
            base=(.72,.685,.61) if chave=='reboco' else (.57,.575,.55)
            cor=np.broadcast_to(np.array(base),(n,n,3)).copy()*(1+nuvem[:,:,None]*.018+fino[:,:,None]*.022)
            poro=fino<-1.85;grao=fino>1.25
            cor*=1-poro[:,:,None]*.17;altura+=grao*.00024-poro*.00055
            rug=.89+nuvem*.023+fino*.026
            if chave=='concreto':
                # Fissura ramificada e estreita em metros, periódica nas bordas.
                fx=xx*PERIODO;fy=yy*PERIODO
                centro=.54+.11*np.sin(fy*5.8)+.013*np.sin(fy*57)+.005*np.sin(fy*173)
                dist=np.abs(fx-centro);trinca=np.clip((.0018-dist)/.0012,0,1)*np.clip((fy-.16)/.05,0,1)*np.clip((1.10-fy)/.05,0,1)
                ramo=np.clip((.0013-np.abs(fy-(.63+(fx-.5)*.45+.009*np.sin(fx*71))))/.0009,0,1)*np.clip((fx-.54)/.035,0,1)*np.clip((.94-fx)/.04,0,1)
                trinca=np.maximum(trinca,ramo*.8);cor*=1-trinca[:,:,None]*.70;altura-=trinca*.002;rug=np.maximum(rug,trinca*.98)
        dy=(np.roll(altura,-1,0)-np.roll(altura,1,0))/(2*PERIODO/n);dx=(np.roll(altura,-1,1)-np.roll(altura,1,1))/(2*PERIODO/n)
        normal=np.stack((-dx,-dy,np.ones_like(dx)),axis=-1);normal/=np.linalg.norm(normal,axis=-1,keepdims=True)
        orm=np.stack((np.ones_like(rug),np.clip(rug,.4,.98),np.zeros_like(rug)),axis=-1)
        for p,a in zip(destinos,(cor,normal*.5+.5,orm)):mb.salvar_png(p,a)
        print('DETALHE_METRICO',chave,'1024 px / 1,20 m',flush=True)


def material_detalhe(pasta,chave,nome,uv_nome='Mundo'):
    # Dica nativa de importação Godot: usa COLOR_0 também na primeira superfície.
    nome+='-vcol'
    mat=bpy.data.materials.get(nome)
    if mat:return mat
    mat=bpy.data.materials.new(nome);mat.use_nodes=True;nt=mat.node_tree;bs=nt.nodes.get('Principled BSDF')
    bs.inputs['Metallic'].default_value=0.;bs.inputs['Roughness'].default_value=1.
    uv=nt.nodes.new('ShaderNodeUVMap');uv.uv_map=uv_nome
    ts={}
    for tipo in ('albedo','normal','orm'):
        t=nt.nodes.new('ShaderNodeTexImage');t.image=mb.imagem(Path(pasta)/f'rua_detalhe_{chave}_{tipo}.png',tipo!='albedo');nt.links.new(uv.outputs[0],t.inputs[0]);ts[tipo]=t
    cor=nt.nodes.new('ShaderNodeVertexColor');cor.layer_name='Desgaste'
    mult=nt.nodes.new('ShaderNodeMixRGB');mult.blend_type='MULTIPLY';mult.inputs[0].default_value=1
    nt.links.new(ts['albedo'].outputs['Color'],mult.inputs[1]);nt.links.new(cor.outputs['Color'],mult.inputs[2]);nt.links.new(mult.outputs[0],bs.inputs['Base Color'])
    # A cor do vértice inclui o tom. O exportador glTF preserva COLOR_0.
    sep=nt.nodes.new('ShaderNodeSeparateColor');nt.links.new(ts['orm'].outputs[0],sep.inputs[0]);nt.links.new(sep.outputs['Green'],bs.inputs['Roughness']);nt.links.new(sep.outputs['Blue'],bs.inputs['Metallic'])
    norm=nt.nodes.new('ShaderNodeNormalMap');norm.uv_map=uv_nome;nt.links.new(ts['normal'].outputs[0],norm.inputs['Color']);nt.links.new(norm.outputs[0],bs.inputs['Normal'])
    from io_scene_gltf2.blender.com.material_helpers import create_settings_group
    g=nt.nodes.new('ShaderNodeGroup');g.node_tree=bpy.data.node_groups.get('glTF Material Output') or create_settings_group('glTF Material Output');nt.links.new(sep.outputs['Red'],g.inputs['Occlusion'])
    mat['uv_metrica']=True;mat['periodo_m']=PERIODO;mat['desgaste']='COLOR_0, baixa frequência';return mat


def desgaste_vertices(obj,nome,indices,desloc,tom=(1,1,1)):
    """Máscaras amplas amostradas antes do export; sem depender de shader próprio."""
    atr=obj.data.color_attributes.get('Desgaste')
    if atr is None:
        atr=obj.data.color_attributes.new(name='Desgaste',type='FLOAT_COLOR',domain='CORNER')
        atr.data.foreach_set('color',np.ones(len(atr.data)*4,np.float32))
    obj.data.color_attributes.active_color=atr
    seed=7000+sum((i+1)*ord(c) for i,c in enumerate(nome))
    for pi in indices:
        p=obj.data.polygons[pi];verts=[obj.data.vertices[obj.data.loops[l].vertex_index].co for l in p.loop_indices]
        if 'pavimento' in nome:
            xs=np.array([[v.x for v in verts]]);zs=np.array([[v.y for v in verts]]);c,_=campo_piso(nome,xs,zs,seed)
            c[:,:,:3]=np.clip(c[:,:,:3],.40,1.02)
        else:
            eixo=0 if abs(p.normal.y)>=abs(p.normal.x) else 1
            xs=np.array([[v[eixo] for v in verts]]);zs=np.array([[v.z for v in verts]])
            largura=2. if 'modulo' in nome else .30;h=1.90 if 'modulo' in nome else 2.05
            c,_=campo(nome,xs,zs,largura,h,p.normal.y<0,desloc,seed+(0 if p.normal.y<0 else 117))
        for j,li in enumerate(p.loop_indices):atr.data[li].color=(*np.clip(c[0,j,:3]*np.array(tom),0,1),1)
    return atr


def finalizar_muro(obj,nome,desloc,pasta):
    originais=list(obj.data.materials);grupos={}
    for p in obj.data.polygons:
        original=originais[p.material_index].name
        chave='bloco' if original.startswith('bloco') else ('concreto' if 'concreto' in original or 'cru' in original else 'reboco')
        grupos.setdefault(chave,[]).append(p.index)
    obj.data.materials.clear()
    tons={'bloco':(1,1,1),'reboco':(1,1,1),'concreto':(.95,.96,.94)}
    variante=('', '_b','_c','_d').index(nome.removeprefix('rua_muro_modulo'))
    tons['reboco']=[(1,.98,.92),(.87,.95,.88),(.96,.97,1),(.92,.87,.79)][variante]
    uv=obj.data.uv_layers.get('Mundo')
    for chave,indices in grupos.items():
        mat=material_detalhe(pasta,chave,nome+'_metrico_'+chave);idx=len(obj.data.materials);obj.data.materials.append(mat)
        desgaste_vertices(obj,nome,indices,desloc,tons[chave])
        for pi in indices:
            p=obj.data.polygons[pi];p.material_index=idx;eixo=max(range(3),key=lambda k:abs(p.normal[k]))
            for li in p.loop_indices:
                v=obj.data.vertices[obj.data.loops[li].vertex_index].co
                u,w=(v.y,v.z) if eixo==0 else ((v.x,v.z) if eixo==1 else (v.x,v.y))
                uv.data[li].uv=((u+variante*.30)/PERIODO,w/PERIODO)
    obj.data.uv_layers.active=uv;uv.active_render=True
    obj['material_metrico']='UV repetida intencionalmente; desgaste COLOR_0';obj['periodo_textura_m']=PERIODO
    # UV0 = Mundo; não há atlas assado nem promessa de UV sem repetição.


def preparar_calcada(obj):
    return [p.index for p in obj.data.polygons if p.normal.z>.99 and all(abs(obj.data.vertices[v].co.y)>=3.17 and abs(obj.data.vertices[v].co.z-.15)<1e-5 for v in p.vertices)]


def finalizar_calcada(obj,nome,indices,desloc,pasta):
    mat=material_detalhe(pasta,'concreto',nome+'_calcada_metrica',uv_nome='Atlas');idx=len(obj.data.materials);obj.data.materials.append(mat)
    desgaste_vertices(obj,nome,indices,desloc)
    uv=obj.data.uv_layers.get('Atlas')
    for pi in indices:
        p=obj.data.polygons[pi];p.material_index=idx
        for li in p.loop_indices:
            v=obj.data.vertices[obj.data.loops[li].vertex_index].co
            # Fase por placa/face; tamanho físico constante, sem esticar as juntas.
            placa=int(math.floor(p.center.x+4));fase=(placa%3)*.27+(0 if p.center.y<0 else .41)
            uv.data[li].uv=(v.x/PERIODO+fase,v.y/PERIODO)
    # UV0 métrica nas placas; UV0 de atlas exclusivo no restante do trecho.
    obj['calcada_metrica']='Normal/albedo/ORM UV0 métrica repetida + COLOR_0; demais superfícies atlas UV0'


def comercio_aberto(a,f):
    """Caixa aberta por baixo, lâminas recolhidas e mercadorias sem inscrição."""
    a.caixa('Caixa_enrolar_teto',(-.85,f-.015,2.63),(3.96,.40,.055),'ferro')
    a.caixa('Caixa_enrolar_fundo',(-.85,f+.16,2.47),(3.96,.04,.34),'aluminio')
    for x in (-2.81,1.11):a.caixa('Caixa_enrolar_lateral',(x,f-.015,2.47),(.04,.40,.34),'ferro')
    a.cilindro('Rolo_laminas_recolhidas',(-.85,f-.015,2.43),.135,3.87,'aluminio',20).rotation_euler.y=math.pi/2
    # Barra inferior e seis lâminas ainda visíveis sob o toldo aberto.
    for i in range(6):
        z=2.20+i*.040
        a.caixa('Lamina_porta_recolhida',(-.85,f+.015,z),(3.78,.060,.043),'aluminio',.003)
    a.caixa('Barra_final_porta_recolhida',(-.85,f-.025,2.175),(3.83,.095,.032),'ferro',.003)
    for j,zz in enumerate((.65,1.18,1.70)):
        a.caixa('Prateleira_loja',(-.85,f+1.46,zz),(3.35,.30,.035),'creme')
        for i in range(8):
            x=-2.30+i*.40+(j%2)*.06;y=f+1.43
            tipo=(i+j*3)%4;cor=('creme','amarelo','verde_claro','reboco_rosa')[(i+2*j)%4]
            h=(.15,.23,.18,.28)[(i+j)%4]
            if tipo==0:
                a.caixa('Caixa_mantimento_sem_marca',(x,y,zz+h/2+.019),(.13,.12,h),cor,.008)
                a.caixa('Dobra_caixa_mantimento',(x,y-.064,zz+h-.015),(.12,.006,.018),'creme')
            elif tipo==1:
                a.caixa('Pacote_papel_sem_marca',(x,y,zz+h/2+.02),(.16,.13,h),cor,.02)
                a.caixa('Vinco_pacote',(x,y,zz+h+.02),(.13,.025,.025),'creme',.003)
            elif tipo==2:
                a.cilindro('Pote_baixo_sem_marca',(x,y,zz+h/2+.02),.065,h,cor,10)
                a.cilindro('Tampa_pote',(x,y,zz+h+.03),.070,.025,'verde',10)
            else:
                a.cilindro('Frasco_sem_marca',(x,y,zz+h*.37+.02),.052,h*.74,cor,10)
                a.cilindro('Ombro_frasco',(x,y,zz+h*.79+.02),.052,h*.10,cor,10,raio2=.024)
                a.cilindro('Gargalo_frasco',(x,y,zz+h*.92+.02),.024,h*.16,'creme',10)
