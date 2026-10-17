"""No ambiente isolado da VM: texturas (2 candidatas) e imagens das peças TRELLIS (3 candidatas) de moveis_sede.json.

Sessão ia3d-sede. Saída em /content/ia3d_sede/<nome>/candidata_<seed>.png e candidatas.json.
"""
from pathlib import Path
import json
import time
import torch
from gerar_imagens import carregar_pipeline, conferir_pesos
from PIL import Image, ImageDraw

RAIZ = Path('/content/ia3d_sede')
RAIZ.mkdir(exist_ok=True)
CONFIG = json.loads(Path('/content/moveis_sede.json').read_text())


def tarefas():
    for i, (nome, t) in enumerate(CONFIG['texturas'].items()):
        yield ('tex_' + nome, t['prompt'], t['tamanho_flux'], [17103300 + i * 10 + c for c in range(2)])
    for i, (nome, p) in enumerate(CONFIG['pecas'].items()):
        if 'prompt' in p:
            yield (nome, p['prompt'], [768, 768], [17103400 + i * 100 + c for c in range(3)])


def gerar():
    conferir_pesos()
    pipeline = carregar_pipeline()
    registros = {}
    for nome, prompt, (largura, altura), seeds in tarefas():
        pasta = RAIZ / nome
        pasta.mkdir(exist_ok=True)
        registros[nome] = []
        for seed in seeds:
            saida = pasta / f'candidata_{seed}.png'
            if not saida.exists():
                pipeline(prompt=prompt, height=altura, width=largura, guidance_scale=0.0, num_inference_steps=4,
                         max_sequence_length=256, generator=torch.Generator('cpu').manual_seed(seed)).images[0].save(saida)
            registros[nome].append({'prompt': prompt, 'seed': seed, 'arquivo': str(saida), 'tamanho': [largura, altura]})
        painel = Image.new('RGB', (len(seeds) * 384, 414), 'white')
        for i, r in enumerate(registros[nome]):
            painel.paste(Image.open(r['arquivo']).resize((384, 384)), (i * 384, 30))
            ImageDraw.Draw(painel).text((i * 384 + 8, 8), str(r['seed']), fill='black')
        painel.save(pasta / 'candidatas.png')
        (RAIZ / 'candidatas.json').write_text(json.dumps(registros, ensure_ascii=False, indent=2))
        print('IMAGENS_CONCLUIDAS', nome, flush=True)
    (RAIZ / 'imagens_ok').write_text(str(time.time()))


if __name__ == '__main__':
    gerar()
