"""Runner do pipeline de geração 3D (FLUX + TRELLIS + Blender) com 2x NVIDIA L40S.

Alocação:
  GPU 0: FLUX.1-schnell (geração 2D das imagens de referência)
  GPU 1: TRELLIS (reconstrução 3D de malha e texturas)
  CPU/Blender: normalização, decimação, escala métrica e exportação glTF/GLB
"""
import argparse
from datetime import datetime, timezone
import json
import os
from pathlib import Path
import subprocess
import sys
import threading
import time

REPO = Path(__file__).resolve().parents[2]
PYTHON_ENV = Path("/home/desktopuser/ia3d-env/bin/python")
BLENDER_BIN = Path("/usr/local/bin/blender")
STAGING_DIR = Path("/home/desktopuser/.local/share/manguinhos/ia3d/lote_prioritario")

MODELOS_PRIORITARIOS = [
    {
        "nome": "geladeira_branca_suburbio",
        "grupo": "casa",
        "destino": REPO / "game/assets/modelos/ia/casa/geladeira_branca_suburbio.glb",
        "prompt": "White one door refrigerator with small freezer door on top, few colorful magnetic letters and postcards on door, slight dents, off-white yellowed tone. Brazilian modest kitchen, front three-quarter view, isolated on white background. No text, no logos.",
        "seed": 18110001,
        "dimensoes_lap": [0.60, 1.55, 0.65],
        "faces": 5500,
        "imagem_existente": REPO / "ferramentas/ia3d/entradas/casa/geladeira_branca_suburbio/18110001.png"
    },
    {
        "nome": "fogao_4bocas_botijao",
        "grupo": "casa",
        "destino": REPO / "game/assets/modelos/ia/casa/fogao_4bocas_botijao.glb",
        "prompt": "White enamel four burner gas stove beside one small gas cylinder covered in cream crochet fabric, two distinct appliances. Black burner grates, oven window. Brazilian modest kitchen, front three-quarter view, entire objects on white background. No logos, no lettering.",
        "seed": 18110011,
        "dimensoes_lap": [1.05, 0.90, 0.62],
        "faces": 6000,
        "imagem_existente": REPO / "ferramentas/ia3d/entradas/casa/fogao_4bocas_botijao/18110011.png"
    },
    {
        "nome": "chuveiro_eletrico_tradicional",
        "grupo": "casa",
        "destino": REPO / "game/assets/modelos/ia/casa/chuveiro_eletrico_tradicional.glb",
        "prompt": "Single traditional white plastic electric shower head with circular spray plate, short wall pipe, visible insulated wires with black tape at connection, small hose. Brazilian modest bathroom, isolated product on white background, three-quarter view. No logos, no text.",
        "seed": 18110041,
        "dimensoes_lap": [0.32, 0.48, 0.40],
        "faces": 3500,
        "imagem_existente": REPO / "ferramentas/ia3d/entradas/casa/chuveiro_eletrico_tradicional/18110041.png"
    },
    {
        "nome": "bancada_redes_esd",
        "grupo": "sede",
        "destino": REPO / "game/assets/modelos/ia/sede/bancada_redes_esd.glb",
        "prompt": "A sturdy industrial electronic repair workbench with blue anti-static ESD mat on top, gray steel frame legs, rear vertical strut with upper shelf holding network test equipment, power strip, clean diffuse studio lighting, plain pure white background, realistic worn object, entire workbench visible and centered with generous margins, front three-quarter view, no text, no lettering, no logo.",
        "seed": 17105001,
        "dimensoes_lap": [1.80, 1.45, 0.75],
        "faces": 6500,
        "imagem_existente": None
    },
    {
        "nome": "rack_homologacao",
        "grupo": "sede",
        "destino": REPO / "game/assets/modelos/ia/sede/rack_homologacao.glb",
        "prompt": "A tall 19-inch black metal server rack enclosure for network homologation, open front showing mounted switches, patch panels with colorful patch cables, rack servers, PDU power strip, ventilation mesh sides, caster wheels, plain pure white background, diffuse studio lighting, realistic datacenter object, entire rack visible and centered with generous margins, front three-quarter view, no text, no lettering, no logo.",
        "seed": 17105101,
        "dimensoes_lap": [0.60, 1.60, 0.80],
        "faces": 7000,
        "imagem_existente": None
    }
]


def iniciar_monitor_vram(log_csv, parar_evento):
    with log_csv.open("w") as f:
        f.write("timestamp,gpu_index,mem_used_mib,gpu_util_pct\n")
        while not parar_evento.is_set():
            try:
                r = subprocess.run(
                    ["nvidia-smi", "--query-gpu=index,memory.used,utilization.gpu", "--format=csv,noheader,nounits"],
                    capture_output=True, text=True, timeout=5
                )
                agora = datetime.now(timezone.utc).isoformat()
                for linha in r.stdout.splitlines():
                    if linha.strip():
                        f.write(f"{agora},{linha.strip()}\n")
                f.flush()
            except Exception:
                pass
            parar_evento.wait(1.0)


def executar_flux_gpu0(item, pasta_item, forcar=False):
    nome = item["nome"]
    seed = item["seed"]
    caminho_imagem = pasta_item / f"{nome}_{seed}.png"
    if not forcar and item.get("imagem_existente") and Path(item["imagem_existente"]).exists():
        print(f"[{nome}] Usando imagem de referência prévia: {item['imagem_existente']}", flush=True)
        import shutil
        shutil.copy2(item["imagem_existente"], caminho_imagem)
        return {"arquivo": str(caminho_imagem), "origem": "reutilizada", "tempo_s": 0.0}
    
    if not forcar and caminho_imagem.exists():
        print(f"[{nome}] Imagem de referência já existe: {caminho_imagem}", flush=True)
        return {"arquivo": str(caminho_imagem), "origem": "cache", "tempo_s": 0.0}
        
    print(f"[{nome}] Gerando referência com FLUX na GPU 0 (seed {seed})...", flush=True)
    env = os.environ.copy()
    env["CUDA_VISIBLE_DEVICES"] = "0"
    
    cmd = [
        str(PYTHON_ENV),
        str(REPO / "ferramentas/ia3d/flux_worker.py"),
        "--prompt", item["prompt"],
        "--seed", str(seed),
        "--resolucao", "768",
        "--passos", "4",
        "--saida", str(caminho_imagem)
    ]
    t0 = time.monotonic()
    r = subprocess.run(cmd, env=env, capture_output=True, text=True, check=True)
    duracao = time.monotonic() - t0
    
    dados = {}
    for linha in r.stdout.splitlines():
        if linha.startswith("RESULTADO_FLUX:"):
            dados = json.loads(linha[len("RESULTADO_FLUX:"):])
            break
    dados["tempo_s"] = round(duracao, 2)
    return dados


def executar_trellis_gpu1(item, pasta_item, imagem_caminho, forcar=False):
    nome = item["nome"]
    caminho_raw_glb = pasta_item / f"{nome}_trellis_raw.glb"
    if not forcar and caminho_raw_glb.exists():
        print(f"[{nome}] Reconstrução TRELLIS já existe: {caminho_raw_glb}", flush=True)
        return {"arquivo": str(caminho_raw_glb), "origem": "cache", "tempo_s": 0.0}
        
    print(f"[{nome}] Reconstruindo malha com TRELLIS na GPU 1...", flush=True)
    env = os.environ.copy()
    env["CUDA_VISIBLE_DEVICES"] = "1"
    env["ATTN_BACKEND"] = "xformers"
    env["SPCONV_ALGO"] = "native"
    env["TRELLIS_RAIZ"] = "/home/desktopuser/TRELLIS"
    
    cmd = [
        str(PYTHON_ENV),
        str(REPO / "ferramentas/ia3d/trellis_worker.py"),
        "--imagem", str(imagem_caminho),
        "--saida", str(caminho_raw_glb),
        "--seed", "81000"
    ]
    t0 = time.monotonic()
    r = subprocess.run(cmd, env=env, capture_output=True, text=True, check=True)
    duracao = time.monotonic() - t0
    
    dados = {}
    for linha in r.stdout.splitlines():
        if linha.startswith("RESULTADO_TRELLIS:"):
            dados = json.loads(linha[len("RESULTADO_TRELLIS:"):])
            break
    dados["tempo_s"] = round(duracao, 2)
    return dados


def executar_blender_finalizar(item, raw_glb, previas_dir):
    nome = item["nome"]
    lap = item["dimensoes_lap"]
    print(f"[{nome}] Finalizando no Blender (escala {lap}, pivot e exportação)...", flush=True)
    cmd = [
        str(BLENDER_BIN),
        "-b",
        "--python-exit-code", "1",
        "--python", str(REPO / "ferramentas/ia3d/blender_finalizar.py"),
        "--",
        "--entrada", str(raw_glb),
        "--destino", str(item["destino"]),
        "--nome", nome,
        "--dimensoes", f"{lap[0]},{lap[1]},{lap[2]}",
        "--faces", str(item["faces"]),
        "--previas-dir", str(previas_dir)
    ]
    t0 = time.monotonic()
    r = subprocess.run(cmd, capture_output=True, text=True, check=True)
    duracao = time.monotonic() - t0
    
    dados = {}
    for linha in r.stdout.splitlines():
        if linha.startswith("RESULTADO_BLENDER:"):
            dados = json.loads(linha[len("RESULTADO_BLENDER:"):])
            break
    dados["tempo_s"] = round(duracao, 2)
    return dados


def atualizar_inventario():
    print("[INVENTARIO] Atualizando docs/INVENTARIO_3D.json...", flush=True)
    cmd = [str(PYTHON_ENV), str(REPO / "ferramentas/ia3d/inventariar_3d.py")]
    r = subprocess.run(cmd, cwd=str(REPO), capture_output=True, text=True, check=True)
    print(r.stdout.strip(), flush=True)


def executar_lote(itens_alvo=None, forcar=False):
    STAGING_DIR.mkdir(parents=True, exist_ok=True)
    previas_dir = REPO / "ferramentas/ia3d/previas"
    log_csv = STAGING_DIR / "vram_monitor.csv"
    
    parar_monitor = threading.Event()
    thread_monitor = threading.Thread(target=iniciar_monitor_vram, args=(log_csv, parar_monitor), daemon=True)
    thread_monitor.start()
    
    itens = [m for m in MODELOS_PRIORITARIOS if (itens_alvo is None or m["nome"] in itens_alvo)]
    print(f"=== INICIANDO PIPELINE DE GERAÇÃO 3D ({len(itens)} modelos prioritários) ===", flush=True)
    print("GPU 0 -> FLUX.1-schnell | GPU 1 -> TRELLIS | CPU/Blender -> Normalização", flush=True)
    
    inicio_total = time.monotonic()
    relatorio = {
        "inicio_utc": datetime.now(timezone.utc).isoformat(),
        "itens": {},
        "hardware": "2x NVIDIA L40S"
    }
    
    try:
        for idx, item in enumerate(itens):
            nome = item["nome"]
            grupo = item["grupo"]
            print(f"\n--- [{idx + 1}/{len(itens)}] Processando: {nome} ({grupo}) ---", flush=True)
            pasta_item = STAGING_DIR / nome
            pasta_item.mkdir(parents=True, exist_ok=True)
            
            t_item_inicio = time.monotonic()
            
            # Etapa 1: FLUX (GPU 0)
            res_flux = executar_flux_gpu0(item, pasta_item, forcar=forcar)
            img_caminho = res_flux["arquivo"]
            
            # Etapa 2: TRELLIS (GPU 1)
            res_trellis = executar_trellis_gpu1(item, pasta_item, img_caminho, forcar=forcar)
            raw_glb = res_trellis["arquivo"]
            
            # Etapa 3: Blender (CPU/GPU)
            previas_grupo = previas_dir / grupo
            res_blender = executar_blender_finalizar(item, raw_glb, previas_grupo)
            
            duracao_item = time.monotonic() - t_item_inicio
            
            destino_glb = Path(item["destino"])
            tamanho_kb = round(destino_glb.stat().st_size / 1024, 1) if destino_glb.exists() else 0
            
            registro = {
                "nome": nome,
                "grupo": grupo,
                "destino": str(destino_glb),
                "tamanho_kb": tamanho_kb,
                "flux": res_flux,
                "trellis": res_trellis,
                "blender": res_blender,
                "duracao_total_s": round(duracao_item, 2)
            }
            relatorio["itens"][nome] = registro
            print(f"[{nome}] CONCLUÍDO com sucesso em {duracao_item:.1f}s ({tamanho_kb} KB, {res_blender.get('triangulos', 0)} triângulos)", flush=True)
            
        atualizar_inventario()
        
    finally:
        parar_monitor.set()
        thread_monitor.join(timeout=10)
        
    duracao_total = time.monotonic() - inicio_total
    relatorio["tempo_total_s"] = round(duracao_total, 2)
    relatorio["fim_utc"] = datetime.now(timezone.utc).isoformat()
    
    picos_vram = {}
    if log_csv.exists():
        for linha in log_csv.read_text().splitlines()[1:]:
            parts = linha.strip().split(",")
            if len(parts) >= 3:
                gpu_id = parts[1].strip()
                mem = int(parts[2].strip())
                picos_vram[gpu_id] = max(picos_vram.get(gpu_id, 0), mem)
    relatorio["picos_vram_mib"] = picos_vram
    
    manifesto_path = STAGING_DIR / "relatorio_lote.json"
    manifesto_path.write_text(json.dumps(relatorio, indent=2, ensure_ascii=False))
    print(f"\n=== LOTE CONCLUÍDO EM {duracao_total:.1f}s ===", flush=True)
    print(f"Picos de VRAM: GPU 0 = {picos_vram.get('0', 0)} MiB, GPU 1 = {picos_vram.get('1', 0)} MiB", flush=True)
    print(f"Relatório salvo em: {manifesto_path}", flush=True)
    return relatorio


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description="Runner de lote 3D (FLUX + TRELLIS + Blender)")
    parser.add_argument("--itens", nargs="*", help="Nomes dos itens para gerar (padrão: todos os 5 prioritários)")
    parser.add_argument("--forcar", action="store_true", help="Força nova geração ignorando caches")
    args = parser.parse_args()
    
    executar_lote(itens_alvo=args.itens, forcar=args.forcar)
