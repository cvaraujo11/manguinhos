"""Entrega compacta, fontes escolhidas e revisões efetivamente usadas na VM."""
import hashlib
import json
from pathlib import Path
import shutil
import subprocess
import tarfile

raiz=Path('/content/saida_grafica')
entradas=raiz/'entradas';entradas.mkdir(exist_ok=True)
cfg=json.loads(Path('/content/grafica.json').read_text())
shutil.copy2('/content/grafica.json',entradas/'grafica_vm.json')
for nome,c in cfg['flux'].items():
    seed=c['escolha']['seed']
    shutil.copy2(f'/content/ia3d/grafica/{nome}/{seed}.png',entradas/f'{nome}_{seed}.png')
    shutil.copy2(f'/content/ia3d/grafica/{nome}_candidatas.jpg',entradas/f'{nome}_candidatas.jpg')
for arq in Path('/content/texturas_grafica').glob('*.png'):shutil.copy2(arq,entradas/arq.name)
for arq in [Path('/content/ia3d/grafica/flux.json'),Path('/content/ia3d/proveniencia_flux.json'),
    Path('/content/ia3d/resultados_3d.json'),Path('/content/ia3d/escolhas.json'),
    Path('/content/laboratorio_preparacao.json'),Path('/content/preparar_laboratorio_vm.log')]:
    if arq.exists():shutil.copy2(arq,entradas/arq.name)
for arq in Path('/content/ia3d/cadeira_balcao').glob('geracao_*.json'):
    shutil.copy2(arq,entradas/f'cadeira_balcao_{arq.name}')
arq=Path('/content/ia3d/cadeira_balcao/tentativas.json')
if arq.exists():shutil.copy2(arq,entradas/'tentativas_banqueta.json')
ambiente={'blender_sha256':hashlib.sha256(Path('/content/blender/blender').read_bytes()).hexdigest()}
fontes=list(Path('/content').glob('*grafica*.py'))+[Path('/content')/n for n in [
    'laboratorio_blender.py','moveis_blender.py','moveis_sede_blender.py','finalizar_blender.py',
    'preparar_colab.py','preparar_laboratorio_vm.py','gerar_imagens.py','gerar_3d.py']]
ambiente['scripts_sha256']={p.name:hashlib.sha256(p.read_bytes()).hexdigest() for p in fontes if p.exists()}
ambiente['modelos_sha256']={p.name:hashlib.sha256(p.read_bytes()).hexdigest() for p in (raiz/'modelos').glob('*.glb')}
for nome,cmd in [('gpu',['nvidia-smi','--query-gpu=name,memory.total,driver_version','--format=csv,noheader']),
    ('blender',['/content/blender/blender','--version']),('pacotes',['uv','pip','freeze','--python','/content/ia3d-env/bin/python'])]:
    ambiente[nome]=subprocess.run(cmd,capture_output=True,text=True,check=True).stdout.strip()
(entradas/'ambiente.json').write_text(json.dumps(ambiente,indent=2))
with tarfile.open('/content/grafica_entrega.tar.gz','w:gz') as t:t.add(raiz,arcname='grafica')
print('PACOTE_OK',Path('/content/grafica_entrega.tar.gz').stat().st_size,flush=True)
