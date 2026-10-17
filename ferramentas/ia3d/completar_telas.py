"""Acrescenta aos *_tela.json a sugestao de integracao: onde pôr o glb no nó pai (mesmo centro da base do Kenney) e onde
cai o marcador da tela nesse nó. Não edita a cena.

python3 ferramentas/ia3d/completar_telas.py
"""
import json
from pathlib import Path

REPO = Path(__file__).resolve().parents[2]
PASTA = REPO / 'game/assets/modelos/ia/moveis'
CFG = json.loads((Path(__file__).with_name('moveis_quarto.json')).read_text())

for nome in ('monitor_lcd', 'notebook_servidor'):
    arq = PASTA / f'{nome}_tela.json'
    d = json.loads(arq.read_text())
    base = CFG[nome]['kenney_centro_da_base_no_pai_godot']
    centro = d['centro_tela_m']
    d['sugestao_integracao'] = {
        'no_pai': CFG[nome]['no_na_cena'],
        'posicao_do_glb_no_pai_godot': base,
        'escala_do_glb': [1, 1, 1],
        'marcador_tela_no_pai_godot': [round(base[i] + centro[i], 4) for i in range(3)],
        'tamanho_marcador_tela_m': d['tamanho_visivel_m'],
        'nota': 'O glb já tem as medidas efetivas do Kenney (escala 1). Antes o marcador Tela do monitor ficava em (0, -0.075, 0.026) com tamanho (0.54, 0.33).',
    }
    arq.write_text(json.dumps(d, indent=1, ensure_ascii=False))
    print(nome, d['sugestao_integracao']['marcador_tela_no_pai_godot'])
