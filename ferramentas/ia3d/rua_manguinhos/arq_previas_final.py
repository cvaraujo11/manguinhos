"""Prévias finais econômicas dos GLBs importados; comparações na mesma câmera."""
from pathlib import Path
import argparse,sys,threading
sys.path.insert(0,str(Path(__file__).resolve().parent))
import bpy
from mathutils import Vector
import arquitetura_blender as a
BASE=Path.home()/'rua_poc/relatorios/B_final_base_glbs'


def importar(nome,antes=False,limpar=True):
    if limpar:a.limpar()
    anteriores=set(bpy.data.objects);bpy.ops.import_scene.gltf(filepath=str((BASE if antes else a.MODELOS)/(nome+'.glb')))
    novos=set(bpy.data.objects)-anteriores
    for o in novos:
        if '-colonly' in o.name or '-convcolonly' in o.name:o.hide_render=True
    objs=[o for o in novos if o.type=='MESH' and not o.hide_render]
    a.selecionar(objs);bpy.ops.object.join();o=bpy.context.object;bpy.ops.object.transform_apply(location=True,rotation=True,scale=True)
    return o


def imagem(nome,sufixo,pos,alvo,ortho=None):
    cam,piso,sol=a.luz_previa();c=bpy.context.scene;c.cycles.samples=40
    c.render.resolution_x=1200;c.render.resolution_y=1000
    cam.data.type='ORTHO' if ortho else 'PERSP';cam.data.lens=40
    if ortho:cam.data.ortho_scale=ortho
    cam.location=pos;a.apontar(cam,alvo);c.render.filepath=str(a.PREVIAS/f'{nome}_{sufixo}.png')
    bpy.ops.render.render(write_still=True);a.medir_vram()
    for o in (cam,piso,sol):bpy.data.objects.remove(o,do_unlink=True)


def proximo(nome,antes=False):
    importar(nome,antes);s='antes_final_1m' if antes else 'final_1m'
    if 'muro_modulo' in nome:imagem(nome,s,(.15,-1.077,1.10),(.15,-.077,1.10))
    elif 'pavimento' in nome:imagem(nome,s,(.35,-3.90,1.15),(.35,-3.90,.15))
    else:imagem(nome,'antes_final_comercio' if antes else 'final_comercio',(.25,-5.4,1.78),(-.85,-1.25,1.65),3.7)


def main():
    ap=argparse.ArgumentParser();ap.add_argument('--antes',action='store_true');ap.add_argument('--so-muros',action='store_true');ap.add_argument('--so-enrolar',action='store_true');ap.add_argument('--so-comercio',action='store_true');args=ap.parse_args(sys.argv[sys.argv.index('--')+1:] if '--' in sys.argv else [])
    a.configurar_cycles_gpu(bpy.context.scene,40);a.ALVO_ATUAL='previas_B_final_antes' if args.antes else 'previas_B_final';a.PICO=0;inicio=a.agora();a.registrar_recurso(inicio,None,'em_execucao')
    parar=threading.Event()
    def monitorar():
        while not parar.wait(.5):a.medir_vram()
    t=threading.Thread(target=monitorar,daemon=True);t.start()
    try:
        if args.antes:
            for n in ('rua_muro_modulo','rua_pavimento_trecho_b','rua_casa_c_comercio'):proximo(n,True)
        elif args.so_comercio:
            o=importar('rua_casa_c_comercio');h=o.dimensions.z
            imagem('rua_casa_c_comercio','final_frente',(0,-16,h*.50),(0,0,h*.50),max(h,o.dimensions.x)*1.18)
            imagem('rua_casa_c_comercio','final_tres_quartos',(10,-15,7),(0,0,2.8),10)
            proximo('rua_casa_c_comercio')
            importar('rua_casa_c_comercio');imagem('rua_casa_c_comercio','final_enrolar',(0,-3.37,1.43),(-.85,-2.42,2.38),3.7)
        elif args.so_enrolar:
            importar('rua_casa_c_comercio')
            imagem('rua_casa_c_comercio','final_enrolar',(0,-3.37,1.43),(-.85,-2.42,2.38),3.7)
        elif args.so_muros:
            for n in ('rua_muro_modulo','rua_muro_modulo_b','rua_muro_modulo_c','rua_muro_modulo_d'):
                o=importar(n);a.previas(o,n)
            proximo('rua_muro_modulo')
        else:
            for n in ('rua_muro_modulo','rua_muro_modulo_b','rua_muro_modulo_c','rua_muro_modulo_d','rua_muro_pilar_b'):
                o=importar(n);a.previas(o,n)
            proximo('rua_muro_modulo')
            for n in ('rua_pavimento_trecho','rua_pavimento_trecho_b'):proximo(n)
            for n in ('rua_casa_a','rua_casa_b','rua_casa_c_comercio'):
                o=importar(n);h=o.dimensions.z
                imagem(n,'final_frente',(0,-16,h*.50),(0,0,h*.50),max(h,o.dimensions.x)*1.18)
            o=importar('rua_casa_c_comercio');imagem('rua_casa_c_comercio','final_tres_quartos',(10,-15,7),(0,0,2.8),10)
            proximo('rua_casa_c_comercio')
            importar('rua_casa_c_comercio');imagem('rua_casa_c_comercio','final_enrolar',(0,-3.37,1.43),(-.85,-2.42,2.38),3.7)
            esquerdo=importar('rua_muro_pilar');esquerdo.location.x=-.24
            direito=importar('rua_muro_pilar_b',limpar=False);direito.location.x=.24
            imagem('rua_muro_pilar','final_par_variacoes',(.6,-1.25,1.10),(0,0,1.10),1.05)
        a.registrar_recurso(inicio,a.agora(),'concluido',arquivos=[str(a.PREVIAS)])
    except Exception as e:
        a.registrar_recurso(inicio,a.agora(),'erro',str(e));raise
    finally:parar.set();t.join(timeout=5)


if __name__=='__main__':main()
