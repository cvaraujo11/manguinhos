"""Consolida os dados locais de auditoria_visual.sh sem misturar perfis ou rodadas."""
import csv
import json
import math
import re
import sys
from datetime import datetime, timedelta
from hashlib import sha256
from pathlib import Path
from statistics import median

LOCAIS = ("Quarto", "Casa", "Grafica", "Laboratorio", "Telecentro")


def linhas(arquivo):
    with arquivo.open(encoding="utf-8") as dados:
        return list(csv.DictReader(dados))


def gravar(arquivo, registros):
    with arquivo.open("w", encoding="utf-8", newline="") as saida:
        tabela = csv.DictWriter(saida, fieldnames=registros[0])
        tabela.writeheader()
        tabela.writerows(registros)


def medir(pasta):
    log = (pasta / "medir.log").read_text()
    if "ERROR:" in log or f"FIM {pasta.name}" not in log:
        raise ValueError(f"Percurso incompleto em {pasta}")
    inicios = re.findall(r"^VOLTA [0-3] (\S+)$", log, re.M)
    if len(inicios) != 4:
        raise ValueError(f"Esperado aquecimento e três voltas em {pasta}")
    memoria = linhas(pasta / "memoria.csv")
    for volta, instante in enumerate(inicios[1:], 1):
        inicio = datetime.fromisoformat(instante)
        fim = inicio + timedelta(seconds=60)
        amostras = [m for m in memoria if inicio <= datetime.fromisoformat(m["utc"]) < fim and m["rss_kib"]]
        if not amostras:
            raise ValueError(f"Faltam dados de memória em {pasta}, volta {volta}")
        if len(amostras) < 55:
            print(f"Amostragem externa parcial em {pasta.name}, volta {volta}, {len(amostras)} leituras")
        quadros = linhas(pasta / f"volta{volta}.csv")
        tempos = sorted(int(q["quadro_us"]) for q in quadros)
        if sum(tempos) < 60_000_000 or sum(tempos) != int(quadros[-1]["tempo_us"]):
            raise ValueError(f"Intervalos inválidos em {pasta}, volta {volta}")
        yield dict(local=pasta.name, volta=volta, quadros=len(tempos),
                   fps=len(tempos)*1e6/sum(tempos),
                   p95_ms=tempos[math.ceil(.95*len(tempos))-1]/1000,
                   p99_ms=tempos[math.ceil(.99*len(tempos))-1]/1000,
                   max_ms=tempos[-1]/1000, picos=sum(t > 33300 for t in tempos),
                   chamadas_max=max(int(q["draw_calls"]) for q in quadros),
                   video_godot_mib=max(int(q["video_bytes"]) for q in quadros)/2**20,
                   amostras_externas=len(amostras),
                   rss_mib=max(int(m["rss_kib"]) for m in amostras)/1024,
                   vram_global_mib=max(int(m["vram_global_bytes"]) for m in amostras)/2**20)


def inventario(base):
    dados = json.loads(Path("docs/INVENTARIO_3D.json").read_text())
    modelos = {m["recurso_godot"]: m for m in dados["modelos"]}
    uso = {local: json.loads((base / local / "instancias.json").read_text()) for local in LOCAIS}
    disco = {"res://"+str(p.relative_to("game")): p for p in Path("game/assets/modelos").rglob("*.glb")}
    for recurso in sorted(set(modelos).union(disco, *uso.values())):
        arquivo = disco.get(recurso)
        digest = sha256(arquivo.read_bytes()).hexdigest() if arquivo else ""
        estado = "ausente" if not arquivo else "novo" if recurso not in modelos else (
            "confere" if digest == modelos[recurso]["sha256"] else "alterado")
        yield dict(recurso=recurso, estado=estado, sha256=digest,
                   **{local: instancias.get(recurso, 0) for local, instancias in uso.items()})


def main(base):
    voltas = [v for local in LOCAIS for v in medir(base / local)]
    gravar(base / "metricas.csv", voltas)
    for local in LOCAIS:
        grupo = [v for v in voltas if v["local"] == local]
        fps, p95 = (median(v[k] for v in grupo) for k in ("fps", "p95_ms"))
        print(local, f"{fps:.2f} FPS, P95 {p95:.3f} ms", "OK" if fps >= 60 and p95 <= 16.7 else "REVER")
    if all((base / local / "instancias.json").exists() for local in LOCAIS):
        registros = list(inventario(base))
        if any(not any(r[local] for r in registros) for local in LOCAIS):
            raise ValueError("Cena sem GLB identificado. Verificar a coleta.")
        gravar(base / "inventario.csv", registros)


if __name__ == "__main__":
    main(Path(sys.argv[1]))
