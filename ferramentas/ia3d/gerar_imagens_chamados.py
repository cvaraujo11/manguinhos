"""FLUX da leva dos chamados do laboratório; execute no Python isolado do Colab.

Reutiliza carregamento NF4 e conferência SHA-256 da primeira leva. Desgaste
não aparece nos prompts: será acrescentado no bake Cycles.
"""
import json
from pathlib import Path
import time
import torch
from PIL import Image, ImageDraw
from gerar_imagens import carregar_pipeline, conferir_pesos, FONTE, REVISAO

RAIZ = Path('/content/ia3d/chamados_lab')


def gerar():
    RAIZ.mkdir(parents=True, exist_ok=True)
    cfg = json.loads(Path('/content/chamados_lab.json').read_text())
    conferir_pesos()
    pipeline = carregar_pipeline()
    manifesto = {}
    for nome, entrada in cfg['flux'].items():
        pasta = RAIZ / nome
        pasta.mkdir(exist_ok=True)
        registros = []
        for seed in entrada['seeds']:
            destino = pasta / f'{seed}.png'
            inicio = time.time()
            if not destino.exists():
                pipeline(
                    prompt=entrada['prompt'],
                    width=entrada['resolucao'],
                    height=entrada['resolucao'],
                    guidance_scale=0.0,
                    num_inference_steps=4,
                    max_sequence_length=256,
                    generator=torch.Generator('cpu').manual_seed(seed),
                ).images[0].save(destino)
            registros.append(dict(
                seed=seed,
                prompt=entrada['prompt'],
                fonte=FONTE,
                revisao=REVISAO,
                arquivo=str(destino),
                segundos=round(time.time() - inicio, 2),
            ))
            print('FLUX_OK', nome, seed, flush=True)
        painel = Image.new('RGB', (1152, 418), 'white')
        d = ImageDraw.Draw(painel)
        for i, r in enumerate(registros):
            painel.paste(Image.open(r['arquivo']).resize((384, 384)), (i * 384, 34))
            d.text((i * 384 + 8, 10), f'{nome} / {r["seed"]}', fill='black')
        painel.save(RAIZ / f'{nome}_candidatas.jpg', quality=92)
        manifesto[nome] = registros
        (RAIZ / 'flux.json').write_text(json.dumps(manifesto, indent=2, ensure_ascii=False))
    (RAIZ / 'flux_ok').write_text(str(time.time()))


if __name__ == '__main__':
    gerar()
