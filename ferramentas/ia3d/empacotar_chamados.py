"""Empacota modelos, prévias e registros de proveniência da leva dos chamados do laboratório."""
import hashlib
import json
from pathlib import Path
import shutil
import subprocess
import tarfile

if __name__ == '__main__':
    raiz = Path('/content/saida_chamados')
    entradas = raiz / 'entradas'
    entradas.mkdir(parents=True, exist_ok=True)
    cfg = json.loads(Path('/content/chamados_lab.json').read_text())
    shutil.copy2('/content/chamados_lab.json', entradas / 'chamados_lab_vm.json')

    for nome, c in cfg.get('flux', {}).items():
        seed = c['escolha']['seed']
        p_img = Path(f'/content/ia3d/chamados_lab/{nome}/{seed}.png')
        p_cand = Path(f'/content/ia3d/chamados_lab/{nome}_candidatas.jpg')
        if p_img.exists():
            shutil.copy2(p_img, entradas / f'{nome}_{seed}.png')
        if p_cand.exists():
            shutil.copy2(p_cand, entradas / f'{nome}_candidatas.jpg')

    for arq in Path('/content/texturas_chamados').glob('*.png'):
        shutil.copy2(arq, entradas / arq.name)

    for arq in [
        Path('/content/ia3d/chamados_lab/flux.json'),
        Path('/content/ia3d/proveniencia_flux.json'),
        Path('/content/ia3d/resultados_3d.json'),
        Path('/content/ia3d/escolhas.json'),
        Path('/content/laboratorio_preparacao.json'),
        Path('/content/preparar_laboratorio_vm.log'),
    ]:
        if arq.exists():
            shutil.copy2(arq, entradas / arq.name)

    for nome in ('kit_crimpagem', 'patch_cord_enrolado'):
        pasta_3d = Path('/content/ia3d') / nome
        if pasta_3d.exists():
            for arq in pasta_3d.glob('geracao_*.json'):
                shutil.copy2(arq, entradas / f'{nome}_{arq.name}')
            for arq in pasta_3d.glob('original_*.glb'):
                shutil.copy2(arq, entradas / f'{nome}_{arq.name}')

    ambiente = {
        'blender_sha256': hashlib.sha256(Path('/content/blender/blender').read_bytes()).hexdigest(),
    }
    fontes = list(Path('/content').glob('*chamados*.py')) + [
        Path('/content') / n for n in [
            'laboratorio_blender.py', 'moveis_blender.py', 'moveis_sede_blender.py',
            'finalizar_blender.py', 'preparar_colab.py', 'preparar_laboratorio_vm.py',
            'gerar_imagens.py', 'gerar_3d.py',
        ]
    ]
    ambiente['scripts_sha256'] = {p.name: hashlib.sha256(p.read_bytes()).hexdigest() for p in fontes if p.exists()}
    ambiente['modelos_sha256'] = {p.name: hashlib.sha256(p.read_bytes()).hexdigest() for p in (raiz / 'modelos').glob('*.glb')}
    for nome, cmd in [
        ('gpu', ['nvidia-smi', '--query-gpu=name,memory.total,driver_version', '--format=csv,noheader']),
        ('blender', ['/content/blender/blender', '--version']),
        ('pacotes', ['uv', 'pip', 'freeze', '--python', '/content/ia3d-env/bin/python']),
    ]:
        ambiente[nome] = subprocess.run(cmd, capture_output=True, text=True, check=True).stdout.strip()
    (entradas / 'ambiente.json').write_text(json.dumps(ambiente, indent=2))

    with tarfile.open('/content/chamados_entrega.tar.gz', 'w:gz') as t:
        t.add(raiz, arcname='chamados_lab')
    print('PACOTE_CHAMADOS_OK', Path('/content/chamados_entrega.tar.gz').stat().st_size, flush=True)
