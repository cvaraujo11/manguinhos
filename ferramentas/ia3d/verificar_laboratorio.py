"""Confere o GLB final com a hierarquia de nós aplicada, inclusive a face da tela.

Rode no repositório: python3 ferramentas/ia3d/verificar_laboratorio.py.
Só grava previas/laboratorio/verificacao.json; falha se o contrato não passar.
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
    if 'matrix' in no: return np.array(no['matrix']).reshape(4, 4, order='F')
    x, y, z, w = no.get('rotation', [0, 0, 0, 1])
    m = np.eye(4)
    m[:3, :3] = [[1-2*(y*y+z*z), 2*(x*y-z*w), 2*(x*z+y*w)],
                 [2*(x*y+z*w), 1-2*(x*x+z*z), 2*(y*z-x*w)],
                 [2*(x*z-y*w), 2*(y*z+x*w), 1-2*(x*x+y*y)]]
    m[:3, :3] = m[:3, :3] @ np.diag(no.get('scale', [1, 1, 1]))
    m[:3, 3] = no.get('translation', [0, 0, 0])
    return m


def dados_accessor(doc, buf, idx):
    a = doc['accessors'][idx]; view = doc['bufferViews'][a['bufferView']]
    tipo = {5126: '<f4', 5125: '<u4', 5123: '<u2', 5121: '<u1'}[a['componentType']]
    n = {'SCALAR': 1, 'VEC2': 2, 'VEC3': 3, 'VEC4': 4}[a['type']]
    tamanho = np.dtype(tipo).itemsize
    inicio = view.get('byteOffset', 0)+a.get('byteOffset', 0)
    return np.ndarray((a['count'], n), dtype=tipo, buffer=buf, offset=inicio,
                      strides=(view.get('byteStride', n*tamanho), tamanho)).copy()


def verificar(nome, cfg):
    arq = REPO/'game/assets/modelos/ia/laboratorio'/f'{nome}.glb'
    doc, buf = ler_glb(arq)
    pontos, telas = [], []
    tri = 0
    def visitar(idx, pai):
        nonlocal tri
        no = doc['nodes'][idx]; mundo = pai @ matriz(no)
        assert np.allclose(no.get('scale', [1, 1, 1]), [1, 1, 1], atol=1e-6), 'Escala de nó diferente de 1'
        if 'mesh' in no:
            for p in doc['meshes'][no['mesh']]['primitives']:
                assert p.get('mode', 4) == 4 and 'NORMAL' in p['attributes'] and 'TEXCOORD_0' in p['attributes']
                v = dados_accessor(doc, buf, p['attributes']['POSITION'])
                v = (np.c_[v, np.ones(len(v))] @ mundo.T)[:, :3]
                assert np.isfinite(v).all()
                inds = dados_accessor(doc, buf, p['indices']).reshape(-1)
                tri += len(inds)//3; pontos.append(v)
                m = doc['materials'][p['material']]
                assert m['pbrMetallicRoughness'].get('metallicFactor', 1) == 0, 'metallic diferente de zero'
                if m.get('name') == 'tela': telas.append((v, inds))
        for filho in no.get('children', []): visitar(filho, mundo)
    for idx in doc['scenes'][doc.get('scene', 0)]['nodes']: visitar(idx, np.eye(4))
    v = np.concatenate(pontos); mn = v.min(axis=0); mx = v.max(axis=0); dim = mx-mn
    alvo = np.array(cfg['alvo_m_LxAxP']); erro = abs(dim/alvo-1)
    assert 0 < tri < 10000, tri
    assert max(erro) <= 0.05, (dim, alvo)
    assert abs(mn[1]) < 1e-5 and abs((mn[0]+mx[0])/2) < 1e-5 and abs((mn[2]+mx[2])/2) < 1e-5, (mn, mx)
    texturas = []
    for im in doc.get('images', []):
        view = doc['bufferViews'][im['bufferView']]; ini = view.get('byteOffset', 0)
        img = Image.open(io.BytesIO(buf[ini:ini+view['byteLength']]))
        assert img.size == (cfg['textura_px'], cfg['textura_px']), img.size
        texturas.append(list(img.size))
    assert texturas and not doc.get('animations') and not doc.get('cameras')
    resultado = dict(triangulos=tri, medidas_LxAxP_m=dim.round(6).tolist(), alvo_LxAxP_m=alvo.tolist(),
                     erro_relativo=erro.round(7).tolist(), minimo_gltf=mn.round(7).tolist(), maximo_gltf=mx.round(7).tolist(),
                     textura_px=texturas, escala_nos=1, metallic=0, tamanho_kb=round(arq.stat().st_size/1024, 1), ok=True)
    if nome == 'monitor_lcd_17':
        assert len(telas) == 1
        v, inds = telas[0]; mn, mx = v.min(axis=0), v.max(axis=0)
        assert len(inds) == 6 and mx[2]-mn[2] < 1e-6, 'Tela não é plano retangular'
        a, b, c = v[inds[:3]]; normal = np.cross(b-a, c-a); normal /= np.linalg.norm(normal)
        assert normal[2] > 0.999, normal
        meta = json.loads(arq.with_name(nome+'_tela.json').read_text())
        centro, tamanho = (mn+mx)/2, (mx-mn)[:2]
        assert np.allclose(centro, meta['centro_tela_m'], atol=1e-5)
        assert np.allclose(tamanho, meta['tamanho_visivel_m'], atol=1e-5)
        assert abs(tamanho[0]/tamanho[1]-4/3) < 1e-4
        assert abs(np.linalg.norm(tamanho)/0.0254-17) < 0.01
        resultado['tela'] = dict(centro_m=centro.round(6).tolist(), tamanho_m=tamanho.round(6).tolist(),
                                  normal=normal.round(6).tolist(), diagonal_polegadas=round(float(np.linalg.norm(tamanho)/0.0254), 4))
    return resultado


if __name__ == '__main__':
    cfg = json.loads((PASTA/'laboratorio.json').read_text())
    res = {n: verificar(n, c) for n, c in cfg['pecas'].items()}
    destino = PASTA/'previas/laboratorio/verificacao.json'
    destino.parent.mkdir(parents=True, exist_ok=True)
    destino.write_text(json.dumps(res, indent=2, ensure_ascii=False))
    for nome, r in res.items(): print(nome, r['triangulos'], r['medidas_LxAxP_m'], 'OK')
