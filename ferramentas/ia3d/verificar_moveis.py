"""Verifica os GLB dos moveis do quarto: triangulos, metallic 0, texturas, medidas e origem (a partir dos accessors do glTF).

python3 ferramentas/ia3d/verificar_moveis.py            -> imprime tabela e grava previas/moveis/verificacao.json
Os minimos/maximos de POSITION estao em eixos glTF/Godot (x largura, y altura, z profundidade; frente = +z).
"""
import io
import json
import struct
from pathlib import Path
from PIL import Image

REPO = Path(__file__).resolve().parents[2]
PASTA = REPO / 'game/assets/modelos/ia/moveis'
CFG = json.loads((Path(__file__).with_name('moveis_quarto.json')).read_text())
SAIDA = Path(__file__).with_name('previas') / 'moveis' / 'verificacao.json'


def ler_glb(caminho):
    bruto = caminho.read_bytes()
    magic, versao, tamanho = struct.unpack_from('<III', bruto)
    assert magic == 0x46546c67 and versao == 2 and tamanho == len(bruto)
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


def verificar(caminho, alvo):
    doc, buf = ler_glb(caminho)
    tris, mn, mx = 0, [1e9] * 3, [-1e9] * 3
    for malha in doc['meshes']:
        for p in malha['primitives']:
            assert p.get('mode', 4) == 4
            tris += doc['accessors'][p['indices']]['count'] // 3
            assert 'TEXCOORD_0' in p['attributes'] and 'NORMAL' in p['attributes']
            a = doc['accessors'][p['attributes']['POSITION']]
            for i in range(3):
                mn[i], mx[i] = min(mn[i], a['min'][i]), max(mx[i], a['max'][i])
    assert 0 < tris <= 10000, f'{tris} triangulos'
    for m in doc['materials']:
        pbr = m['pbrMetallicRoughness']
        assert pbr.get('metallicFactor', 1) == 0, 'metallic != 0'
    maior_textura = 0
    for im in doc.get('images', []):
        v = doc['bufferViews'][im['bufferView']]
        ini = v.get('byteOffset', 0)
        img = Image.open(io.BytesIO(buf[ini:ini + v['byteLength']]))
        maior_textura = max(maior_textura, max(img.size))
        assert max(img.size) <= 2048
    assert not doc.get('cameras') and not doc.get('animations')
    dim = [mx[i] - mn[i] for i in range(3)]
    erro = [abs(dim[i] / alvo[i] - 1) for i in range(3)]
    centro_x, centro_z = (mn[0] + mx[0]) / 2, (mn[2] + mx[2]) / 2
    return {'triangulos': tris, 'largura_altura_profundidade_m': [round(d, 4) for d in dim], 'alvo_m': alvo,
            'erro_relativo': [round(e, 4) for e in erro], 'maior_textura_px': maior_textura, 'materiais': len(doc['materials']),
            'origem_base_centro': {'min_y': round(mn[1], 4), 'centro_x': round(centro_x, 4), 'centro_z': round(centro_z, 4)},
            'tamanho_arquivo_kb': round(caminho.stat().st_size / 1024), 'ok': max(erro) <= 0.05 and abs(mn[1]) < 0.002 and abs(centro_x) < 0.003 and abs(centro_z) < 0.003}


if __name__ == '__main__':
    res = {}
    for nome, c in CFG.items():
        if nome.startswith('_'):
            continue
        for sufixo in ('', '_estilizada'):
            arq = PASTA / f'{nome}{sufixo}.glb'
            if arq.exists():
                res[arq.name] = verificar(arq, c['alvo_largura_altura_profundidade_m'])
                r = res[arq.name]
                print(f"{arq.name:38s} tri={r['triangulos']:5d} dim={r['largura_altura_profundidade_m']} erro%={[round(e*100,1) for e in r['erro_relativo']]} tex={r['maior_textura_px']} {r['tamanho_arquivo_kb']}KB {'OK' if r['ok'] else 'FALHA'}")
    SAIDA.parent.mkdir(parents=True, exist_ok=True)
    SAIDA.write_text(json.dumps(res, indent=1, ensure_ascii=False))
