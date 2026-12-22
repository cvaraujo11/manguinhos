#!/usr/bin/env python3
"""Painel local ultraleve do repositório Manguinhos (v1).

Biblioteca padrão do Python 3 apenas (zero pip, zero npm, zero banco de dados).
Escaneia automaticamente cenas (.tscn), scripts (.cs), plantas (planta.json),
modelos (.glb), licenças, auditoria M5.4 e portas MCP.

Uso:
    python3 ferramentas/painel_manguinhos.py
    python3 ferramentas/painel_manguinhos.py --porta 8787
    python3 ferramentas/painel_manguinhos.py --uma-vez
"""

from __future__ import annotations

import argparse
import csv
import hashlib
import http.server
import json
import re
import socket
import statistics
import sys
import threading
import time
from collections import Counter, defaultdict
from datetime import datetime
from pathlib import Path
from urllib.parse import parse_qs, urlparse

ROOT = Path(__file__).resolve().parents[1]
GAME_DIR = ROOT / "game"
MODEL_DIR = GAME_DIR / "assets" / "modelos"
CENAS_DIR = GAME_DIR / "cenas"
INV_JSON = ROOT / "docs" / "INVENTARIO_3D.json"
M54_MD = ROOT / "docs" / "QOL" / "M5.4.md"
REF_DIR = ROOT / "builds" / "M5.4" / "01-referencia"
NOTA_FILE = ROOT / "builds" / "painel_notas.json"
MAPA_HTML = ROOT / "Manguinhos — Fluxo Blender, GLB, Godot e C#.html"

# Mapeamento cena -> scripts responsáveis pelo que nasce em execução
SCRIPTS_POR_CENA: dict[str, list[str]] = {
    "Quarto": [
        "game/scripts/Quarto.cs",
        "game/scripts/MontagemQuarto.cs",
        "game/scripts/QuartoEquipamentos.cs",
        "game/scripts/CaboRede.cs",
        "game/scripts/Tutorial.cs",
    ],
    "Casa": [
        "game/scripts/lugares/Casa.cs",
        "game/scripts/lugares/CasaCozinhaSala.cs",
        "game/scripts/lugares/CasaBanheiroServico.cs",
    ],
    "Grafica": ["game/scripts/lugares/Grafica.cs"],
    "Laboratorio": ["game/scripts/lugares/Laboratorio.cs"],
    "Telecentro": ["game/scripts/lugares/Telecentro.cs"],
}

PLANTA_POR_CENA: dict[str, str] = {
    "Quarto": "docs/quarto/planta.json",
    "Casa": "docs/casa/planta.json",
    "Grafica": "docs/grafica/planta.json",
    "Laboratorio": "docs/laboratorio/planta.json",
    "Telecentro": "docs/telecentro/planta.json",
}

_HASH_CACHE: dict[str, tuple[int, int, str]] = {}
_CACHE_LOCK = threading.Lock()


def sha256_cached(path: Path) -> str:
    st = path.stat()
    key = str(path)
    with _CACHE_LOCK:
        hit = _HASH_CACHE.get(key)
        if hit and hit[0] == st.st_mtime_ns and hit[1] == st.st_size:
            return hit[2]
    h = hashlib.sha256()
    with path.open("rb") as f:
        for chunk in iter(lambda: f.read(1 << 20), b""):
            h.update(chunk)
    digest = h.hexdigest()
    with _CACHE_LOCK:
        _HASH_CACHE[key] = (st.st_mtime_ns, st.st_size, digest)
    return digest


def porta_aberta(porta: int, host: str = "127.0.0.1", timeout: float = 0.12) -> bool:
    try:
        with socket.create_connection((host, porta), timeout=timeout):
            return True
    except OSError:
        return False


def ler_consts_cs(texto: str) -> dict[str, str]:
    consts: dict[str, str] = {}
    for _ in range(3):
        for m in re.finditer(r'const\s+string\s+(\w+)\s*=\s*"([^"]+)"\s*;', texto):
            consts[m.group(1)] = m.group(2)
        for m in re.finditer(r'const\s+string\s+(\w+)\s*=\s*(\w+)\s*\+\s*"([^"]+)"\s*;', texto):
            if m.group(2) in consts:
                consts[m.group(1)] = consts[m.group(2)] + m.group(3)
    return consts


def extrair_glbs_cs(path: Path) -> list[str]:
    if not path.exists():
        return []
    texto = path.read_text(encoding="utf-8", errors="ignore")
    consts = ler_consts_cs(texto)
    achados: set[str] = set()

    # 1. Caminhos literais res://assets/modelos/...glb
    for m in re.finditer(r'res://assets/modelos/[A-Za-z0-9_/\-]+\.glb', texto):
        achados.add(m.group(0))

    # 2. Chamadas Modelo(pai, "sub/peca", ...)
    for m in re.finditer(r'\bModelo\s*\([^,]+,\s*"([A-Za-z0-9_/\-]+)"', texto):
        achados.add(f"res://assets/modelos/ia/{m.group(1)}.glb")

    # 3. Concatenações com constantes: Const + "nome.glb" ou Const + "nome"
    for var, pref in consts.items():
        if not pref.startswith("res://assets/modelos/"):
            continue
        pat = re.compile(rf'\b{re.escape(var)}\s*\+\s*"([A-Za-z0-9_/\-]+\.glb)"')
        for m in pat.finditer(texto):
            achados.add(pref + m.group(1))
    return sorted(achados)


def extrair_interacoes_cs(path: Path) -> list[str]:
    if not path.exists():
        return []
    texto = path.read_text(encoding="utf-8", errors="ignore")
    ids: set[str] = set()
    for m in re.finditer(r'SetMeta\("interacao",\s*"([^"]+)"\)', texto):
        ids.add(m.group(1))
    for m in re.finditer(r'\bAlvo\s*\([^,]+,\s*"[^"]+",\s*"([^"]+)"', texto):
        ids.add(m.group(1))
    # braços de switch em TextoDoAlvo / Interagir
    for m in re.finditer(r'TextoDoAlvo\s*=\s*(?:alvo\s*=>\s*alvo\s*switch|[^;]+;)', texto):
        bloco = texto[m.start():m.start() + 1800]
        for k in re.finditer(r'^\s*"([a-z0-9_:]+)"\s*=>', bloco, re.M):
            ids.add(k.group(1))
    for m in re.finditer(r'string\??\s+TextoDoAlvo\([^)]*\)\s*=>\s*alvo\s*switch\s*\{([^}]+)\}', texto, re.S):
        for k in re.finditer(r'"([a-z0-9_:]+)"(?:\s+or\s+"([a-z0-9_:]+)")*', m.group(1)):
            for g in re.findall(r'"([a-z0-9_:]+)"', k.group(0)):
                ids.add(g)
    for m in re.finditer(r'SetMeta\("interacao",\s*"([a-z0-9_:]+)"\s*\+', texto):
        ids.add(m.group(1) + "*")
    return sorted(ids)


def parse_tscn(path: Path) -> dict:
    texto = path.read_text(encoding="utf-8", errors="ignore")
    glbs = re.findall(r'path="(res://assets/modelos/[^"]+\.glb)"', texto)
    nos = re.findall(r'^\[node name="([^"]+)"(?: type="([^"]+)")?', texto, re.M)
    return {
        "arquivo": str(path.relative_to(ROOT)),
        "nos_total": len(nos),
        "glbs": sorted(set(glbs)),
        "glbs_ocorrencias": len(glbs),
    }


def ler_licencas() -> dict[str, str]:
    mapa: dict[str, str] = {}
    for p in MODEL_DIR.rglob("LICENCAS*.md"):
        pasta = str(p.parent.relative_to(MODEL_DIR))
        if pasta == ".":
            pasta = ""
        mapa[pasta] = str(p.relative_to(ROOT))
    # pastas sem LICENCAS próprio herdam da pasta mãe se existir
    for p in MODEL_DIR.rglob("CREDITOS*.md"):
        pasta = str(p.parent.relative_to(MODEL_DIR))
        mapa.setdefault(pasta, str(p.relative_to(ROOT)))
    return mapa


def licenca_para_grupo(grupo: str, lic_map: dict[str, str]) -> str | None:
    partes = grupo.split("/") if grupo else []
    for i in range(len(partes), -1, -1):
        chave = "/".join(partes[:i])
        if chave in lic_map:
            return lic_map[chave]
    return None


def ler_auditoria_m541() -> tuple[dict[str, dict[str, int]], dict[str, dict]]:
    inv_runtime: dict[str, dict[str, int]] = defaultdict(dict)
    inv_csv = REF_DIR / "inventario.csv"
    if inv_csv.exists():
        with inv_csv.open(encoding="utf-8", newline="") as f:
            for r in csv.DictReader(f):
                rec = r["recurso"]
                for cena in ("Quarto", "Casa", "Grafica", "Laboratorio", "Telecentro"):
                    v = int(r.get(cena, 0) or 0)
                    if v > 0:
                        inv_runtime[cena][rec] = v

    metricas: dict[str, dict] = {}
    met_csv = REF_DIR / "metricas.csv"
    if met_csv.exists():
        grupos: dict[str, list[dict]] = defaultdict(list)
        with met_csv.open(encoding="utf-8", newline="") as f:
            for r in csv.DictReader(f):
                grupos[r["local"]].append(r)
        for cena, rows in grupos.items():
            metricas[cena] = {
                "fps_mediano": round(statistics.median(float(x["fps"]) for x in rows), 1),
                "p95_mediano_ms": round(statistics.median(float(x["p95_ms"]) for x in rows), 2),
                "chamadas_max": max(int(x["chamadas_max"]) for x in rows),
                "video_mib": round(max(float(x["video_godot_mib"]) for x in rows), 0),
                "picos_total": sum(int(x["picos"]) for x in rows),
            }
    return inv_runtime, metricas


def ler_etapas_m54() -> list[dict]:
    if not M54_MD.exists():
        return []
    texto = M54_MD.read_text(encoding="utf-8", errors="ignore")
    etapas = []
    partes = re.split(r'^## (M5\.4\.\d+)\s*—\s*(.+)$', texto, flags=re.M)
    for i in range(1, len(partes), 3):
        cod, titulo, corpo = partes[i], partes[i + 1].strip(), partes[i + 2]
        # cortar antes do próximo "---" ou seção "## "
        corpo = re.split(r'^## ', corpo, flags=re.M)[0]
        feitos = len(re.findall(r'^- \[x\]', corpo, flags=re.M))
        abertos = len(re.findall(r'^- \[ \]', corpo, flags=re.M))
        # Telecentro/Casa/Grafica/Lab usam tabela com [ ] / [x]
        if feitos + abertos == 0:
            feitos = len(re.findall(r'^\|\s*\[x\]', corpo, flags=re.M))
            abertos = len(re.findall(r'^\|\s*\[ \]', corpo, flags=re.M))
        etapas.append({
            "codigo": cod,
            "titulo": titulo,
            "feitos": feitos,
            "total": feitos + abertos,
            "concluida": (feitos + abertos) > 0 and abertos == 0,
        })
    return etapas


def ler_nota() -> dict:
    if NOTA_FILE.exists():
        try:
            return json.loads(NOTA_FILE.read_text(encoding="utf-8"))
        except Exception:
            pass
    return {"texto": "", "atualizado_em": None}


def salvar_nota(texto: str) -> dict:
    NOTA_FILE.parent.mkdir(parents=True, exist_ok=True)
    dados = {"texto": texto[:4000], "atualizado_em": datetime.now().strftime("%d/%m/%Y %H:%M")}
    NOTA_FILE.write_text(json.dumps(dados, ensure_ascii=False, indent=2), encoding="utf-8")
    return dados


def escanear_repositorio() -> dict:
    t0 = time.perf_counter()

    # 1. Catálogo histórico docs/INVENTARIO_3D.json
    catalogo: dict[str, dict] = {}
    if INV_JSON.exists():
        inv_raw = json.loads(INV_JSON.read_text(encoding="utf-8"))
        for m in inv_raw.get("modelos", []):
            catalogo[m["recurso_godot"]] = m

    # 2. Auditoria M5.4.1 (se existir localmente)
    inv_runtime, metricas = ler_auditoria_m541()

    # 3. Licenças
    lic_map = ler_licencas()

    # 4. Todos os GLBs em disco
    modelos_disco: list[dict] = []
    por_grupo: Counter[str] = Counter()
    alertas: list[dict] = []

    for p in sorted(MODEL_DIR.rglob("*.glb")):
        rel_model = p.relative_to(MODEL_DIR)
        grupo = str(rel_model.parent) if str(rel_model.parent) != "." else ""
        rec = f"res://assets/modelos/{rel_model.as_posix()}"
        sha = sha256_cached(p)
        size = p.stat().st_size
        cat = catalogo.get(rec)
        if cat is None:
            status_cat = "fora_catalogo"
        elif cat.get("sha256") != sha:
            status_cat = "hash_alterado"
        else:
            status_cat = "ok"
        lic = licenca_para_grupo(grupo, lic_map)
        por_grupo[grupo or "(raiz)"] += 1
        modelos_disco.append({
            "recurso": rec,
            "nome": p.stem,
            "grupo": grupo or "(raiz)",
            "kib": round(size / 1024, 1),
            "sha256_curto": sha[:10],
            "status_catalogo": status_cat,
            "licenca": lic,
            "usos_auditoria": sum(inv_runtime[c].get(rec, 0) for c in inv_runtime),
            "cenas_estaticas": [],
        })

    by_rec = {m["recurso"]: m for m in modelos_disco}

    # 5. Cenas (.tscn + .cs + planta.json + auditoria)
    cenas: list[dict] = []
    pocs = [str(p.relative_to(ROOT)) for p in sorted((CENAS_DIR / "poc").glob("*.tscn"))] if (CENAS_DIR / "poc").exists() else []

    for tscn_path in sorted(CENAS_DIR.glob("*.tscn")):
        nome = tscn_path.stem
        info_tscn = parse_tscn(tscn_path)
        glbs_cs: set[str] = set()
        interacoes: set[str] = set()
        scripts = SCRIPTS_POR_CENA.get(nome, [])
        for sp in scripts:
            full = ROOT / sp
            glbs_cs.update(extrair_glbs_cs(full))
            interacoes.update(extrair_interacoes_cs(full))

        planta_info = None
        planta_rel = PLANTA_POR_CENA.get(nome)
        divergencias_cena: list[str] = []
        if planta_rel and (ROOT / planta_rel).exists():
            pl = json.loads((ROOT / planta_rel).read_text(encoding="utf-8"))
            ed = pl.get("edificio", {})
            pecas_pl = pl.get("pecas", [])
            planta_info = {
                "arquivo": planta_rel,
                "largura_m": ed.get("largura_m"),
                "profundidade_m": ed.get("profundidade_m"),
                "pe_direito_m": ed.get("pe_direito_m"),
                "area_m2": ed.get("area_bruta_m2"),
                "pecas": len(pecas_pl),
            }
            # Conferir GLBs listados na planta vs usados em execução/auditoria
            runtime_set = set(inv_runtime.get(nome, {}).keys())
            static_set = set(info_tscn["glbs"]) | glbs_cs
            for pc in pecas_pl:
                rec = pc.get("recurso_godot")
                if not rec:
                    continue
                if rec not in static_set and (not runtime_set or rec not in runtime_set):
                    divergencias_cena.append(f"Planta lista {Path(rec).name} ({pc.get('id')}), mas não foi detectado na cena.")

        # Consolidar móveis/peças da cena (união de tscn + cs + planta + auditoria)
        rt_map = inv_runtime.get(nome, {})
        todos_glbs = sorted(set(info_tscn["glbs"]) | glbs_cs | set(rt_map.keys()))
        pecas_lista = []
        for rec in todos_glbs:
            if rec in by_rec:
                by_rec[rec]["cenas_estaticas"].append(nome)
            origens = []
            if rec in info_tscn["glbs"]:
                origens.append("tscn")
            if rec in glbs_cs:
                origens.append("cs")
            if rec in rt_map:
                origens.append(f"runtime:{rt_map[rec]}")
            pecas_lista.append({
                "recurso": rec,
                "nome": Path(rec).stem,
                "grupo": by_rec[rec]["grupo"] if rec in by_rec else rec.replace("res://assets/modelos/", "").rsplit("/", 1)[0],
                "origens": origens,
                "qtd_runtime": rt_map.get(rec, 0),
                "status_catalogo": by_rec[rec]["status_catalogo"] if rec in by_rec else "ausente_disco",
            })

        cenas.append({
            "nome": nome,
            "arquivo_tscn": info_tscn["arquivo"],
            "nos_tscn": info_tscn["nos_total"],
            "glbs_tscn": len(info_tscn["glbs"]),
            "glbs_cs": len(glbs_cs),
            "glbs_runtime_unicos": len(rt_map),
            "glbs_runtime_total": sum(rt_map.values()),
            "glbs_total_unicos": len(pecas_lista),
            "pecas": pecas_lista,
            "interacoes": sorted(interacoes),
            "scripts": scripts,
            "planta": planta_info,
            "divergencias": divergencias_cena,
            "metricas": metricas.get(nome),
        })

    # 6. Alertas globais
    alterados = [m for m in modelos_disco if m["status_catalogo"] == "hash_alterado"]
    fora_cat = [m for m in modelos_disco if m["status_catalogo"] == "fora_catalogo"]
    sem_lic = [m for m in modelos_disco if not m["licenca"] and not m["grupo"].startswith("kenney")]
    sem_uso = [m for m in modelos_disco if m["usos_auditoria"] == 0 and not m["cenas_estaticas"]]

    for m in alterados:
        alertas.append({"nivel": "aviso", "tipo": "hash_alterado", "texto": f"{m['nome']}.glb difere do hash em INVENTARIO_3D.json", "detalhe": m["recurso"]})
    if fora_cat:
        grupos_fc = Counter(m["grupo"] for m in fora_cat)
        resumo = ", ".join(f"{g} ({n})" for g, n in grupos_fc.most_common(4))
        alertas.append({"nivel": "info", "tipo": "fora_catalogo", "texto": f"{len(fora_cat)} GLBs fora de INVENTARIO_3D.json", "detalhe": resumo})
    if sem_lic:
        grupos_sl = Counter(m["grupo"] for m in sem_lic)
        resumo = ", ".join(f"{g} ({n})" for g, n in grupos_sl.most_common(4))
        alertas.append({"nivel": "aviso", "tipo": "sem_licenca", "texto": f"{len(sem_lic)} GLBs sem LICENCAS.md na pasta", "detalhe": resumo})
    for c in cenas:
        for d in c["divergencias"]:
            alertas.append({"nivel": "info", "tipo": "divergencia_planta", "texto": f"{c['nome']}: {d}", "detalhe": c["planta"]["arquivo"] if c["planta"] else ""})

    # 7. MCPs
    mcps = {
        "blender_9876": porta_aberta(9876),
        "godot_8642": porta_aberta(8642),
        "godot_9500": porta_aberta(9500),
    }

    # 8. Plantas extras sem .tscn principal (ex: guanabara_jr, rua_manguinhos)
    plantas_extras = []
    for p in sorted((ROOT / "docs").glob("*/planta.json")):
        rel = str(p.relative_to(ROOT))
        if rel not in PLANTA_POR_CENA.values():
            pl = json.loads(p.read_text(encoding="utf-8"))
            plantas_extras.append({
                "arquivo": rel,
                "nome": pl.get("nome", p.parent.name),
                "pecas": len(pl.get("pecas", [])),
            })

    dur_ms = round((time.perf_counter() - t0) * 1000, 1)
    return {
        "gerado_em": datetime.now().strftime("%d/%m/%Y %H:%M:%S"),
        "duracao_scan_ms": dur_ms,
        "resumo": {
            "cenas_principais": len(cenas),
            "cenas_poc": len(pocs),
            "glbs_disco": len(modelos_disco),
            "glbs_catalogo_ok": sum(1 for m in modelos_disco if m["status_catalogo"] == "ok"),
            "glbs_fora_catalogo": len(fora_cat),
            "glbs_hash_alterado": len(alterados),
            "glbs_sem_uso": len(sem_uso),
            "glbs_sem_licenca": len(sem_lic),
            "alertas": len(alertas),
        },
        "mcps": mcps,
        "cenas": cenas,
        "pocs": pocs,
        "plantas_extras": plantas_extras,
        "por_grupo": [{"grupo": g, "qtd": n} for g, n in sorted(por_grupo.items())],
        "modelos": modelos_disco,
        "alertas": alertas,
        "etapas_m54": ler_etapas_m54(),
        "nota": ler_nota(),
    }


DASHBOARD_HTML = r"""<!DOCTYPE html>
<html lang="pt-BR">
<head>
<meta charset="UTF-8">
<meta name="viewport" content="width=device-width, initial-scale=1.0">
<title>Manguinhos · Painel do Projeto</title>
<style>
  :root {
    --bg: #FAF8F4; --surface: #FFFFFF; --soft: #F2EFE9; --ink: #182026;
    --ink2: #43505C; --mute: #64727E; --line: #DDD8CE;
    --teal: #0F766E; --teal-bg: #EAF5F3;
    --amber: #A87308; --amber-bg: #FCF6E8;
    --terra: #B85A3A; --terra-bg: #FBF1EC;
    --blue: #1D4ED8; --blue-bg: #EEF3FD;
    --ok: #15803D; --bad: #B91C1C;
    --r: 12px;
  }
  html[data-theme="dark"] {
    --bg: #14171A; --surface: #1D2126; --soft: #252A30; --ink: #ECE8DF;
    --ink2: #B9C1C9; --mute: #8D97A2; --line: #303740;
    --teal: #52C4B8; --teal-bg: #162826;
    --amber: #E5B44A; --amber-bg: #292318;
    --terra: #E28868; --terra-bg: #2B201C;
    --blue: #7AA7FF; --blue-bg: #192233;
    --ok: #4ADE80; --bad: #F87171;
  }
  *{box-sizing:border-box}
  body{margin:0;background:var(--bg);color:var(--ink);font:15px/1.5 system-ui,-apple-system,"Segoe UI",sans-serif;padding-bottom:64px}
  code,.mono{font-family:ui-monospace,"Adwaita Mono","JetBrains Mono",monospace}
  header{position:sticky;top:0;z-index:30;background:color-mix(in srgb,var(--bg) 93%,transparent);backdrop-filter:blur(8px);border-bottom:1px solid var(--line)}
  .h-in{max-width:1120px;margin:0 auto;padding:10px 20px;display:flex;flex-wrap:wrap;align-items:center;justify-content:space-between;gap:10px}
  .brand{font-weight:800;font-size:16px;display:flex;align-items:center;gap:8px}
  .brand span{color:var(--terra)}
  .tabs{display:flex;flex-wrap:wrap;gap:6px}
  .tab,.btn{border:1px solid var(--line);background:var(--surface);color:var(--ink2);padding:6px 12px;border-radius:8px;font-size:13px;font-weight:600;cursor:pointer;text-decoration:none}
  .tab.active{background:var(--ink);color:var(--bg);border-color:var(--ink)}
  .btn:hover,.tab:hover{color:var(--ink);border-color:var(--ink2)}
  main{max-width:1120px;margin:0 auto;padding:24px 20px 0}
  .status-bar{display:flex;flex-wrap:wrap;align-items:center;gap:8px 14px;font-size:12.5px;color:var(--mute);margin-bottom:18px}
  .pill{display:inline-flex;align-items:center;gap:6px;padding:3px 10px;border-radius:999px;background:var(--surface);border:1px solid var(--line);color:var(--ink2);font-weight:600}
  .dot{width:8px;height:8px;border-radius:50%;background:var(--mute)}
  .dot.on{background:var(--ok)} .dot.off{background:var(--bad)}
  .kpis{display:grid;grid-template-columns:repeat(5,minmax(0,1fr));gap:10px;margin-bottom:20px}
  .kpi{background:var(--surface);border:1px solid var(--line);border-radius:var(--r);padding:14px 16px}
  .kpi .v{font-size:26px;font-weight:800;line-height:1.1}
  .kpi .l{font-size:12px;color:var(--mute);margin-top:4px;font-weight:600}
  .kpi.warn .v{color:var(--amber)}
  .view{display:none} .view.active{display:block}
  .scene-grid{display:grid;grid-template-columns:repeat(auto-fit,minmax(310px,1fr));gap:12px}
  .card{background:var(--surface);border:1px solid var(--line);border-radius:var(--r);padding:16px}
  .card h3{margin:0 0 4px;font-size:18px;display:flex;justify-content:space-between;align-items:center;gap:8px}
  .sub{font-size:12.5px;color:var(--mute);margin:0 0 12px}
  .stats-row{display:flex;flex-wrap:wrap;gap:6px;margin-bottom:12px}
  .tag{font-size:12px;font-weight:600;padding:3px 8px;border-radius:6px;background:var(--soft);color:var(--ink2)}
  .tag.ok{background:var(--teal-bg);color:var(--teal)}
  .tag.warn{background:var(--amber-bg);color:var(--amber)}
  .tag.terra{background:var(--terra-bg);color:var(--terra)}
  .tag.blue{background:var(--blue-bg);color:var(--blue)}
  .meter{height:6px;background:var(--soft);border-radius:999px;overflow:hidden;margin:6px 0}
  .meter > div{height:100%;background:var(--teal)}
  .search{width:100%;max-width:420px;padding:9px 12px;border-radius:9px;border:1px solid var(--line);background:var(--surface);color:var(--ink);font-size:14px}
  .toolbar{display:flex;flex-wrap:wrap;gap:8px;align-items:center;margin-bottom:14px}
  table{width:100%;border-collapse:collapse;font-size:13.5px}
  th,td{text-align:left;padding:9px 10px 9px 0;border-bottom:1px solid var(--line);vertical-align:top}
  th{font-size:11.5px;text-transform:uppercase;letter-spacing:.05em;color:var(--mute)}
  .detail-box{margin-top:16px;background:var(--surface);border:1px solid var(--line);border-left:5px solid var(--teal);border-radius:var(--r);padding:18px}
  .chips{display:flex;flex-wrap:wrap;gap:6px}
  .nota-box textarea{width:100%;min-height:92px;border-radius:9px;border:1px solid var(--line);background:var(--bg);color:var(--ink);padding:10px 12px;font:inherit;resize:vertical}
  .alert-item{padding:12px 14px;border-radius:10px;border:1px solid var(--line);background:var(--surface);margin-bottom:8px;border-left:4px solid var(--amber)}
  .alert-item.info{border-left-color:var(--blue)}
  .m54-row{display:flex;align-items:center;gap:12px;padding:9px 0;border-bottom:1px solid var(--line)}
  .m54-row .cod{font-weight:800;min-width:66px;color:var(--teal)}
  .m54-row .bar{flex:0 0 110px}
  @media (max-width:860px){.kpis{grid-template-columns:repeat(2,minmax(0,1fr))}}
</style>
</head>
<body>
<header>
  <div class="h-in">
    <div class="brand">Manguinhos <span>· Painel v1</span></div>
    <nav class="tabs" role="tablist">
      <button class="tab active" data-tab="visao">Cenas</button>
      <button class="tab" data-tab="modelos">GLBs</button>
      <button class="tab" data-tab="interacoes">Interações</button>
      <button class="tab" data-tab="alertas">Alertas</button>
      <a class="tab" href="/mapa" target="_blank">Mapa rápido ↗</a>
    </nav>
    <div style="display:flex;gap:6px">
      <button class="btn" id="btnScan">Reescanear</button>
      <button class="btn" id="btnTheme">Escuro</button>
    </div>
  </div>
</header>

<main>
  <div class="status-bar" id="statusBar">Carregando...</div>
  <div class="kpis" id="kpis"></div>

  <!-- ABA 1: CENAS -->
  <section class="view active" id="v-visao">
    <div class="scene-grid" id="sceneGrid"></div>
    <div id="sceneDetail"></div>

    <div class="card nota-box" style="margin-top:18px">
      <div style="display:flex;justify-content:space-between;align-items:center;gap:8px;margin-bottom:8px;flex-wrap:wrap">
        <strong>Onde parei (salvo em <code>builds/painel_notas.json</code>)</strong>
        <span class="sub" id="notaMeta" style="margin:0"></span>
      </div>
      <textarea id="notaTxt" placeholder="Anote em 1 linha o que falta fazer antes de pausar..."></textarea>
      <div style="margin-top:8px;display:flex;justify-content:flex-end">
        <button class="btn" id="btnSalvarNota">Salvar nota</button>
      </div>
    </div>

    <div class="card" style="margin-top:14px">
      <strong>Progresso M5.4 (lido de <code>docs/QOL/M5.4.md</code>)</strong>
      <div id="m54List" style="margin-top:8px"></div>
    </div>
  </section>

  <!-- ABA 2: MODELOS GLB -->
  <section class="view" id="v-modelos">
    <div class="toolbar">
      <input class="search" id="buscaGlb" placeholder="Filtrar por nome, grupo ou cena...">
      <select class="btn" id="filtroStatus">
        <option value="todos">Todos os status</option>
        <option value="ok">No catálogo</option>
        <option value="fora_catalogo">Fora do catálogo</option>
        <option value="hash_alterado">Hash alterado</option>
        <option value="sem_uso">Sem uso detectado</option>
        <option value="sem_licenca">Sem licença</option>
      </select>
      <span class="sub" id="glbCount" style="margin:0"></span>
    </div>
    <div class="card" style="overflow-x:auto">
      <table>
        <thead><tr><th>Modelo</th><th>Grupo</th><th>Tam.</th><th>Status</th><th>Cenas / usos</th><th>Licença</th></tr></thead>
        <tbody id="glbBody"></tbody>
      </table>
    </div>
  </section>

  <!-- ABA 3: INTERAÇÕES -->
  <section class="view" id="v-interacoes">
    <p class="sub">Alvos detectados automaticamente por regex em <code>game/scripts/**/*.cs</code> (<code>SetMeta("interacao", ...)</code>, <code>Alvo(...)</code> e <code>TextoDoAlvo</code>).</p>
    <div class="scene-grid" id="intGrid"></div>
  </section>

  <!-- ABA 4: ALERTAS -->
  <section class="view" id="v-alertas">
    <div id="alertList"></div>
    <div class="card" style="margin-top:14px">
      <strong>Plantas extras (ainda sem <code>.tscn</code> principal) & PoCs</strong>
      <div id="extrasBox" style="margin-top:8px;font-size:13.5px;color:var(--ink2)"></div>
    </div>
  </section>
</main>

<script>
let DATA = null;
let cenaSel = "Quarto";

async function carregar(forcar = false) {
  const res = await fetch(forcar ? "/api/dados?forcar=1" : "/api/dados");
  DATA = await res.json();
  renderAll();
}

function renderAll() {
  const r = DATA.resumo;
  const m = DATA.mcps;
  document.getElementById("statusBar").innerHTML = `
    <span>Escaneado em <strong>${DATA.gerado_em}</strong> (${DATA.duracao_scan_ms} ms)</span>
    <span class="pill"><span class="dot ${m.blender_9876 ? "on" : "off"}"></span>Blender :9876</span>
    <span class="pill"><span class="dot ${m.godot_8642 && m.godot_9500 ? "on" : "off"}"></span>Godot :8642/9500</span>
  `;
  document.getElementById("kpis").innerHTML = `
    <div class="kpi"><div class="v">${r.cenas_principais}</div><div class="l">Cenas (+${r.cenas_poc} PoCs)</div></div>
    <div class="kpi"><div class="v">${r.glbs_disco}</div><div class="l">GLBs em disco</div></div>
    <div class="kpi"><div class="v">${r.glbs_catalogo_ok}</div><div class="l">No catálogo (hash OK)</div></div>
    <div class="kpi ${r.glbs_sem_uso > 0 ? "warn" : ""}"><div class="v">${r.glbs_sem_uso}</div><div class="l">Sem uso detectado</div></div>
    <div class="kpi ${r.alertas > 0 ? "warn" : ""}"><div class="v">${r.alertas}</div><div class="l">Alertas</div></div>
  `;

  // Cenas
  document.getElementById("sceneGrid").innerHTML = DATA.cenas.map(c => {
    const fps = c.metricas ? `${c.metricas.fps_mediano} FPS` : "sem medição";
    const pl = c.planta ? `${c.planta.largura_m}×${c.planta.profundidade_m} m` : "—";
    const sel = c.nome === cenaSel ? 'style="border-color:var(--teal);border-width:2px"' : "";
    return `
      <div class="card" ${sel} data-cena="${c.nome}" style="cursor:pointer">
        <h3>${c.nome} <span class="tag ${c.metricas ? "ok" : ""}">${fps}</span></h3>
        <p class="sub">${c.arquivo_tscn} · planta ${pl}</p>
        <div class="stats-row">
          <span class="tag blue">${c.glbs_total_unicos} peças únicas</span>
          <span class="tag">${c.glbs_tscn} no .tscn</span>
          <span class="tag">${c.glbs_cs} via C#</span>
          <span class="tag terra">${c.interacoes.length} interações</span>
        </div>
        ${c.divergencias.length ? `<div class="tag warn">${c.divergencias.length} divergência(s) com planta</div>` : `<div class="sub" style="margin:0">Clique para ver os móveis e peças</div>`}
      </div>
    `;
  }).join("");
  document.querySelectorAll("[data-cena]").forEach(el => {
    el.addEventListener("click", () => { cenaSel = el.dataset.cena; renderCenaDetalhe(); renderAll(); });
  });
  renderCenaDetalhe();

  // M5.4
  document.getElementById("m54List").innerHTML = DATA.etapas_m54.map(e => {
    const pct = e.total ? Math.round((e.feitos / e.total) * 100) : 0;
    return `<div class="m54-row">
      <span class="cod mono">${e.codigo}</span>
      <span style="flex:1">${e.titulo}</span>
      <div class="meter bar"><div style="width:${pct}%"></div></div>
      <span class="sub mono" style="margin:0;min-width:46px;text-align:right">${e.feitos}/${e.total}</span>
    </div>`;
  }).join("");

  // Nota
  const notaTxt = document.getElementById("notaTxt");
  if (document.activeElement !== notaTxt) notaTxt.value = DATA.nota.texto || "";
  document.getElementById("notaMeta").textContent = DATA.nota.atualizado_em ? `Último salvo: ${DATA.nota.atualizado_em}` : "Sem nota ainda";

  // Modelos
  renderModelos();

  // Interações
  document.getElementById("intGrid").innerHTML = DATA.cenas.map(c => `
    <div class="card">
      <h3>${c.nome} <span class="tag terra">${c.interacoes.length}</span></h3>
      <p class="sub">${c.scripts.join(" · ") || "—"}</p>
      <div class="chips">${c.interacoes.length ? c.interacoes.map(i => `<span class="tag mono">${i}</span>`).join("") : '<span class="sub">Nenhuma meta detectada</span>'}</div>
    </div>
  `).join("");

  // Alertas
  document.getElementById("alertList").innerHTML = DATA.alertas.length
    ? DATA.alertas.map(a => `<div class="alert-item ${a.nivel === "info" ? "info" : ""}"><strong>${a.texto}</strong><div class="sub mono" style="margin:2px 0 0">${a.detalhe || ""}</div></div>`).join("")
    : `<div class="card">Nenhum alerta detectado.</div>`;

  document.getElementById("extrasBox").innerHTML = `
    <div><strong>Plantas sem cena principal:</strong> ${DATA.plantas_extras.map(p => `${p.nome} (${p.pecas} peças)`).join(" · ") || "nenhuma"}</div>
    <div style="margin-top:6px"><strong>PoCs em <code>game/cenas/poc/</code>:</strong> ${DATA.pocs.map(p => `<code>${p}</code>`).join(" · ") || "nenhuma"}</div>
  `;
}

function renderCenaDetalhe() {
  const c = DATA.cenas.find(x => x.nome === cenaSel) || DATA.cenas[0];
  if (!c) return;
  const met = c.metricas
    ? `FPS mediano <strong>${c.metricas.fps_mediano}</strong> · P95 <strong>${c.metricas.p95_mediano_ms} ms</strong> · máx. chamadas <strong>${c.metricas.chamadas_max}</strong> · vídeo Godot <strong>${c.metricas.video_mib} MiB</strong> · picos >33 ms: <strong>${c.metricas.picos_total}</strong>`
    : "Sem medição local registrada em builds/M5.4/01-referencia/metricas.csv";
  document.getElementById("sceneDetail").innerHTML = `
    <div class="detail-box">
      <div style="display:flex;justify-content:space-between;flex-wrap:wrap;gap:8px;margin-bottom:8px">
        <h3 style="margin:0">${c.nome} — ${c.glbs_total_unicos} peças/móveis únicos (${c.glbs_runtime_total} ocorrências na auditoria)</h3>
        <span class="tag blue">${c.nos_tscn} nós no .tscn</span>
      </div>
      <div class="sub">${met}</div>
      ${c.divergencias.length ? `<div style="margin-bottom:10px">${c.divergencias.map(d => `<div class="tag warn" style="display:block;margin-bottom:4px">⚠ ${d}</div>`).join("")}</div>` : ""}
      <div style="overflow-x:auto">
        <table>
          <thead><tr><th>Peça</th><th>Grupo</th><th>Origem</th><th>Status catálogo</th></tr></thead>
          <tbody>
            ${c.pecas.map(p => `<tr>
              <td><strong>${p.nome}</strong></td>
              <td class="mono">${p.grupo}</td>
              <td>${p.origens.map(o => `<span class="tag">${o}</span>`).join(" ")}</td>
              <td><span class="tag ${p.status_catalogo === "ok" ? "ok" : "warn"}">${p.status_catalogo}</span></td>
            </tr>`).join("")}
          </tbody>
        </table>
      </div>
    </div>
  `;
}

function renderModelos() {
  const q = document.getElementById("buscaGlb").value.trim().toLowerCase();
  const st = document.getElementById("filtroStatus").value;
  const rows = DATA.modelos.filter(m => {
    if (st === "sem_uso" && (m.usos_auditoria > 0 || m.cenas_estaticas.length > 0)) return false;
    else if (st === "sem_licenca" && m.licenca) return false;
    else if (["ok","fora_catalogo","hash_alterado"].includes(st) && m.status_catalogo !== st) return false;
    if (!q) return true;
    return `${m.nome} ${m.grupo} ${m.cenas_estaticas.join(" ")}`.toLowerCase().includes(q);
  });
  document.getElementById("glbCount").textContent = `${rows.length} de ${DATA.modelos.length} exibidos`;
  document.getElementById("glbBody").innerHTML = rows.map(m => `<tr>
    <td><strong>${m.nome}</strong><div class="sub mono" style="margin:0">${m.sha256_curto}</div></td>
    <td class="mono">${m.grupo}</td>
    <td>${m.kib} KiB</td>
    <td><span class="tag ${m.status_catalogo === "ok" ? "ok" : "warn"}">${m.status_catalogo}</span></td>
    <td>${m.cenas_estaticas.join(", ") || "—"} ${m.usos_auditoria ? `<span class="tag blue">×${m.usos_auditoria}</span>` : ""}</td>
    <td class="mono" style="font-size:12px">${m.licenca ? m.licenca.replace("game/assets/modelos/","") : '<span class="tag warn">sem arquivo</span>'}</td>
  </tr>`).join("");
}

// Abas e controles
document.querySelectorAll("button.tab[data-tab]").forEach(btn => {
  btn.addEventListener("click", () => {
    document.querySelectorAll("button.tab[data-tab]").forEach(b => b.classList.remove("active"));
    document.querySelectorAll(".view").forEach(v => v.classList.remove("active"));
    btn.classList.add("active");
    document.getElementById("v-" + btn.dataset.tab).classList.add("active");
  });
});
document.getElementById("buscaGlb").addEventListener("input", renderModelos);
document.getElementById("filtroStatus").addEventListener("change", renderModelos);
document.getElementById("btnScan").addEventListener("click", () => carregar(true));
document.getElementById("btnSalvarNota").addEventListener("click", async () => {
  const txt = document.getElementById("notaTxt").value;
  const res = await fetch("/api/nota", { method:"POST", headers:{"Content-Type":"application/json"}, body: JSON.stringify({ texto: txt }) });
  const nota = await res.json();
  DATA.nota = nota;
  document.getElementById("notaMeta").textContent = `Salvo: ${nota.atualizado_em}`;
});
const btnTheme = document.getElementById("btnTheme");
function setTheme(t){
  document.documentElement.setAttribute("data-theme", t);
  btnTheme.textContent = t === "dark" ? "Claro" : "Escuro";
  try { localStorage.setItem("manguinhos_painel_theme", t); } catch {}
}
setTheme((()=>{ try{return localStorage.getItem("manguinhos_painel_theme")}catch{return null} })() || "light");
btnTheme.addEventListener("click", () => setTheme(document.documentElement.getAttribute("data-theme") === "dark" ? "light" : "dark"));

carregar();
</script>
</body>
</html>
"""


class Handler(http.server.BaseHTTPRequestHandler):
    def log_message(self, format, *args):
        return  # terminal limpo

    def _send(self, code: int, body: bytes, ctype: str):
        self.send_response(code)
        self.send_header("Content-Type", ctype)
        self.send_header("Content-Length", str(len(body)))
        self.send_header("Cache-Control", "no-store")
        self.end_headers()
        self.wfile.write(body)

    def do_GET(self):
        parsed = urlparse(self.path)
        if parsed.path in ("/", "/index.html"):
            return self._send(200, DASHBOARD_HTML.encode("utf-8"), "text/html; charset=utf-8")
        if parsed.path == "/mapa" and MAPA_HTML.exists():
            return self._send(200, MAPA_HTML.read_bytes(), "text/html; charset=utf-8")
        if parsed.path == "/api/dados":
            payload = escanear_repositorio()
            return self._send(200, json.dumps(payload, ensure_ascii=False).encode("utf-8"), "application/json; charset=utf-8")
        if parsed.path == "/api/nota":
            return self._send(200, json.dumps(ler_nota(), ensure_ascii=False).encode("utf-8"), "application/json; charset=utf-8")
        return self._send(404, b"Nao encontrado", "text/plain; charset=utf-8")

    def do_POST(self):
        if self.path == "/api/nota":
            length = int(self.headers.get("Content-Length", "0") or 0)
            raw = self.rfile.read(length) if length else b"{}"
            try:
                body = json.loads(raw.decode("utf-8"))
                nota = salvar_nota(str(body.get("texto", "")))
                return self._send(200, json.dumps(nota, ensure_ascii=False).encode("utf-8"), "application/json; charset=utf-8")
            except Exception as e:
                return self._send(400, json.dumps({"erro": str(e)}).encode("utf-8"), "application/json; charset=utf-8")
        return self._send(404, b"Nao encontrado", "text/plain; charset=utf-8")


def main():
    ap = argparse.ArgumentParser(description="Painel local ultraleve do Manguinhos (v1)")
    ap.add_argument("--host", default="127.0.0.1")
    ap.add_argument("--porta", type=int, default=8787)
    ap.add_argument("--uma-vez", action="store_true", help="Escaneia, imprime resumo e sai")
    args = ap.parse_args()

    if args.uma_vez:
        d = escanear_repositorio()
        print(json.dumps({
            "duracao_scan_ms": d["duracao_scan_ms"],
            "resumo": d["resumo"],
            "mcps": d["mcps"],
            "cenas": [{k: c[k] for k in ("nome", "glbs_total_unicos", "glbs_tscn", "glbs_cs", "glbs_runtime_unicos", "interacoes", "divergencias")} for c in d["cenas"]],
            "alertas": d["alertas"],
        }, ensure_ascii=False, indent=2))
        return

    srv = http.server.ThreadingHTTPServer((args.host, args.porta), Handler)
    print(f"Manguinhos Painel v1 rodando em http://{args.host}:{args.porta}")
    print("Ctrl+C para encerrar.")
    try:
        srv.serve_forever()
    except KeyboardInterrupt:
        print("\nEncerrado.")


if __name__ == "__main__":
    main()
