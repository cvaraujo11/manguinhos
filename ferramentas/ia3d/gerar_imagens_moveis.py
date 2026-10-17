"""No ambiente isolado da VM: 3 candidatas FLUX por entrada de moveis_quarto_flux.json (texturas 1024 e referências TRELLIS 768)."""
from pathlib import Path
import json
import time
import torch
from gerar_imagens import carregar_pipeline, conferir_pesos
from PIL import Image, ImageDraw

RAIZ = Path('/content/ia3d')
ENTRADAS = json.loads(Path('/content/moveis_quarto_flux.json').read_text())


def gerar():
    conferir_pesos()
    pipeline = carregar_pipeline()
    registros = {}
    for indice, (nome, e) in enumerate(ENTRADAS.items()):
        pasta = RAIZ / nome
        pasta.mkdir(exist_ok=True)
        largura, altura = e['tamanho_flux']
        registros[nome] = []
        for candidata in range(3):
            seed = 17104000 + indice * 100 + candidata
            saida = pasta / f'candidata_{seed}.png'
            if not saida.exists():
                pipeline(prompt=e['prompt'], height=altura, width=largura, guidance_scale=0.0,
                         num_inference_steps=4, max_sequence_length=256,
                         generator=torch.Generator('cpu').manual_seed(seed)).images[0].save(saida)
            registros[nome].append({'prompt': e['prompt'], 'seed': seed, 'arquivo': str(saida), 'tamanho': [largura, altura]})
        painel = Image.new('RGB', (3 * 340, 370), 'white')
        for i, r in enumerate(registros[nome]):
            im = Image.open(r['arquivo']).convert('RGB')
            im.thumbnail((340, 340))
            painel.paste(im, (i * 340, 30))
            ImageDraw.Draw(painel).text((i * 340 + 8, 8), str(r['seed']), fill='black')
        painel.save(pasta / 'candidatas.png')
        (RAIZ / 'candidatas_moveis.json').write_text(json.dumps(registros, ensure_ascii=False, indent=2))
        print('IMAGENS_CONCLUIDAS', nome, flush=True)
    (RAIZ / 'imagens_moveis_ok').write_text(str(time.time()))


if __name__ == '__main__':
    gerar()
