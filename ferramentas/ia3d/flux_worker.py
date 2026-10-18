"""Worker FLUX.1-schnell isolado em GPU específica (tipicamente GPU 0)."""
import argparse
import json
from pathlib import Path
import time
import torch
from diffusers import FluxPipeline, FluxTransformer2DModel, BitsAndBytesConfig, FlowMatchEulerDiscreteScheduler
from huggingface_hub import hf_hub_download

FONTE = "Niansuh/FLUX.1-schnell"
REVISAO = "e69accbbbb51bd4722bc6ec9a3a2fa620e7ce7e5"


def gerar_imagem(prompt, seed, resolucao, passos, destino):
    destino = Path(destino)
    destino.parent.mkdir(parents=True, exist_ok=True)
    t0 = time.monotonic()
    
    # Se já existir e for válido, podemos registrar e reutilizar se solicitado
    print(f"[FLUX] Carregando pipeline na GPU ({torch.cuda.get_device_name(0)})...", flush=True)
    transformador = FluxTransformer2DModel.from_pretrained(
        FONTE, revision=REVISAO, subfolder="transformer",
        quantization_config=BitsAndBytesConfig(
            load_in_4bit=True,
            bnb_4bit_quant_type="nf4",
            bnb_4bit_compute_dtype=torch.bfloat16,
            bnb_4bit_use_double_quant=True
        ),
        torch_dtype=torch.bfloat16
    )
    config_scheduler = json.loads(Path(hf_hub_download(FONTE, "scheduler/config.json", revision=REVISAO)).read_text())
    scheduler = FlowMatchEulerDiscreteScheduler.from_config(config_scheduler)
    pipeline = FluxPipeline.from_pretrained(
        FONTE, revision=REVISAO, transformer=transformador, scheduler=scheduler,
        torch_dtype=torch.bfloat16
    )
    pipeline.enable_model_cpu_offload()
    pipeline.vae.enable_tiling()
    
    t_carga = time.monotonic() - t0
    print(f"[FLUX] Pipeline pronto em {t_carga:.1f}s. Gerando com seed {seed}...", flush=True)
    
    torch.cuda.reset_peak_memory_stats()
    t_gen = time.monotonic()
    gerador = torch.Generator("cpu").manual_seed(seed)
    imagem = pipeline(
        prompt=prompt,
        width=resolucao,
        height=resolucao,
        guidance_scale=0.0,
        num_inference_steps=passos,
        max_sequence_length=256,
        generator=gerador
    ).images[0]
    torch.cuda.synchronize()
    duracao = time.monotonic() - t_gen
    
    imagem.save(destino)
    pico_vram = round(torch.cuda.max_memory_allocated() / (1024**3), 2)
    print(f"[FLUX] Imagem salva em {destino} ({duracao:.1f}s, pico {pico_vram} GiB)", flush=True)
    
    resultado = {
        "arquivo": str(destino),
        "seed": seed,
        "prompt": prompt,
        "resolucao": resolucao,
        "passos": passos,
        "tempo_carga_s": round(t_carga, 2),
        "tempo_geracao_s": round(duracao, 2),
        "pico_vram_gib": pico_vram,
        "gpu": torch.cuda.get_device_name(0)
    }
    return resultado


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description="Gerador FLUX")
    parser.add_argument("--prompt", type=str, required=True)
    parser.add_argument("--seed", type=int, required=True)
    parser.add_argument("--resolucao", type=int, default=768)
    parser.add_argument("--passos", type=int, default=4)
    parser.add_argument("--saida", type=str, required=True)
    args = parser.parse_args()
    
    res = gerar_imagem(args.prompt, args.seed, args.resolucao, args.passos, args.saida)
    print(f"RESULTADO_FLUX:{json.dumps(res)}")
