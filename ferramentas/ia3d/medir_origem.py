"""Mede a origem de cada GLB de game/assets/modelos/carioca em relação ao centro da base.

python3 ferramentas/ia3d/medir_origem.py            -> imprime a tabela e grava previas/carioca/origem.json
Lê o glTF direto (JSON + BIN), aplica a hierarquia de nós (matrix ou TRS) e mede os vértices no espaço do mundo
do glTF, que é o espaço que o Godot usa depois de importar (x largura, y altura, z profundidade).
Centro da base = (centro em x, mínimo em y, centro em z) da caixa. Deslocamento = origem - centro da base.
Só biblioteca padrão e numpy. Leitura de GLB copiada de verificar_laboratorio.py / verificar_moveis.py.
"""
import json
import struct
from pathlib import Path

import numpy as np

PASTA = Path(__file__).resolve().parent
REPO = PASTA.parents[1]
MODELOS = REPO / 'game/assets/modelos/carioca'
SAIDA = PASTA / 'previas' / 'carioca' / 'origem.json'


def ler_glb(caminho):
    bruto = caminho.read_bytes()
    magic, versao, tamanho = struct.unpack_from('<III', bruto)
    assert magic == 0x46546c67 and versao == 2 and tamanho == len(bruto), caminho
    cursor, doc, buf = 12, None, None
    while cursor < len(bruto):
        n, tipo = struct.unpack_from('<II', bruto, cursor)
        trecho = bruto[cursor + 8:cursor + 8 + n]
        if tipo == 0x4e4f534a:
            doc = json.loads(trecho)
        if tipo == 0x004e4942:
            buf = trecho
        cursor += 8 + n
    return doc, buf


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


def accessor(doc, buf, idx):
    a = doc['accessors'][idx]
    view = doc['bufferViews'][a['bufferView']]
    tipo = {5126: '<f4', 5125: '<u4', 5123: '<u2', 5121: '<u1'}[a['componentType']]
    n = {'SCALAR': 1, 'VEC2': 2, 'VEC3': 3, 'VEC4': 4}[a['type']]
    tamanho = np.dtype(tipo).itemsize
    inicio = view.get('byteOffset', 0) + a.get('byteOffset', 0)
    return np.ndarray((a['count'], n), dtype=tipo, buffer=buf, offset=inicio,
                      strides=(view.get('byteStride', n * tamanho), tamanho)).copy()


def vertices_no_mundo(doc, buf):
    """Devolve (vértices no mundo, nomes dos nós com malha), percorrendo a hierarquia a partir da cena."""
    pontos, nomes = [], []

    def visitar(idx, pai):
        no = doc['nodes'][idx]
        mundo = pai @ matriz(no)
        if 'mesh' in no:
            nomes.append(no.get('name', f'no{idx}'))
            for p in doc['meshes'][no['mesh']]['primitives']:
                v = accessor(doc, buf, p['attributes']['POSITION']).astype(float)
                pontos.append((np.c_[v, np.ones(len(v))] @ mundo.T)[:, :3])
        for filho in no.get('children', []):
            visitar(filho, mundo)

    cena = doc['scenes'][doc.get('scene', 0)]
    for idx in cena['nodes']:
        visitar(idx, np.eye(4))
    return np.concatenate(pontos), nomes


def medir(arq):
    doc, buf = ler_glb(arq)
    v, nomes = vertices_no_mundo(doc, buf)
    mn, mx = v.min(axis=0), v.max(axis=0)
    dim = mx - mn
    centro_base = np.array([(mn[0] + mx[0]) / 2, mn[1], (mn[2] + mx[2]) / 2])
    desloc = -centro_base  # origem (0,0,0) menos centro da base
    return dict(
        peca=arq.stem,
        min_m=mn.round(4).tolist(), max_m=mx.round(4).tolist(), tamanho_LxAxP_m=dim.round(4).tolist(),
        centro_base_m=centro_base.round(4).tolist(),
        origem_menos_centro_base_m=desloc.round(4).tolist(),
        deslocamento_xz_m=round(float(np.hypot(desloc[0], desloc[2])), 4),
        deslocamento_total_m=round(float(np.linalg.norm(desloc)), 4),
        nos_com_malha=len(nomes),
    )


def main():
    resultados = [medir(arq) for arq in sorted(MODELOS.glob('*.glb'))]
    SAIDA.parent.mkdir(parents=True, exist_ok=True)
    SAIDA.write_text(json.dumps(resultados, indent=2, ensure_ascii=False))
    print(f"{'peca':24} {'tamanho LxAxP (m)':28} {'origem - centro base (m)':34} {'xz':>7} {'total':>7}")
    for r in resultados:
        print(f"{r['peca']:24} {str(r['tamanho_LxAxP_m']):28} {str(r['origem_menos_centro_base_m']):34} "
              f"{r['deslocamento_xz_m']:7.3f} {r['deslocamento_total_m']:7.3f}")


if __name__ == '__main__':
    main()
