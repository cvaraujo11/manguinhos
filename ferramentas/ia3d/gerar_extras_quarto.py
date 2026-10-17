"""Candidatas FLUX extras para segundas tentativas de peças que o TRELLIS errou. Roda na VM."""
from pathlib import Path
import json
import torch
from gerar_imagens import carregar_pipeline, conferir_pesos

RAIZ = Path('/content/ia3d')
EXTRAS = json.loads(Path('/content/extras_quarto.json').read_text())

if __name__ == '__main__':
    conferir_pesos()
    pipeline = carregar_pipeline()
    for nome, e in EXTRAS.items():
        (RAIZ / nome).mkdir(exist_ok=True)
        for seed in e['seeds']:
            saida = RAIZ / nome / f'candidata_{seed}.png'
            if not saida.exists():
                pipeline(prompt=e['prompt'], height=768, width=768, guidance_scale=0.0, num_inference_steps=4,
                         max_sequence_length=256, generator=torch.Generator('cpu').manual_seed(seed)).images[0].save(saida)
            print('EXTRA', nome, seed, flush=True)
    (RAIZ / 'extras_ok').write_text('ok')
