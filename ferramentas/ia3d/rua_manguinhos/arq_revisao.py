"""Prévias de revisão em câmera fixa e comparação com a rodada 1.

Blender: --python arq_revisao.py -- --antes | --comparar
Os originais da rodada 1 são preservados como PNGs com prefixos dos assets B.
"""
from pathlib import Path
import argparse
import shutil
import sys
import threading
import time
try:
    import bpy
    from mathutils import Vector
except ImportError:
    bpy=None
sys.path.insert(0,str(Path(__file__).resolve().parent))
if bpy is not None:import arquitetura_blender as arq
PREVIAS=Path(__file__).resolve().parents[1]/'previas/rua_manguinhos' 

CASAS=['rua_casa_a','rua_casa_b','rua_casa_c_comercio']
IDS=CASAS+['rua_muro_modulo','rua_muro_modulo_b','rua_pavimento_trecho','rua_pavimento_trecho_b','rua_portao_social','rua_portao_garagem','rua_poste']


def olho(obj,nome,sufixo='olho_8m'):
    cam,piso,sol=arq.luz_previa();cena=bpy.context.scene
    cena.render.resolution_x=1440;cena.render.resolution_y=1080
    cam.data.type='PERSP';cam.data.lens=29
    frente=min((obj.matrix_world@Vector(v)).y for v in obj.bound_box)
    cam.location=(0,frente-8,1.60);arq.apontar(cam,(0,frente+.30,2.60))
    cena.render.filepath=str(arq.PREVIAS/f'{nome}_{sufixo}.png');bpy.ops.render.render(write_still=True);arq.medir_vram()
    for o in (cam,piso,sol):bpy.data.objects.remove(o,do_unlink=True)


def antes():
    arq.configurar_cycles_gpu(bpy.context.scene,48)
    arq.ALVO_ATUAL='rodada2_registro_antes';arq.PICO=0;inicio=arq.agora()
    arq.registrar_recurso(inicio,None,'em_execucao');parar=threading.Event()
    def monitorar():
        while not parar.wait(.5):arq.medir_vram()
    t=threading.Thread(target=monitorar,daemon=True);t.start()
    try:
        for nome in IDS:
            origem=arq.PREVIAS/f'{nome}_tres_quartos.png';destino=arq.PREVIAS/f'{nome}_antes_rodada1.png'
            if not destino.exists():shutil.copyfile(origem,destino)
        for nome in CASAS:
            destino=arq.PREVIAS/f'{nome}_antes_olho_8m.png'
            if destino.exists():continue
            arq.limpar();bpy.ops.import_scene.gltf(filepath=str(arq.MODELOS/(nome+'.glb')))
            objs=[o for o in bpy.context.scene.objects if o.type=='MESH' and '-colonly' not in o.name]
            for o in bpy.context.scene.objects:
                if '-colonly' in o.name:o.hide_render=True
            arq.selecionar(objs);bpy.ops.object.join();obj=bpy.context.object
            olho(obj,nome,'antes_olho_8m')
        arq.registrar_recurso(inicio,arq.agora(),'concluido',arquivos=[str(arq.PREVIAS/f'{n}_antes_rodada1.png') for n in IDS])
    except Exception as e:
        arq.registrar_recurso(inicio,arq.agora(),'erro',str(e));raise
    finally:parar.set();t.join(timeout=5)


def rever(nomes=None):
    arq.configurar_cycles_gpu(bpy.context.scene,48)
    arq.ALVO_ATUAL='rodada2_previas_glb';arq.PICO=0;inicio=arq.agora()
    arq.registrar_recurso(inicio,None,'em_execucao');parar=threading.Event()
    def monitorar():
        while not parar.wait(.5):arq.medir_vram()
    t=threading.Thread(target=monitorar,daemon=True);t.start()
    try:
        for nome in nomes or IDS+['rua_muro_pilar']:
            arq.limpar();bpy.ops.import_scene.gltf(filepath=str(arq.MODELOS/(nome+'.glb')))
            objs=[o for o in bpy.context.scene.objects if o.type=='MESH' and '-colonly' not in o.name]
            for o in bpy.context.scene.objects:
                if '-colonly' in o.name:o.hide_render=True
            arq.selecionar(objs);bpy.ops.object.join();obj=bpy.context.object
            bpy.ops.object.transform_apply(location=True,rotation=True,scale=True)
            arq.previas(obj,nome)
            detalhes={
                'rua_poste':('fuste',(0,.55,2.25),(1.2,-3.0,2.8),2.6),
                'rua_casa_b':('bloco_vazado',(-1.95,-2.97,3.50),(-1.1,-4.4,4.7),1.25),
                'rua_casa_a':('bloco',(1.,-2.56,4.7),(2.1,-6.,5.5),1.8)}
            if nome in detalhes:
                sufixo,alvo,pos,escala=detalhes[nome];cam,piso,sol=arq.luz_previa()
                cam.data.type='ORTHO';cam.data.ortho_scale=escala;cam.location=pos;arq.apontar(cam,alvo)
                bpy.context.scene.render.filepath=str(PREVIAS/f'{nome}_{sufixo}.png');bpy.ops.render.render(write_still=True)
                for o in (cam,piso,sol):bpy.data.objects.remove(o,do_unlink=True)
        arq.registrar_recurso(inicio,arq.agora(),'concluido',arquivos=[str(PREVIAS/f'{n}_tres_quartos.png') for n in IDS])
    except Exception as e:
        arq.registrar_recurso(inicio,arq.agora(),'erro',str(e));raise
    finally:parar.set();t.join(timeout=5)


def comparar():
    from PIL import Image,ImageDraw,ImageFont
    ordem=CASAS+['rua_muro_modulo','rua_pavimento_trecho_b','rua_portao_social','rua_portao_garagem','rua_poste']
    largura=1800;altura_linha=645;folha=Image.new('RGB',(largura,altura_linha*len(ordem)),(32,32,32));d=ImageDraw.Draw(folha)
    for i,nome in enumerate(ordem):
        arquivos=[PREVIAS/f'{nome}_antes_olho_8m.png',PREVIAS/f'{nome}_olho_8m.png'] if nome in CASAS else [PREVIAS/f'{nome}_antes_rodada1.png',PREVIAS/f'{nome}_tres_quartos.png']
        for j,p in enumerate(arquivos):
            im=Image.open(p).convert('RGB');im.thumbnail((895,610))
            folha.paste(im,(j*900+(895-im.width)//2,i*altura_linha+30+(610-im.height)//2))
            d.text((j*900+12,i*altura_linha+8),nome+' | '+('ANTES rodada 1' if j==0 else 'DEPOIS rodada 2')+(' | camera 1,60 m / distancia 8 m' if nome in CASAS else ''),fill=(240,235,225))
    destino=PREVIAS/'painel_B_antes_depois.png';folha.save(destino);print('COMPARACAO',destino,flush=True)


def main():
    ap=argparse.ArgumentParser();ap.add_argument('--antes',action='store_true');ap.add_argument('--comparar',action='store_true');ap.add_argument('--previas-importadas',action='store_true');ap.add_argument('--somente',nargs='+',choices=IDS+['rua_muro_pilar'])
    args=ap.parse_args(sys.argv[sys.argv.index('--')+1:] if '--' in sys.argv else (sys.argv[1:] if bpy is None else []))
    if args.antes:antes()
    if args.previas_importadas:rever(args.somente)
    if args.comparar:comparar()


if __name__=='__main__':main()
