"""Empacota saídas e brutos; credenciais e estado da CLI nunca entram."""
from pathlib import Path
import tarfile,json,hashlib,subprocess
P=Path('/content')
ambiente={'blender_sha256':hashlib.sha256((P/'blender/blender').read_bytes()).hexdigest(),
    'scripts_sha256':{f.name:hashlib.sha256(f.read_bytes()).hexdigest() for f in P.glob('*colegio*.py')},
    'modelos_sha256':{f.stem:hashlib.sha256(f.read_bytes()).hexdigest() for f in (P/'saida_colegio/modelos').rglob('*.glb')}}
for n,cmd in [('gpu',['nvidia-smi','--query-gpu=name,memory.total,driver_version','--format=csv,noheader']),('blender',['/content/blender/blender','--version']),('pacotes',['uv','pip','freeze','--python','/content/ia3d-env/bin/python'])]:
    ambiente[n]=subprocess.run(cmd,check=True,capture_output=True,text=True).stdout.strip()
(P/'saida_colegio/previas/ambiente.json').write_text(json.dumps(ambiente,indent=2))
with tarfile.open(P/'colegio_entrega.tar.gz','w:gz') as tar:
    for nome in ['saida_colegio','ia3d/colegio','ia3d/proveniencia_flux.json','texturas_colegio','texturas_laboratorio','colegio_preparacao.json','preparacao_colegio_2.log','colegio.json','nomes_ficticios.json']:
        arq=P/nome
        if arq.exists():tar.add(arq,arcname=nome)
print('PACOTE_COLEGIO_OK',flush=True)
