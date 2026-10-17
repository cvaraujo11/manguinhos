"""Segunda tentativa visual, em fila após o lote principal; nunca faz terceira."""
from pathlib import Path
import json
import subprocess
import sys
import time

RAIZ=Path('/content/ia3d')

if __name__=='__main__':
    while not (RAIZ/'lote_3d_ok').exists():
        time.sleep(3)
    for nome in sys.argv[1:]:
        destino=RAIZ/nome
        if (destino/'geracao_1.json').exists():
            continue
        inicio=time.time()
        with (destino/'tentativa_1.log').open('w') as arquivo:
            p=subprocess.run(['/content/ia3d-env/bin/python','-u','/content/gerar_3d.py',nome,'--tentativa','1'],
                stdout=arquivo,stderr=subprocess.STDOUT,timeout=1200)
        registros=json.loads((RAIZ/'resultados_3d.json').read_text())
        registros[nome].append({'tentativa':1,'codigo':p.returncode,
            'sucesso':p.returncode==0 and (destino/'geracao_1.json').exists(),
            'segundos':time.time()-inicio,'motivo':'Revisão visual: piso gerado ou espessura excessiva na primeira malha.'})
        (RAIZ/'resultados_3d.json').write_text(json.dumps(registros,indent=2,ensure_ascii=False))
        print('PECA_3D_TERMINADA',nome,'segunda_tentativa',p.returncode,flush=True)
    (RAIZ/'repeticoes_ok').write_text(str(time.time()))
