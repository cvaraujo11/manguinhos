"""Auditoria independente E: mede o GLB entregue sem alterar sua importação."""
import collections
import hashlib
import importlib.util
import json
from pathlib import Path

import numpy as np

RAIZ = Path(__file__).resolve().parents[3]
spec = importlib.util.spec_from_file_location('prontidao', RAIZ / 'ferramentas/ia3d/verificar_prontidao.py')
v = importlib.util.module_from_spec(spec)
spec.loader.exec_module(v)
SAIDA = RAIZ / 'docs/rua_manguinhos/qualidade'
ALVOS = {
    'casa_a': [6, 6.3, 7], 'casa_b': [5, 3.6, 7], 'casa_c_comercio': [7, 6.5, 7],
    'muro_modulo': [2, 1.9, .2], 'muro_modulo_b': [2, 1.9, .2], 'muro_pilar': [.3, 2.05, .3],
    'portao_social': [1, 2.1, .12], 'portao_garagem': [3, 2.2, .12],
    'pavimento_trecho': [8, .15, 9.6], 'pavimento_trecho_b': [8, .15, 9.6],
    'poste': [.9, 9.5, 1.8], 'caixa_dagua': [1.5, 1.1, 1.5],
    'arvore_calcada': [4.5, 6.5, 4.5], 'vaso_espada': [.45, .9, .45],
    'touceira_mato': [.6, .35, .6], 'touceira_mato_b': [.6, .35, .6],
    'conteiner_lixo': [.58, 1.07, .73], 'engradados': [.7, .9, .5],
    'conjunto_bar': [1.6, .9, 1.6],
}


def medir(arq, manifesto):
    doc, buf, pasta = v.ler_glb(arq)
    pontos, colisoes, primitivas = [], [], []
    tris_visuais = tris_colisao = 0

    def visitar(i, pai, colisao=False):
        nonlocal tris_visuais, tris_colisao
        no = doc['nodes'][i]
        t = pai @ v.matriz(no)
        colisao = colisao or no.get('name', '').endswith(('-colonly', '-convcolonly'))
        if colisao:
            colisoes.append(no.get('name', ''))
        if 'mesh' in no:
            for p in doc['meshes'][no['mesh']]['primitives']:
                tri = v.contar_triangulos(doc, p)
                if colisao:
                    tris_colisao += tri
                    continue
                tris_visuais += tri
                pos = v.ler_accessor(doc, buf, p['attributes']['POSITION'])
                pontos.append((np.c_[pos, np.ones(len(pos))] @ t.T)[:, :3])
                info = {'no': no.get('name'), 'triangulos': tri}
                uv = p['attributes'].get('TEXCOORD_0')
                if uv is not None:
                    uv = v.ler_accessor(doc, buf, uv)
                    info['uv_min'] = uv.min(0).tolist()
                    info['uv_max'] = uv.max(0).tolist()
                    info['vertices_uv_fora_01'] = int(np.any((uv < -1e-5) | (uv > 1.00001), axis=1).sum())
                else:
                    info['uv_ausente'] = True
                norm = p['attributes'].get('NORMAL')
                if norm is None:
                    info['normal_ausente'] = True
                elif p.get('mode', 4) == 4:
                    n = v.ler_accessor(doc, buf, norm)
                    idx = v.ler_accessor(doc, buf, p['indices']).ravel() if 'indices' in p else np.arange(len(pos))
                    idx = idx.reshape(-1, 3)
                    a, b, c = pos[idx[:, 0]], pos[idx[:, 1]], pos[idx[:, 2]]
                    faces = np.cross(b-a, c-a)
                    area = np.linalg.norm(faces, axis=1)
                    medias = n[idx].mean(1)
                    dot = (faces * medias).sum(1)
                    info['tri_normais_opostas_ao_winding'] = int(((dot < -1e-8) & (area > 1e-9)).sum())
                    info['tri_degenerados'] = int((area <= 1e-9).sum())
                    info['normais_nao_unitarias'] = int((np.abs(np.linalg.norm(n, axis=1)-1) > .01).sum())
                    # Em componentes fechados, volume negativo indica orientação global invertida.
                    coords = np.round(pos, 5)
                    _, solda = np.unique(coords, axis=0, return_inverse=True)
                    faces_idx = solda[idx]
                    arestas = collections.Counter(tuple(sorted((int(f[j]), int(f[(j+1)%3])))) for f in faces_idx for j in range(3))
                    fechada = bool(arestas) and all(n == 2 for n in arestas.values())
                    volume = float(np.einsum('ij,ij->i', a, np.cross(b,c)).sum()/6)
                    info.update(malha_fechada=fechada, volume_assinado_m3=volume,
                                volume_negativo_fechado=fechada and volume < -1e-7)
                primitivas.append(info)
        for filho in no.get('children', []):
            visitar(filho, t, colisao)

    for i in v.nos_raiz(doc):
        visitar(i, np.eye(4))
    pts = np.concatenate(pontos)
    mn, mx = pts.min(0), pts.max(0)
    dim = mx-mn
    alvo = ALVOS.get(arq.stem.removeprefix('rua_'))
    tamanhos, erros_imagens = v.checar_texturas(doc, buf, pasta)
    materiais = []
    for mat in doc.get('materials', []):
        pbr = mat.get('pbrMetallicRoughness', {})
        materiais.append({'nome': mat.get('name'), 'metallic_explicito': 'metallicFactor' in pbr,
                          'roughness_explicito': 'roughnessFactor' in pbr,
                          'metallic': pbr.get('metallicFactor', 1), 'roughness': pbr.get('roughnessFactor', 1),
                          'alfa': mat.get('alphaMode', 'OPAQUE'), 'dupla_face': mat.get('doubleSided', False),
                          'normal': 'normalTexture' in mat})
    meta = manifesto.get(arq.stem)
    return dict(id=arq.stem, sha256=hashlib.sha256(arq.read_bytes()).hexdigest(),
                dimensoes_visuais_lap_m=dim.tolist(), min_visual=mn.tolist(), max_visual=mx.tolist(),
                alvo_lap_m=alvo, desvio_percentual=((dim/np.array(alvo)-1)*100).tolist() if alvo else None,
                triangulos_visuais=tris_visuais, triangulos_colisao=tris_colisao,
                colisoes=sorted(set(colisoes)), texturas_px=tamanhos, erros_imagens=erros_imagens,
                materiais=materiais, primitivas=primitivas,
                manifesto_presente=meta is not None, manifesto_chaves=sorted(meta) if meta else [],
                sha_manifesto_confere=(meta.get('sha256') == hashlib.sha256(arq.read_bytes()).hexdigest()) if meta and 'sha256' in meta else None,
                aprovacao_manifesto={k:meta.get(k) for k in ['aprovacao_tecnica', 'aprovacao_visual']} if meta else {})


def main():
    manifestos = {}
    for agente in 'BC':
        d = json.loads((RAIZ / f'ferramentas/ia3d/rua_manguinhos/manifesto_{agente}.json').read_text())
        for a in d['assets']:
            manifestos[a['id']] = a
    assets = [medir(a, manifestos) for a in sorted((RAIZ/'game/assets/modelos/ia/rua_manguinhos').glob('*.glb'))]
    planta = json.loads((RAIZ/'game/cenas/poc/RuaManguinhos.planta.json').read_text())
    contagens = collections.Counter(p['asset'] for p in planta['pecas'])
    somas = [{'id': a['id'], 'instancias': contagens[a['id']], 'tri_por_asset': a['triangulos_visuais'],
              'tri_instanciados': contagens[a['id']]*a['triangulos_visuais']} for a in assets]
    saida = dict(agente='E', metodo='GLB final; transforms completos; geometria de colisão excluída das medidas visuais',
                 limites='Normais: winding e volume fechado são indícios; não provam orientação externa de cada componente. UV: intervalo, sem prova de sobreposição.',
                 assets=assets, cena=somas, triangulos_glb_instanciados=sum(s['tri_instanciados'] for s in somas),
                 instancias_bloqueio=contagens['bloqueio'],
                 planta_documental_igual_execucao=(RAIZ/'docs/rua_manguinhos/planta.json').read_bytes() == (RAIZ/'game/cenas/poc/RuaManguinhos.planta.json').read_bytes())
    SAIDA.mkdir(parents=True, exist_ok=True)
    (SAIDA/'auditoria_glbs.json').write_text(json.dumps(saida, indent=2, ensure_ascii=False)+'\n')
    for a in assets:
        problemas = [f'{d:+.1f}%' for d in a['desvio_percentual'] or [] if abs(d)>5]
        print(a['id'], 'LAP=' + ','.join(f'{x:.3f}' for x in a['dimensoes_visuais_lap_m']),
              f"tri={a['triangulos_visuais']}", 'desvios>5%=' + ','.join(problemas))
    print('Triângulos GLB instanciados:', saida['triangulos_glb_instanciados'])


if __name__ == '__main__':
    main()
