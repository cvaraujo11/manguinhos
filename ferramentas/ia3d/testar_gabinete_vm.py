"""Gera três referências FLUX na VM; não altera modelos do jogo.

~/ia3d-env/bin/python ferramentas/ia3d/testar_gabinete_vm.py --saida PASTA
"""
import argparse
from datetime import datetime, timezone
from importlib.metadata import version
import json
import os
from pathlib import Path
import subprocess
import threading
import time


def executar(saida):
    saida.mkdir(parents=True, exist_ok=True)
    os.environ['IA3D_RAIZ'] = str(saida)
    import torch
    from PIL import Image, ImageDraw, ImageFont
    from gerar_imagens import carregar_pipeline, conferir_pesos, MODELO, FONTE, REVISAO

    cfg = json.loads(Path(__file__).with_name('gabinete_vm.json').read_text())
    manifesto = {
        'inicio_utc': datetime.now(timezone.utc).isoformat(),
        'configuracao': cfg, 'modelo': MODELO, 'fonte': FONTE, 'revisao': REVISAO,
        'licenca_modelo': 'Apache-2.0', 'status': 'iniciando',
        'versoes': {p: version(p) for p in ('torch', 'diffusers', 'transformers', 'bitsandbytes')},
        'gpu': torch.cuda.get_device_name(0), 'candidatas': [],
    }
    def registrar():
        (saida / 'manifesto.json').write_text(json.dumps(manifesto, indent=2, ensure_ascii=False))

    parar = threading.Event()
    def medir():
        with (saida / 'gpu.csv').open('w') as arquivo:
            arquivo.write('utc,index,memory_used_MiB,utilization_percent\n')
            while not parar.is_set():
                r = subprocess.run(['nvidia-smi', '--query-gpu=index,memory.used,utilization.gpu',
                                    '--format=csv,noheader,nounits'], capture_output=True, text=True, timeout=15)
                agora = datetime.now(timezone.utc).isoformat()
                for linha in r.stdout.splitlines():
                    arquivo.write(f'{agora},{linha}\n')
                arquivo.flush()
                parar.wait(1)

    monitor = threading.Thread(target=medir, daemon=True)
    monitor.start()
    inicio = time.monotonic()
    registrar()
    try:
        conferir_pesos()
        manifesto['status'] = 'carregando_pesos'
        registrar()
        print('CARREGANDO_FLUX', flush=True)
        pipeline = carregar_pipeline()
        manifesto['tokens_clip'] = len(pipeline.tokenizer.encode(cfg['prompt']))
        if manifesto['tokens_clip'] > pipeline.tokenizer.model_max_length:
            raise ValueError('Encurte o prompt: ele excede o limite de tokens do CLIP.')
        manifesto['carga_segundos'] = round(time.monotonic() - inicio, 2)
        manifesto['status'] = 'gerando'
        registrar()
        for seed in cfg['seeds']:
            destino = saida / f'gabinete_{seed}.png'
            torch.cuda.reset_peak_memory_stats()
            t = time.monotonic()
            pipeline(prompt=cfg['prompt'], width=cfg['resolucao'], height=cfg['resolucao'],
                     guidance_scale=0.0, num_inference_steps=4, max_sequence_length=256,
                     generator=torch.Generator('cpu').manual_seed(seed)).images[0].save(destino)
            torch.cuda.synchronize()
            manifesto['candidatas'].append({
                'seed': seed, 'arquivo': destino.name,
                'segundos': round(time.monotonic() - t, 2),
                'pico_alocado_GiB': round(torch.cuda.max_memory_allocated() / 1024**3, 3),
                'pico_reservado_GiB': round(torch.cuda.max_memory_reserved() / 1024**3, 3),
            })
            registrar()
            print('CANDIDATA_OK', manifesto['candidatas'][-1], flush=True)

        painel = Image.new('RGB', (1536, 568), 'white')
        desenho = ImageDraw.Draw(painel)
        fonte = ImageFont.truetype('/usr/share/fonts/truetype/dejavu/DejaVuSans.ttf', 17)
        for i, r in enumerate(manifesto['candidatas']):
            desenho.text((i * 512 + 12, 12), f"{i + 1} | seed {r['seed']} | {r['segundos']} s", fill='black', font=fonte)
            with Image.open(saida / r['arquivo']) as imagem:
                painel.paste(imagem.resize((512, 512), Image.Resampling.LANCZOS), (i * 512, 56))
        painel.save(saida / 'candidatas.png')
        manifesto['status'] = 'candidatas_geradas_revisao_pendente'
    except Exception as erro:
        manifesto['status'] = 'erro'
        manifesto['erro'] = f'{type(erro).__name__}: {erro}'
        raise
    finally:
        parar.set()
        monitor.join(timeout=20)
        manifesto['total_segundos'] = round(time.monotonic() - inicio, 2)
        picos = {}
        for linha in (saida / 'gpu.csv').read_text().splitlines()[1:]:
            _, indice, memoria, _ = linha.split(',')
            picos[indice.strip()] = max(picos.get(indice.strip(), 0), int(memoria))
        manifesto['pico_vram_observado_MiB_por_gpu'] = picos
        registrar()
    print('PAINEL', saida / 'candidatas.png', flush=True)


if __name__ == '__main__':
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--saida', type=Path, required=True)
    args = parser.parse_args()
    executar(args.saida.expanduser().resolve())
