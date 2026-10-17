"""Finaliza as peças uma por vez, para não sobrecarregar o PC de desenvolvimento.

python3 ferramentas/ia3d/finalizar_lote.py --somente mochila caixa_som_festa
Brutos extraídos: /tmp/ia3d-bruto/rodada/ia3d/<peça>/original_<tentativa>.glb
"""
import argparse
import hashlib
import json
import os
from pathlib import Path
import subprocess
import sys
import time

PASTA=Path(__file__).resolve().parent
BRUTOS=Path('/tmp/ia3d-bruto')


def registrar_contagem_exportada(nome,dados):
    # O exportador descarta triângulos degenerados: registrar o que há no GLB,
    # conservando também a contagem da malha do Blender para auditoria.
    from verificar_entregas import ler_glb,MODELOS
    contagens=[]
    for sufixo in ['','_estilizada']:
        doc,_=ler_glb(MODELOS/f'{nome}{sufixo}.glb')
        contagens.append(sum(doc['accessors'][p['indices']]['count']//3
            for m in doc['meshes'] for p in m['primitives']))
    assert contagens[0]==contagens[1]
    dados.setdefault('faces_blender',dados['faces'])
    dados['faces']=contagens[0]


def executar(nomes):
    ajustes=json.loads((PASTA/'ajustes_finais.json').read_text())
    for nome in nomes or list(ajustes):
        ajuste=ajustes[nome]
        entrada=BRUTOS/f'rodada/ia3d/{nome}/original_{ajuste["tentativa"]}.glb'
        assert entrada.stat().st_size>12,entrada
        comando=['xvfb-run','-a',str(Path('~/.local/bin/blender').expanduser()),
            '-b','--python-exit-code','1','--python',str(PASTA/'finalizar_blender.py'),'--',
            str(entrada),nome,'--altura',str(ajuste['altura']),
            '--giro',str(ajuste['giro']),'--faces',str(ajuste['faces']),
            '--cortar-base',str(ajuste['cortar_base'])]
        for campo,bandeira in [('cor_uniforme','--cor-uniforme')]:
            if ajuste.get(campo):
                comando.extend([bandeira,ajuste[campo]])
        for campo,bandeira in [('reparar_prancheta','--reparar-prancheta'),('retomar_previas','--retomar-previas'),('azul_marinho','--azul-marinho'),('realcar_led','--realcar-led'),('reparar_quadro','--reparar-quadro'),('corrigir_vaos','--corrigir-vaos')]:
            if ajuste.get(campo):
                comando.append(bandeira)
        ambiente=dict(os.environ,LIBGL_ALWAYS_SOFTWARE='1')
        print('FINALIZANDO_LOCAL',nome,flush=True)
        with (BRUTOS/f'blender_final_{nome}.log').open('w') as arquivo:
            subprocess.run(comando,stdout=arquivo,stderr=subprocess.STDOUT,env=ambiente,check=True,timeout=420)
        caminho=PASTA/f'previas/{nome}_dados.json'
        dados=json.loads(caminho.read_text())
        dados['sha256_entrada']=hashlib.sha256(entrada.read_bytes()).hexdigest()
        dados['entrada_bruta']=str(entrada)
        dados['tentativa_escolhida']=ajuste['tentativa']
        dados['estudio']='EEVEE, AgX, 24 amostras, 800 × 800, Mesa por software'
        registrar_contagem_exportada(nome,dados)
        caminho.write_text(json.dumps(dados,indent=2,ensure_ascii=False))
        print('PECA_LOCAL_TERMINADA',nome,dados['faces'],dados['medidas_lap_m'],flush=True)


if __name__=='__main__':
    analisador=argparse.ArgumentParser()
    analisador.add_argument('--somente',nargs='*')
    analisador.add_argument('--aguardar-reparo-carteira',action='store_true')
    args=analisador.parse_args()
    if args.aguardar_reparo_carteira:
        limite=time.monotonic()+300
        while True:
            caminho=PASTA/'previas/carteira_formica_dados.json'
            if caminho.exists() and json.loads(caminho.read_text()).get('reparo_prancheta'):
                break
            assert time.monotonic()<limite,'O reparo da carteira não terminou no tempo esperado'
            time.sleep(2)
    executar(args.somente)
