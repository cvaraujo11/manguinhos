"""Gera a planta de estudo do telecentro em SVG e JSON, em metros.

Uso: python3 ferramentas/gerar_planta_telecentro.py
PNG: rsvg-convert docs/telecentro/planta.svg -o docs/telecentro/planta.png
Não altera cenas. O inventário fornece dimensões; os posicionamentos são projeto.
"""
from collections import deque
from html import escape
import json
import math
from pathlib import Path

RAIZ = Path(__file__).resolve().parents[1]
SAIDA = RAIZ / 'docs/telecentro'
ESCALA, OX, OZ = 70, 110, 220


def gerar_dados():
    inventario = json.loads((RAIZ / 'docs/INVENTARIO_3D.json').read_text())
    acervo = {m['arquivo'].removeprefix('game/assets/modelos/'): m for m in inventario['modelos']}
    salas = [
        ('publico', '01', 'ACESSO PÚBLICO', [0.25, 4.75, 7.55, 7.0], '#E2EEF1', [3.9, 5.15]),
        ('oficina', '02', 'OFICINA DE REDES', [0.25, 0.25, 7.55, 4.35], '#F3E7D5', [3.9, 0.54]),
        ('equipe', '03', 'EXTENSÃO E PESQUISA', [10.2, 0.25, 7.55, 4.35], '#E8EADC', [13.7, 0.54]),
        ('atendimento', '04', 'ATENDIMENTO', [10.2, 4.75, 7.55, 3.4], '#F3E7D5', [13.9, 5.14]),
        ('apoio', '05', 'CONVIVÊNCIA / CAFÉ', [10.2, 8.3, 4.3, 3.45], '#F1EADF', [12.35, 8.7]),
        ('sanitario', 'S', 'SANITÁRIO', [14.65, 8.3, 3.1, 3.45], '#E9EEEE', [16.2, 8.7]),
        ('galeria', 'G', 'GALERIA', [7.95, 0.25, 2.1, 11.5], '#E5EFE7', [9.72, 6.3]),
    ]
    ambientes = [dict(id=i, numero=n, nome=nome, retangulo_xz_m=r, cor=cor,
                       rotulo_xz_m=rotulo, area_livre_m2=round(r[2]*r[3], 3))
                 for i, n, nome, r, cor, rotulo in salas]
    paredes = [
        ('oeste', [0, 0, .25, 12]), ('leste', [17.75, 0, .25, 12]),
        ('fundo', [.25, 0, 17.5, .25]), ('frente', [.25, 11.75, 17.5, .25]),
        ('galeria_oeste', [7.8, .25, .15, 11.5]), ('galeria_leste', [10.05, .25, .15, 11.5]),
        ('oficina_publico', [.25, 4.6, 7.55, .15]),
        ('equipe_atendimento', [10.2, 4.6, 7.55, .15]),
        ('atendimento_apoio', [10.2, 8.15, 7.55, .15]),
        ('apoio_sanitario', [14.5, 8.3, .15, 3.45]),
    ]
    # A posição e o comprimento são medidos no eixo longo da parede.
    aberturas = [
        ('entrada', 'frente', 8.2, 1.6, 'porta_dupla', ['exterior', 'galeria']),
        ('saida_fundo', 'fundo', 8.4, 1.2, 'porta', ['exterior', 'galeria']),
        ('vao_publico', 'galeria_oeste', 7.55, 1.3, 'arco_aberto', ['galeria', 'publico']),
        ('porta_oficina', 'galeria_oeste', 2.95, 1.1, 'correr', ['galeria', 'oficina']),
        ('porta_equipe', 'galeria_leste', 2.95, 1.1, 'correr', ['galeria', 'equipe']),
        ('vao_atendimento', 'galeria_leste', 5.1, 1.4, 'arco_aberto', ['galeria', 'atendimento']),
        ('vao_apoio', 'galeria_leste', 9.0, 1.3, 'arco_aberto', ['galeria', 'apoio']),
        ('porta_sanitario', 'apoio_sanitario', 9.0, 1.0, 'correr', ['apoio', 'sanitario']),
    ]
    portas = [dict(id=i, parede=p, inicio_m=a, largura_livre_m=c, tipo=t, liga=liga,
                   altura_livre_m=2.4 if t == 'arco_aberto' else 2.2)
              for i,p,a,c,t,liga in aberturas]
    janelas = []
    for parede, intervalos in {
        'oeste': [(.85, 1.45), (5.25, 1.4), (9.8, 1.35)],
        'leste': [(1.0, 1.3), (5.25, 1.4)],
        'fundo': [(1.1, 1.9), (4.7, 1.9), (11.1, 1.9), (15.2, 1.8)],
        'frente': [(1.0, 1.9), (4.95, 1.9), (11.0, 1.8)],
    }.items():
        for inicio, largura in intervalos:
            janelas.append(dict(parede=parede, inicio_m=inicio, largura_m=largura,
                                peitoril_m=1.05, verga_m=2.95))
    janelas.append(dict(parede='leste', inicio_m=10.5, largura_m=.8, peitoril_m=1.8, verga_m=2.65))

    pecas = []

    def peca(id, sala, modelo, x, z, papel, y=0, giro=0, piso=True, rotulo=''):
        m = acervo[modelo]
        largura, altura, profundidade = m['dimensoes_LxAxP_m']
        w,d = (profundidade,largura) if giro % 180 else (largura,profundidade)
        pecas.append(dict(id=id, ambiente=sala, papel=papel, modelo=m['arquivo'],
                          recurso_godot=m['recurso_godot'], centro_base_planta_m=[x,y,z],
                          centro_base_godot_m=[round(x-9,4),y,round(z-6,4)],
                          rotacao_y_graus=giro, dimensoes_modelo_m=[largura,altura,profundidade],
                          retangulo_xz_m=[round(x-w/2,4),round(z-d/2,4),w,d],
                          bloqueia_piso=piso, rotulo=rotulo))

    def mesa(id, sala, modelo, x, z, giro=0, rotulo=''):
        peca(id,sala,modelo,x,z,'mesa',giro=giro,rotulo=rotulo)
        return acervo[modelo]['dimensoes_LxAxP_m'][1]

    def cadeira(id, sala, x,z,giro=180):
        peca(id,sala,'ia/colegio/cadeira_escolar.glb',x,z,'cadeira',giro=giro)

    def pc(id,sala,x,z,y,giro=0):
        # Usuário ao sul em giro 0; frente do monitor +Z. Unidades em cima da mesa.
        rad=math.radians(giro)
        def local(dx,dz):
            return (x+dx*math.cos(rad)+dz*math.sin(rad), z-dx*math.sin(rad)+dz*math.cos(rad))
        for sufixo,modelo,dx,dz,papel in [
            ('monitor','ia/laboratorio/monitor_lcd_17.glb',0,-.15,'monitor'),
            ('teclado','ia/moveis/teclado.glb',-.01,.14,'periferico'),
            ('mouse','ia/moveis/mouse.glb',.31,.21,'periferico'),
            ('cpu','ia/laboratorio/gabinete_preto_antigo.glb',.31,-.08,'gabinete'),
        ]:
            xx,zz=local(dx,dz)
            peca(f'{id}_{sufixo}',sala,modelo,xx,zz,papel,y=y,giro=giro,piso=False,
                 rotulo=id if papel=='monitor' else '')

    # Três bancadas de três postos, mais uma mesa individual P10.
    numero=1
    for x,z in [(1.8,6.35),(6.15,6.35),(1.8,9.25)]:
        y=mesa(f'bancada_publico_{numero}', 'publico','ia/laboratorio/bancada_laboratorio.glb',x,z)
        for dx in [-.8,0,.8]:
            id=f'P{numero:02d}'
            pc(id,'publico',x+dx,z,y)
            cadeira(f'{id}_cadeira','publico',x+dx,z+.925)
            numero+=1
    y=mesa('mesa_individual','publico','ia/moveis/mesa_mdf.glb',5.75,9.23,rotulo='P10 · individual')
    pc('P10','publico',5.75,9.23,y)
    peca('tela_projecao','publico','ia/laboratorio/chamados/tela_projecao.glb',3.9,4.81,'parede',y=1.3,piso=False)
    peca('projetor','publico','ia/laboratorio/chamados/projetor_teto.glb',3.9,8.1,'teto',y=2.95,giro=180,piso=False)
    peca('ap_publico','publico','ia/laboratorio/chamados/ponto_acesso_teto.glb',3.9,10.8,'teto',y=3.36,piso=False)

    for i,x in enumerate([2.0,5.4],1):
        mesa(f'bancada_oficina_{i}','oficina','ia/laboratorio/bancada_laboratorio.glb',x,1.1,rotulo='manutenção')
        for dx in [-.6,.6]: cadeira(f'oficina_{i}_{dx}','oficina',x+dx,1.95)
    mesa('mesa_oficina','oficina','ia/moveis/mesa_mdf.glb',3.9,3.5,rotulo='práticas')
    peca('kit','oficina','ia/laboratorio/chamados/kit_crimpagem.glb',3.9,3.5,'objeto',y=.76,piso=False)
    peca('rack','oficina','carioca/rack_parede.glb',.5,3.45,'rack',y=1.25,giro=90,piso=False,rotulo='rack')
    peca('nobreak','oficina','carioca/nobreak.glb',.98,4.1,'apoio')
    peca('armario_oficina','oficina','carioca/armario_aco.glb',2.15,4.3,'armario')

    for id,z in [('E01',1.55),('E02',3.45)]:
        y=mesa(f'{id}_mesa','equipe','ia/moveis/mesa_mdf.glb',16.85,z,giro=270)
        pc(id,'equipe',16.85,z,y,giro=270)
        cadeira(f'{id}_cadeira','equipe',15.9,z,giro=90)
    mesa('mesa_pesquisa','equipe','ia/moveis/mesa_mdf.glb',12.0,2.3,rotulo='estudo compartilhado')
    for x in [11.5,12.5]:
        cadeira(f'pesquisa_n_{x}','equipe',x,1.55,giro=0)
        cadeira(f'pesquisa_s_{x}','equipe',x,3.05)
    peca('estante_equipe','equipe','ia/sede/estante_aco.glb',13.9,.6,'armario')

    mesa('balcao','atendimento','ia/grafica/balcao_atendimento.glb',14.2,6.7,giro=180,rotulo='recepção')
    # Mesa lateral em altura de trabalho; área de aproximação sem cadeira fixa.
    mesa('atendimento_baixo','atendimento','ia/moveis/mesa_mdf.glb',15.75,6.73,giro=180,rotulo='apoio sentado')
    pc('A01','atendimento',14.2,6.7,1.05)
    cadeira('recepcao_cadeira','atendimento',14.2,7.5,giro=0)
    peca('impressora','atendimento','ia/grafica/impressora_multifuncional.glb',17.25,7.5,'impressora',rotulo='impressão')
    peca('resmas','atendimento','ia/grafica/estante_resmas.glb',17.0,5.0,'armario')

    for i,x in enumerate([11.2,12.1],1): cadeira(f'espera_{i}','apoio',x,10.1)
    mesa('cafe','apoio','ia/moveis/mesa_mdf.glb',11.6,11.1,rotulo='café / avisos')
    peca('garrafa','apoio','carioca/garrafa_termica.glb',11.6,11.1,'objeto',y=.76,piso=False)
    peca('frigobar','apoio','ia/sede/frigobar.glb',13.75,11.25,'apoio')
    peca('bebedouro','apoio','carioca/bebedouro_galao.glb',13.75,8.95,'apoio')

    reservas=[
        dict(id='aproximacao_P10',ambiente='publico',centro_xz_m=[5.75,10.5],raio_m=.75,tipo='manobra'),
        dict(id='aproximacao_atendimento',ambiente='atendimento',centro_xz_m=[15.75,5.55],raio_m=.75,tipo='manobra'),
        dict(id='manobra_sanitario',ambiente='sanitario',centro_xz_m=[16.2,9.45],raio_m=.75,tipo='manobra'),
    ]
    novas_pecas=[
        dict(id='vaso',ambiente='sanitario',rotulo='vaso',retangulo_xz_m=[16.85,10.45,.7,.7],bloqueia_piso=True),
        dict(id='lavatorio',ambiente='sanitario',rotulo='lavatório',retangulo_xz_m=[17.05,8.7,.6,.5],bloqueia_piso=True),
    ]
    return dict(versao=1,estado='estudo de planta para jogo; composição proposta',
                referencia='NAHM: pavilhão térreo, salão claro e galerias; docs/INVENTARIO_3D_TELECENTRO.md',
                unidades='metros',edificio=dict(largura_m=18,profundidade_m=12,area_bruta_m2=216,
                pe_direito_m=3.4,paredes_externas_m=.25,divisorias_m=.15,piso_y_m=0),
                coordenadas=dict(planta='X para a direita; Z para a frente/entrada (parte inferior do desenho)',
                godot='X = planta.X - 9; Y = altura; Z = planta.Z - 6; origem no centro do edifício',
                ancoragem='centro_base: compensar o centro_base_m do GLB ou usar MontadorSala.Colocar; não atribuir esta posição diretamente à origem bruta de todos os GLBs',
                rotacao='rotação Y em graus no Godot; +Z é a frente do objeto em giro zero'),
                ambientes=ambientes,paredes=[dict(id=i,retangulo_xz_m=r) for i,r in paredes],
                portas=portas,janelas=janelas,pecas=pecas,reservas=reservas,pecas_a_produzir=novas_pecas,
                verificacao_rotas=dict(passo_m=.1,raio_jogador_m=.30,folga_m=.05,
                inicio_xz_m=[9,11.2],destinos_xz_m=dict(publico=[3.9,8.1],oficina=[6.9,3.5],
                equipe=[10.8,3.5],atendimento=[11.2,5.9],apoio=[12.8,9.5],sanitario=[15.6,9.5],saida_fundo=[9,.4])))


def segmentos_paredes(dados):
    segmentos=[]
    for parede in dados['paredes']:
        x,z,w,d=parede['retangulo_xz_m'];vertical=d>w
        inicio=z if vertical else x;fim=inicio+(d if vertical else w)
        portas=sorted((p for p in dados['portas'] if p['parede']==parede['id']),key=lambda p:p['inicio_m'])
        cursor=inicio
        for p in portas:
            a,b=p['inicio_m'],p['inicio_m']+p['largura_livre_m']
            assert cursor <= a < b <= fim, p['id']
            if a>cursor: segmentos.append([x,cursor,w,a-cursor] if vertical else [cursor,z,a-cursor,d])
            cursor=b
        if fim>cursor: segmentos.append([x,cursor,w,fim-cursor] if vertical else [cursor,z,fim-cursor,d])
    return segmentos


def distancia_retangulo(px,pz,r):
    x,z,w,d=r
    return math.hypot(max(x-px,0,px-x-w),max(z-pz,0,pz-z-d))


def verificar(dados):
    salas={a['id']:a['retangulo_xz_m'] for a in dados['ambientes']}
    for item in dados['pecas']+dados['pecas_a_produzir']:
        x,z,w,d=item['retangulo_xz_m'];sx,sz,sw,sd=salas[item['ambiente']]
        assert sx-.001<=x and sz-.001<=z and x+w<=sx+sw+.001 and z+d<=sz+sd+.001, item['id']
        if item.get('modelo'):
            assert (RAIZ/item['modelo']).is_file(), item['modelo']
            assert item['centro_base_planta_m'][1]+item['dimensoes_modelo_m'][1]<=dados['edificio']['pe_direito_m']+.001, item['id']
    piso=[p for p in dados['pecas']+dados['pecas_a_produzir'] if p['bloqueia_piso']]
    def intersecao(a,b):
        x,z,w,d=a;xx,zz,ww,dd=b
        return min(x+w,xx+ww)-max(x,xx)>1e-4 and min(z+d,zz+dd)-max(z,zz)>1e-4
    for i,a in enumerate(piso):
        for b in piso[i+1:]: assert not intersecao(a['retangulo_xz_m'],b['retangulo_xz_m']), (a['id'],b['id'])
    # Os quatro componentes de cada PC ficam sobre o tampo, sem interseção entre si.
    for monitor in (p for p in dados['pecas'] if p['papel']=='monitor'):
        prefixo=monitor['id'].removesuffix('_monitor')
        componentes=[p for p in dados['pecas'] if p['id'].startswith(prefixo+'_') and p['papel'] in ('monitor','periferico','gabinete')]
        for i,a in enumerate(componentes):
            for b in componentes[i+1:]: assert not intersecao(a['retangulo_xz_m'],b['retangulo_xz_m']), (a['id'],b['id'])
        tampos=[p for p in dados['pecas'] if p['papel']=='mesa' and p['ambiente']==monitor['ambiente'] and abs(p['dimensoes_modelo_m'][1]-monitor['centro_base_planta_m'][1])<.001]
        for p in componentes:
            x,z,w,d=p['retangulo_xz_m']
            assert any(t['retangulo_xz_m'][0]-.001<=x and t['retangulo_xz_m'][1]-.001<=z and x+w<=t['retangulo_xz_m'][0]+t['retangulo_xz_m'][2]+.001 and z+d<=t['retangulo_xz_m'][1]+t['retangulo_xz_m'][3]+.001 for t in tampos), p['id']
    obstaculos=segmentos_paredes(dados)+[p['retangulo_xz_m'] for p in dados['pecas']+dados['pecas_a_produzir'] if p['bloqueia_piso']]
    for reserva in dados['reservas']:
        x,z=reserva['centro_xz_m'];raio=reserva['raio_m']
        assert all(distancia_retangulo(x,z,r)>=raio-1e-5 for r in obstaculos), reserva['id']
    config=dados['verificacao_rotas'];passo=config['passo_m'];raio=config['raio_jogador_m']+config['folga_m']
    livres={(ix,iz) for ix in range(181) for iz in range(121)
            if all(distancia_retangulo(ix*passo,iz*passo,r)>=raio-1e-5 for r in obstaculos)}
    def celula(p): return tuple(round(v/passo) for v in p)
    origem=celula(config['inicio_xz_m']);assert origem in livres
    pais={origem:None};fila=deque([origem])
    while fila:
        x,z=fila.popleft()
        for n in [(x+1,z),(x-1,z),(x,z+1),(x,z-1)]:
            if n in livres and n not in pais: pais[n]=(x,z);fila.append(n)
    rotas={}
    for nome,destino in config['destinos_xz_m'].items():
        cel=celula(destino);assert cel in pais, f'Sem passagem para {nome}'
        caminho=[]
        while cel is not None:
            caminho.append([round(cel[0]*passo,2),round(cel[1]*passo,2)]);cel=pais[cel]
        rotas[nome]=dict(comprimento_m=round((len(caminho)-1)*passo,1),pontos_xz_m=caminho[::-1])
    dados['rotas_verificadas']=rotas
    dados['limites_da_verificacao']='Conectividade com portas abertas e obstáculos no piso. Não simula portas em movimento, colisões 3D, alcance de interação, cadeiras ocupadas ou conformidade normativa.'


def gerar_svg(dados):
    partes=['<svg xmlns="http://www.w3.org/2000/svg" width="1800" height="1320" viewBox="0 0 1800 1320">',
            '<title>Planta de estudo do Telecentro da Fundação Manguinhos</title>',
            '<desc>Pavilhão térreo de dezoito por doze metros, galeria central e sete ambientes. Dez postos públicos, dois de equipe e um de recepção. Proposta para jogo.</desc>',
            '<defs><pattern id="tijolo" width="12" height="8" patternUnits="userSpaceOnUse"><rect width="12" height="8" fill="#95614C"/><path d="M0 0H12M0 4H12M6 0V4M0 4V8M12 4V8" stroke="#C59C87" stroke-width=".5"/></pattern></defs>',
            '<rect width="1800" height="1320" fill="#F8F5ED"/>',
            '<g font-family="DejaVu Sans, sans-serif" fill="#243C3D">']
    def texto(x,y,s,tamanho=16,cor='#243C3D',ancora='start',peso='normal',extra=''):
        partes.append(f'<text x="{x:.2f}" y="{y:.2f}" font-size="{tamanho}" fill="{cor}" text-anchor="{ancora}" font-weight="{peso}" {extra}>{escape(str(s))}</text>')
    def linha(x1,y1,x2,y2,cor='#667778',largura=1,extra=''):
        partes.append(f'<line x1="{x1:.2f}" y1="{y1:.2f}" x2="{x2:.2f}" y2="{y2:.2f}" stroke="{cor}" stroke-width="{largura}" {extra}/>')
    def rect(x,z,w,d,cor,borda='none',extra=''):
        partes.append(f'<rect x="{OX+x*ESCALA:.2f}" y="{OZ+z*ESCALA:.2f}" width="{w*ESCALA:.2f}" height="{d*ESCALA:.2f}" fill="{cor}" stroke="{borda}" {extra}/>')
    def fmt(n): return f'{n:.2f}'.replace('.',',')
    texto(70,60,'TELECENTRO',40,peso='bold')
    texto(72,93,'FUNDAÇÃO MANGUINHOS  /  PLANTA DE ESTUDO V1',19)
    texto(72,125,'Pavilhão térreo · referência NAHM · 18 × 12 m · 216 m² de área bruta',17,cor='#756351')
    texto(1730,61,'MANGUINHOS',17,ancora='end',peso='bold')
    texto(1730,89,'18.10.2026',15,ancora='end')
    texto(1730,119,'PROPOSTA PARA O JOGO',13,ancora='end',cor='#95614C')

    def cota_h(x1,x2,z,rotulo):
        y=OZ+z*ESCALA;a=OX+x1*ESCALA;b=OX+x2*ESCALA
        linha(a,y,b,y);linha(a,y-5,a,y+5);linha(b,y-5,b,y+5)
        texto((a+b)/2,y-8,rotulo,14,ancora='middle')
    def cota_v(z1,z2,x,rotulo):
        xx=OX+x*ESCALA;a=OZ+z1*ESCALA;b=OZ+z2*ESCALA
        linha(xx,a,xx,b);linha(xx-5,a,xx+5,a);linha(xx-5,b,xx+5,b)
        texto(xx-10,(a+b)/2,rotulo,14,ancora='middle',extra=f'transform="rotate(-90 {xx-10} {(a+b)/2})"')
    cota_h(0,18,-.7,'18,00 m')
    cota_h(.25,7.8,-.2,'7,55');cota_h(7.95,10.05,-.2,'2,10');cota_h(10.2,17.75,-.2,'7,55')
    cota_v(0,12,-.75,'12,00 m');cota_v(.25,4.6,-.25,'4,35');cota_v(4.75,11.75,-.25,'7,00')
    for sala in dados['ambientes']:rect(*sala['retangulo_xz_m'],sala['cor'])
    # Linha de circulação principal; as rotas completas ficam no JSON.
    linha(OX+9*ESCALA,OZ+.45*ESCALA,OX+9*ESCALA,OZ+11.5*ESCALA,'#428C7C',3,'stroke-dasharray="9 7"')
    for r in segmentos_paredes(dados): rect(*r,'url(#tijolo)','#674F42')
    paredes={p['id']:p['retangulo_xz_m'] for p in dados['paredes']}
    for janela in dados['janelas']:
        x,z,w,d=paredes[janela['parede']];a=janela['inicio_m'];c=janela['largura_m']
        r=[x,a,w,c] if d>w else [a,z,c,d]
        rect(*r,'#B8D9DF','#4B7D88')
        xx,zz,ww,dd=r
        linha(OX+(xx+ww/2)*ESCALA,OZ+zz*ESCALA,OX+(xx+ww/2)*ESCALA,OZ+(zz+dd)*ESCALA,'#4B7D88') if dd>ww else linha(OX+xx*ESCALA,OZ+(zz+dd/2)*ESCALA,OX+(xx+ww)*ESCALA,OZ+(zz+dd/2)*ESCALA,'#4B7D88')
    for porta in dados['portas']:
        x,z,w,d=paredes[porta['parede']];a=porta['inicio_m'];c=porta['largura_livre_m'];vertical=d>w
        xx=x+w/2 if vertical else a+c/2;zz=a+c/2 if vertical else z+d/2
        cor='#428C7C' if porta['tipo']=='arco_aberto' else '#976644'
        if vertical: linha(OX+xx*ESCALA,OZ+a*ESCALA,OX+xx*ESCALA,OZ+(a+c)*ESCALA,cor,2,'stroke-dasharray="4 4"')
        else: linha(OX+a*ESCALA,OZ+zz*ESCALA,OX+(a+c)*ESCALA,OZ+zz*ESCALA,cor,2,'stroke-dasharray="4 4"')
        texto(OX+xx*ESCALA+(-12 if vertical else 0),OZ+zz*ESCALA-5,fmt(c),11,ancora='end' if vertical else 'middle',cor='#6D5845')

    # Objetos sobre tampos aparecem depois dos móveis do piso.
    rotulos_pc=[]
    for p in sorted(dados['pecas'],key=lambda p: not p['bloqueia_piso']):
        r=p['retangulo_xz_m'];papel=p['papel'];x,y,z=p['centro_base_planta_m'];cx=OX+x*ESCALA;cy=OZ+z*ESCALA
        if papel=='teto':
            partes.append(f'<circle cx="{cx}" cy="{cy}" r="9" fill="none" stroke="#758D83" stroke-dasharray="3 3"/>')
        elif papel=='monitor':
            rect(*r,'#35555B','#243C3D')
            rotulos_pc.append((p,cx,cy))
        elif papel=='periferico':rect(*r,'#9CACAD','#6D8589')
        elif papel=='gabinete':rect(*r,'#5A6461','#31413E')
        elif papel=='objeto':rect(*r,'#C09C60','#8B693E')
        else:
            cor={'mesa':'#DDC9A5','cadeira':'#8BB2BF','armario':'#BABFB2','impressora':'#C1C8C3','rack':'#596C6E','parede':'#FAFAF5'}.get(papel,'#C3D1C9')
            rect(*r,cor,'#655D4D',extra='stroke-width="1.2" rx="2"')
            if p['rotulo'] and papel not in ('mesa','parede'):
                texto(cx,cy+4,p['rotulo'],10,ancora='middle')
            if papel=='mesa' and p['rotulo']:
                xx,zz,ww,dd=r
                tem_monitor=any(q['papel']=='monitor' and xx<=q['centro_base_planta_m'][0]<=xx+ww and zz<=q['centro_base_planta_m'][2]<=zz+dd for q in dados['pecas'])
                if not tem_monitor: texto(cx,cy+4,p['rotulo'],10,ancora='middle',cor='#6B5439')
    for p,cx,cy in rotulos_pc:
        if p['rotacao_y_graus']%180:
            texto(cx-32,cy+4,p['rotulo'],10,ancora='end',peso='bold')
        else:
            texto(cx,cy-11,p['rotulo'],10,ancora='middle',peso='bold')
    for p in dados['pecas_a_produzir']:
        rect(*p['retangulo_xz_m'],'#FFFFFF','#73898A',extra='stroke-dasharray="4 3" rx="8"')
        x,z,w,d=p['retangulo_xz_m'];texto(OX+(x+w/2)*ESCALA,OZ+(z+d/2)*ESCALA+4,p['rotulo'],10,ancora='middle')
    for r in dados['reservas']:
        x,z=r['centro_xz_m'];cx=OX+x*ESCALA;cy=OZ+z*ESCALA
        partes.append(f'<circle cx="{cx}" cy="{cy}" r="{r["raio_m"]*ESCALA}" fill="none" stroke="#428C7C" stroke-width="1.7" stroke-dasharray="5 4"/>')
        texto(cx,cy+4,'Ø 1,50 livre',11,ancora='middle',cor='#2F7166')
    for sala in dados['ambientes']:
        x,z=sala['rotulo_xz_m'];cx=OX+x*ESCALA;cy=OZ+z*ESCALA
        nome=f'{sala["numero"]}  {sala["nome"]}'
        if sala['id']=='galeria':
            texto(cx,cy,'GALERIA · 2,10 m livres',14,ancora='middle',peso='bold',extra=f'transform="rotate(-90 {cx} {cy})"')
        else:
            texto(cx,cy,nome,16 if sala['id'] in ('equipe','apoio','sanitario') else 18,ancora='middle',peso='bold')
    texto(OX+3.9*ESCALA,OZ+5.48*ESCALA,'10 postos · P10 com mesa individual',12,ancora='middle')
    texto(OX+13.1*ESCALA,OZ+4.35*ESCALA,'2 postos + mesa compartilhada',12,ancora='middle')
    rect(7,12.15,4,.7,'#E5DFD0')
    texto(OX+9*ESCALA,OZ+12.58*ESCALA,'ENTRADA NIVELADA',13,ancora='middle',peso='bold')
    texto(OX+9*ESCALA,OZ+12.95*ESCALA,'Frente / chegada pelo campus',13,ancora='middle')

    # Painel lateral de leitura: distingue medidas de projeto e validação no jogo.
    x=1425;y=245
    texto(x,y,'ORGANIZAÇÃO',19,peso='bold')
    for titulo,linhas in [
        ('01  Acesso público', ['7,55 × 7,00 m · 52,85 m²','9 PCs em bancadas + P10 individual']),
        ('02  Oficina de redes', ['7,55 × 4,35 m · 32,84 m²','2 bancadas, mesa de práticas e rack']),
        ('03  Extensão e pesquisa', ['7,55 × 4,35 m · 32,84 m²','Equipe, bolsistas e estudo conjunto']),
        ('04  Atendimento', ['7,55 × 3,40 m · 25,67 m²','Recepção, apoio sentado e impressão']),
        ('05  Convivência e apoio', ['4,30 × 3,45 m · 14,84 m²','Espera, café, água e mural']),
        ('S   Sanitário reservado', ['3,10 × 3,45 m · 10,70 m²','Louças esquemáticas a produzir']),
    ]:
        y+=43;texto(x,y,titulo,16,peso='bold')
        for t in linhas:y+=23;texto(x,y,t,13)
    y+=53;texto(x,y,'LEGENDA',18,peso='bold')
    for cor,t in [('#95614C','Alvenaria / divisórias'),('#B8D9DF','Janelas'),('#DDC9A5','Mobiliário do acervo'),('#428C7C','Circulação e áreas livres')]:
        y+=29;partes.append(f'<rect x="{x}" y="{y-13}" width="18" height="16" fill="{cor}"/>');texto(x+28,y,t,13)
    y+=40
    for t in ['Portas e arcos: larguras livres.','Tracejado cinza: peça a produzir.','Piso único, sem degraus internos.','Pé-direito proposto: 3,40 m.']:
        texto(x,y,t,13);y+=25
    y+=18
    for t in ['Estudo de cenário fictício.','Cotas para montagem no Godot.','Circulação conferida em planta.']:
        texto(x,y,t,12,cor='#816655');y+=20
    linha(70,1170,1730,1170,'#D1C6B7')
    texto(75,1204,'ESCALA GRÁFICA',12,peso='bold')
    for i in range(4):
        partes.append(f'<rect x="{75+i*70}" y="1222" width="70" height="13" fill="{"#314E4F" if i%2==0 else "#D7D5C8"}"/>')
        texto(75+i*70,1256,str(i),12)
    texto(355,1256,'4 m',12)
    texto(455,1204,'Arquitetura NAHM + computadores e serviços comunitários.',16,peso='bold')
    texto(455,1234,'Cotas em metros; origem para Godot no centro do edifício. Frente = +Z.',14)
    texto(455,1262,'Manobra e rotas são reservas de projeto; conferir colisões e alcance na cena 3D.',13,cor='#756351')
    partes.append('</g></svg>')
    return '\n'.join(partes)+'\n'


def main():
    dados=gerar_dados();verificar(dados)
    SAIDA.mkdir(parents=True,exist_ok=True)
    serializado=json.dumps(dados,ensure_ascii=False,indent=2)+'\n'
    (SAIDA/'planta.json').write_text(serializado)
    runtime=RAIZ/'game/assets/telecentro'
    runtime.mkdir(parents=True,exist_ok=True)
    (runtime/'planta.json').write_text(serializado)
    (SAIDA/'planta.svg').write_text(gerar_svg(dados))
    print(f'{len(dados["ambientes"])} ambientes; {len(dados["pecas"])} instâncias do acervo; 7 destinos alcançáveis.')
    print(f'Área livre dos ambientes: {sum(a["area_livre_m2"] for a in dados["ambientes"]):.2f} m²; área bruta: 216 m².')
    print(SAIDA/'planta.svg')


if __name__=='__main__':
    main()
