"""Gera as plantas de estudo das outras cenas do jogo em SVG, JSON e PNG.

Cenas cobertas:
1. Quarto da protagonista (game/cenas/Quarto.tscn -> docs/quarto/)
2. Laboratório do Colégio Imperial (game/cenas/Laboratorio.tscn -> docs/laboratorio/)
3. Gráfica rápida do bairro (game/cenas/Grafica.tscn -> docs/grafica/)
4. Sede da Guanabara Jr. (game/cenas/poc/SalaGuanabaraJr.tscn -> docs/guanabara_jr/)

Uso:
    python3 ferramentas/gerar_plantas_cenas.py
"""
from html import escape
import json
import math
from pathlib import Path
import subprocess

RAIZ = Path(__file__).resolve().parents[1]
INVENTARIO_PATH = RAIZ / 'docs/INVENTARIO_3D.json'


def carregar_acervo():
    inventario = json.loads(INVENTARIO_PATH.read_text())
    return {m['arquivo'].removeprefix('game/assets/modelos/'): m for m in inventario['modelos']}


def criar_dados_quarto(acervo):
    # Dimensões do quarto: x de -2 a 2 (4.0m), z de -1.7 a 1.7 (3.4m), y de 0 a 2.6m
    # Origem Godot no centro (0, 0, 0).
    # Coordenadas da planta: X de 0 a 4.0m, Z de 0 a 3.4m (Z+ para a frente / porta).
    # Godot.X = Planta.X - 2.0; Godot.Z = Planta.Z - 1.7; Godot.Y = Altura
    largura, profundidade, pe_direito = 4.0, 3.4, 2.6
    ambientes = [{
        "id": "quarto_dormitorio",
        "numero": "01",
        "nome": "QUARTO E HOMELAB",
        "retangulo_xz_m": [0.1, 0.1, 3.8, 3.2],
        "cor": "#F2EBE1",
        "rotulo_xz_m": [2.0, 1.7],
        "area_livre_m2": 12.16
    }]
    paredes = [
        {"id": "parede_fundo", "retangulo_xz_m": [0.0, 0.0, 4.0, 0.1], "tipo": "tijolo_cru", "espessura_m": 0.1},
        {"id": "parede_frente", "retangulo_xz_m": [0.0, 3.3, 4.0, 0.1], "tipo": "reboco", "espessura_m": 0.1},
        {"id": "parede_esquerda", "retangulo_xz_m": [0.0, 0.1, 0.1, 3.2], "tipo": "reboco_janela", "espessura_m": 0.1},
        {"id": "parede_direita", "retangulo_xz_m": [3.9, 0.1, 0.1, 3.2], "tipo": "reboco", "espessura_m": 0.1},
    ]
    portas = [
        {"id": "porta_quarto", "parede": "parede_frente", "inicio_m": 0.6, "largura_livre_m": 0.8, "tipo": "madeira_giro", "altura_livre_m": 2.1, "liga": ["quarto", "corredor_casa"]}
    ]
    janelas = [
        {"id": "janela_grade", "parede": "parede_esquerda", "inicio_m": 0.8, "largura_m": 1.2, "peitoril_m": 1.0, "verga_m": 2.1, "tipo": "grade_ferro_verde", "vista": "Laje vizinha e Castelo Mourisco"}
    ]

    pecas = []
    def add_peca(id_peca, modelo, x_godot, y_godot, z_godot, rot_y=0, papel='objeto', rotulo='', piso=True, escala=1.0):
        m = acervo.get(modelo)
        if m:
            lx, ly, lz = m['dimensoes_LxAxP_m']
            lx *= escala; ly *= escala; lz *= escala
            recurso = m['recurso_godot']
            arquivo = m['arquivo']
        else:
            lx, ly, lz = 0.5, 0.5, 0.5
            recurso = f"res://assets/modelos/{modelo}"
            arquivo = f"game/assets/modelos/{modelo}"
        w, d = (lz, lx) if (rot_y % 180 != 0) else (lx, lz)
        x_planta = round(x_godot + 2.0, 4)
        z_planta = round(z_godot + 1.7, 4)
        pecas.append({
            "id": id_peca,
            "ambiente": "quarto_dormitorio",
            "papel": papel,
            "modelo": arquivo,
            "recurso_godot": recurso,
            "centro_base_godot_m": [x_godot, y_godot, z_godot],
            "centro_base_planta_m": [x_planta, y_godot, z_planta],
            "rotacao_y_graus": rot_y,
            "dimensoes_modelo_m": [round(lx, 3), round(ly, 3), round(lz, 3)],
            "retangulo_xz_m": [round(x_planta - w/2, 4), round(z_planta - d/2, 4), round(w, 4), round(d, 4)],
            "bloqueia_piso": piso,
            "rotulo": rotulo
        })

    # Móveis do quarto
    add_peca('mesa_mdf', 'ia/moveis/mesa_mdf.glb', 0.1, 0, -1.33, rot_y=0, papel='mesa', rotulo='Mesa MDF')
    add_peca('monitor_lcd', 'ia/moveis/monitor_lcd.glb', 0.1, 0.76, -1.33, rot_y=0, papel='monitor', rotulo='PC Homelab', piso=False)
    add_peca('teclado', 'ia/moveis/teclado.glb', 0.1, 0.76, -1.13, rot_y=0, papel='periferico', piso=False)
    add_peca('mouse', 'ia/moveis/mouse.glb', 0.41, 0.76, -1.13, rot_y=0, papel='periferico', piso=False)
    add_peca('gabinete_aberto', 'carioca/gabinete_bege.glb', 0.62, 0.76, -1.38, rot_y=0, papel='gabinete', rotulo='Gabinete aberto', piso=False)
    add_peca('cadeira_plastico', 'ia/cadeira_plastico.glb', -0.1, 0, -0.72, rot_y=8, papel='cadeira', rotulo='Cadeira')
    add_peca('cama_solteiro', 'ia/moveis/cama_solteiro.glb', 1.45, 0, 0.45, rot_y=0, papel='cama', rotulo='Cama solteiro')
    add_peca('estante_baixa', 'ia/moveis/estante_baixa.glb', -1.65, 0, -1.45, rot_y=0, papel='armario', rotulo='Estante baixa')
    add_peca('livros_estante', 'ia/moveis/livros_estante.glb', -1.65, 0.62, -1.45, rot_y=0, papel='objeto', piso=False)
    add_peca('notebook_servidor', 'ia/moveis/notebook_servidor.glb', -1.65, 0.62, -1.45, rot_y=0, papel='gabinete', rotulo='Servidor local', piso=False)
    add_peca('caixa_papelao', 'ia/moveis/caixa_papelao.glb', -1.65, 0, -0.95, rot_y=0, papel='objeto', rotulo='Caixa cabos')
    add_peca('roteador_operadora', 'ia/quarto/roteador_domestico.glb', -1.4, 1.46, -1.56, rot_y=0, papel='roteador', rotulo='Roteador Wi-Fi', piso=False)
    add_peca('ventilador_coluna', 'ia/ventilador_coluna.glb', -1.55, 0, 0.9, rot_y=138, papel='objeto', rotulo='Ventilador')
    add_peca('mochila', 'ia/mochila.glb', 0.9, 0, 1.45, rot_y=20, papel='objeto', rotulo='Mochila')
    add_peca('chinelo_dedo', 'ia/quarto/chinelo_dedo.glb', 0.9, 0, 0.35, rot_y=-70, papel='objeto')
    add_peca('luminaria', 'ia/quarto/luminaria_articulada.glb', -0.5, 0.76, -1.5, rot_y=25, papel='objeto', piso=False)
    add_peca('jiboia_vaso', 'ia/quarto/jiboia_vaso.glb', -1.88, 1.04, 0.05, rot_y=0, papel='objeto', piso=False, escala=0.65)
    add_peca('pilha_apostilas', 'ia/quarto/pilha_apostilas.glb', -0.95, 0, -1.45, rot_y=12, papel='objeto')

    reservas = [
        {"id": "reserva_manobra_centro", "centro_xz_m": [2.0, 2.0], "raio_m": 0.65, "funcao": "circulação livre e manobra entre cama, mesa e porta"}
    ]
    rotas_verificadas = [
        {"origem": "porta_quarto", "destino": "mesa_mdf", "distancia_m": 2.2, "status": "livre"},
        {"origem": "porta_quarto", "destino": "cama_solteiro", "distancia_m": 1.4, "status": "livre"},
        {"origem": "porta_quarto", "destino": "estante_baixa", "distancia_m": 2.6, "status": "livre"}
    ]

    return {
        "versao": 1,
        "cena": "Quarto.tscn",
        "nome": "Quarto da protagonista (Manguinhos)",
        "estado": "cena navegável com montagem de primitivas e móveis IA",
        "referencia": "docs/IDENTIDADE_VISUAL.md seção 9.1; LORE.md",
        "unidades": "metros",
        "edificio": {
            "largura_m": largura,
            "profundidade_m": profundidade,
            "area_bruta_m2": round(largura * profundidade, 2),
            "pe_direito_m": pe_direito,
            "paredes_externas_m": 0.1,
            "piso_y_m": 0.0
        },
        "coordenadas": {
            "planta": "X para a direita; Z para a frente/porta (parte inferior)",
            "godot": "X = planta.X - 2.0; Y = altura_apoio; Z = planta.Z - 1.7; origem no centro do quarto",
            "ancoragem": "centro_base do objeto"
        },
        "ambientes": ambientes,
        "paredes": paredes,
        "portas": portas,
        "janelas": janelas,
        "pecas": pecas,
        "reservas": reservas,
        "rotas_verificadas": rotas_verificadas
    }


def criar_dados_laboratorio(acervo):
    # Dimensões do laboratório: x de -3.2 a 3.2 (6.4m), z de -4.2 a 4.2 (8.4m), pé-direito 3.4m
    # Origem Godot no centro. Planta: X de 0 a 6.4, Z de 0 a 8.4 (Z+ para a porta do corredor).
    # Godot.X = Planta.X - 3.2; Godot.Z = Planta.Z - 4.2; Godot.Y = Altura
    largura, profundidade, pe_direito = 6.4, 8.4, 3.4
    ambientes = [
        {"id": "bancadas_alunos", "numero": "01", "nome": "BANCADAS DE ALUNOS", "retangulo_xz_m": [0.3, 2.0, 4.2, 5.8], "cor": "#E2EEF1", "rotulo_xz_m": [2.4, 4.8], "area_livre_m2": 24.36},
        {"id": "posto_docente", "numero": "02", "nome": "MESA DO PROFESSOR", "retangulo_xz_m": [4.0, 0.4, 2.1, 2.2], "cor": "#F3E7D5", "rotulo_xz_m": [5.0, 1.5], "area_livre_m2": 4.62},
        {"id": "projecao_quadros", "numero": "03", "nome": "PROJEÇÃO E QUADROS", "retangulo_xz_m": [1.0, 0.3, 3.0, 1.5], "cor": "#E8EADC", "rotulo_xz_m": [2.5, 0.9], "area_livre_m2": 4.5},
        {"id": "infraestrutura_rack", "numero": "04", "nome": "INFRAESTRUTURA E REDE", "retangulo_xz_m": [4.8, 2.6, 1.3, 3.8], "cor": "#EFE5DC", "rotulo_xz_m": [5.5, 4.2], "area_livre_m2": 4.94},
        {"id": "acesso_corredor", "numero": "05", "nome": "ACESSO E CORREDOR", "retangulo_xz_m": [4.8, 6.4, 1.3, 1.7], "cor": "#E5EFE7", "rotulo_xz_m": [5.5, 7.2], "area_livre_m2": 2.21}
    ]
    paredes = [
        {"id": "parede_fundo_quadro", "retangulo_xz_m": [0.0, 0.0, 6.4, 0.15], "tipo": "alvenaria_barrado", "espessura_m": 0.15},
        {"id": "parede_frente_aviso", "retangulo_xz_m": [0.0, 8.25, 6.4, 0.15], "tipo": "alvenaria_barrado", "espessura_m": 0.15},
        {"id": "parede_esquerda_janelas", "retangulo_xz_m": [0.0, 0.15, 0.3, 8.1], "tipo": "cantaria_antiga_30cm", "espessura_m": 0.3},
        {"id": "parede_direita_porta", "retangulo_xz_m": [6.25, 0.15, 0.15, 8.1], "tipo": "alvenaria_barrado", "espessura_m": 0.15},
    ]
    portas = [
        {"id": "porta_lab_corredor", "parede": "parede_direita_porta", "inicio_m": 6.75, "largura_livre_m": 0.9, "tipo": "madeira_giro_75graus", "altura_livre_m": 2.1, "liga": ["laboratorio", "corredor_2andar"]}
    ]
    janelas = [
        {"id": "janela_centro_sul", "parede": "parede_esquerda_janelas", "inicio_m": 1.0, "largura_m": 1.2, "peitoril_m": 0.95, "verga_m": 2.95, "tipo": "madeira_bandeira_vidro", "vista": "Sobrado imperial azulejado"},
        {"id": "janela_centro_meio", "parede": "parede_esquerda_janelas", "inicio_m": 3.6, "largura_m": 1.2, "peitoril_m": 0.95, "verga_m": 2.95, "tipo": "madeira_bandeira_vidro", "vista": "Edifício eclético rua larga"},
        {"id": "janela_centro_norte", "parede": "parede_esquerda_janelas", "inicio_m": 6.2, "largura_m": 1.2, "peitoril_m": 0.95, "verga_m": 2.95, "tipo": "madeira_bandeira_vidro", "vista": "Torres e sobrados Centro"}
    ]

    pecas = []
    def add_peca(id_peca, ambiente, modelo, x_godot, y_godot, z_godot, rot_y=0, papel='objeto', rotulo='', piso=True, escala=1.0):
        m = acervo.get(modelo)
        if m:
            lx, ly, lz = m['dimensoes_LxAxP_m']
            lx *= escala; ly *= escala; lz *= escala
            recurso = m['recurso_godot']
            arquivo = m['arquivo']
        else:
            lx, ly, lz = 0.5, 0.5, 0.5
            recurso = f"res://assets/modelos/{modelo}"
            arquivo = f"game/assets/modelos/{modelo}"
        w, d = (lz, lx) if (rot_y % 180 != 0) else (lx, lz)
        x_planta = round(x_godot + 3.2, 4)
        z_planta = round(z_godot + 4.2, 4)
        pecas.append({
            "id": id_peca,
            "ambiente": ambiente,
            "papel": papel,
            "modelo": arquivo,
            "recurso_godot": recurso,
            "centro_base_godot_m": [x_godot, y_godot, z_godot],
            "centro_base_planta_m": [x_planta, y_godot, z_planta],
            "rotacao_y_graus": rot_y,
            "dimensoes_modelo_m": [round(lx, 3), round(ly, 3), round(lz, 3)],
            "retangulo_xz_m": [round(x_planta - w/2, 4), round(z_planta - d/2, 4), round(w, 4), round(d, 4)],
            "bloqueia_piso": piso,
            "rotulo": rotulo
        })

    # 3 bancadas de alunos com 9 postos
    fileiras = [-1.4, 0.65, 2.7]
    lugar = 1
    for f_idx, zb in enumerate(fileiras):
        add_peca(f'bancada_{f_idx+1}', 'bancadas_alunos', 'ia/laboratorio/bancada_laboratorio.glb', -0.5, 0, zb, 0, papel='mesa', rotulo=f'Bancada {f_idx+1}')
        tampo = 0.76
        for s in range(3):
            x = -1.3 + s * 0.8
            p_id = f"pc_{lugar:02d}"
            add_peca(f'{p_id}_mon', 'bancadas_alunos', 'ia/laboratorio/monitor_lcd_17.glb', x + 0.08, tampo, zb - 0.12, rot_y=0, papel='monitor', rotulo=f'PC {lugar:02d}', piso=False)
            add_peca(f'{p_id}_cpu', 'bancadas_alunos', 'ia/laboratorio/gabinete_preto_antigo.glb', x - 0.24, tampo, zb - 0.06, rot_y=0, papel='gabinete', piso=False)
            add_peca(f'{p_id}_tec', 'bancadas_alunos', 'ia/moveis/teclado.glb', x + 0.08, tampo, zb + 0.16, rot_y=0, papel='periferico', piso=False)
            add_peca(f'{p_id}_cad', 'bancadas_alunos', 'ia/laboratorio/cadeira_polipropileno_azul.glb', x + 0.05, 0, zb + 0.62, rot_y=180, papel='cadeira', rotulo=f'Cadeira {lugar:02d}')
            add_peca(f'{p_id}_est', 'bancadas_alunos', 'ia/laboratorio/estabilizador.glb', x - 0.05, 0, zb - 0.2, rot_y=0, papel='objeto', piso=False)
            lugar += 1

    # Mesa do professor
    add_peca('mesa_professor', 'posto_docente', 'ia/sede/mesa_escritorio.glb', 1.6, 0, -3.0, 180, papel='mesa', rotulo='Mesa do Professor')
    add_peca('pc_prof_mon', 'posto_docente', 'ia/laboratorio/monitor_lcd_17.glb', 1.75, 0.76, -2.85, 190, papel='monitor', rotulo='PC Docente', piso=False)
    add_peca('pc_prof_cpu', 'posto_docente', 'ia/laboratorio/gabinete_preto_antigo.glb', 1.15, 0.76, -2.9, 180, papel='gabinete', piso=False)
    add_peca('cadeira_prof', 'posto_docente', 'ia/sede/cadeira_giratoria.glb', 1.7, 0, -3.6, 10, papel='cadeira', rotulo='Cadeira giratória')
    add_peca('samambaia_prof', 'posto_docente', 'ia/laboratorio/samambaia_vaso.glb', 2.15, 0.76, -2.85, 30, papel='objeto', piso=False, escala=0.7)

    # Quadros e Projeção
    add_peca('quadro_rede', 'projecao_quadros', 'ia/laboratorio/quadro_branco.glb', -1.15, 1.55, -4.17, 0, papel='objeto', rotulo='Quadro Diagrama Rede', piso=False)
    add_peca('quadro_recados', 'projecao_quadros', 'ia/laboratorio/quadro_branco_apagado.glb', 0.15, 1.55, -4.17, 0, papel='objeto', rotulo='Quadro de Avisos', piso=False)
    add_peca('tela_projecao', 'projecao_quadros', 'ia/laboratorio/chamados/tela_projecao.glb', -0.5, 2.5, -4.15, 0, papel='objeto', rotulo='Tela Retrátil', piso=False)

    # Infraestrutura
    add_peca('rack_switch', 'infraestrutura_rack', 'carioca/rack_parede.glb', 3.14, 1.9, 0.6, -90, papel='rack', rotulo='Rack Switch', piso=False)
    add_peca('nobreak_rack', 'infraestrutura_rack', 'carioca/nobreak.glb', 2.95, 0, 0.6, -90, papel='objeto', rotulo='Nobreak')
    add_peca('armario_pecas', 'infraestrutura_rack', 'carioca/armario_aco.glb', 2.9, 0, -1.7, -90, papel='armario', rotulo='Armário Peças')
    add_peca('ar_condicionado', 'infraestrutura_rack', 'carioca/ar_condicionado_janela.glb', 3.1, 2.5, -0.5, -90, papel='objeto', rotulo='Ar de janela', piso=False)
    add_peca('extintor_lab', 'acesso_corredor', 'carioca/extintor.glb', 3.05, 0.25, 2.15, -90, papel='objeto', rotulo='Extintor')

    reservas = [
        {"id": "reserva_corredor_central", "centro_xz_m": [2.3, 4.2], "raio_m": 0.75, "funcao": "circulação livre entre as bancadas e a saída"},
        {"id": "reserva_cadeirante_frente", "centro_xz_m": [1.5, 6.9], "raio_m": 0.75, "funcao": "aproximação e giro livre de cadeira de rodas"}
    ]
    rotas_verificadas = [
        {"origem": "porta_lab_corredor", "destino": "pc_05", "distancia_m": 3.8, "status": "livre"},
        {"origem": "porta_lab_corredor", "destino": "pc_07", "distancia_m": 2.9, "status": "livre"},
        {"origem": "porta_lab_corredor", "destino": "mesa_professor", "distancia_m": 5.4, "status": "livre"}
    ]

    return {
        "versao": 1,
        "cena": "Laboratorio.tscn",
        "nome": "Laboratório de Informática (Colégio Imperial)",
        "estado": "cena navegável com montagem de código e chamados físicos",
        "referencia": "docs/INVENTARIO_3D_TELECENTRO.md; LORE.md",
        "unidades": "metros",
        "edificio": {
            "largura_m": largura,
            "profundidade_m": profundidade,
            "area_bruta_m2": round(largura * profundidade, 2),
            "pe_direito_m": pe_direito,
            "paredes_externas_m": 0.15,
            "piso_y_m": 0.0
        },
        "coordenadas": {
            "planta": "X para a direita; Z para a frente/porta do corredor",
            "godot": "X = planta.X - 3.2; Y = altura_apoio; Z = planta.Z - 4.2; origem no centro do laboratório",
            "ancoragem": "centro_base do objeto"
        },
        "ambientes": ambientes,
        "paredes": paredes,
        "portas": portas,
        "janelas": janelas,
        "pecas": pecas,
        "reservas": reservas,
        "rotas_verificadas": rotas_verificadas
    }


def criar_dados_grafica(acervo):
    # Dimensões da gráfica: x de -2.5 a 2.5 (5.0m), z de -2.25 a 2.25 (4.5m), pé-direito 3.0m
    # Origem Godot no centro. Planta: X de 0 a 5.0, Z de 0 a 4.5 (Z+ para a porta de enrolar / rua).
    # Godot.X = Planta.X - 2.5; Godot.Z = Planta.Z - 2.25; Godot.Y = Altura
    largura, profundidade, pe_direito = 5.0, 4.5, 3.0
    ambientes = [
        {"id": "atendimento_balcao", "numero": "01", "nome": "BALCÃO E ATENDIMENTO", "retangulo_xz_m": [1.2, 2.0, 2.6, 1.6], "cor": "#F3E7D5", "rotulo_xz_m": [2.5, 2.8], "area_livre_m2": 4.16},
        {"id": "parque_impressao", "numero": "02", "nome": "IMPRESSÃO E CÓPIAS", "retangulo_xz_m": [3.2, 0.2, 1.6, 1.8], "cor": "#E2EEF1", "rotulo_xz_m": [4.0, 1.1], "area_livre_m2": 2.88},
        {"id": "bancada_acabamento", "numero": "03", "nome": "ACABAMENTO E ENCADERNAÇÃO", "retangulo_xz_m": [0.2, 0.8, 1.6, 2.2], "cor": "#E8EADC", "rotulo_xz_m": [1.0, 1.9], "area_livre_m2": 3.52},
        {"id": "estoque_resmas", "numero": "04", "nome": "ESTOQUE DE PAPEL", "retangulo_xz_m": [0.2, 0.2, 1.4, 0.6], "cor": "#EFE5DC", "rotulo_xz_m": [0.9, 0.5], "area_livre_m2": 0.84},
        {"id": "espera_calcada", "numero": "05", "nome": "ESPERA E ENTRADA", "retangulo_xz_m": [0.2, 3.6, 4.6, 0.8], "cor": "#E5EFE7", "rotulo_xz_m": [2.5, 4.0], "area_livre_m2": 3.68}
    ]
    paredes = [
        {"id": "parede_fundo_comercial", "retangulo_xz_m": [0.0, 0.0, 5.0, 0.15], "tipo": "alvenaria_reboco", "espessura_m": 0.15},
        {"id": "parede_frente_rua", "retangulo_xz_m": [0.0, 4.35, 5.0, 0.15], "tipo": "porta_enrolar_comercial", "espessura_m": 0.15},
        {"id": "parede_esquerda", "retangulo_xz_m": [0.0, 0.15, 0.15, 4.2], "tipo": "alvenaria_reboco", "espessura_m": 0.15},
        {"id": "parede_direita", "retangulo_xz_m": [4.85, 0.15, 0.15, 4.2], "tipo": "alvenaria_reboco", "espessura_m": 0.15},
    ]
    portas = [
        {"id": "porta_enrolar_rua", "parede": "parede_frente_rua", "inicio_m": 0.6, "largura_livre_m": 3.2, "tipo": "enrolar_aco_recolhida", "altura_livre_m": 2.6, "liga": ["grafica", "calcada_manguinhos"]}
    ]
    janelas = []

    pecas = []
    def add_peca(id_peca, ambiente, modelo, x_godot, y_godot, z_godot, rot_y=0, papel='objeto', rotulo='', piso=True, escala=1.0):
        m = acervo.get(modelo)
        if m:
            lx, ly, lz = m['dimensoes_LxAxP_m']
            lx *= escala; ly *= escala; lz *= escala
            recurso = m['recurso_godot']
            arquivo = m['arquivo']
        else:
            lx, ly, lz = 0.5, 0.5, 0.5
            recurso = f"res://assets/modelos/{modelo}"
            arquivo = f"game/assets/modelos/{modelo}"
        w, d = (lz, lx) if (rot_y % 180 != 0) else (lx, lz)
        x_planta = round(x_godot + 2.5, 4)
        z_planta = round(z_godot + 2.25, 4)
        pecas.append({
            "id": id_peca,
            "ambiente": ambiente,
            "papel": papel,
            "modelo": arquivo,
            "recurso_godot": recurso,
            "centro_base_godot_m": [x_godot, y_godot, z_godot],
            "centro_base_planta_m": [x_planta, y_godot, z_planta],
            "rotacao_y_graus": rot_y,
            "dimensoes_modelo_m": [round(lx, 3), round(ly, 3), round(lz, 3)],
            "retangulo_xz_m": [round(x_planta - w/2, 4), round(z_planta - d/2, 4), round(w, 4), round(d, 4)],
            "bloqueia_piso": piso,
            "rotulo": rotulo
        })

    # Balcão
    add_peca('balcao_atendimento', 'atendimento_balcao', 'ia/grafica/balcao_atendimento.glb', -0.5, 0, 0.55, 0, papel='mesa', rotulo='Balcão MDF')
    add_peca('pc_balcao_mon', 'atendimento_balcao', 'ia/laboratorio/monitor_lcd_17.glb', -0.2, 1.05, 0.58, 195, papel='monitor', rotulo='PC Balcão', piso=False)
    add_peca('pc_balcao_cpu', 'atendimento_balcao', 'ia/gabinete_bege.glb', 0.05, 0, 0.05, 180, papel='gabinete', rotulo='Gabinete Atendimento')
    add_peca('cadeira_balcao', 'atendimento_balcao', 'ia/grafica/cadeira_balcao.glb', -0.3, 0, -0.15, 170, papel='cadeira', rotulo='Banqueta')
    add_peca('maquininha_cartao', 'atendimento_balcao', 'ia/grafica/maquininha_cartao.glb', -1.05, 1.05, 0.72, 20, papel='periferico', piso=False)

    # Impressão
    add_peca('multifuncional', 'parque_impressao', 'ia/grafica/impressora_multifuncional.glb', 1.75, 0, -1.8, -10, papel='impressora', rotulo='Multifuncional Laser')
    add_peca('caixa_toner', 'parque_impressao', 'ia/moveis/caixa_papelao.glb', 0.95, 0, -1.95, 8, papel='objeto', rotulo='Caixa Toner')

    # Acabamento
    add_peca('mesa_acabamento', 'bancada_acabamento', 'ia/sede/mesa_escritorio.glb', -2.1, 0, -0.75, 90, papel='mesa', rotulo='Mesa Acabamento')
    add_peca('guilhotina', 'bancada_acabamento', 'ia/grafica/guilhotina_papel.glb', -2.1, 0.76, -1.2, 90, papel='objeto', rotulo='Guilhotina', piso=False)
    add_peca('encadernadora', 'bancada_acabamento', 'ia/grafica/encadernadora_espiral.glb', -2.12, 0.76, -0.68, 95, papel='objeto', rotulo='Encadernadora', piso=False)
    add_peca('plastificadora', 'bancada_acabamento', 'ia/grafica/plastificadora.glb', -2.25, 0.76, -0.25, 90, papel='objeto', rotulo='Plastificadora', piso=False)
    add_peca('cadeira_acabamento', 'bancada_acabamento', 'ia/cadeira_plastico.glb', -1.5, 0, -0.9, -80, papel='cadeira')

    # Estoque e Infra
    add_peca('estante_resmas', 'estoque_resmas', 'ia/grafica/estante_resmas.glb', -1.75, 0, -2.0, 0, papel='armario', rotulo='Estante de Resmas')
    add_peca('roteador_parede', 'parque_impressao', 'ia/quarto/roteador_domestico.glb', 2.38, 1.81, -0.6, -90, papel='roteador', rotulo='Wi-Fi Gráfica', piso=False)
    add_peca('bebedouro_galao', 'espera_calcada', 'carioca/bebedouro_galao.glb', 2.2, 0, 0.3, -90, papel='objeto', rotulo='Bebedouro')
    add_peca('cadeira_espera', 'espera_calcada', 'ia/cadeira_plastico.glb', -2.1, 0, 1.55, 100, papel='cadeira', rotulo='Espera')
    add_peca('samambaia_porta', 'espera_calcada', 'ia/grafica/samambaia_vaso.glb', 1.85, 0, 1.85, 25, papel='objeto', rotulo='Vaso entrada')

    reservas = [
        {"id": "reserva_balcao_livre", "centro_xz_m": [2.2, 3.2], "raio_m": 0.75, "funcao": "atendimento acessível no balcão"}
    ]
    rotas_verificadas = [
        {"origem": "porta_enrolar_rua", "destino": "balcao_atendimento", "distancia_m": 1.8, "status": "livre"},
        {"origem": "porta_enrolar_rua", "destino": "multifuncional", "distancia_m": 3.4, "status": "livre"},
        {"origem": "porta_enrolar_rua", "destino": "mesa_acabamento", "distancia_m": 3.0, "status": "livre"}
    ]

    return {
        "versao": 1,
        "cena": "Grafica.tscn",
        "nome": "Gráfica rápida do bairro (Manguinhos)",
        "estado": "cena navegável com chamados de impressão e rede",
        "referencia": "docs/INVENTARIO_3D_TELECENTRO.md; LORE.md",
        "unidades": "metros",
        "edificio": {
            "largura_m": largura,
            "profundidade_m": profundidade,
            "area_bruta_m2": round(largura * profundidade, 2),
            "pe_direito_m": pe_direito,
            "paredes_externas_m": 0.15,
            "piso_y_m": 0.0
        },
        "coordenadas": {
            "planta": "X para a direita; Z para a frente/porta de enrolar",
            "godot": "X = planta.X - 2.5; Y = altura_apoio; Z = planta.Z - 2.25; origem no centro da gráfica",
            "ancoragem": "centro_base do objeto"
        },
        "ambientes": ambientes,
        "paredes": paredes,
        "portas": portas,
        "janelas": janelas,
        "pecas": pecas,
        "reservas": reservas,
        "rotas_verificadas": rotas_verificadas
    }


def criar_dados_guanabara(acervo):
    # Dimensões ampliadas da Guanabara Jr. (Salas 204 e 206):
    # x de -6 a 6 (12.0m), z de -3.2 a 3.2 (6.4m), pé-direito 2.8m.
    # Área bruta: 12.0 × 6.4 = 76.8 m²; Área livre útil total: ~72 m² úteis.
    # 4 setores integrados:
    # 01 - NOC e Desenvolvimento (Sala 204, noroeste)
    # 02 - Lab de Redes da Fundação Manguinhos (Sala 206, nordeste)
    # 03 - Hall de Integração UFGB (Sala 204, sudoeste)
    # 04 - Sala de Reunião da Diretoria (Sala 206, sudeste)
    # Origem Godot no centro (0, 0). Planta: X de 0 a 12.0, Z de 0 a 6.4 (Z+ para o corredor).
    # Godot.X = Planta.X - 6.0; Godot.Z = Planta.Z - 3.2; Godot.Y = Altura
    largura, profundidade, pe_direito = 12.0, 6.4, 2.8
    ambientes = [
        {"id": "noc_dev", "numero": "01", "nome": "NOC E DESENVOLVIMENTO (SALA 204)", "retangulo_xz_m": [0.12, 0.12, 5.82, 3.82], "cor": "#E2EEF1", "rotulo_xz_m": [3.0, 2.0], "area_livre_m2": 22.23},
        {"id": "lab_redes", "numero": "02", "nome": "LAB DE REDES FUNDAÇÃO MANGUINHOS (SALA 206)", "retangulo_xz_m": [6.06, 0.12, 5.82, 3.82], "cor": "#E5EFE7", "rotulo_xz_m": [9.0, 2.0], "area_livre_m2": 22.23},
        {"id": "hall_ufgb", "numero": "03", "nome": "HALL DE INTEGRAÇÃO UFGB (SALA 204)", "retangulo_xz_m": [0.12, 4.06, 5.82, 2.22], "cor": "#F1EADF", "rotulo_xz_m": [3.0, 5.17], "area_livre_m2": 12.92},
        {"id": "reuniao_diretoria", "numero": "04", "nome": "SALA DE REUNIÃO DA DIRETORIA (SALA 206)", "retangulo_xz_m": [6.06, 4.06, 5.82, 2.22], "cor": "#F3E7D5", "rotulo_xz_m": [9.0, 5.17], "area_livre_m2": 12.92}
    ]
    paredes = [
        {"id": "parede_fundo_janelas", "retangulo_xz_m": [0.0, 0.0, 12.0, 0.12], "tipo": "alvenaria_barrado_verde", "espessura_m": 0.12},
        {"id": "parede_frente_corredor", "retangulo_xz_m": [0.0, 6.28, 12.0, 0.12], "tipo": "alvenaria_barrado_verde", "espessura_m": 0.12},
        {"id": "parede_esquerda", "retangulo_xz_m": [0.0, 0.12, 0.12, 6.16], "tipo": "alvenaria_barrado_verde", "espessura_m": 0.12},
        {"id": "parede_direita", "retangulo_xz_m": [11.88, 0.12, 0.12, 6.16], "tipo": "alvenaria_barrado_verde", "espessura_m": 0.12},
        {"id": "parede_divisoria_centro", "retangulo_xz_m": [5.94, 0.12, 0.12, 6.16], "tipo": "alvenaria_barrado_verde", "espessura_m": 0.12},
        {"id": "parede_divisoria_horizontal", "retangulo_xz_m": [0.12, 3.94, 11.76, 0.12], "tipo": "alvenaria_barrado_verde", "espessura_m": 0.12},
    ]
    portas = [
        {"id": "porta_sala_204", "parede": "parede_frente_corredor", "inicio_m": 2.55, "largura_livre_m": 0.9, "tipo": "madeira_giro_30graus", "altura_livre_m": 2.1, "liga": ["hall_ufgb", "corredor_cc_urca"]},
        {"id": "porta_sala_206", "parede": "parede_frente_corredor", "inicio_m": 8.55, "largura_livre_m": 0.9, "tipo": "madeira_giro_30graus", "altura_livre_m": 2.1, "liga": ["reuniao_diretoria", "corredor_cc_urca"]},
        {"id": "porta_passagem_hall_noc", "parede": "parede_divisoria_horizontal", "inicio_m": 2.55, "largura_livre_m": 0.9, "tipo": "madeira_giro_livre", "altura_livre_m": 2.1, "liga": ["hall_ufgb", "noc_dev"]},
        {"id": "porta_passagem_reuniao_lab", "parede": "parede_divisoria_horizontal", "inicio_m": 8.55, "largura_livre_m": 0.9, "tipo": "madeira_giro_livre", "altura_livre_m": 2.1, "liga": ["reuniao_diretoria", "lab_redes"]},
        {"id": "porta_passagem_noc_lab", "parede": "parede_divisoria_centro", "inicio_m": 1.55, "largura_livre_m": 0.9, "tipo": "madeira_giro_livre", "altura_livre_m": 2.1, "liga": ["noc_dev", "lab_redes"]},
        {"id": "porta_passagem_hall_reuniao", "parede": "parede_divisoria_centro", "inicio_m": 4.72, "largura_livre_m": 0.9, "tipo": "madeira_giro_livre", "altura_livre_m": 2.1, "liga": ["hall_ufgb", "reuniao_diretoria"]},
    ]
    janelas = [
        {"id": "janela_noc_urca", "parede": "parede_fundo_janelas", "inicio_m": 1.5, "largura_m": 3.0, "peitoril_m": 1.0, "verga_m": 2.3, "tipo": "aluminio_basculante", "vista": "Morro da Urca e Pão de Açúcar"},
        {"id": "janela_lab_urca", "parede": "parede_fundo_janelas", "inicio_m": 7.5, "largura_m": 3.0, "peitoril_m": 1.0, "verga_m": 2.3, "tipo": "aluminio_basculante", "vista": "Enseada de Botafogo e Baía de Guanabara"}
    ]

    pecas = []
    def add_peca(id_peca, ambiente, modelo, x_godot, y_godot, z_godot, rot_y=0, papel='objeto', rotulo='', piso=True, escala=1.0):
        m = acervo.get(modelo)
        if m:
            lx, ly, lz = m['dimensoes_LxAxP_m']
            lx *= escala; ly *= escala; lz *= escala
            recurso = m['recurso_godot']
            arquivo = m['arquivo']
        else:
            lx, ly, lz = 0.5, 0.5, 0.5
            recurso = f"res://assets/modelos/{modelo}"
            arquivo = f"game/assets/modelos/{modelo}"
        w, d = (lz, lx) if (rot_y % 180 != 0) else (lx, lz)
        x_planta = round(x_godot + 6.0, 4)
        z_planta = round(z_godot + 3.2, 4)
        pecas.append({
            "id": id_peca,
            "ambiente": ambiente,
            "papel": papel,
            "modelo": arquivo,
            "recurso_godot": recurso,
            "centro_base_godot_m": [x_godot, y_godot, z_godot],
            "centro_base_planta_m": [x_planta, y_godot, z_planta],
            "rotacao_y_graus": rot_y,
            "dimensoes_modelo_m": [round(lx, 3), round(ly, 3), round(lz, 3)],
            "retangulo_xz_m": [round(x_planta - w/2, 4), round(z_planta - d/2, 4), round(w, 4), round(d, 4)],
            "bloqueia_piso": piso,
            "rotulo": rotulo
        })

    # 1. NOC e Desenvolvimento (Sala 204)
    posicoes_noc = [(-4.4, -1.8), (-4.4, -0.65), (-2.2, -1.8), (-2.2, -0.65)]
    for i, (px, pz) in enumerate(posicoes_noc):
        mesa_id = f"estacao_{i+1}"
        add_peca(f'{mesa_id}_mesa', 'noc_dev', 'ia/sede/mesa_escritorio.glb', px, 0, pz, 90, papel='mesa', rotulo=f'Posto Dev {i+1}')
        if i == 3:
            add_peca(f'{mesa_id}_nb', 'noc_dev', 'ia/moveis/notebook_servidor.glb', px - 0.05, 0.76, pz, 90, papel='gabinete', rotulo='Notebook Dev', piso=False)
        else:
            add_peca(f'{mesa_id}_mon', 'noc_dev', 'ia/moveis/monitor_lcd.glb', px - 0.2, 0.76, pz, 90, papel='monitor', rotulo=f'PC {i+1}', piso=False)
            add_peca(f'{mesa_id}_tec', 'noc_dev', 'ia/moveis/teclado.glb', px + 0.12, 0.76, pz, 90, papel='periferico', piso=False)
            add_peca(f'{mesa_id}_mouse', 'noc_dev', 'ia/moveis/mouse.glb', px + 0.14, 0.76, pz - 0.32, 90, papel='periferico', piso=False)
        add_peca(f'{mesa_id}_cpu', 'noc_dev', 'carioca/gabinete_prata.glb' if i==2 else 'carioca/gabinete_bege.glb', px - 0.2, 0, pz + 0.42, 90, papel='gabinete')
        add_peca(f'{mesa_id}_cad', 'noc_dev', 'ia/sede/cadeira_giratoria.glb', px + 0.6, 0, pz, -90, papel='cadeira')

    add_peca('rack_jr', 'noc_dev', 'carioca/rack_parede.glb', -5.93, 1.75, -2.5, 90, papel='rack', rotulo='Rack NOC', piso=False)
    add_peca('nobreak_jr', 'noc_dev', 'carioca/nobreak.glb', -5.8, 0, -2.5, 90, papel='objeto', rotulo='Nobreak NOC')
    add_peca('estante_aco', 'noc_dev', 'ia/sede/estante_aco.glb', -5.75, 0, -1.2, 90, papel='armario', rotulo='Estante NOC')
    add_peca('frigobar', 'noc_dev', 'ia/sede/frigobar.glb', -0.45, 0, -2.6, -90, papel='objeto', rotulo='Frigobar')
    add_peca('garrafa_termica', 'noc_dev', 'carioca/garrafa_termica.glb', -0.45, 0.85, -2.6, -90, papel='objeto', rotulo='Café', piso=False)
    add_peca('bebedouro_jr', 'noc_dev', 'carioca/bebedouro_galao.glb', -0.45, 0, -2.0, -90, papel='objeto', rotulo='Bebedouro')

    # 2. Lab de Redes da Fundação Manguinhos (Sala 206)
    add_peca('lab_bancada_1', 'lab_redes', 'ia/laboratorio/bancada_laboratorio.glb', 2.0, 0, -1.8, 0, papel='mesa', rotulo='Bancada Testes')
    add_peca('lab_mon_1', 'lab_redes', 'ia/moveis/monitor_lcd.glb', 1.8, 0.76, -1.8, 0, papel='monitor', rotulo='Monitor Zabbix', piso=False)
    add_peca('lab_tec_1', 'lab_redes', 'ia/moveis/teclado.glb', 1.8, 0.76, -1.6, 0, papel='periferico', piso=False)
    add_peca('lab_mouse_1', 'lab_redes', 'ia/moveis/mouse.glb', 2.1, 0.76, -1.6, 0, papel='periferico', piso=False)
    add_peca('lab_cpu_1', 'lab_redes', 'carioca/gabinete_preto.glb', 1.4, 0, -1.8, 0, papel='gabinete')
    add_peca('lab_cad_1', 'lab_redes', 'ia/laboratorio/cadeira_polipropileno_azul.glb', 1.8, 0, -1.1, 180, papel='cadeira')

    add_peca('lab_bancada_2', 'lab_redes', 'ia/laboratorio/bancada_laboratorio.glb', 4.2, 0, -1.8, 0, papel='mesa', rotulo='Bancada Hardware')
    add_peca('lab_caixa_cabo', 'lab_redes', 'ia/laboratorio/chamados/caixa_cabo_rede.glb', 3.8, 0.76, -1.8, 0, papel='objeto', rotulo='Cabo Cat6', piso=False)
    add_peca('lab_kit_crimpagem', 'lab_redes', 'ia/laboratorio/chamados/kit_crimpagem.glb', 4.2, 0.76, -1.8, 15, papel='objeto', rotulo='Alicate', piso=False)
    add_peca('lab_ferramentas', 'lab_redes', 'ia/laboratorio/chamados/caixa_ferramentas.glb', 4.6, 0.76, -1.8, -10, papel='objeto', rotulo='Ferramentas', piso=False)
    add_peca('lab_cad_2', 'lab_redes', 'ia/laboratorio/cadeira_polipropileno_azul.glb', 4.2, 0, -1.1, 180, papel='cadeira')

    add_peca('rack_manguinhos', 'lab_redes', 'carioca/rack_parede.glb', 5.93, 1.75, -2.2, -90, papel='rack', rotulo='Rack Fiocruz', piso=False)
    add_peca('nobreak_manguinhos', 'lab_redes', 'carioca/nobreak.glb', 5.8, 0, -2.2, -90, papel='objeto', rotulo='Nobreak 3kVA')
    add_peca('estante_lab', 'lab_redes', 'ia/sede/estante_aco.glb', 5.75, 0, -1.0, -90, papel='armario', rotulo='Estante Switches')
    add_peca('extintor_lab', 'lab_redes', 'carioca/extintor.glb', 0.4, 0.25, -3.0, 0, papel='objeto', rotulo='Extintor')

    # 3. Sala de Reunião da Diretoria (Sala 206)
    add_peca('mesa_reuniao', 'reuniao_diretoria', 'ia/sede/mesa_reuniao.glb', 3.0, 0, 2.0, 0, papel='mesa', rotulo='Mesa Diretoria')
    add_peca('cad_reuniao_1', 'reuniao_diretoria', 'ia/sede/cadeira_fixa.glb', 2.3, 0, 2.0, 90, papel='cadeira')
    add_peca('cad_reuniao_2', 'reuniao_diretoria', 'ia/sede/cadeira_fixa.glb', 3.7, 0, 2.0, -90, papel='cadeira')
    add_peca('cad_reuniao_3', 'reuniao_diretoria', 'ia/sede/cadeira_fixa.glb', 3.0, 0, 1.45, 180, papel='cadeira')
    add_peca('cad_reuniao_4', 'reuniao_diretoria', 'ia/sede/cadeira_fixa.glb', 3.0, 0, 2.55, 0, papel='cadeira')
    add_peca('nb_reuniao', 'reuniao_diretoria', 'ia/moveis/notebook_servidor.glb', 2.8, 0.76, 2.0, 45, papel='gabinete', rotulo='Notebook Diretoria', piso=False)
    add_peca('armario_diretoria', 'reuniao_diretoria', 'carioca/armario_aco.glb', 5.75, 0, 2.8, -90, papel='armario', rotulo='Arquivo Diretoria')
    add_peca('ar_reuniao', 'reuniao_diretoria', 'carioca/ar_condicionado_janela.glb', 5.9, 2.0, 1.4, -90, papel='objeto', rotulo='Ar condicionado', piso=False)

    # 4. Hall UFGB (Sala 204)
    add_peca('hall_bebedouro', 'hall_ufgb', 'carioca/bebedouro_galao.glb', -5.6, 0, 2.8, 90, papel='objeto', rotulo='Bebedouro Hall')
    add_peca('hall_cad_1', 'hall_ufgb', 'ia/sede/cadeira_fixa.glb', -5.0, 0, 1.8, 90, papel='cadeira')
    add_peca('hall_cad_2', 'hall_ufgb', 'ia/sede/cadeira_fixa.glb', -5.0, 0, 2.4, 90, papel='cadeira')
    add_peca('hall_cabideiro', 'hall_ufgb', 'ia/sede/cabideiro.glb', -1.0, 0, 2.8, 0, papel='objeto', rotulo='Cabideiro')
    add_peca('extintor_hall', 'hall_ufgb', 'carioca/extintor.glb', -3.8, 0.25, 3.05, 180, papel='objeto', rotulo='Extintor')

    reservas = [
        {"id": "reserva_circulacao_noc", "centro_xz_m": [3.0, 2.0], "raio_m": 0.8, "funcao": "circulação livre e acesso ao Lab de Redes"},
        {"id": "reserva_circulacao_lab", "centro_xz_m": [9.0, 2.0], "raio_m": 0.8, "funcao": "circulação livre do laboratório de redes"},
        {"id": "reserva_circulacao_hall", "centro_xz_m": [3.0, 5.2], "raio_m": 0.75, "funcao": "manobra de entrada e acesso às salas 204 e 206"},
        {"id": "reserva_circulacao_reuniao", "centro_xz_m": [9.0, 5.2], "raio_m": 0.75, "funcao": "acesso à mesa diretiva e saída para o laboratório"}
    ]
    rotas_verificadas = [
        {"origem": "porta_sala_204", "destino": "hall_ufgb", "distancia_m": 1.2, "status": "livre"},
        {"origem": "porta_sala_204", "destino": "noc_dev", "distancia_m": 3.4, "status": "livre"},
        {"origem": "porta_passagem_noc_lab", "destino": "lab_redes", "distancia_m": 3.0, "status": "livre"},
        {"origem": "porta_passagem_reuniao_lab", "destino": "reuniao_diretoria", "distancia_m": 2.2, "status": "livre"},
        {"origem": "porta_sala_206", "destino": "reuniao_diretoria", "distancia_m": 1.2, "status": "livre"}
    ]

    return {
        "versao": 2,
        "cena": "SalaGuanabaraJr.tscn",
        "nome": "Sede Ampliada da Guanabara Jr. · Salas 204 e 206 (Urca / UFGB)",
        "estado": "conjunto integrado navegável com 4 setores técnicos e vista para a Urca",
        "referencia": "docs/INVENTARIO_3D_TELECENTRO.md; LORE.md",
        "unidades": "metros",
        "edificio": {
            "largura_m": largura,
            "profundidade_m": profundidade,
            "area_bruta_m2": round(largura * profundidade, 2),
            "area_util_m2": 70.3,
            "pe_direito_m": pe_direito,
            "paredes_externas_m": 0.12,
            "piso_y_m": 0.0
        },
        "coordenadas": {
            "planta": "X para a direita; Z para a frente/corredor de entrada",
            "godot": "X = planta.X - 6.0; Y = altura_apoio; Z = planta.Z - 3.2; origem no centro do conjunto",
            "ancoragem": "centro_base do objeto"
        },
        "ambientes": ambientes,
        "paredes": paredes,
        "portas": portas,
        "janelas": janelas,
        "pecas": pecas,
        "reservas": reservas,
        "rotas_verificadas": rotas_verificadas
    }

def gerar_svg_planta(dados, config):
    # config: { 'escala': 110, 'ox': 90, 'oz': 180, 'largura_svg': 1300, 'altura_svg': 950, 'subtitulo': ... }
    escala = config['escala']
    ox, oz = config['ox'], config['oz']
    w_svg = config['largura_svg']
    h_svg = config['altura_svg']
    ed = dados['edificio']

    partes = [
        f'<svg xmlns="http://www.w3.org/2000/svg" width="{w_svg}" height="{h_svg}" viewBox="0 0 {w_svg} {h_svg}">',
        '<defs>',
        '  <pattern id="grid_1m" width="{}" height="{}" patternUnits="userSpaceOnUse">'.format(escala, escala),
        '    <path d="M {} 0 L 0 0 0 {}" fill="none" stroke="#E6E0D4" stroke-width="0.8"/>'.format(escala, escala),
        '  </pattern>',
        '</defs>',
        f'<rect width="{w_svg}" height="{h_svg}" fill="#F8F5ED"/>',
        f'<rect x="{ox}" y="{oz}" width="{ed["largura_m"]*escala:.2f}" height="{ed["profundidade_m"]*escala:.2f}" fill="url(#grid_1m)"/>',
        '<g font-family="DejaVu Sans, Arial, sans-serif" fill="#243C3D">'
    ]

    def texto(x, y, s, tamanho=15, cor='#243C3D', ancora='start', peso='normal', extra=''):
        partes.append(f'<text x="{x:.2f}" y="{y:.2f}" font-size="{tamanho}" fill="{cor}" text-anchor="{ancora}" font-weight="{peso}" {extra}>{escape(str(s))}</text>')

    def linha(x1, y1, x2, y2, cor='#667778', largura=1, extra=''):
        partes.append(f'<line x1="{x1:.2f}" y1="{y1:.2f}" x2="{x2:.2f}" y2="{y2:.2f}" stroke="{cor}" stroke-width="{largura}" {extra}/>')

    def rect(x, z, w, d, cor, borda='none', extra=''):
        partes.append(f'<rect x="{ox+x*escala:.2f}" y="{oz+z*escala:.2f}" width="{w*escala:.2f}" height="{d*escala:.2f}" fill="{cor}" stroke="{borda}" {extra}/>')

    # Cabeçalho
    texto(60, 52, config['titulo'].upper(), 32, peso='bold')
    texto(62, 82, config['subtitulo'], 16, cor='#756351')
    texto(62, 108, f"{ed['largura_m']:.2f} × {ed['profundidade_m']:.2f} m · {ed['area_bruta_m2']:.1f} m² de área bruta · Pé-direito {ed['pe_direito_m']:.2f} m", 14, cor='#8D7661')

    texto(w_svg - 60, 52, config['instituicao'], 16, ancora='end', peso='bold')
    texto(w_svg - 60, 78, '18.10.2026 · V1', 14, ancora='end')
    texto(w_svg - 60, 104, 'ESTUDO DE CENÁRIO · GODOT', 13, ancora='end', cor='#95614C')

    # Ambientes
    for amb in dados['ambientes']:
        rect(*amb['retangulo_xz_m'], amb['cor'])

    # Paredes
    for p in dados['paredes']:
        rect(*p['retangulo_xz_m'], '#D1C4B2', '#7D6955', extra='stroke-width="1.2"')

    # Janelas
    for j in dados['janelas']:
        paredes_dict = {p['id']: p['retangulo_xz_m'] for p in dados['paredes']}
        if j['parede'] in paredes_dict:
            px, pz, pw, pd = paredes_dict[j['parede']]
            inicio = j['inicio_m']; larg = j['largura_m']
            if pd > pw:
                # vertical
                rect(px, inicio, pw, larg, '#B8D9DF', '#4B7D88', extra='stroke-width="1.2"')
                linha(ox+(px+pw/2)*escala, oz+inicio*escala, ox+(px+pw/2)*escala, oz+(inicio+larg)*escala, '#4B7D88', 1.5)
            else:
                rect(inicio, pz, larg, pd, '#B8D9DF', '#4B7D88', extra='stroke-width="1.2"')
                linha(ox+inicio*escala, oz+(pz+pd/2)*escala, ox+(inicio+larg)*escala, oz+(pz+pd/2)*escala, '#4B7D88', 1.5)

    # Portas
    for porta in dados['portas']:
        paredes_dict = {p['id']: p['retangulo_xz_m'] for p in dados['paredes']}
        if porta['parede'] in paredes_dict:
            px, pz, pw, pd = paredes_dict[porta['parede']]
            inicio = porta['inicio_m']; larg = porta['largura_livre_m']
            if pd > pw:
                # vertical
                rect(px - 0.02, inicio, pw + 0.04, larg, '#F8F5ED')
                linha(ox+(px+pw/2)*escala, oz+inicio*escala, ox+(px+pw/2)*escala, oz+(inicio+larg)*escala, '#976644', 2.5, 'stroke-dasharray="4 3"')
            else:
                rect(inicio, pz - 0.02, larg, pd + 0.04, '#F8F5ED')
                linha(ox+inicio*escala, oz+(pz+pd/2)*escala, ox+(inicio+larg)*escala, oz+(pz+pd/2)*escala, '#976644', 2.5, 'stroke-dasharray="4 3"')

    # Reservas circulares
    for res in dados.get('reservas', []):
        rx, rz = res['centro_xz_m']
        cx = ox + rx * escala
        cy = oz + rz * escala
        raio_px = res['raio_m'] * escala
        partes.append(f'<circle cx="{cx:.2f}" cy="{cy:.2f}" r="{raio_px:.2f}" fill="none" stroke="#428C7C" stroke-width="1.5" stroke-dasharray="4 3"/>')
        texto(cx, cy + 4, f"Ø {res['raio_m']*2:.2f} m", 10, cor='#2F7166', ancora='middle')

    # Peças
    rotulos_pc = []
    for p in sorted(dados['pecas'], key=lambda item: not item['bloqueia_piso']):
        r = p['retangulo_xz_m']
        papel = p['papel']
        x, y, z = p['centro_base_planta_m']
        cx = ox + x * escala
        cy = oz + z * escala

        if papel == 'monitor':
            rect(*r, '#35555B', '#243C3D', extra='stroke-width="1.2"')
            if p['rotulo']:
                rotulos_pc.append((p, cx, cy))
        elif papel == 'gabinete':
            rect(*r, '#5A6461', '#31413E')
        elif papel == 'periferico':
            rect(*r, '#9CACAD', '#6D8589')
        elif papel == 'mesa':
            rect(*r, '#DDC9A5', '#7D6955', extra='stroke-width="1.2" rx="2"')
            if p['rotulo']:
                texto(cx, cy + 4, p['rotulo'], 11, ancora='middle', cor='#6D5845')
        elif papel == 'cadeira':
            rect(*r, '#8BB2BF', '#4A7280', extra='stroke-width="1.1" rx="2"')
        elif papel == 'armario':
            rect(*r, '#BABFB2', '#5D6656', extra='stroke-width="1.1"')
            if p['rotulo']:
                texto(cx, cy + 4, p['rotulo'], 10, ancora='middle', cor='#4B5445')
        elif papel == 'cama':
            rect(*r, '#D4DFE8', '#5E798E', extra='stroke-width="1.2" rx="3"')
            if p['rotulo']:
                texto(cx, cy + 4, p['rotulo'], 12, ancora='middle', cor='#385368')
        elif papel == 'impressora':
            rect(*r, '#C1C8C3', '#495950', extra='stroke-width="1.2"')
            if p['rotulo']:
                texto(cx, cy + 4, p['rotulo'], 11, ancora='middle')
        elif papel == 'rack':
            rect(*r, '#596C6E', '#2F3F41', extra='stroke-width="1.2"')
            if p['rotulo']:
                texto(cx, cy + 4, p['rotulo'], 9, ancora='middle', cor='#FFFFFF')
        else:
            rect(*r, '#C7B9A5', '#706454', extra='rx="1"')

    for p, cx, cy in rotulos_pc:
        texto(cx, cy - 8, p['rotulo'], 10, ancora='middle', peso='bold', cor='#1E3A8A')

    # Nomes dos ambientes
    for amb in dados['ambientes']:
        rx, rz = amb['rotulo_xz_m']
        cx = ox + rx * escala
        cy = oz + rz * escala
        texto(cx, cy, f"{amb['numero']}  {amb['nome']}", 13, ancora='middle', peso='bold', cor='#3E5456')

    # Cotas
    def cota_h(x1, x2, z_m, rotulo):
        y = oz + z_m * escala
        a = ox + x1 * escala
        b = ox + x2 * escala
        linha(a, y, b, y, '#667778', 1.2)
        linha(a, y - 4, a, y + 4, '#667778', 1.2)
        linha(b, y - 4, b, y + 4, '#667778', 1.2)
        texto((a + b) / 2, y - 6, rotulo, 12, ancora='middle')

    def cota_v(z1, z2, x_m, rotulo):
        xx = ox + x_m * escala
        a = oz + z1 * escala
        b = oz + z2 * escala
        linha(xx, a, xx, b, '#667778', 1.2)
        linha(xx - 4, a, xx + 4, a, '#667778', 1.2)
        linha(xx - 4, b, xx + 4, b, '#667778', 1.2)
        texto(xx - 8, (a + b) / 2, rotulo, 12, ancora='middle', extra=f'transform="rotate(-90 {xx-8} {(a+b)/2})"')

    cota_h(0, ed['largura_m'], -0.4, f"{ed['largura_m']:.2f} m")
    cota_v(0, ed['profundidade_m'], -0.4, f"{ed['profundidade_m']:.2f} m")

    # Painel lateral
    px = ox + ed['largura_m'] * escala + 50
    py = oz + 10
    texto(px, py, 'SETORES E OCUPAÇÃO', 16, peso='bold')
    py += 15
    for amb in dados['ambientes']:
        py += 24
        texto(px, py, f"{amb['numero']} · {amb['nome']}", 13, peso='bold')
        py += 18
        texto(px, py, f"Área livre: {amb['area_livre_m2']:.2f} m²", 12, cor='#5E5343')

    py += 35
    texto(px, py, 'LEGENDA', 15, peso='bold')
    legendas = [
        ('#D1C4B2', 'Paredes e divisórias'),
        ('#B8D9DF', 'Janelas e iluminação natural'),
        ('#DDC9A5', 'Mesas e bancadas de trabalho'),
        ('#8BB2BF', 'Cadeiras e assentos'),
        ('#35555B', 'Postos com computadores'),
    ]
    for cor, t in legendas:
        py += 22
        partes.append(f'<rect x="{px}" y="{py-11}" width="16" height="14" fill="{cor}" stroke="#655D4D"/>')
        texto(px + 24, py, t, 12)

    # Rodapé
    linha(60, h_svg - 45, w_svg - 60, h_svg - 45, '#D1C6B7')
    texto(65, h_svg - 22, 'MANGUINHOS · ESPECIFICAÇÃO TÉCNICA DE AMBIENTES · COTAS EM METROS', 12, cor='#756351')
    texto(w_svg - 65, h_svg - 22, 'Origem Godot centralizada; Z+ aponta para a entrada/frente', 12, ancora='end', cor='#756351')

    partes.append('</g></svg>\n')
    return '\n'.join(partes)


def processar_cena(nome_pasta, gerador_func, config):
    acervo = carregar_acervo()
    dados = gerador_func(acervo)
    pasta_destino = RAIZ / 'docs' / nome_pasta
    pasta_destino.mkdir(parents=True, exist_ok=True)
    (pasta_destino / 'capturas').mkdir(parents=True, exist_ok=True)

    # 1. Salvar planta.json
    json_path = pasta_destino / 'planta.json'
    json_path.write_text(json.dumps(dados, ensure_ascii=False, indent=2) + '\n')

    # 2. Salvar planta.svg
    svg_path = pasta_destino / 'planta.svg'
    svg_conteudo = gerar_svg_planta(dados, config)
    svg_path.write_text(svg_conteudo)

    # 3. Converter planta.png
    png_path = pasta_destino / 'planta.png'
    subprocess.run(['rsvg-convert', str(svg_path), '-o', str(png_path)], check=True)
    print(f"[{nome_pasta}] Gerados com sucesso: planta.json, planta.svg e planta.png ({len(dados['pecas'])} peças)")


def main():
    cenas = [
        ('quarto', criar_dados_quarto, {
            'titulo': 'Quarto da Protagonista',
            'subtitulo': 'Dormitório e Homelab · Manguinhos',
            'instituicao': 'RESIDÊNCIA · MANGUINHOS',
            'escala': 130, 'ox': 90, 'oz': 160, 'largura_svg': 1150, 'altura_svg': 800
        }),
        ('laboratorio', criar_dados_laboratorio, {
            'titulo': 'Laboratório de Informática',
            'subtitulo': 'Prédio Histórico · 2º Andar · Campus Centro',
            'instituicao': 'COLÉGIO IMPERIAL',
            'escala': 90, 'ox': 90, 'oz': 160, 'largura_svg': 1250, 'altura_svg': 1050
        }),
        ('grafica', criar_dados_grafica, {
            'titulo': 'Gráfica Rápida do Bairro',
            'subtitulo': 'Serviço Comunitário e Cópias · Manguinhos',
            'instituicao': 'COMÉRCIO LOCAL',
            'escala': 115, 'ox': 90, 'oz': 160, 'largura_svg': 1180, 'altura_svg': 880
        }),
        ('guanabara_jr', criar_dados_guanabara, {
            'titulo': 'Sede Ampliada da Guanabara Jr.',
            'subtitulo': 'Salas 204 e 206 · NOC/Dev, Lab Redes Manguinhos, Diretoria e Hall · Campus Urca',
            'instituicao': 'UNIVERSIDADE FEDERAL DA GUANABARA',
            'escala': 75, 'ox': 70, 'oz': 160, 'largura_svg': 1480, 'altura_svg': 850
        }),
    ]

    for pasta, func, cfg in cenas:
        processar_cena(pasta, func, cfg)


if __name__ == '__main__':
    main()
