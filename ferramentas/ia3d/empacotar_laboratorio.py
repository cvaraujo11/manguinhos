"""Pacote de entrega e proveniência, sem os pesos dos modelos ou cache."""
import json
from pathlib import Path
import shutil
import subprocess
import tarfile
import hashlib

if __name__ == '__main__':
    raiz = Path('/content/saida_laboratorio')
    entradas = raiz/'entradas'; entradas.mkdir(exist_ok=True)
    cfg = json.loads(Path('/content/laboratorio.json').read_text())
    for nome, c in cfg['flux'].items():
        seed = c['escolha']['seed']
        shutil.copy2(f'/content/ia3d/laboratorio/{nome}/{seed}.png', entradas/f'{nome}_{seed}.png')
        shutil.copy2(f'/content/ia3d/laboratorio/{nome}_candidatas.jpg', entradas/f'{nome}_candidatas.jpg')
    for n in ['flux.json']:
        shutil.copy2(Path('/content/ia3d/laboratorio')/n, entradas/n)
    for n in ['proveniencia_flux.json', 'resultados_3d.json', 'escolhas.json']:
        p = Path('/content/ia3d')/n
        if p.exists(): shutil.copy2(p, entradas/n)
    for nome, c in cfg['pecas'].items():
        for tentativa in range(2):
            p = Path('/content/ia3d')/nome/f'geracao_{tentativa}.json'
            if p.exists(): shutil.copy2(p, entradas/f'{nome}_trellis_{tentativa}.json')
    for nome in ['quadro.png', 'etiqueta.png', 'formica_cinza.png']:
        shutil.copy2(Path('/content/texturas_laboratorio')/nome, entradas/nome)
    for nome in ['laboratorio_preparacao.json', 'preparar_laboratorio_vm.log']:
        p = Path('/content')/nome
        if p.exists(): shutil.copy2(p, entradas/nome)
    ambiente = {}
    ambiente['blender_binario_sha256'] = hashlib.sha256(Path('/content/blender/blender').read_bytes()).hexdigest()
    for nome, cmd in [('gpu', ['nvidia-smi','--query-gpu=name,memory.total,driver_version','--format=csv,noheader']),
                      ('python', ['/content/ia3d-env/bin/python','--version']),
                      ('blender', ['/content/blender/blender','--version']),
                      ('pacotes', ['uv','pip','freeze','--python','/content/ia3d-env/bin/python'])]:
        r = subprocess.run(cmd, capture_output=True, text=True, check=True)
        ambiente[nome] = r.stdout.strip() if nome != 'blender' else r.stdout.splitlines()[0]
    (entradas/'ambiente.json').write_text(json.dumps(ambiente, indent=2))
    with tarfile.open('/content/laboratorio_entrega.tar.gz','w:gz') as t:
        t.add(raiz, arcname='laboratorio')
    print('PACOTE_OK', Path('/content/laboratorio_entrega.tar.gz').stat().st_size, flush=True)
