#!/usr/bin/env python3
"""Desenha a planta contratual da rua e confere sua implantação, sem rede."""

import argparse
import json
import math
from collections import Counter
from pathlib import Path

from PIL import Image, ImageDraw, ImageFont


RAIZ = Path(__file__).resolve().parents[3]
PLANTA = RAIZ / "docs/rua_manguinhos/planta.json"
MEDIDAS = {
    "rua_casa_a": (6, 6.3, 7),
    "rua_casa_b": (5, 3.6, 7),
    "rua_casa_c_comercio": (7, 6.5, 7),
    "rua_muro_modulo": (2, 1.9, .2),
    "rua_muro_modulo_b": (2, 1.9, .2),
    "rua_muro_pilar": (.3, 2.05, .3),
    "rua_portao_social": (1, 2.1, .12),
    "rua_portao_garagem": (3, 2.2, .12),
    "rua_pavimento_trecho": (8, .15, 9.6),
    "rua_pavimento_trecho_b": (8, .15, 9.6),
    "rua_poste": (.9, 9.5, 1.8),
    "rua_caixa_dagua": (1.5, 1.1, 1.5),
    "rua_arvore_calcada": (4.5, 6.5, 4.5),
    "rua_vaso_espada": (.45, .9, .45),
    "rua_touceira_mato": (.6, .35, .6),
    "rua_conteiner_lixo": (.58, 1.07, .73),
    "rua_engradados": (.7, .9, .5),
    "rua_conjunto_bar": (1.6, .9, 1.6),
    "rua_moto": (2, 1.1, .7),
    "rua_laje_kit": None,
    "rua_laje_ferros": None,
    "rua_laje_varal": None,
    "bloqueio": None,
}
TOL = 1e-5


def limites(peca):
    """AABB em XZ, incluindo a rotação do volume local."""
    largura, _, profundidade = peca["bloqueio"]["tamanho"]
    angulo = math.radians(peca["rot_y_graus"])
    meia_x = (abs(math.cos(angulo)) * largura + abs(math.sin(angulo)) * profundidade) / 2
    meia_z = (abs(math.sin(angulo)) * largura + abs(math.cos(angulo)) * profundidade) / 2
    x, _, z = peca["posicao"]
    return x - meia_x, z - meia_z, x + meia_x, z + meia_z


def contem(externo, interno):
    return (interno[0] >= externo[0] - TOL and interno[1] >= externo[1] - TOL
            and interno[2] <= externo[2] + TOL and interno[3] <= externo[3] + TOL)


def intercepta(a, b):
    return (min(a[2], b[2]) - max(a[0], b[0]) > TOL
            and min(a[3], b[3]) - max(a[1], b[1]) > TOL)


def verificar(planta):
    """Confere o contrato espacial; não substitui a revisão da cena ou dos GLB."""
    erros = []
    campos = ("versao", "unidade", "eixo_rua", "limites_jogaveis", "spawn", "sol",
              "cameras", "lotes", "pecas", "fundo", "cabos")
    for campo in campos:
        if campo not in planta:
            erros.append(f"Campo obrigatório ausente: {campo}")
    if erros:
        return erros
    if (planta["versao"], planta["unidade"], planta["eixo_rua"]) != (1, "m", "X"):
        erros.append("Esperados versão 1, unidade m e eixo X")

    lotes = {lote["id"]: lote for lote in planta["lotes"]}
    pecas = {peca["id"]: peca for peca in planta["pecas"]}
    for nome, registros in (("lotes", planta["lotes"]), ("peças", planta["pecas"]),
                            ("câmeras", planta["cameras"]), ("fundo", planta["fundo"])):
        chave = "nome" if nome == "câmeras" else "id"
        repetidos = [item for item, total in Counter(r[chave] for r in registros).items() if total > 1]
        if repetidos:
            erros.append(f"Identificadores repetidos em {nome}: {repetidos}")
    for lado in ("norte", "sul"):
        sequencia = sorted((l for l in lotes.values() if l["lado"] == lado), key=lambda l: l["x_min"])
        final = 0
        anterior = None
        for lote in sequencia:
            largura = lote["x_max"] - lote["x_min"]
            if abs(lote["x_min"] - final) > TOL:
                erros.append(f"{lote['id']}: sobreposição ou lacuna após x={final}")
            if largura <= 0 or lote["profundidade"] <= 0:
                erros.append(f"{lote['id']}: lote sem área positiva")
            if lote["casa_protagonista"]:
                if abs(largura - 9.4) > TOL:
                    erros.append(f"{lote['id']}: frente da protagonista deve medir 9,40 m")
            elif not 5 - TOL <= largura <= 8 + TOL:
                erros.append(f"{lote['id']}: frente fora da faixa 5–8 m")
            if anterior is not None and abs(anterior - largura) < TOL:
                erros.append(f"{lote['id']}: largura igual à do lote anterior")
            final, anterior = lote["x_max"], largura
        if abs(final - 80) > TOL:
            erros.append(f"Lado {lado}: lotes não fecham os 80 m")
    if any(l["lado"] not in ("norte", "sul") for l in lotes.values()):
        erros.append("Lado de lote inválido")
    if sum(l["casa_protagonista"] for l in lotes.values()) != 1:
        erros.append("Deve existir exatamente um lote da protagonista")

    pavimentos = []
    for peca in planta["pecas"]:
        identificador = peca["id"]
        obrigatorios = ("asset", "posicao", "rot_y_graus", "variante", "colisao", "camada", "bloqueio")
        if any(campo not in peca for campo in obrigatorios):
            erros.append(f"{identificador}: peça incompleta")
            continue
        asset = peca["asset"]
        if asset not in MEDIDAS:
            erros.append(f"{identificador}: asset inválido {asset}")
        if "escala" in peca or "espelhamento" in peca:
            erros.append(f"{identificador}: usar escala 1, sem espelhamento")
        if len(peca["posicao"]) != 3 or len(peca["bloqueio"]["tamanho"]) != 3:
            erros.append(f"{identificador}: posição e tamanho precisam de três números")
            continue
        valores = [*peca["posicao"], peca["rot_y_graus"], *peca["bloqueio"]["tamanho"]]
        if any(not isinstance(v, (int, float)) or not math.isfinite(v) for v in valores):
            erros.append(f"{identificador}: coordenadas não finitas ou não numéricas")
            continue
        if min(peca["bloqueio"]["tamanho"]) <= 0:
            erros.append(f"{identificador}: tamanho não positivo")
        if asset in MEDIDAS and MEDIDAS[asset] is not None:
            if any(abs(a - b) > TOL for a, b in zip(peca["bloqueio"]["tamanho"], MEDIDAS[asset])):
                erros.append(f"{identificador}: medidas diferentes do inventário")
        if peca["colisao"] not in ("caixa", "convexa", "nenhuma"):
            erros.append(f"{identificador}: tipo de colisão inválido")
        if peca["camada"] not in ("jogavel", "fundo"):
            erros.append(f"{identificador}: camada inválida")
        caixa = limites(peca)
        if asset.startswith("rua_pavimento_trecho"):
            pavimentos.append(caixa)
            if not contem((0, -4.8, 80, 4.8), caixa):
                erros.append(f"{identificador}: pavimento fora da faixa contratual")
            if abs(peca["posicao"][1]) > TOL:
                erros.append(f"{identificador}: apoio do pavimento deve ser y=0")
            continue
        lote = lotes.get(peca.get("lote"))
        if lote is None:
            erros.append(f"{identificador}: sem lote válido para verificar a implantação")
            continue
        if lote["lado"] == "norte":
            retangulo_lote = (lote["x_min"], 4.8, lote["x_max"], 4.8 + lote["profundidade"])
            lote_e_calcada = (lote["x_min"], 3, lote["x_max"], retangulo_lote[3])
        else:
            retangulo_lote = (lote["x_min"], -4.8 - lote["profundidade"], lote["x_max"], -4.8)
            lote_e_calcada = (lote["x_min"], retangulo_lote[1], lote["x_max"], -3)
        if not contem(lote_e_calcada, caixa):
            erros.append(f"{identificador}: peça fora do lote e da sua calçada")
        if peca["camada"] == "jogavel" and intercepta(caixa, (0, -3, 80, 3)):
            erros.append(f"{identificador}: invade a pista")
        # Reserva contínua de 1,20 m junto à sarjeta, mesmo com o volume de bloqueio.
        if intercepta(caixa, (0, 3, 80, 4.2)) or intercepta(caixa, (0, -4.2, 80, -3)):
            erros.append(f"{identificador}: bloqueia a faixa livre de 1,20 m")
        if peca["asset"].startswith("rua_casa_") or peca.get("papel") == "casa_protagonista":
            if not contem(retangulo_lote, caixa):
                erros.append(f"{identificador}: edifício fora do lote")
            esperado = 180 if lote["lado"] == "norte" else 0
            if abs(peca["rot_y_graus"] % 360 - esperado) > TOL:
                erros.append(f"{identificador}: frente da casa não olha para a rua")

    pavimentos.sort()
    if len(pavimentos) != 10 or any(abs(p[0] - i * 8) > TOL for i, p in enumerate(pavimentos)):
        erros.append("Pavimento deve ter dez trechos contíguos de 8 m")
    for cabo in planta["cabos"]:
        for chave in ("de", "para"):
            valor = cabo[chave]
            if isinstance(valor, str) and (valor not in pecas or pecas[valor]["asset"] != "rua_poste"):
                erros.append(f"Cabo com poste inexistente: {valor}")
        if cabo["altura_m"] <= cabo["flecha_m"] or cabo["quantidade"] < 1:
            erros.append("Cabo com altura, flecha ou quantidade inválida")
    cameras = {camera["nome"]: camera for camera in planta["cameras"]}
    for nome in ("geral", "olhos", "close_fachada", "horizonte"):
        if nome not in cameras:
            erros.append(f"Câmera obrigatória ausente: {nome}")
    for camera in cameras.values():
        if camera["posicao"] == camera["alvo"] or not 1 < camera["fov"] < 179:
            erros.append(f"{camera['nome']}: câmera inválida")
    if "olhos" in cameras and abs(cameras["olhos"]["posicao"][1] - 1.75) > TOL:
        erros.append("Câmera olhos deve estar a 1,60 m acima da calçada de y=0,15")
    regioes = [(r["min"][0], r["min"][1], r["max"][0], r["max"][1])
               for r in planta["limites_jogaveis"]]
    if not any(all(abs(a - b) < TOL for a, b in zip(r, (0, -4.8, 80, 4.8))) for r in regioes):
        erros.append("Área jogável principal não corresponde a 80 × 9,60 m")
    x, _, z = planta["spawn"]["posicao"]
    if not any(contem(r, (x, z, x, z)) for r in regioes):
        erros.append("Spawn fora da área jogável")
    for regiao in regioes:
        if regiao[2] <= regiao[0] or regiao[3] <= regiao[1]:
            erros.append("Região jogável sem área positiva")
        for peca in planta["pecas"]:
            if (peca["colisao"] == "nenhuma" or peca["asset"].startswith("rua_pavimento_trecho")
                    or peca.get("papel") == "piso_recuo"):
                continue
            if peca["posicao"][1] > 1.95:
                continue
            if intercepta(regiao, limites(peca)):
                # Regiões são superfícies caminháveis; objetos de uso podem ocupá-las.
                if peca.get("papel") not in ("mobiliario_comercio",):
                    erros.append(f"{peca['id']}: bloqueio dentro de uma região caminhável")
    castelos = [f for f in planta["fundo"] if f["tipo"] == "castelo"]
    if len(castelos) != 1:
        erros.append("Esperado exatamente um castelo no fundo")
    else:
        castelo = castelos[0]
        x, y, z = castelo["posicao"]
        if not 350 <= math.hypot(x, z) <= 600 or x <= 80 or z >= 0 or y <= 0:
            erros.append("Castelo fora do setor leste-sul, distância ou elevação contratual")
    return erros


def fonte(tamanho, negrito=False):
    nome = "DejaVuSans-Bold.ttf" if negrito else "DejaVuSans.ttf"
    return ImageFont.truetype(f"/usr/share/fonts/truetype/dejavu/{nome}", tamanho)


def desenhar(planta, saida):
    imagem = Image.new("RGB", (2400, 1680), "#F3EEE4")
    desenho = ImageDraw.Draw(imagem)
    tinta = "#293C3A"
    desenho.text((85, 35), "RUA DE MANGUINHOS  /  EXTERIOR POC", font=fonte(34, True), fill=tinta)
    desenho.text((85, 85), "Planta de implantação · 80 m · cotas em metros · versão 1 · avaliação visual pendente",
                 font=fonte(21), fill=tinta)
    escala, origem_x, origem_z = 25, 175, 600

    def ponto(x, z):
        return origem_x + x * escala, origem_z - z * escala

    def retangulo(caixa, cor, borda=None, espessura=1):
        x0, z0, x1, z1 = caixa
        desenho.rectangle((*ponto(x0, z1), *ponto(x1, z0)), fill=cor, outline=borda, width=espessura)

    def texto_centro(x, z, texto, tamanho=15, cor=tinta):
        desenho.text(ponto(x, z), texto, font=fonte(tamanho, True), fill=cor, anchor="mm")

    for lote in planta["lotes"]:
        x0, x1 = lote["x_min"], lote["x_max"]
        sinal = 1 if lote["lado"] == "norte" else -1
        zs = sorted((sinal * 4.8, sinal * (4.8 + lote["profundidade"])))
        retangulo((x0, zs[0], x1, zs[1]), "#DED7C7", "#B5AD9C", 2)
        if lote["casa_protagonista"]:
            retangulo((x0, zs[0], x1, zs[1]), "#E8D4AE", "#BB7339", 3)
        largura = f"{x1 - x0:.2f}".replace(".", ",")
        texto_centro((x0 + x1) / 2, sinal * 17.65, f"{lote['id']} · {largura} m", 17)
    retangulo((0, -4.8, 80, 4.8), "#C8C4B9", tinta, 2)
    retangulo((0, -3, 80, 3), "#666D6D")
    for sinal in (-1, 1):
        z0, z1 = sorted((sinal * 2.7, sinal * 3))
        retangulo((0, z0, 80, z1), "#969B97")
        z0, z1 = sorted((sinal * 3.1, sinal * 4.7))
        retangulo((0, z0, 80, z1), "#D5DACB")
    for i in range(0, 81, 8):
        for a, b in ((-4.8, -3), (3, 4.8)):
            desenho.line((*ponto(i, a), *ponto(i, b)), fill="#AAA99E", width=1)
    for regiao in planta["limites_jogaveis"][1:]:
        retangulo((*regiao["min"], *regiao["max"]), "#E0E4CF", "#7B9473", 2)

    for peca in planta["pecas"]:
        asset = peca["asset"]
        if asset.startswith("rua_pavimento"):
            continue
        caixa = limites(peca)
        cor = peca["bloqueio"]["cor"]
        x, _, z = peca["posicao"]
        if asset == "rua_arvore_calcada":
            x0, z0, x1, z1 = caixa
            desenho.ellipse((*ponto(x0, z1), *ponto(x1, z0)), fill="#90A573", outline="#567052", width=3)
            px, py = ponto(x, z)
            desenho.ellipse((px - 5, py - 5, px + 5, py + 5), fill="#66533E")
            texto_centro(x, z + .7, peca["rotulo_planta"], 16)
        else:
            retangulo(caixa, cor, "#53605A", 1)
        if asset.startswith("rua_casa_") or peca.get("papel") == "casa_protagonista":
            rotulo = "CASA 24" if peca.get("papel") == "casa_protagonista" else asset.removeprefix("rua_casa_").upper()
            texto_centro(x, z, rotulo, 15)
        elif asset == "rua_poste":
            texto_centro(x, z - 1.35, peca["rotulo_planta"], 15)
    for cabo in planta["cabos"]:
        de = next(p for p in planta["pecas"] if p["id"] == cabo["de"])
        para = next(p for p in planta["pecas"] if p["id"] == cabo["para"])
        desenho.line((*ponto(de["posicao"][0], de["posicao"][2]),
                      *ponto(para["posicao"][0], para["posicao"][2])), fill="#484B4A", width=2)
    for camera in planta["cameras"]:
        x, _, z = camera["posicao"]
        if not -17 <= z <= 17:
            continue
        px, py = ponto(x, z)
        tx, _, tz = camera["alvo"]
        dx, dz = tx - x, tz - z
        comprimento = math.hypot(dx, dz)
        if comprimento > 0:
            desenho.line((px, py, px + 42 * dx / comprimento, py - 42 * dz / comprimento), fill="#A54F37", width=3)
        desenho.ellipse((px - 10, py - 10, px + 10, py + 10), fill="#FBF5E9", outline="#A54F37", width=3)
        desenho.text((px + 13, py - 24), camera["rotulo_planta"], font=fonte(15, True), fill="#873E2C")
    x, _, z = planta["spawn"]["posicao"]
    px, py = ponto(x, z)
    desenho.polygon(((px - 8, py - 7), (px + 10, py), (px - 8, py + 7)), fill="#276E83")
    desenho.text((px - 44, py + 15), "INÍCIO", font=fonte(14, True), fill="#276E83")
    for x in range(0, 81, 5):
        px, py = ponto(x, 0)
        desenho.line((px, py - 5, px, py + 5), fill="#D8D9CF", width=2)
        deslocamento = 10 if x == 0 else -14 if x == 80 else 0
        desenho.text((px + deslocamento, py + 12), str(x), anchor="mt", font=fonte(16), fill="#F5F0E3")
    for z in (-15, -10, -4.8, -3, 0, 3, 4.8, 10, 15):
        px, py = ponto(0, z)
        desenho.text((px - 16, py), f"z={z:g}", anchor="rm", font=fonte(15), fill=tinta)
    texto_centro(40, 1.35, "PISTA 6,00 m   /   SARJETAS 0,30 m INCLUÍDAS", 17, "#F3EEE4")
    texto_centro(40, -3.95, "CALÇADA SUL 1,80 m · TOPO y=0,15", 15)
    texto_centro(40, 3.95, "CALÇADA NORTE 1,80 m · LIVRE ≥ 1,30 m", 15)
    # Norte geográfico do contrato: +Z para cima; leste +X para a direita.
    desenho.line((2275, 280, 2275, 180), fill=tinta, width=4)
    desenho.polygon(((2275, 166), (2264, 189), (2286, 189)), fill=tinta)
    desenho.text((2275, 143), "N / +Z", anchor="mm", font=fonte(20, True), fill=tinta)
    desenho.text((2260, 316), "+X → L", anchor="mm", font=fonte(18, True), fill=tinta)
    desenho.line((180, 1090, 430, 1090), fill=tinta, width=5)
    for px in (180, 305, 430):
        desenho.line((px, 1083, px, 1097), fill=tinta, width=3)
    desenho.text((180, 1100), "0                 5                10 m", font=fonte(16), fill=tinta)
    desenho.text((800, 1080), "N5 / S7: acessos curtos fechados · S5: comércio com recuo · P1–P3: postes (32 m)",
                 font=fonte(18), fill=tinta)

    # Painéis inferiores: leitura da planta, localização do fundo e câmeras.
    for caixa in ((65, 1155, 680, 1635), (705, 1155, 1650, 1635), (1675, 1155, 2335, 1635)):
        desenho.rounded_rectangle(caixa, radius=12, fill="#E7E1D4", outline="#C9C1AF", width=2)
    desenho.text((90, 1177), "LEGENDA E IMPLANTAÇÃO", font=fonte(21, True), fill=tinta)
    linhas = [
        "A: sobrado, bloco aparente no pavimento alto",
        "B: casa térrea, laje e pintura dessaturada",
        "C_COMERCIO: Mercearia da Esquina (fictícia)",
        "CASA 24: protagonista · 9,40 × 6,80 m",
        "T1 / T2: árvores em reentrâncias da calçada",
        "Verde claro: superfície caminhável / recuos",
        "Verde escuro: portões; cinza: muro e concreto",
        "Linhas P1–P3: cabos aéreos (não no chão)",
        "Passagem livre contínua: ≥ 1,30 m nesta planta",
        "O desenho usa o volume integral dos bloqueios.",
        "Dimensões locais L × A × P; frente dos GLB +Z.",
        "Obra própria / CC0 · sem geração por IA",
    ]
    for i, linha in enumerate(linhas):
        desenho.text((90, 1224 + i * 31), linha, font=fonte(17), fill=tinta)
    desenho.text((730, 1177), "FUNDO · LOCALIZAÇÃO EM ESCALA REDUZIDA", font=fonte(21, True), fill=tinta)
    # Coordenadas globais: escala única neste painel, sem compressão seletiva das distâncias.
    def distante(x, z):
        return 765 + x * 1.35, 1520 - z * 1.35

    for fundo in planta["fundo"]:
        x, _, z = fundo["posicao"]
        largura, _, profundidade = fundo["tamanho"]
        angulo = math.radians(fundo["rot_y_graus"])
        dx = (abs(math.cos(angulo)) * largura + abs(math.sin(angulo)) * profundidade) / 2
        dz = (abs(math.sin(angulo)) * largura + abs(math.cos(angulo)) * profundidade) / 2
        cores = {"castelo": "#C2694A", "casario": "#AF987B", "bloco_pac": "#A7B7B5",
                 "via_ferrea": "#8C8C88", "morro": "#A0AE83"}
        desenho.rectangle((*distante(x - dx, z + dz), *distante(x + dx, z - dz)),
                          fill=cores[fundo["tipo"]], outline="#697461", width=1)
    desenho.rectangle((*distante(0, 4.8), *distante(80, -4.8)), fill="#566968")
    desenho.line((*distante(61, 3.9), *distante(460, -18)), fill="#A54F37", width=2)
    desenho.text(distante(0, -18), "RUA 0–80 m", font=fonte(15, True), fill=tinta)
    desenho.text(distante(345, 75), "CASTELO\n(460, −18) · base y=14", font=fonte(15, True), fill=tinta)
    desenho.text(distante(0, 212), "FERROVIA NORTE · z=190 m", font=fonte(15, True), fill=tinta)
    desenho.text((1140, 1230), "Linha terracota: visada H → castelo.", font=fonte(17), fill=tinta)
    desenho.text((1140, 1255), "Orientação e distâncias ficcionais.", font=fonte(17), fill=tinta)
    desenho.text((1700, 1177), "CÂMERAS / SOL", font=fonte(21, True), fill=tinta)
    for i, camera in enumerate(planta["cameras"]):
        pos = ", ".join(f"{n:g}" for n in camera["posicao"])
        desenho.text((1700, 1225 + i * 32), f"{camera['rotulo_planta']}: {camera['nome']}  ({pos})",
                     font=fonte(17), fill=tinta)
    desenho.text((1700, 1470), "G: vista alta, fora do recorte principal", font=fonte(17), fill=tinta)
    desenho.text((1700, 1505), "Olhos: 1,60 m acima do piso da calçada", font=fonte(17), fill=tinta)
    desenho.text((1700, 1540), "Sol: noroeste · elevação 28° · luz quente", font=fonte(17), fill=tinta)
    desenho.text((1700, 1575), "Castelo: frente nativa +X → oeste (180°)", font=fonte(17), fill=tinta)
    saida.parent.mkdir(parents=True, exist_ok=True)
    imagem.save(saida)


def main():
    argumentos = argparse.ArgumentParser(description=__doc__)
    argumentos.add_argument("--planta", type=Path, default=PLANTA, help="JSON de entrada")
    argumentos.add_argument("--saida", type=Path, help="PNG de saída (padrão: ao lado do JSON)")
    argumentos.add_argument("--verificar", action="store_true", help="Somente verificar, sem gerar PNG")
    args = argumentos.parse_args()
    try:
        planta = json.loads(args.planta.read_text(encoding="utf-8"))
        erros = verificar(planta)
    except (OSError, ValueError, KeyError, TypeError, IndexError) as erro:
        print(f"ERRO: planta ilegível ou estrutura inválida: {erro}")
        return 1
    if erros:
        for erro in erros:
            print(f"ERRO: {erro}")
        return 1
    print(f"OK: {len(planta['lotes'])} lotes; {len(planta['pecas'])} peças; "
          f"{len(planta['cameras'])} câmeras; {len(planta['fundo'])} elementos de fundo.")
    print("OK: lotes contíguos, assets válidos, medidas, rotações, pista e faixa livre de 1,20 m.")
    print("OK: pavimento 80 m, regiões caminháveis, spawn, cabos e posição do castelo.")
    if not args.verificar:
        saida = args.saida or args.planta.with_suffix(".png")
        desenhar(planta, saida)
        print(f"PNG: {saida} (2400 × 1680)")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
