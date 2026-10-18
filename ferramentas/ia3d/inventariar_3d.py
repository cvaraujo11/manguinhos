"""Inventário técnico dos GLBs entregues, sem Blender nem importação do Godot.

python3 ferramentas/ia3d/inventariar_3d.py
Requer NumPy e Pillow, como os verificadores deste diretório. Não altera modelos.
As medidas incluem a hierarquia da cena glTF, antes da escala aplicada pelo jogo.
"""
import argparse
from collections import Counter, defaultdict
import hashlib
import io
import json
from pathlib import Path

from PIL import Image

from medir_origem import ler_glb, vertices_no_mundo

REPO = Path(__file__).resolve().parents[2]
MODELOS = REPO / 'game/assets/modelos'


def inventariar(caminho):
    doc, buf = ler_glb(caminho)
    vertices, nomes = vertices_no_mundo(doc, buf)
    minimo, maximo = vertices.min(axis=0), vertices.max(axis=0)
    triangulos = superficies = 0

    def visitar(idx):
        nonlocal triangulos, superficies
        no = doc['nodes'][idx]
        if 'mesh' in no:
            for p in doc['meshes'][no['mesh']]['primitives']:
                modo = p.get('mode', 4)
                if modo not in (4, 5, 6):
                    raise ValueError(f'{caminho}: primitiva não triangular, modo {modo}')
                contagem = doc['accessors'][p.get('indices', p['attributes']['POSITION'])]['count']
                triangulos += contagem // 3 if modo == 4 else max(contagem - 2, 0)
                superficies += 1
        for filho in no.get('children', []):
            visitar(filho)

    for idx in doc['scenes'][doc.get('scene', 0)]['nodes']:
        visitar(idx)

    imagens = []
    for imagem in doc.get('images', []):
        if 'bufferView' in imagem:
            view = doc['bufferViews'][imagem['bufferView']]
            inicio = view.get('byteOffset', 0)
            fonte = io.BytesIO(buf[inicio:inicio + view['byteLength']])
        else:
            raise ValueError(f'{caminho}: imagem externa; inventário precisa tratar {imagem.get("uri")}')
        with Image.open(fonte) as img:
            imagens.append(list(img.size))

    return {
        'arquivo': caminho.relative_to(REPO).as_posix(),
        'recurso_godot': 'res://' + caminho.relative_to(REPO / 'game').as_posix(),
        'grupo': caminho.parent.relative_to(MODELOS).as_posix(),
        'nome': caminho.stem,
        'bytes': caminho.stat().st_size,
        'sha256': hashlib.sha256(caminho.read_bytes()).hexdigest(),
        'dimensoes_LxAxP_m': (maximo - minimo).round(4).tolist(),
        'minimo_m': minimo.round(4).tolist(),
        'maximo_m': maximo.round(4).tolist(),
        'centro_base_m': [round(float((minimo[0] + maximo[0]) / 2), 4),
                          round(float(minimo[1]), 4),
                          round(float((minimo[2] + maximo[2]) / 2), 4)],
        'triangulos_cena_gltf': triangulos,
        'superficies_cena_gltf': superficies,
        'nos_com_malha': len(nomes),
        'materiais': len(doc.get('materials', [])),
        'imagens_px': imagens,
        'animacoes_gltf': len(doc.get('animations', [])),
    }


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--saida', type=Path, default=REPO / 'docs/INVENTARIO_3D.json')
    args = parser.parse_args()
    modelos = [inventariar(p) for p in sorted(MODELOS.rglob('*.glb'))]
    hashes = defaultdict(list)
    for modelo in modelos:
        hashes[modelo['sha256']].append(modelo['arquivo'])
    resultado = {
        'escopo': 'GLBs em game/assets/modelos; não inclui malhas geradas em C# nem transformações das cenas Godot',
        'metodo': 'Vértices e triângulos da cena glTF padrão, com a hierarquia de nós aplicada; dimensões em metros, L × A × P; deduplicação por SHA-256 do arquivo completo. Contagens técnicas não equivalem a aprovação visual ou medição de FPS.',
        'totais': {
            'arquivos_glb': len(modelos),
            'conteudos_distintos': len(hashes),
            'bytes': sum(m['bytes'] for m in modelos),
            'maior_contagem_triangulos_por_glb': max(m['triangulos_cena_gltf'] for m in modelos),
        },
        'por_grupo': dict(sorted(Counter(m['grupo'] for m in modelos).items())),
        'arquivos_identicos': [v for v in hashes.values() if len(v) > 1],
        'modelos': modelos,
    }
    args.saida.parent.mkdir(parents=True, exist_ok=True)
    args.saida.write_text(json.dumps(resultado, ensure_ascii=False, indent=2) + '\n')
    print(json.dumps(resultado['totais'], ensure_ascii=False))
    print(f'Inventário: {args.saida}')


if __name__ == '__main__':
    main()
