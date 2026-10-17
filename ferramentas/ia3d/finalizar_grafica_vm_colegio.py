"""Finalização sequencial derivada da gráfica, com logs exclusivos por peça."""
import json,subprocess,sys,time
from pathlib import Path
P=Path('/content');R=P/'saida_colegio';(R/'logs').mkdir(parents=True,exist_ok=True)
cfg=json.loads((P/'colegio.json').read_text())['pecas']
for n in sys.argv[1:] or cfg:
    t=time.time()
    with (R/'logs'/f'{n}.log').open('w') as f:
        p=subprocess.run(['/content/blender/blender','-b','--python-exit-code','1','--python','/content/construir_blender_colegio.py','--',n],stdout=f,stderr=subprocess.STDOUT,timeout=900)
    print('PECA_FINALIZADA',n,p.returncode,round(time.time()-t,2),flush=True)
    assert p.returncode==0,f'{n}: leia o log; não exportado como sucesso'
print('FINALIZACAO_OK',flush=True)
