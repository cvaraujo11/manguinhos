"""Executa até duas tentativas por peça, preserva erros e avança para a próxima."""
from pathlib import Path
import json
import subprocess
import time

RAIZ=Path('/content/ia3d')
PYTHON='/content/ia3d-env/bin/python'


def executar():
    escolhas=json.loads((RAIZ/'escolhas.json').read_text())
    resultados={}
    for nome in escolhas:
        resultados[nome]=[]
        for tentativa in range(2):
            log=RAIZ/nome/f'tentativa_{tentativa}.log'
            inicio=time.time()
            with log.open('w') as arquivo:
                try:
                    retorno=subprocess.run([PYTHON,'-u','/content/gerar_3d.py',nome,
                        '--tentativa',str(tentativa)],stdout=arquivo,stderr=subprocess.STDOUT,timeout=1200)
                    codigo=retorno.returncode
                except subprocess.TimeoutExpired:
                    codigo=124
            sucesso=codigo==0 and (RAIZ/nome/f'original_{tentativa}.glb').exists()
            resultados[nome].append({'tentativa':tentativa,'codigo':codigo,'sucesso':sucesso,'segundos':time.time()-inicio})
            (RAIZ/'resultados_3d.json').write_text(json.dumps(resultados,indent=2,ensure_ascii=False))
            print('TENTATIVA_3D',nome,tentativa,codigo,flush=True)
            if sucesso:
                break
        print('PECA_3D_TERMINADA',nome,flush=True)
    (RAIZ/'lote_3d_ok').write_text(str(time.time()))
    print('LOTE_3D_CONCLUIDO',flush=True)


if __name__=='__main__':
    executar()
