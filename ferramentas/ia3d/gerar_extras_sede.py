"""No ambiente isolado da VM: gera candidatas FLUX extras de extras_sede.json (segunda tentativa de uma peça)."""
from pathlib import Path
import json
import time
import torch
from gerar_imagens import carregar_pipeline, conferir_pesos
from PIL import Image, ImageDraw

RAIZ = Path('/content/ia3d_sede')
EXTRAS = json.loads(Path('/content/extras_sede.json').read_text())


def gerar():
    conferir_pesos()
    pipeline = carregar_pipeline()
    registros = {}
    for nome, e in EXTRAS.items():
        pasta = RAIZ / nome
        pasta.mkdir(exist_ok=True)
        registros[nome] = []
        for seed in e['seeds']:
            saida = pasta / f'candidata_{seed}.png'
            if not saida.exists():
                pipeline(prompt=e['prompt'], height=768, width=768, guidance_scale=0.0, num_inference_steps=4, max_sequence_length=256,
                         generator=torch.Generator('cpu').manual_seed(seed)).images[0].save(saida)
            registros[nome].append({'prompt': e['prompt'], 'seed': seed, 'arquivo': str(saida)})
        painel = Image.new('RGB', (len(e['seeds']) * 384, 414), 'white')
        for i, r in enumerate(registros[nome]):
            painel.paste(Image.open(r['arquivo']).resize((384, 384)), (i * 384, 30))
            ImageDraw.Draw(painel).text((i * 384 + 8, 8), str(r['seed']), fill='black')
        painel.save(pasta / 'candidatas.png')
        print('EXTRAS_CONCLUIDAS', nome, flush=True)
    (RAIZ / 'extras_ok').write_text(str(time.time()))
    (RAIZ / 'candidatas_extras.json').write_text(json.dumps(registros, ensure_ascii=False, indent=2))


if __name__ == '__main__':
    gerar()
