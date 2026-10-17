"""Executar com colab exec; prepara ambiente isolado e registra instalação em /content."""
from pathlib import Path
import os
import subprocess
import time
import io
import tarfile
import urllib.request

RAIZ = Path('/content')
AMBIENTE = RAIZ / 'ia3d-env'
PYTHON = str(AMBIENTE / 'bin/python')
REVISAO_TRELLIS = '442aa1e1afb9014e80681d3bf604e8d728a86ee7'
REVISAO_FLEXICUBES = '815e075a2a400d06c48d94c347674344ed6ae5c5'


def executar(argumentos, **opcoes):
    print('+', ' '.join(argumentos), flush=True)
    subprocess.run(argumentos, check=True, **opcoes)


def baixar_codigo(repositorio, revisao, destino):
    destino = Path(destino)
    destino.mkdir(parents=True, exist_ok=True)
    conteudo = urllib.request.urlopen(f'https://codeload.github.com/{repositorio}/tar.gz/{revisao}').read()
    with tarfile.open(fileobj=io.BytesIO(conteudo),mode='r:gz') as arquivo:
        for item in arquivo.getmembers():
            if not item.isfile():
                continue
            relativo = Path(*Path(item.name).parts[1:])
            caminho = (destino / relativo).resolve()
            assert caminho.is_relative_to(destino.resolve())
            caminho.parent.mkdir(parents=True,exist_ok=True)
            caminho.write_bytes(arquivo.extractfile(item).read())


def preparar():
    inicio = time.time()
    if not Path(PYTHON).exists():
        executar(['uv', 'venv', '--python', '3.11', str(AMBIENTE)])
    executar(['uv', 'pip', 'install', '--python', PYTHON, 'torch==2.6.0',
              'torchvision==0.21.0', 'xformers==0.0.29.post3',
              '--index-url', 'https://download.pytorch.org/whl/cu124'])
    executar(['uv', 'pip', 'install', '--python', PYTHON,
              'numpy==1.26.4', 'transformers==4.49.0', 'diffusers==0.35.2',
              'huggingface-hub<1', 'accelerate', 'bitsandbytes', 'sentencepiece', 'protobuf',
              'pillow', 'imageio', 'imageio-ffmpeg', 'tqdm', 'easydict',
              'opencv-python-headless<4.12', 'scipy', 'ninja', 'rembg==2.0.65',
              'onnxruntime', 'trimesh', 'open3d', 'xatlas', 'pyvista',
              'pymeshfix==0.17.0', 'igraph', 'spconv-cu120', 'plyfile',
              'git+https://github.com/EasternJournalist/utils3d.git@9a4eb15e4021b67b12c460c7057d642626897ec8'])
    if not Path('/content/TRELLIS').exists():
        baixar_codigo('microsoft/TRELLIS',REVISAO_TRELLIS,'/content/TRELLIS')
        baixar_codigo('MaxtirError/FlexiCubes',REVISAO_FLEXICUBES,
                      '/content/TRELLIS/trellis/representations/mesh/flexicubes')
    executar(['uv', 'pip', 'install', '--python', PYTHON, 'kaolin==0.18.0',
              '-f', 'https://nvidia-kaolin.s3.us-east-2.amazonaws.com/torch-2.6.0_cu124.html'])
    # Exportação própria das cores do decodificador de malha: não usa os
    # renderizadores Gaussian/Octree com restrições comerciais, nem os compila.
    (RAIZ / 'preparacao_ok').write_text(str(time.time() - inicio))


if __name__ == '__main__':
    preparar()
