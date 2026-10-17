"""No ambiente isolado da VM: gera 3 candidatas FLUX por item de pecas_quarto.json que usa FLUX."""
from pathlib import Path
import json
import time
import torch
from gerar_imagens import carregar_pipeline, conferir_pesos, RAIZ as _R  # noqa: F401
from PIL import Image, ImageDraw

RAIZ = Path('/content/ia3d')
PECAS = {k: v for k, v in json.loads(Path('/content/pecas_quarto.json').read_text()).items()
         if v['metodo'].startswith('flux')}


def gerar():
    conferir_pesos()
    pipeline = carregar_pipeline()
    registros = {}
    for indice, (nome, peca) in enumerate(PECAS.items()):
        pasta = RAIZ / nome
        pasta.mkdir(exist_ok=True)
        largura, altura = peca.get('tamanho_flux', [768, 768])
        registros[nome] = []
        for candidata in range(3):
            seed = 17102600 + indice * 100 + candidata
            saida = pasta / f'candidata_{seed}.png'
            if not saida.exists():
                pipeline(prompt=peca['prompt'], height=altura, width=largura, guidance_scale=0.0,
                         num_inference_steps=4, max_sequence_length=256,
                         generator=torch.Generator('cpu').manual_seed(seed)).images[0].save(saida)
            registros[nome].append({'prompt': peca['prompt'], 'seed': seed, 'arquivo': str(saida),
                                    'tamanho': [largura, altura]})
        painel = Image.new('RGB', (3 * 320, 380), 'white')
        for i, registro in enumerate(registros[nome]):
            im = Image.open(registro['arquivo'])
            im.thumbnail((320, 350))
            painel.paste(im, (i * 320, 30))
            ImageDraw.Draw(painel).text((i * 320 + 8, 8), str(registro['seed']), fill='black')
        painel.save(pasta / 'candidatas.png')
        (RAIZ / 'candidatas.json').write_text(json.dumps(registros, ensure_ascii=False, indent=2))
        print('IMAGENS_CONCLUIDAS', nome, flush=True)
    (RAIZ / 'imagens_ok').write_text(str(time.time()))


if __name__ == '__main__':
    gerar()
