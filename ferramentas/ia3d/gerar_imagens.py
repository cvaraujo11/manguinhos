"""No ambiente isolado da VM: python gerar_imagens.py. Candidatas ficam em /content."""
from pathlib import Path
import json
import time
import hashlib
import os
import requests
import torch
from diffusers import FluxPipeline, FluxTransformer2DModel, BitsAndBytesConfig, FlowMatchEulerDiscreteScheduler
from huggingface_hub import hf_hub_download
from PIL import Image, ImageDraw

RAIZ = Path(os.environ.get('IA3D_RAIZ', '/content/ia3d'))
MODELO = 'black-forest-labs/FLUX.1-schnell'
FONTE = 'Niansuh/FLUX.1-schnell'
REVISAO = 'e69accbbbb51bd4722bc6ec9a3a2fa620e7ce7e5'


def conferir_pesos():
    RAIZ.mkdir(parents=True, exist_ok=True)
    resposta = requests.get(f'https://huggingface.co/api/models/{MODELO}?blobs=true', timeout=60)
    resposta.raise_for_status()
    original = resposta.json()
    resposta = requests.get(f'https://huggingface.co/api/models/{FONTE}/revision/{REVISAO}?blobs=true', timeout=60)
    resposta.raise_for_status()
    espelho = resposta.json()
    hashes = {x['rfilename']: x.get('lfs', {}).get('sha256') for x in original['siblings']}
    pesos = [x for x in espelho['siblings'] if x['rfilename'].endswith('.safetensors')]
    assert len(pesos) == 7
    for arquivo in pesos:
        assert arquivo['lfs']['sha256'] == hashes[arquivo['rfilename']]
    (RAIZ / 'proveniencia_flux.json').write_text(json.dumps({
        'modelo': MODELO, 'revisao_original': original['sha'], 'fonte_download': FONTE,
        'revisao_fonte': REVISAO, 'pesos': pesos,
        'motivo': 'Original exige aceite e token; cópia pública Apache 2.0 com os sete pesos idênticos por SHA-256.'
    }, indent=2, ensure_ascii=False))


def carregar_pipeline():
    # Quantização NF4 em tempo de carga dos pesos originais; não é fine-tune.
    transformador = FluxTransformer2DModel.from_pretrained(
        FONTE, revision=REVISAO, subfolder='transformer',
        quantization_config=BitsAndBytesConfig(load_in_4bit=True,
            bnb_4bit_quant_type='nf4',bnb_4bit_compute_dtype=torch.bfloat16,
            bnb_4bit_use_double_quant=True), torch_dtype=torch.bfloat16)
    # O espelho preserva o nome antigo config.json do scheduler.
    config_scheduler = json.loads(Path(hf_hub_download(FONTE,'scheduler/config.json',revision=REVISAO)).read_text())
    scheduler = FlowMatchEulerDiscreteScheduler.from_config(config_scheduler)
    pipeline = FluxPipeline.from_pretrained(
        FONTE, revision=REVISAO, transformer=transformador, scheduler=scheduler,
        torch_dtype=torch.bfloat16)
    pipeline.enable_model_cpu_offload()
    pipeline.vae.enable_tiling()
    return pipeline


def gerar():
    PECAS = json.loads(Path(os.environ.get('IA3D_PECAS', '/content/pecas.json')).read_text())
    conferir_pesos()
    pipeline=carregar_pipeline()
    registros = {}
    for indice, (nome, peca) in enumerate(PECAS.items()):
        pasta = RAIZ / nome
        pasta.mkdir(exist_ok=True)
        registros[nome] = []
        for candidata in range(3):
            seed = 17102026 + indice * 100 + candidata
            saida = pasta / f'candidata_{seed}.png'
            if not saida.exists():
                imagem = pipeline(prompt=peca['prompt'], height=768, width=768,
                                  guidance_scale=0.0, num_inference_steps=4,
                                  max_sequence_length=256,
                                  generator=torch.Generator('cpu').manual_seed(seed)).images[0]
                imagem.save(saida)
            registros[nome].append({'prompt': peca['prompt'], 'seed': seed,
                'modelo': MODELO, 'fonte': FONTE, 'revisao': REVISAO,
                'quantizacao_transformador': 'NF4 bitsandbytes', 'arquivo': str(saida)})
        painel = Image.new('RGB', (3 * 384, 414), 'white')
        desenho = ImageDraw.Draw(painel)
        for i, registro in enumerate(registros[nome]):
            painel.paste(Image.open(registro['arquivo']).resize((384,384)),(i*384,30))
            desenho.text((i*384+8,8), str(registro['seed']),fill='black')
        painel.save(pasta / 'candidatas.png')
        (RAIZ / 'candidatas.json').write_text(json.dumps(registros, ensure_ascii=False, indent=2))
        print('IMAGENS_CONCLUIDAS', nome, flush=True)
    (RAIZ / 'imagens_ok').write_text(str(time.time()))


if __name__ == '__main__':
    gerar()
