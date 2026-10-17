"""Conferidor genérico de prontidão para engine de modelos GLB.

Uso:
  python3 ferramentas/ia3d/verificar_prontidao.py PASTA_OU_GLB... [--max-tri N] [--max-textura PX] [--json SAIDA]

Para cada .glb (uma pasta confere os .glb diretos dela): medidas L×A×P com os transforms
dos nós aplicados, triângulos, origem no centro da base, escala dos nós raiz, materiais
(metallic e textura), nós de colisão da convenção do Godot e tamanho do arquivo.

Código de saída 1 se alguma peça tiver ✘ (triângulos acima do dobro do limite, arquivo
ilegível ou origem a mais de 5 cm). Não depende de leva: lê qualquer GLB binário (glTF 2.0).
"""
import argparse
import base64
import io
import json
import struct
import sys
from pathlib import Path
from urllib.parse import unquote

import numpy as np
from PIL import Image

OK, AVISO, ERRO, INFO = 'ok', 'aviso', 'erro', 'info'
SIMBOLO = {OK: '✔', AVISO: '⚠', ERRO: '✘', INFO: '·'}
GRAVIDADE = {INFO: 0, OK: 0, AVISO: 1, ERRO: 2}
ROTULOS = {'medidas': 'medidas', 'triangulos': 'triângulos', 'origem': 'origem', 'escala': 'escala',
           'materiais': 'materiais', 'textura': 'textura', 'colisao': 'colisão', 'tamanho': 'arquivo'}
SUFIXOS_COLISAO = ('-colonly', '-convcolonly', '-col')
TIPO_COMPONENTE = {5120: '<i1', 5121: '<u1', 5122: '<i2', 5123: '<u2', 5125: '<u4', 5126: '<f4'}
NUM_COMPONENTES = {'SCALAR': 1, 'VEC2': 2, 'VEC3': 3, 'VEC4': 4}
COLUNAS = [('Peça', None), ('Medidas L×A×P (m)', 'medidas'), ('Triângulos', 'triangulos'),
           ('Origem', 'origem'), ('Escala', 'escala'), ('Materiais', 'materiais'),
           ('Textura', 'textura'), ('Colisão', 'colisao'), ('Arquivo', 'tamanho')]


class ErroGlb(Exception):
    pass


def item(status, texto, valor=None, mensagem=''):
    return {'status': status, 'texto': texto, 'valor': valor, 'mensagem': mensagem}


def fmt(x, casas=2):
    return f'{x:.{casas}f}'.replace('.', ',')


def ler_glb(caminho):
    bruto = caminho.read_bytes()
    if len(bruto) < 12:
        raise ErroGlb('menor que o cabeçalho GLB')
    magic, versao, tamanho = struct.unpack_from('<III', bruto)
    if magic != 0x46546C67 or versao != 2:
        raise ErroGlb('cabeçalho não é GLB 2.0')
    if tamanho != len(bruto):
        raise ErroGlb(f'tamanho declarado ({tamanho}) difere do arquivo ({len(bruto)})')
    cursor, doc, buf = 12, None, None
    while cursor + 8 <= len(bruto):
        n, tipo = struct.unpack_from('<II', bruto, cursor)
        if cursor + 8 + n > len(bruto):
            raise ErroGlb('bloco truncado')
        trecho = bruto[cursor + 8:cursor + 8 + n]
        if tipo == 0x4E4F534A:
            doc = json.loads(trecho)
        elif tipo == 0x004E4942 and buf is None:
            buf = trecho
        cursor += 8 + n
    if doc is None:
        raise ErroGlb('sem bloco JSON')
    return doc, buf or b'', caminho.parent


def matriz(no):
    if 'matrix' in no:
        return np.array(no['matrix'], dtype=float).reshape(4, 4, order='F')
    x, y, z, w = no.get('rotation', [0, 0, 0, 1])
    m = np.eye(4)
    m[:3, :3] = [[1-2*(y*y+z*z), 2*(x*y-z*w), 2*(x*z+y*w)],
                 [2*(x*y+z*w), 1-2*(x*x+z*z), 2*(y*z-x*w)],
                 [2*(x*z-y*w), 2*(y*z+x*w), 1-2*(x*x+y*y)]]
    m[:3, :3] = m[:3, :3] @ np.diag(no.get('scale', [1, 1, 1]))
    m[:3, 3] = no.get('translation', [0, 0, 0])
    return m


def escala_no(no):
    if 'matrix' in no:
        return np.linalg.norm(matriz(no)[:3, :3], axis=0)
    return np.array(no.get('scale', [1, 1, 1]), dtype=float)


def ler_accessor(doc, buf, idx):
    a = doc['accessors'][idx]
    view = doc['bufferViews'][a['bufferView']]
    tipo = np.dtype(TIPO_COMPONENTE[a['componentType']])
    n = NUM_COMPONENTES[a['type']]
    passo = view.get('byteStride', n * tipo.itemsize)
    inicio = view.get('byteOffset', 0) + a.get('byteOffset', 0)
    return np.ndarray((a['count'], n), dtype=tipo, buffer=buf, offset=inicio,
                      strides=(passo, tipo.itemsize)).copy()


def contar_triangulos(doc, p):
    modo = p.get('mode', 4)
    if 'indices' in p:
        n = doc['accessors'][p['indices']]['count']
    else:
        n = doc['accessors'][p['attributes']['POSITION']]['count']
    if modo == 4:
        return n // 3
    if modo in (5, 6):
        return max(n - 2, 0)
    return 0


def nos_raiz(doc):
    cenas = doc.get('scenes')
    if cenas:
        return list(cenas[doc.get('scene', 0)].get('nodes', []))
    filhos = {c for no in doc.get('nodes', []) for c in no.get('children', [])}
    return [i for i in range(len(doc.get('nodes', []))) if i not in filhos]


def percorrer(doc, buf, raizes):
    tri, pontos, colisao, usados = 0, [], [], []

    def visitar(idx, pai):
        nonlocal tri
        no = doc['nodes'][idx]
        mundo = pai @ matriz(no)
        nome = no.get('name', '')
        if nome.lower().endswith(SUFIXOS_COLISAO):
            colisao.append(nome)
        if 'mesh' in no:
            for p in doc['meshes'][no['mesh']]['primitives']:
                pos = ler_accessor(doc, buf, p['attributes']['POSITION'])
                pontos.append((np.c_[pos, np.ones(len(pos))] @ mundo.T)[:, :3])
                tri += contar_triangulos(doc, p)
                usados.append(p.get('material'))
        for filho in no.get('children', []):
            visitar(filho, mundo)

    for r in raizes:
        visitar(r, np.eye(4))
    v = np.concatenate(pontos) if pontos else np.zeros((0, 3))
    return tri, v, colisao, usados


def bytes_imagem(doc, buf, pasta, im):
    if 'bufferView' in im:
        view = doc['bufferViews'][im['bufferView']]
        ini = view.get('byteOffset', 0)
        return buf[ini:ini + view['byteLength']]
    uri = im.get('uri', '')
    if uri.startswith('data:'):
        return base64.b64decode(uri.split(',', 1)[1])
    return (pasta / unquote(uri)).read_bytes()


def checar_texturas(doc, buf, pasta):
    tamanhos, problemas = [], []
    for i, im in enumerate(doc.get('images', [])):
        try:
            tamanhos.append(list(Image.open(io.BytesIO(bytes_imagem(doc, buf, pasta, im))).size))
        except Exception as erro:
            problemas.append(f'imagem {i} ilegível ({erro})')
    return tamanhos, problemas


def medir(arq, max_tri, max_textura):
    doc, buf, pasta = ler_glb(arq)
    raizes = nos_raiz(doc)
    tri, v, colisao, usados = percorrer(doc, buf, raizes)
    if len(v) == 0:
        raise ErroGlb('sem geometria')
    mn, mx = v.min(axis=0), v.max(axis=0)
    dim = mx - mn
    base = np.array([(mn[0] + mx[0]) / 2, mn[1], (mn[2] + mx[2]) / 2])
    desvio = float(np.linalg.norm(base))
    itens = {}

    itens['medidas'] = item(OK, '×'.join(fmt(d) for d in dim), dim.round(6).tolist())

    if tri > 2 * max_tri:
        st, msg = ERRO, f'{tri} triângulos, mais que o dobro do limite ({max_tri})'
    elif tri > max_tri:
        st, msg = AVISO, f'{tri} triângulos acima do limite ({max_tri})'
    else:
        st, msg = OK, ''
    itens['triangulos'] = item(st, f'{tri:,}'.replace(',', '.'), tri, msg)

    cm = desvio * 100
    if desvio < 0.01:
        st, msg = OK, ''
    elif desvio <= 0.05:
        st, msg = AVISO, f'centro da base a {fmt(cm, 1)} cm da origem'
    else:
        st, msg = ERRO, f'centro da base a {fmt(cm, 1)} cm da origem (acima de 5 cm)'
    itens['origem'] = item(st, f'{fmt(cm, 1)} cm', round(cm, 4), msg)

    escalas = [escala_no(doc['nodes'][r]) for r in raizes]
    fora = [doc['nodes'][r].get('name', f'nó {r}') for r, e in zip(raizes, escalas)
            if not np.allclose(e, 1, atol=1e-6)]
    if fora:
        itens['escala'] = item(AVISO, '≠ 1', [e.round(6).tolist() for e in escalas],
                               f'nós raiz com escala ≠ 1: {", ".join(fora)}')
    else:
        itens['escala'] = item(OK, '1', [e.round(6).tolist() for e in escalas])

    metalicos, sem_base = 0, 0
    for idx in set(usados):
        m = doc['materials'][idx] if idx is not None else {}
        pbr = m.get('pbrMetallicRoughness', {})
        if float(pbr.get('metallicFactor', 1.0)) > 0:
            metalicos += 1
        if 'baseColorTexture' not in pbr:
            sem_base += 1
    if metalicos:
        itens['materiais'] = item(AVISO, 'metallic > 0', metalicos,
                                  f'{metalicos} material(is) com metallic > 0 (ausente = 1 pelo glTF)')
    else:
        itens['materiais'] = item(OK, 'metallic 0', 0)

    tamanhos, problemas = checar_texturas(doc, buf, pasta)
    maior = max((max(t) for t in tamanhos), default=0)
    msgs = list(problemas)
    if not tamanhos:
        st, texto = AVISO, 'ausente'
        msgs.append('sem imagem embutida')
    elif maior > max_textura:
        st, texto = AVISO, f'{maior} px'
        msgs.append(f'maior lado {maior} px acima de {max_textura}')
    else:
        st, texto = OK, f'{maior} px'
    if sem_base:
        st = AVISO
        msgs.append(f'{sem_base} material(is) sem baseColorTexture')
    itens['textura'] = item(st, texto, tamanhos, '; '.join(msgs))

    itens['colisao'] = item(INFO, 'sim' if colisao else 'não', colisao,
                            f'nós de colisão: {", ".join(colisao)}' if colisao else '')

    kb = round(arq.stat().st_size / 1024, 1)
    itens['tamanho'] = item(INFO, f'{fmt(kb, 1)} KB', kb)

    return dict(arquivo=str(arq), nome=arq.stem, status=pior(itens), itens=itens,
                triangulos=tri)


def pior(itens):
    gravidade = max(GRAVIDADE[it['status']] for it in itens.values())
    return {v: k for k, v in GRAVIDADE.items()}[gravidade] if gravidade else OK


def ler_peca(arq, max_tri, max_textura):
    try:
        return medir(arq, max_tri, max_textura)
    except Exception as erro:
        msg = str(erro) or type(erro).__name__
        return dict(arquivo=str(arq), nome=arq.stem, status=ERRO,
                    itens={'tamanho': item(ERRO, 'ilegível', None, msg)})


def coletar(entradas):
    grupos, avulsos = [], []
    for e in entradas:
        p = Path(e)
        if p.is_dir():
            arquivos = sorted(f for f in p.iterdir() if f.suffix.lower() == '.glb')
            if not arquivos:
                print(f'⚠ nenhum .glb em {p}', file=sys.stderr)
            grupos.append((str(p), arquivos))
        else:
            avulsos.append(p)
    if avulsos:
        grupos.append(('arquivos', avulsos))
    return grupos


def celula(it):
    if it is None:
        return '–'
    return f"{SIMBOLO[it['status']]} {it['texto']}"


def imprimir_tabela(pecas):
    cabecalho = [c for c, _ in COLUNAS]
    linhas = [[p['nome']] + [celula(p['itens'].get(k)) for _, k in COLUNAS[1:]] for p in pecas]
    larguras = [max(len(str(l[i])) for l in [cabecalho] + linhas) for i in range(len(cabecalho))]

    def linha(valores):
        return '  '.join(str(c).ljust(w) for c, w in zip(valores, larguras))

    print(linha(cabecalho))
    print('  '.join('-' * w for w in larguras))
    for l in linhas:
        print(linha(l))
    for p in pecas:
        for chave, it in p['itens'].items():
            if it['status'] in (AVISO, ERRO) and it['mensagem']:
                print(f"  {SIMBOLO[it['status']]} {p['nome']} · {ROTULOS[chave]}: {it['mensagem']}")


def main(argv=None):
    ap = argparse.ArgumentParser(description='Conferidor de prontidão para engine de modelos GLB.')
    ap.add_argument('entradas', nargs='+', metavar='PASTA_OU_GLB')
    ap.add_argument('--max-tri', type=int, default=10000, help='aviso acima deste número de triângulos')
    ap.add_argument('--max-textura', type=int, default=2048, help='aviso acima deste lado em px')
    ap.add_argument('--json', metavar='SAIDA', help='grava o relatório completo neste arquivo')
    args = ap.parse_args(argv)

    relatorio = {'limites': {'max_triangulos': args.max_tri, 'max_textura_px': args.max_textura},
                 'grupos': []}
    for nome, arquivos in coletar(args.entradas):
        if not arquivos:
            continue
        pecas = [ler_peca(a, args.max_tri, args.max_textura) for a in arquivos]
        print(f'\n{nome}')
        imprimir_tabela(pecas)
        relatorio['grupos'].append({'origem': nome, 'pecas': pecas})

    todas = [p for g in relatorio['grupos'] for p in g['pecas']]
    contagem = {s: sum(p['status'] == s for p in todas) for s in (OK, AVISO, ERRO)}
    relatorio['resumo'] = contagem
    print(f"\n{len(todas)} peça(s): {contagem[OK]} ✔, {contagem[AVISO]} ⚠, {contagem[ERRO]} ✘")

    if args.json:
        destino = Path(args.json)
        destino.parent.mkdir(parents=True, exist_ok=True)
        destino.write_text(json.dumps(relatorio, indent=2, ensure_ascii=False), encoding='utf-8')
    return 1 if contagem[ERRO] else 0


if __name__ == '__main__':
    sys.exit(main())
