"""Blender: mede o tamanho EFETIVO de cada móvel do Kenney na cena do quarto (bounds do glb com os transforms
dos nós + escala e posição do nó em Quarto.tscn). Eixos Godot: x largura, y altura, z profundidade; frente = +z.

blender -b --python ferramentas/ia3d/medir_kenney.py -- <pasta kenney_furniture> <saida.json>
Posições em relação ao nó pai do Modelo (Mesa, Monitor, Cama, Estante, Servidor) ou à cena (Teclado, Mouse).
"""
import json
import sys
from pathlib import Path
import bpy
from mathutils import Vector

# nome: (glb, escala Godot (x,y,z), posição do modelo no pai (x,y,z))
ITENS = {
    'mesa_mdf': ('table.glb', (1.7836, 2.3242, 1.4765), (-0.75, 0, 0.33)),
    'monitor_lcd': ('computerScreen.glb', (1.43, 1.43, 1.43), (-0.281, -0.32, 0.074)),
    'teclado': ('computerKeyboard.glb', (1.56, 0.8, 1.27), (-0.37, 0.76, -1.095)),
    'mouse': ('computerMouse.glb', (1.2, 1.2, 1.2), (0.22, 0.76, -1.079)),
    'cama_solteiro': ('bedSingle.glb', (1.611, 1.467, 1.733), (-1.0805, 0, 0.975)),
    'estante_baixa': ('bookcaseOpenLow.glb', (1.25, 1.55, 1.36), (-0.25, 0, 0.17)),
    'livros_estante': ('books.glb', (1.7, 1.7, 1.7), (-0.2275, 0.32, 0.08)),
    'caixa_papelao': ('cardboardBoxClosed.glb', (1, 1, 1), (-0.106, 0.02, 0.106)),
    'notebook_servidor': ('laptop.glb', (1.25, 1.25, 1.25), (-0.165, 0, 0.15)),
}

pasta = Path(sys.argv[sys.argv.index('--') + 1])
saida = Path(sys.argv[sys.argv.index('--') + 2])
resultado = {}
for nome, (arquivo, esc, pos) in ITENS.items():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.gltf(filepath=str(pasta / arquivo))
    pts = []
    for o in bpy.context.scene.objects:
        if o.type == 'MESH':
            for c in o.bound_box:
                pts.append(o.matrix_world @ Vector(c))
    # Blender (x, y, z) -> Godot/glTF (x, z, -y)
    g = [(p.x, p.z, -p.y) for p in pts]
    mn = [min(p[i] for p in g) for i in range(3)]
    mx = [max(p[i] for p in g) for i in range(3)]
    bruto = [mx[i] - mn[i] for i in range(3)]
    mn_c = [mn[i] * esc[i] + pos[i] for i in range(3)]
    mx_c = [mx[i] * esc[i] + pos[i] for i in range(3)]
    resultado[nome] = {
        'glb': arquivo, 'escala': esc, 'posicao_modelo': pos,
        'bruto_lax_p': [round(bruto[0], 4), round(bruto[1], 4), round(bruto[2], 4)],
        'efetivo_largura_altura_prof': [round((mx_c[i] - mn_c[i]), 4) for i in range(3)],
        'min_no_pai': [round(v, 4) for v in mn_c], 'max_no_pai': [round(v, 4) for v in mx_c],
        'centro_base_no_pai': [round((mn_c[0] + mx_c[0]) / 2, 4), round(mn_c[1], 4), round((mn_c[2] + mx_c[2]) / 2, 4)],
        'triangulos': sum(len(o.data.polygons) for o in bpy.context.scene.objects if o.type == 'MESH'),
    }
    print(nome, resultado[nome]['efetivo_largura_altura_prof'], resultado[nome]['centro_base_no_pai'], flush=True)
saida.write_text(json.dumps(resultado, indent=1))
