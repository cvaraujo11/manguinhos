"""Finaliza o sofá TRELLIS para o contrato da casa, sem criar variante extra."""
import argparse
import json
from pathlib import Path
import sys
import bpy
import numpy as np

sys.path.insert(0,str(Path(__file__).resolve().parent))
import finalizar_blender as fb


def estampar_e_assar(obj):
    """Estampa própria sobre o tecido castanho; preserva a manta clara."""
    mat=obj.data.materials[0]
    nodes=mat.node_tree.nodes;links=mat.node_tree.links
    bs=next(n for n in nodes if n.type=='BSDF_PRINCIPLED')
    original=next(n for n in nodes if n.type=='TEX_IMAGE' and n.image)
    yy,xx=np.mgrid[:256,:256]
    x=(xx-128)/100;y=(yy-128)/100
    ang=np.arctan2(y,x);r=np.sqrt(x*x+y*y)
    petala=r < (.47+.17*np.cos(5*ang))
    pixels=np.ones((256,256,4),dtype=np.float32)
    pixels[:,:,:3]=(.72,.62,.44)
    pixels[:,:,3]=petala.astype(np.float32)
    pixels[r<.12,:3]=(.34,.25,.13)
    img=bpy.data.images.new('Flor_autoral',width=256,height=256,alpha=True)
    img.pixels.foreach_set(pixels.ravel())
    flor=nodes.new('ShaderNodeTexImage');flor.image=img;flor.projection='BOX';flor.projection_blend=.1
    coord=nodes.new('ShaderNodeTexCoord')
    esc=nodes.new('ShaderNodeVectorMath');esc.operation='SCALE';esc.inputs['Scale'].default_value=9
    links.new(coord.outputs['Generated'],esc.inputs[0]);links.new(esc.outputs[0],flor.inputs['Vector'])
    canais=nodes.new('ShaderNodeSeparateColor');links.new(original.outputs['Color'],canais.inputs[0])
    diferenca=nodes.new('ShaderNodeMath');diferenca.operation='SUBTRACT'
    links.new(canais.outputs['Red'],diferenca.inputs[0]);links.new(canais.outputs['Green'],diferenca.inputs[1])
    proporcao=nodes.new('ShaderNodeMath');proporcao.operation='DIVIDE'
    links.new(diferenca.outputs[0],proporcao.inputs[0]);links.new(canais.outputs['Red'],proporcao.inputs[1])
    mascara=nodes.new('ShaderNodeMath');mascara.operation='GREATER_THAN';mascara.inputs[1].default_value=.22
    links.new(proporcao.outputs[0],mascara.inputs[0])
    fator=nodes.new('ShaderNodeMath');fator.operation='MULTIPLY'
    links.new(mascara.outputs[0],fator.inputs[0]);links.new(flor.outputs['Alpha'],fator.inputs[1])
    intensidade=nodes.new('ShaderNodeMath');intensidade.operation='MULTIPLY';intensidade.inputs[1].default_value=.48
    links.new(fator.outputs[0],intensidade.inputs[0])
    mistura=nodes.new('ShaderNodeMixRGB');mistura.blend_type='MIX'
    links.new(intensidade.outputs[0],mistura.inputs[0]);links.new(original.outputs['Color'],mistura.inputs[1]);links.new(flor.outputs['Color'],mistura.inputs[2])
    emissao=nodes.new('ShaderNodeEmission');links.new(mistura.outputs[0],emissao.inputs[0])
    output=next(n for n in nodes if n.type=='OUTPUT_MATERIAL');links.new(emissao.outputs[0],output.inputs['Surface'])
    baked=bpy.data.images.new('Sofa_estampado_atlas_1024',width=1024,height=1024)
    target=nodes.new('ShaderNodeTexImage');target.image=baked
    for n in nodes:n.select=False
    target.select=True;nodes.active=target
    fb.configurar_cycles_gpu(bpy.context.scene,amostras=1)
    bpy.context.view_layer.objects.active=obj;obj.select_set(True)
    bpy.context.scene.render.bake.margin=8
    bpy.ops.object.bake(type='EMIT')
    baked.filepath_raw=str(fb.SAIDA/'sofa_estampado_atlas.png');baked.file_format='PNG';baked.save();baked.pack()
    links.new(target.outputs['Color'],bs.inputs['Base Color']);links.new(bs.outputs[0],output.inputs['Surface'])


def executar(entrada):
    repo=Path(__file__).resolve().parents[2]
    nome='sofa_2lugares_estampado'
    fb.SAIDA=repo/'game/assets/modelos/ia/casa'
    fb.PREVIAS=repo/'ferramentas/ia3d/previas/casa'
    fb.ALVO=[1.50,.85,.80]
    fb.CYCLES=True
    fb.TEXTURA_PX=1024
    obj,imagens,dados=fb.preparar(entrada,nome,.85,0,9000,0)
    estampar_e_assar(obj)
    bpy.context.view_layer.update()
    dados['medidas_lap_m']=[round(obj.dimensions.x,5),round(obj.dimensions.z,5),round(obj.dimensions.y,5)]
    dados['entrada']=str(entrada)
    dados['metodo']='FLUX -> TRELLIS -> Blender; cores do decodificador em atlas UV'
    dados['estampa']='Flores procedurais próprias, aplicadas ao tecido castanho e assadas no atlas UV 1024; manta preservada pela máscara de cor.'
    dados['aprovacao_visual']='pendente'
    fb.exportar(obj,fb.SAIDA/f'{nome}.glb')
    camera=fb.estudio(obj)
    fb.renderizar(camera,obj,nome,'trellis')
    (fb.PREVIAS/f'{nome}_dados.json').write_text(json.dumps(dados,indent=2,ensure_ascii=False))
    print('SOFA_OK',json.dumps(dados),flush=True)


if __name__=='__main__':
    parser=argparse.ArgumentParser(description=__doc__)
    parser.add_argument('entrada',type=Path)
    args=parser.parse_args(sys.argv[sys.argv.index('--')+1:])
    executar(args.entrada)
