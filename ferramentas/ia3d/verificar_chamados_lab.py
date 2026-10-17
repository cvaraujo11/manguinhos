"""Confere os 8 GLBs finais dos chamados do laboratório com a hierarquia de nós aplicada.

Rode no repositório: python3 ferramentas/ia3d/verificar_chamados_lab.py.
Grava previas/chamados_lab/verificacao.json; falha se qualquer peça violar o contrato.
"""
import io
import json
from pathlib import Path
import numpy as np
from PIL import Image
from verificar_moveis import ler_glb

PASTA = Path(__file__).resolve().parent
REPO = PASTA.parents[1]


def matriz(no):
    if 'matrix' in no:
        return np.array(no['matrix']).reshape(4, 4, order='F')
    x, y, z, w = no.get('rotation', [0, 0, 0, 1])
    m = np.eye(4)
    m[:3, :3] = [
        [1 - 2 * (y * y + z * z), 2 * (x * y - z * w), 2 * (x * z + y * w)],
        [2 * (x * y + z * w), 1 - 2 * (x * x + z * z), 2 * (y * z - x * w)],
        [2 * (x * z - y * w), 2 * (y * z + x * w), 1 - 2 * (x * x + y * y)],
    ]
    m[:3, :3] = m[:3, :3] @ np.diag(no.get('scale', [1, 1, 1]))
    m[:3, 3] = no.get('translation', [0, 0, 0])
    return m


def dados_accessor(doc, buf, idx):
    a = doc['accessors'][idx]
    view = doc['bufferViews'][a['bufferView']]
    tipo = {5126: '<f4', 5125: '<u4', 5123: '<u2', 5121: '<u1'}[a['componentType']]
    n = {'SCALAR': 1, 'VEC2': 2, 'VEC3': 3, 'VEC4': 4}[a['type']]
    tamanho = np.dtype(tipo).itemsize
    inicio = view.get('byteOffset', 0) + a.get('byteOffset', 0)
    return np.ndarray(
        (a['count'], n),
        dtype=tipo,
        buffer=buf,
        offset=inicio,
        strides=(view.get('byteStride', n * tamanho), tamanho),
    ).copy()


def verificar(nome, cfg):
    arq = REPO / 'game/assets/modelos/ia/laboratorio/chamados' / f'{nome}.glb'
    assert arq.exists(), f'Arquivo ausente: {arq}'
    doc, buf = ler_glb(arq)
    pontos = []
    tri = 0

    def visitar(idx, pai):
        nonlocal tri
        no = doc['nodes'][idx]
        mundo = pai @ matriz(no)
        assert np.allclose(no.get('scale', [1, 1, 1]), [1, 1, 1], atol=1e-6), f'{nome}: escala de nó diferente de 1'
        if 'mesh' in no:
            for p in doc['meshes'][no['mesh']]['primitives']:
                assert p.get('mode', 4) == 4 and 'NORMAL' in p['attributes'] and 'TEXCOORD_0' in p['attributes']
                v = dados_accessor(doc, buf, p['attributes']['POSITION'])
                v = (np.c_[v, np.ones(len(v))] @ mundo.T)[:, :3]
                assert np.isfinite(v).all()
                inds = dados_accessor(doc, buf, p['indices']).reshape(-1)
                tri += len(inds) // 3
                pontos.append(v)
                m = doc['materials'][p['material']]
                assert m['pbrMetallicRoughness'].get('metallicFactor', 1) == 0, f'{nome}: metallic diferente de zero'
        for filho in no.get('children', []):
            visitar(filho, mundo)

    for idx in doc['scenes'][doc.get('scene', 0)]['nodes']:
        visitar(idx, np.eye(4))

    v = np.concatenate(pontos)
    mn = v.min(axis=0)
    mx = v.max(axis=0)
    dim = mx - mn
    alvo = np.array(cfg['alvo_m_LxAxP'])
    erro = abs(dim / alvo - 1)

    max_tri = cfg.get('triangulos_maximo', 2000)
    assert 0 < tri <= max_tri, f'{nome}: {tri} triângulos (limite {max_tri})'
    assert max(erro) <= 0.05, f'{nome}: dimensão {dim} fora de ±5% de {alvo}'
    assert abs(mn[1]) < 1e-5 and abs((mn[0] + mx[0]) / 2) < 1e-5 and abs((mn[2] + mx[2]) / 2) < 1e-5, (nome, mn, mx)

    texturas = []
    for im in doc.get('images', []):
        view = doc['bufferViews'][im['bufferView']]
        ini = view.get('byteOffset', 0)
        img = Image.open(io.BytesIO(buf[ini : ini + view['byteLength']]))
        assert img.size == (cfg['textura_px'], cfg['textura_px']), f'{nome}: textura {img.size} != {cfg["textura_px"]}'
        texturas.append(list(img.size))
    assert texturas and not doc.get('animations') and not doc.get('cameras')

    if nome in ('ponto_acesso_teto', 'projetor_teto', 'tela_projecao'):
        assert cfg.get('face_encosto') and cfg['face_encosto'].get('face_gltf'), f'{nome}: face_encosto ausente no JSON'

    return dict(
        triangulos=tri,
        triangulos_maximo=max_tri,
        medidas_LxAxP_m=dim.round(6).tolist(),
        alvo_LxAxP_m=alvo.tolist(),
        erro_relativo=erro.round(7).tolist(),
        minimo_gltf=mn.round(7).tolist(),
        maximo_gltf=mx.round(7).tolist(),
        textura_px=texturas,
        escala_nos=1,
        metallic=0,
        face_encosto=cfg.get('face_encosto'),
        tamanho_kb=round(arq.stat().st_size / 1024, 1),
        ok=True,
    )


if __name__ == '__main__':
    cfg = json.loads((PASTA / 'chamados_lab.json').read_text())
    assert len(cfg['pecas']) == 8, f'Esperadas 8 peças, encontradas {len(cfg["pecas"])}'
    res = {n: verificar(n, c) for n, c in cfg['pecas'].items()}
    destino = PASTA / 'previas/chamados_lab/verificacao.json'
    destino.parent.mkdir(parents=True, exist_ok=True)
    destino.write_text(json.dumps(res, indent=2, ensure_ascii=False))
    for nome, r in res.items():
        print(nome, f"{r['triangulos']}/{r['triangulos_maximo']} tri", r['medidas_LxAxP_m'], 'OK')
