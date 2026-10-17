"""Reconstrói e finaliza a banqueta. No máximo duas chamadas TRELLIS, inclusive erros."""
import json
from pathlib import Path
import shutil
import subprocess
import sys
import time

raiz=Path('/content/ia3d');pasta=raiz/'cadeira_balcao';pasta.mkdir(exist_ok=True)
arquivo=Path('/content/grafica.json');cfg=json.loads(arquivo.read_text())
escolha=cfg['flux']['cadeira_balcao']['escolha']
fonte=Path(f'/content/ia3d/grafica/cadeira_balcao/{escolha["seed"]}.png')
shutil.copy2(fonte,pasta/'entrada.png')
escolhas={'cadeira_balcao':dict(arquivo=str(pasta/'entrada.png'),seed=escolha['seed'],
    prompt=cfg['flux']['cadeira_balcao']['prompt'])}
(raiz/'escolhas.json').write_text(json.dumps(escolhas,indent=2,ensure_ascii=False))
arq=pasta/'tentativas.json'
tentativas=json.loads(arq.read_text()) if arq.exists() else []
entrada=None
if '--procedural' not in sys.argv:
    for i in ([1] if '--repetir' in sys.argv else [0,1]):
        assert not any(t['tentativa']==i for t in tentativas), 'Não repetir tentativa já consumida'
        registro={'tentativa':i,'inicio':time.time()};tentativas.append(registro)
        arq.write_text(json.dumps(tentativas,indent=2))
        with (pasta/f'tentativa_{i}.log').open('w') as log:
            try:
                r=subprocess.run(['/content/ia3d-env/bin/python','-u','/content/gerar_3d.py','cadeira_balcao',
                    '--tentativa',str(i)],stdout=log,stderr=subprocess.STDOUT,timeout=1200)
                registro['codigo']=r.returncode
            except subprocess.TimeoutExpired:registro['codigo']=124
        registro['segundos']=time.time()-registro['inicio'];arq.write_text(json.dumps(tentativas,indent=2))
        if registro['codigo']==0 and (pasta/f'original_{i}.glb').exists():
            entrada=str(pasta/f'original_{i}.glb');break
peca=cfg['pecas']['cadeira_balcao']
peca['entrada_trellis']=entrada;peca['giro_blender']=0
peca['metodo']='FLUX → TRELLIS (assento) + estrutura procedural' if entrada else 'procedural, reserva após TRELLIS'
peca['tentativas_trellis']=tentativas
arquivo.write_text(json.dumps(cfg,indent=2,ensure_ascii=False))
subprocess.run(['/usr/local/bin/python','-u','/content/finalizar_grafica_vm.py','cadeira_balcao'],check=True)
if arq.exists() and Path('/content/saida_grafica/entradas').exists():
    shutil.copy2(arq,Path('/content/saida_grafica/entradas/tentativas_banqueta.json'))
print('BANQUETA_OK',entrada,flush=True)
