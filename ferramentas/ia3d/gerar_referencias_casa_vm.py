"""Referências FLUX da casa na VM. Preserva cada imagem e retoma arquivos existentes."""
import argparse
import json
import os
from pathlib import Path
import time


def executar(saida):
    saida.mkdir(parents=True, exist_ok=True)
    os.environ['IA3D_RAIZ'] = str(saida)
    import torch
    from PIL import Image, ImageDraw, ImageFont
    from gerar_imagens import carregar_pipeline, conferir_pesos, MODELO, FONTE, REVISAO
    cfg = json.loads(Path(__file__).with_name('casa.json').read_text())
    conferir_pesos()
    inicio = time.monotonic()
    pipeline = carregar_pipeline()
    relatorio = {'modelo': MODELO, 'fonte': FONTE, 'revisao': REVISAO,
                 'carga_segundos': round(time.monotonic() - inicio, 2), 'pecas': {}}
    fonte = ImageFont.truetype('/usr/share/fonts/truetype/dejavu/DejaVuSans.ttf', 16)
    for peca in cfg['pecas']:
        nome = peca['nome']
        pasta = saida / nome
        pasta.mkdir(exist_ok=True)
        tokens = len(pipeline.tokenizer.encode(peca['prompt']))
        if tokens > pipeline.tokenizer.model_max_length:
            raise ValueError(f'Prompt {nome} tem {tokens} tokens CLIP; encurte para 77.')
        relatorio['pecas'][nome] = {'configuracao': peca, 'tokens_clip': tokens, 'candidatas': []}
        painel = Image.new('RGB', (1152, 420), 'white')
        desenho = ImageDraw.Draw(painel)
        for i, seed in enumerate(peca['seeds']):
            arquivo = pasta / f'{seed}.png'
            t = time.monotonic()
            existia = arquivo.exists()
            torch.cuda.reset_peak_memory_stats()
            if not existia:
                pipeline(prompt=peca['prompt'], width=768, height=768, guidance_scale=0,
                         num_inference_steps=4, max_sequence_length=256,
                         generator=torch.Generator('cpu').manual_seed(seed)).images[0].save(arquivo)
            torch.cuda.synchronize()
            registro = {'seed': seed, 'arquivo': str(arquivo.relative_to(saida)),
                        'reutilizada': existia, 'segundos': round(time.monotonic() - t, 2),
                        'pico_alocado_GiB': round(torch.cuda.max_memory_allocated() / 1024**3, 3)}
            relatorio['pecas'][nome]['candidatas'].append(registro)
            with Image.open(arquivo) as img:
                painel.paste(img.resize((384, 384)), (i * 384, 36))
            desenho.text((i * 384 + 8, 8), f'{i + 1} | {seed}', font=fonte, fill='black')
            (saida / 'flux.json').write_text(json.dumps(relatorio, indent=2, ensure_ascii=False))
            print('CANDIDATA_OK', nome, registro, flush=True)
        painel.save(pasta / 'candidatas.png')
        print('PECA_OK', nome, flush=True)
    relatorio['total_segundos_sem_carga'] = round(time.monotonic() - inicio - relatorio['carga_segundos'], 2)
    (saida / 'flux.json').write_text(json.dumps(relatorio, indent=2, ensure_ascii=False))
    print('LOTE_OK', saida, flush=True)


if __name__ == '__main__':
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--saida', type=Path, required=True)
    args = parser.parse_args()
    executar(args.saida.expanduser().resolve())
