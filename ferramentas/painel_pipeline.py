#!/usr/bin/env python3
"""Painel de terminal para acompanhar os workers de IA que geram assets 3D.

Mostra os processos `agy -p ...` e `codex exec ...` em execução, a última
atividade de cada um, o estado dos relatórios dos workers, o saldo e as
sessões do Colab, e avisa quando um worker parece travado.

Em um terminal, o painel é interativo (tecle `?` para a lista de teclas):
selecionar worker, ver detalhe, pausar, atualizar na hora, mudar o intervalo
e silenciar notificações. Com --uma-vez ou sem terminal, imprime texto simples.

Só biblioteca padrão. Somente leitura: não envia sinais a processos, não
altera worktrees nem sessões do Colab. A CLI do Colab é chamada no máximo
a cada 60 s, com timeout de 30 s.

Uso (detalhes em ferramentas/ia3d/LEIAME.md, seção "Painel do pipeline"):
    python3 ferramentas/painel_pipeline.py
    python3 ferramentas/painel_pipeline.py --uma-vez
    python3 ferramentas/painel_pipeline.py --worker quadro=REL.md,ERR.log
"""
import argparse
import fnmatch
import glob
import json
import os
import re
import select
import shlex
import shutil
import subprocess
import sys
import termios
import textwrap
import threading
import time
import tty
from collections import deque
from datetime import datetime

LARGURA_PADRAO = 100           # largura quando a saída não é um terminal
BARRA_OCIO = 8                 # largura da barra de ociosidade por worker
EVENTOS_VISIVEIS = 6
CPU_BAIXA_PCT = 5.0            # abaixo disso, um worker sem atividade é tido como travado
COLAB_MIN_INTERVALO_S = 60
COLAB_TIMEOUT_S = 30
GIT_TIMEOUT_S = 10
LIMITE_ENTRADAS = 20000        # teto ao percorrer árvores de arquivos
TICK = os.sysconf('SC_CLK_TCK')
PASTA_CONVERSAS = os.path.expanduser('~/.gemini/antigravity-cli/conversations')
PADRAO_BRUTO = '/tmp/ia3d-*-bruto'

USAR_COR = sys.stdout.isatty() and 'NO_COLOR' not in os.environ
VERDE, AMARELO, VERMELHO, NEGRITO, DIM, RESET = (
    '\033[32m', '\033[33m', '\033[31m', '\033[1m', '\033[2m', '\033[0m')

UTF8 = (sys.stdout.encoding or '').lower().replace('-', '') == 'utf8'
SIM = ({'ok': '✔', 'erro': '✘', 'aviso': '▲', 'info': '•', 'andando': '⟳', 'bolinha': '●',
        'cheio': '█', 'vazio': '░', 'regua': '─', 'sel': '▶', 'ret': '…', 'sep': '·'}
       if UTF8 else
       {'ok': '+', 'erro': 'x', 'aviso': '!', 'info': '-', 'andando': '~', 'bolinha': '*',
        'cheio': '#', 'vazio': '-', 'regua': '-', 'sel': '>', 'ret': '...', 'sep': '|'})
# nível de alerta ou evento -> (chave do símbolo, cor)
NIVEIS = {'vermelho': ('erro', VERMELHO), 'amarelo': ('aviso', AMARELO),
          'verde': ('ok', VERDE), 'info': ('info', '')}


def colorir(texto, cor):
    return f'{cor}{texto}{RESET}' if USAR_COR else texto


def idade(segundos):
    if segundos is None:
        return 'desconhecida'
    s = int(segundos)
    if s < 60:
        return f'{s}s'
    if s < 3600:
        return f'{s // 60}m{s % 60:02d}s'
    return f'{s // 3600}h{(s % 3600) // 60:02d}m'


# ---------------------------------------------------------------- processos

def descobrir_processos():
    """Lê /proc e devolve (pid, tipo, argv) dos workers agy e codex exec."""
    achados = []
    eu = os.getpid()
    for entrada in os.listdir('/proc'):
        if not entrada.isdigit() or int(entrada) == eu:
            continue
        pid = int(entrada)
        try:
            with open(f'/proc/{pid}/cmdline', 'rb') as f:
                argv = [a.decode('utf-8', 'replace') for a in f.read().split(b'\0') if a]
        except OSError:
            continue
        if not argv:
            continue
        base = os.path.basename(argv[0])
        # `agy` sem -p é o processo de fundo do CLI, não um worker.
        if base == 'agy' and '-p' in argv:
            achados.append((pid, 'agy', argv))
        elif base == 'codex' and len(argv) > 1 and argv[1] == 'exec':
            achados.append((pid, 'codex exec', argv))
    return achados


def ler_stat(pid):
    """Devolve (ticks de CPU utime+stime, starttime em ticks) de /proc/PID/stat."""
    with open(f'/proc/{pid}/stat') as f:
        s = f.read()
    campos = s[s.rindex(')') + 2:].split()   # campo 3 (state) é o índice 0
    return int(campos[11]) + int(campos[12]), int(campos[19])


def uptime():
    with open('/proc/uptime') as f:
        return float(f.read().split()[0])


def cwd_do_processo(pid):
    try:
        return os.readlink(f'/proc/{pid}/cwd')
    except OSError:
        return None


# ---------------------------------------------------------------- atividade

# Arquivos que mudam sozinhos enquanto o worker está parado (o vigia de consumo grava a cada minuto) não contam
# como atividade: senão uma trava parece trabalho. Ampliável com --ignorar.
IGNORAR = ['consumo*.json', 'consumo*.jsonl']


def ignorado(caminho):
    nome = os.path.basename(caminho.rstrip('/'))
    return any(fnmatch.fnmatch(nome, p) for p in IGNORAR)


def mtime_maximo(caminho, limite=LIMITE_ENTRADAS):
    """Maior mtime de um arquivo ou de uma árvore, sem os arquivos de IGNORAR. Devolve (mtime, caminho)."""
    if ignorado(caminho):
        return None, None
    try:
        melhor = (os.path.getmtime(caminho), caminho)
    except OSError:
        return None, None
    if not os.path.isdir(caminho):
        return melhor
    n = 0
    for raiz, pastas, arquivos in os.walk(caminho):
        for nome in pastas + arquivos:
            n += 1
            if n > limite:
                return melhor
            if ignorado(nome):
                continue
            try:
                m = os.lstat(os.path.join(raiz, nome)).st_mtime
            except OSError:
                continue
            if m > melhor[0]:
                melhor = (m, os.path.join(raiz, nome))
    return melhor


def git(cwd, *args):
    r = subprocess.run(['git', '--no-optional-locks', *args], cwd=cwd,
                       capture_output=True, text=True, timeout=GIT_TIMEOUT_S)
    return r.returncode, r.stdout


def atividade_worktree(cwd):
    """Mtime mais recente entre arquivos alterados do worktree e .git/index."""
    if not cwd:
        return None, 'sem cwd'
    try:
        rc, topo = git(cwd, 'rev-parse', '--show-toplevel')
        if rc != 0:
            return None, 'não é worktree git'
        topo = topo.strip()
        candidatos = []
        rc, indice = git(cwd, 'rev-parse', '--git-path', 'index')
        if rc == 0:
            candidatos.append(mtime_maximo(os.path.join(cwd, indice.strip()), limite=1))
        rc, status = git(cwd, 'status', '--porcelain', '-z')
        if rc == 0:
            itens = status.split('\0')
            i = 0
            while i < len(itens):
                item = itens[i]
                i += 1
                if len(item) < 4:
                    continue
                x, y, caminho = item[0], item[1], item[3:]
                if x in 'RC' or y in 'RC':   # renomeação: o caminho antigo vem a seguir
                    i += 1
                candidatos.append(mtime_maximo(os.path.join(topo, caminho), limite=2000))
        validos = [c for c in candidatos if c and c[0] is not None]
        if not validos:
            return None, 'sem arquivos alterados'
        m, caminho = max(validos)
        return m, os.path.basename(caminho.rstrip('/'))
    except (subprocess.TimeoutExpired, OSError) as e:
        return None, f'git falhou: {e.__class__.__name__}'


def bruto_do_worktree(cwd):
    """
    Pasta bruta de um worker, pelo nome do worktree: manguinhos-argon-lab usa /tmp/ia3d-argon-lab-bruto e
    manguinhos-codex-colegio usa /tmp/ia3d-colegio-bruto. None quando nenhuma casa.
    """
    if not cwd:
        return None
    sufixo = os.path.basename(cwd.rstrip('/'))
    sufixo = sufixo[len('manguinhos-'):] if sufixo.startswith('manguinhos-') else sufixo
    for pasta in glob.glob(PADRAO_BRUTO):
        meio = os.path.basename(pasta)[len('ia3d-'):-len('-bruto')]
        if meio and (sufixo == meio or sufixo.endswith('-' + meio)):
            return pasta
    return None


LINHA_MODELO = re.compile(r'^I(\d{2})(\d{2}) (\d{2}):(\d{2}):(\d{2})\.\d+ .*streamGenerateContent')


def atividade_modelo_agy(pid):
    """
    Última chamada ao modelo feita por este processo agy: a linha streamGenerateContent mais recente no log do CLI
    que o próprio processo mantém aberto. É o sinal de que o worker está pensando, mesmo sem mexer em arquivo.
    """
    try:
        logs = [os.readlink(os.path.join(f'/proc/{pid}/fd', fd)) for fd in os.listdir(f'/proc/{pid}/fd')]
    except OSError:
        return None
    logs = [l for l in logs if '/antigravity-cli/log/cli-' in l and l.endswith('.log')]
    if not logs:
        return None
    try:
        with open(logs[0], 'rb') as arq:
            arq.seek(0, os.SEEK_END)
            arq.seek(max(0, arq.tell() - 65536))
            linhas = arq.read().decode('utf-8', 'replace').splitlines()
    except OSError:
        return None
    hoje = datetime.now()
    for linha in reversed(linhas):
        m = LINHA_MODELO.match(linha)
        if m:
            mes, dia, h, mi, se = map(int, m.groups())
            try:
                return datetime(hoje.year, mes, dia, h, mi, se).timestamp()
            except ValueError:
                return None
    return None


def atividade_bruto():
    melhor = (None, None)
    for pasta in glob.glob(PADRAO_BRUTO):
        m = mtime_maximo(pasta)
        if m[0] is not None and (melhor[0] is None or m[0] > melhor[0]):
            melhor = m
    return melhor


def atividade_conversas_agy():
    melhor = (None, None)
    for wal in glob.glob(os.path.join(PASTA_CONVERSAS, '*.db-wal')):
        try:
            m = os.path.getmtime(wal)
        except OSError:
            continue
        if melhor[0] is None or m > melhor[0]:
            melhor = (m, os.path.basename(wal))
    return melhor


# ---------------------------------------------------------------- relatórios

def estado_worker(nome, rel, err):
    rel_bytes = os.path.getsize(rel) if rel and os.path.isfile(rel) else None
    codigo = None
    if err and os.path.isfile(err):
        with open(err, errors='replace') as f:
            for linha in f:
                m = re.search(r'exit=(-?\d+)', linha)
                if m:
                    codigo = int(m.group(1))
    terminou = (rel_bytes or 0) > 0 or codigo is not None
    return {'nome': nome, 'relatorio': rel, 'relatorio_bytes': rel_bytes,
            'errlog': err, 'terminou': terminou, 'exit': codigo}


def parse_worker(valor):
    if '=' not in valor:
        raise argparse.ArgumentTypeError('use NOME=CAMINHO_RELATORIO[,CAMINHO_ERROLOG]')
    nome, resto = valor.split('=', 1)
    partes = resto.split(',', 1)
    err = partes[1] if len(partes) > 1 else None
    if not nome or not partes[0]:
        raise argparse.ArgumentTypeError('nome e caminho do relatório não podem ser vazios')
    return nome, partes[0], err


# ---------------------------------------------------------------- colab

def rodar_colab(sub):
    binario = shutil.which('colab') or 'colab'
    try:
        r = subprocess.run([binario, '--auth=oauth2', sub], capture_output=True,
                           text=True, timeout=COLAB_TIMEOUT_S)
    except subprocess.TimeoutExpired:
        return None, f'colab {sub}: tempo esgotado ({COLAB_TIMEOUT_S} s)'
    except OSError as e:
        return None, f'colab {sub}: {e.__class__.__name__}'
    return (r.stdout + r.stderr), (None if r.returncode == 0 else f'colab {sub}: saída {r.returncode}')


def consultar_colab(estado, agora, forcar):
    """Consulta o Colab no máximo a cada 60 s; entre consultas, devolve o último valor."""
    if forcar or estado.get('quando') is None or agora - estado['quando'] >= COLAB_MIN_INTERVALO_S:
        novo = {'saldo': None, 'taxa': None, 'sessoes': None, 'sessoes_linhas': [], 'nomes': None,
                'erros': [], 'quando': agora}
        usage, erro = rodar_colab('usage')
        if erro:
            novo['erros'].append(erro)
        if usage:
            m = re.search(r'Current balance:\s*([\d.]+)', usage)
            novo['saldo'] = float(m.group(1)) if m else None
            m = re.search(r'Usage rate:\s*([\d.]+)/hr', usage)
            novo['taxa'] = float(m.group(1)) if m else None
            if novo['saldo'] is None:
                novo['erros'].append('usage: saldo não encontrado na saída')
        sessoes, erro = rodar_colab('sessions')
        if erro:
            novo['erros'].append(erro)
        if sessoes is not None:
            if 'No active sessions found' in sessoes:
                novo['sessoes'] = False
                novo['nomes'] = set()
            elif erro is None:
                linhas = [l.strip() for l in sessoes.splitlines() if l.strip()]
                novo['sessoes'] = bool(linhas)
                novo['sessoes_linhas'] = linhas[:3]
                novo['nomes'] = {m.group(1) for l in linhas if (m := re.match(r'\[([^\]]+)\]', l))}
        estado.clear()
        estado.update(novo)
    return estado


# ---------------------------------------------------------------- ciclo

class Estado:
    def __init__(self):
        self.cpu_anterior = {}     # (pid, starttime) -> (ticks, monotonic)
        self.colab = {}
        self.ativos = {}           # chave de alerta já anunciada -> mensagem
        self.pids = None           # (pid, start) -> rótulo dos workers do ciclo anterior
        self.eventos = deque(maxlen=20)   # (hora, nível, mensagem), o mais recente primeiro
        self.sessoes_vistas = {}   # (pid, start) -> sessões do Colab desse worker que já apareceram ativas


def amostrar_cpu(processos, estado):
    """CPU% desde a leitura anterior; sem leitura anterior, mede uma janela de 1 s."""
    def ler_todos():
        m = time.monotonic()
        r = {}
        for p in processos:
            try:
                r[p['pid']] = ler_stat(p['pid'])[0]
            except (OSError, ValueError, IndexError):
                pass
        return m, r

    chaves = [(p['pid'], p['start']) for p in processos]
    inicio = ler_todos()
    if any(c not in estado.cpu_anterior for c in chaves):
        time.sleep(1.0)
        atual = ler_todos()
    else:
        atual = inicio
    for p, chave in zip(processos, chaves):
        p['cpu_pct'] = None
        pid = p['pid']
        if pid not in atual[1]:
            continue
        if chave in estado.cpu_anterior:
            t0, m0 = estado.cpu_anterior[chave]
        elif pid in inicio[1]:
            t0, m0 = inicio[1][pid], inicio[0]
        else:
            continue
        dt = atual[0] - m0
        if dt > 0:
            p['cpu_pct'] = max(0.0, (atual[1][pid] - t0) / TICK / dt * 100)
        estado.cpu_anterior[chave] = (atual[1][pid], atual[0])
    vivas = set(chaves)
    for chave in list(estado.cpu_anterior):
        if chave not in vivas:
            del estado.cpu_anterior[chave]


def montar_processos(estado, bruto):
    processos = []
    agora = time.time()
    subida = uptime()
    cache_wt = {}
    for pid, tipo, argv in descobrir_processos():
        try:
            _, inicio = ler_stat(pid)
        except (OSError, ValueError, IndexError):
            continue
        cwd = cwd_do_processo(pid)
        tempo = subida - inicio / TICK
        if cwd not in cache_wt:
            cache_wt[cwd] = atividade_worktree(cwd)
        wt_m, wt_desc = cache_wt[cwd]
        fontes = []
        if wt_m is not None:
            fontes.append((wt_m, f'worktree: {wt_desc}'))
        if tipo == 'agy' and (modelo := atividade_modelo_agy(pid)) is not None:
            fontes.append((modelo, 'modelo respondendo'))
        # Bruto só conta para o dono da pasta; sem dono identificado, vale a pasta mais recente de todas.
        pasta = bruto_do_worktree(cwd)
        proprio = mtime_maximo(pasta) if pasta else bruto
        if proprio[0] is not None:
            fontes.append((proprio[0], f'bruto{"" if pasta else " (compartilhado)"}: {os.path.basename(proprio[1])}'))
        # Ociosidade nunca conta de antes do processo nascer: um worker novo num worktree antigo não está parado.
        fontes.append((agora - tempo, 'início do processo'))
        # Produção: só arquivo novo (worktree e bruto próprio). O modelo respondendo não conta, porque um worker
        # esperando uma VM que já caiu continua "pensando" sem produzir nada.
        producao = [ts for ts, fonte in fontes if fonte != 'modelo respondendo']
        ativ_ts, ativ_fonte = max(fontes)
        processos.append({
            'pid': pid, 'tipo': tipo, 'start': inicio, 'cwd': cwd, 'argv': argv,
            'worktree': os.path.basename(cwd.rstrip('/')) if cwd else '?',
            'tempo_s': round(tempo), 'ativ_ts': ativ_ts, 'ativ_fonte': ativ_fonte,
            'ativ_idade_s': max(0, round(agora - ativ_ts)),
            'producao_idade_s': max(0, round(agora - max(producao))),
            'sessoes': sessoes_do_worker(argv),
        })
    processos.sort(key=lambda p: p['pid'])   # ordem estável entre ciclos
    amostrar_cpu(processos, estado)
    return processos


def sessoes_do_worker(argv):
    """Sessões do Colab que o prompt do worker manda criar (colab ... new -s NOME)."""
    texto = ' '.join(argv) if isinstance(argv, (list, tuple)) else str(argv or '')
    return sorted(set(re.findall(r'\bnew -s ([A-Za-z0-9_-]+)', texto)))


def montar_alertas(processos, workers, colab, parado_min, teto, saldo_inicial, sem_producao_min=15, estado=None):
    alertas = []
    nomes = colab.get('nomes')
    for p in processos:
        chave = (p['pid'], p['start'])
        if estado is not None and nomes is not None:
            vistas = estado.sessoes_vistas.setdefault(chave, set())
            vistas.update(n for n in p['sessoes'] if n in nomes)
            # A sessão do worker já esteve ativa e sumiu, com o worker ainda vivo: a VM caiu e ele não sabe.
            for sumida in sorted(vistas - nomes):
                alertas.append({'nivel': 'vermelho', 'chave': f"sessao:{sumida}:{p['pid']}",
                                'msg': f"SESSÃO {sumida} SUMIU do Colab e o worker {p['worktree']} segue vivo: a VM caiu"})
        if p['producao_idade_s'] > sem_producao_min * 60:
            alertas.append({'nivel': 'amarelo', 'chave': f"producao:{p['pid']}:{p['start']}",
                            'msg': f"{p['worktree']}: nenhum arquivo novo há {idade(p['producao_idade_s'])} "
                                   f"(o modelo pode estar esperando algo que não volta)"})
    for p in processos:
        ocioso = p['ativ_idade_s'] > parado_min * 60
        cpu_baixa = p['cpu_pct'] is not None and p['cpu_pct'] < CPU_BAIXA_PCT
        if ocioso and cpu_baixa:
            alertas.append({'nivel': 'vermelho', 'chave': f"trava:{p['pid']}:{p['start']}",
                            'msg': (f"POSSÍVEL TRAVA: {p['tipo']} pid {p['pid']} "
                                    f"({p['worktree']}) sem atividade há {idade(p['ativ_idade_s'])}, "
                                    f"CPU {p['cpu_pct']:.1f}%")})
    for w in workers:
        if w['terminou']:
            if w['exit'] not in (None, 0):
                alertas.append({'nivel': 'vermelho', 'chave': f"erro:{w['nome']}",
                                'msg': f"worker {w['nome']} terminou com erro (exit={w['exit']})"})
            else:
                codigo = '' if w['exit'] is None else f" (exit={w['exit']})"
                alertas.append({'nivel': 'verde', 'chave': f"terminou:{w['nome']}",
                                'msg': f"worker {w['nome']} terminou{codigo}"})
    if colab.get('sessoes') and not processos:
        alertas.append({'nivel': 'vermelho', 'chave': 'colab-sem-worker',
                        'msg': 'VM DO COLAB LIGADA SEM WORKER (gastando)'})
    if teto is not None and saldo_inicial is not None and colab.get('saldo') is not None:
        gasto = max(0.0, saldo_inicial - colab['saldo'])
        if gasto > teto:
            alertas.append({'nivel': 'vermelho', 'chave': 'teto',
                            'msg': f'gasto de {gasto:.2f} CU acima do teto de {teto:.2f} CU'})
    return alertas


def registrar_evento(estado, nivel, msg):
    estado.eventos.appendleft((datetime.now().strftime('%H:%M:%S'), nivel, msg))


def eventos_de_processos(processos, estado):
    """Registra no histórico os workers que apareceram ou sumiram desde o ciclo anterior."""
    atuais = {(p['pid'], p['start']): p for p in processos}
    if estado.pids is not None:
        for chave, p in atuais.items():
            if chave not in estado.pids:
                registrar_evento(estado, 'info', f"{p['tipo']} pid {p['pid']} iniciou ({p['worktree']})")
        for chave, rotulo in estado.pids.items():
            if chave not in atuais:
                registrar_evento(estado, 'info', f'{rotulo} saiu')
    estado.pids = {k: f"{p['tipo']} pid {p['pid']} ({p['worktree']})" for k, p in atuais.items()}


def anunciar_novos(alertas, estado, notificar=True):
    """Histórico de eventos e, com notificar, notify-send (ou bip) uma vez por transição de alerta."""
    atuais = {a['chave']: a['msg'] for a in alertas}
    novos = [a for a in alertas if a['chave'] not in estado.ativos]
    for chave, msg in estado.ativos.items():
        if chave not in atuais:
            registrar_evento(estado, 'info', f'resolvido: {msg}')
    estado.ativos = atuais
    for a in novos:
        registrar_evento(estado, a['nivel'], a['msg'])
    if not notificar:
        return
    tem_notify = shutil.which('notify-send') is not None
    for a in novos:
        if tem_notify:
            urg = 'critical' if a['nivel'] == 'vermelho' else 'normal'
            try:
                subprocess.run(['notify-send', '-u', urg, 'Painel do pipeline', a['msg']],
                               capture_output=True, timeout=5)
            except (subprocess.TimeoutExpired, OSError):
                pass
        elif a['nivel'] == 'vermelho':
            sys.stdout.write('\a')
            sys.stdout.flush()


def executar_ciclo(args, estado):
    agora = time.time()
    bruto = atividade_bruto()
    processos = montar_processos(estado, bruto)
    workers = [estado_worker(n, r, e) for n, r, e in args.worker]
    colab = consultar_colab(estado.colab, agora, forcar=False)  # respeita o mínimo de 60 s
    conversas = atividade_conversas_agy()
    alertas = montar_alertas(processos, workers, colab, args.parado_min, args.teto, args.saldo_inicial,
                             args.sem_producao_min, estado)
    return {'ts': datetime.fromtimestamp(agora).isoformat(timespec='seconds'),
            'processos': processos, 'workers': workers, 'colab': colab,
            'conversas_agy': {'ultima_escrita_s': None if conversas[0] is None else max(0, round(agora - conversas[0])),
                              'arquivo': conversas[1]},
            'bruto': {'ultima_escrita_s': None if bruto[0] is None else max(0, round(agora - bruto[0])),
                      'arquivo': bruto[1]},
            'alertas': alertas}


# ---------------------------------------------------------------- saída

ANSI = re.compile(r'\033\[[0-9;?]*[A-Za-z]')


def largura_visivel(texto):
    return len(ANSI.sub('', texto))


def cortar(texto, largura):
    """Corta pelo comprimento visível, sem partir sequências ANSI."""
    if largura_visivel(texto) <= largura:
        return texto
    limite = max(largura - len(SIM['ret']), 0)
    saida, visiveis, i = [], 0, 0
    while i < len(texto) and visiveis < limite:
        m = ANSI.match(texto, i)
        if m:
            saida.append(m.group())
            i = m.end()
        else:
            saida.append(texto[i])
            visiveis += 1
            i += 1
    return ''.join(saida) + SIM['ret'] + (RESET if USAR_COR else '')


def largura_painel():
    cols = shutil.get_terminal_size((LARGURA_PADRAO + 1, 24)).columns
    return max(60, min(cols - 1, 160))


def secao(titulo, largura, extra=''):
    cab = f"{SIM['regua'] * 2} {titulo} " + (f'({extra}) ' if extra else '')
    return colorir(cab, NEGRITO) + colorir(SIM['regua'] * max(0, largura - len(cab)), DIM)


def barra(fracao, largura):
    cheios = round(min(max(fracao, 0.0), 1.0) * largura)
    return SIM['cheio'] * cheios + SIM['vazio'] * (largura - cheios)


def fracao_ocio(p, args):
    return p['ativ_idade_s'] / max(args.parado_min * 60, 1)


def cor_ocio(p, args):
    """Verde: ativo. Amarelo: a partir de metade do limite. Vermelho: trava provável."""
    f = fracao_ocio(p, args)
    cpu_baixa = p['cpu_pct'] is not None and p['cpu_pct'] < CPU_BAIXA_PCT
    if f > 1 and cpu_baixa:
        return VERMELHO
    return AMARELO if f >= 0.5 else VERDE


def nivel_geral(c, args):
    if any(a['nivel'] == 'vermelho' for a in c['alertas']):
        return 'vermelho'
    if any(cor_ocio(p, args) != VERDE for p in c['processos']):
        return 'amarelo'
    return 'verde'


ROTULO_GERAL = {'vermelho': 'ALERTA', 'amarelo': 'ATENÇÃO', 'verde': 'OK'}
COR_GERAL = {'vermelho': VERMELHO, 'amarelo': AMARELO, 'verde': VERDE}


def cabecalho(c, args):
    titulo = colorir('PAINEL DO PIPELINE', NEGRITO)
    if c is None:
        return f'{titulo}  coletando dados...'
    nivel = nivel_geral(c, args)
    selo = colorir(f"{SIM['bolinha']} {ROTULO_GERAL[nivel]}", COR_GERAL[nivel] + NEGRITO)
    resumo = [c['ts'].replace('T', ' '), f"{len(c['processos'])} worker(s)"]
    saldo = c['colab'].get('saldo')
    if saldo is not None:
        resumo.append(f'saldo {saldo:.2f} CU')
    return f'{titulo}  {selo}  ' + colorir(f" {SIM['sep']} ".join(resumo), DIM)


def processo_selecionado(c, ui):
    if not ui or c is None or not c['processos']:
        return None
    for p in c['processos']:
        if (p['pid'], p['start']) == ui.sel:
            return p
    return c['processos'][0]


def mover_selecao(c, ui, delta):
    if c is None or not c['processos']:
        return
    ps = c['processos']
    i = max(0, min(len(ps) - 1, ps.index(processo_selecionado(c, ui)) + delta))
    ui.sel = (ps[i]['pid'], ps[i]['start'])


def linhas_alertas(c, largura):
    n = len(c['alertas'])
    saida = [secao('ALERTAS', largura, str(n) if n else '')]
    if not c['alertas']:
        saida.append('  ' + colorir(f"{SIM['ok']} nenhum", VERDE))
    ordem = {'vermelho': 0, 'amarelo': 1, 'verde': 2}
    for a in sorted(c['alertas'], key=lambda a: ordem.get(a['nivel'], 3)):
        simbolo, cor = NIVEIS[a['nivel']]
        for i, parte in enumerate(textwrap.wrap(a['msg'], largura - 6) or ['']):
            prefixo = f'  {SIM[simbolo]} ' if i == 0 else '    '
            saida.append(colorir(prefixo + parte, cor))
    return saida


def linhas_processos(c, args, ui, largura):
    n = len(c['processos'])
    saida = [secao('WORKERS AGY / CODEX EM EXECUÇÃO', largura, str(n) if n else '')]
    if not c['processos']:
        saida.append('  nenhum processo agy -p ou codex exec encontrado')
        return saida
    sel = processo_selecionado(c, ui)
    saida.append(colorir(
        f"   {'PID':>7}  {'WORKTREE':<22} {'TIPO':<10} {'TEMPO':>8} {'CPU%':>6}  "
        f"{'OCIOSO':<{BARRA_OCIO}}  ÚLTIMA ATIVIDADE", DIM))
    for p in c['processos']:
        cor = cor_ocio(p, args)
        marca = SIM['sel'] if (ui and p is sel) else ' '
        cpu = 'n/d' if p['cpu_pct'] is None else f"{p['cpu_pct']:.1f}"
        ocio = colorir(barra(fracao_ocio(p, args), BARRA_OCIO), cor)
        ativ = colorir(f"há {idade(p['ativ_idade_s'])}", cor)
        saida.append(cortar(
            f" {marca} {p['pid']:>7}  {p['worktree'][:22]:<22} {p['tipo']:<10} "
            f"{idade(p['tempo_s']):>8} {cpu:>6}  {ocio}  {ativ} ({p['ativ_fonte']})", largura))
    return saida


def linhas_detalhe(p, largura):
    saida = [secao(f"DETALHE pid {p['pid']}", largura)]
    saida.append(cortar(f"  worktree   {p['cwd'] or '?'}", largura))
    saida.append(cortar(f"  atividade  {p['ativ_fonte']} (há {idade(p['ativ_idade_s'])})", largura))
    comando = textwrap.wrap(shlex.join(p['argv']), largura - 13) or ['']
    for i, parte in enumerate(comando[:4]):
        saida.append(f"  {'comando' if i == 0 else '':<9}  {parte}")
    if len(comando) > 4:
        saida.append(f"  {'':<9}  {SIM['ret']}")
    return saida


def linhas_relatorios(c, largura):
    saida = [secao('RELATÓRIOS DOS WORKERS', largura)]
    if not c['workers']:
        saida.append('  nenhum (use --worker NOME=RELATORIO[,ERRLOG])')
        return saida
    nome_larg = max(8, max(len(w['nome']) for w in c['workers']))
    for w in c['workers']:
        icone = SIM['andando']
        if w['terminou']:
            if w['exit'] in (None, 0):
                texto, nivel, icone = 'terminou' if w['exit'] is None else 'terminou exit=0', 'verde', SIM['ok']
            else:
                texto, nivel, icone = f"terminou exit={w['exit']}", 'vermelho', SIM['erro']
        elif w['relatorio'] and not os.path.exists(w['relatorio']):
            texto, nivel = 'em andamento; relatório não existe', 'amarelo'
        else:
            texto, nivel = 'em andamento', 'amarelo'
        cor = NIVEIS[nivel][1]
        rel = f"relatório {w['relatorio_bytes']} bytes" if w['relatorio_bytes'] is not None else 'relatório ausente'
        saida.append(cortar(f"  {colorir(icone, cor)} {w['nome']:<{nome_larg}}  "
                            + colorir(texto, cor) + '  ' + colorir(f'({rel})', DIM), largura))
    return saida


def linhas_colab(c, args, largura):
    saida = [secao('COLAB', largura)]
    col = c['colab']
    if col.get('quando') is None:
        saida.append('  sem consulta ainda')
        return saida
    saldo, taxa = col['saldo'], col['taxa']
    if saldo is not None:
        linha = f'  saldo {saldo:.2f} CU'
        if taxa is not None:
            linha += f" {SIM['sep']} taxa {taxa:.2f}/hr"
            if taxa > 0:
                linha += f" {SIM['sep']} dura ~{idade(saldo / taxa * 3600)} nesse ritmo"
        saida.append(cortar(linha + colorir(f"  (consultado há {idade(time.time() - col['quando'])})", DIM), largura))
        if args.saldo_inicial is not None:
            gasto = args.saldo_inicial - saldo
            if gasto < 0:
                # Saldo atual acima do inicial: o --saldo-inicial está errado ou entrou crédito novo.
                saida.append(colorir(f'  saldo atual acima do --saldo-inicial {args.saldo_inicial:.2f}: confira o valor passado', AMARELO))
            elif args.teto:
                f = gasto / args.teto
                cor = VERMELHO if f >= 1 else AMARELO if f >= 0.7 else VERDE
                saida.append(f'  gasto {gasto:.2f} / {args.teto:.2f} CU  ' + colorir(barra(f, 16), cor))
            else:
                saida.append(f'  gasto desde {args.saldo_inicial:.2f}: {gasto:.2f} CU')
    if col['sessoes'] is None:
        saida.append(colorir('  sessões: desconhecido', AMARELO))
    elif col['sessoes']:
        saida.append(colorir('  sessões ativas:', AMARELO))
        saida += [cortar(f'    {l}', largura) for l in col['sessoes_linhas']]
    else:
        saida.append('  sessões ativas: nenhuma')
    for e in col['erros']:
        saida.append(colorir(cortar(f'  {e}', largura), AMARELO))
    return saida


def linhas_conversas(c, largura):
    saida = [secao('CONVERSAS AGY E BRUTOS', largura)]
    cv = c['conversas_agy']
    cv_txt = 'nenhuma .db-wal encontrada' if cv['ultima_escrita_s'] is None else \
        f"última escrita há {idade(cv['ultima_escrita_s'])} ({cv['arquivo']})"
    saida.append(cortar(f'  conversas agy: {cv_txt} (não atribuível a um worker)', largura))
    br = c['bruto']
    br_txt = f'nenhum arquivo em {PADRAO_BRUTO}' if br['ultima_escrita_s'] is None else \
        f"última escrita há {idade(br['ultima_escrita_s'])} ({os.path.basename(br['arquivo'])})"
    saida.append(cortar(f'  brutos {PADRAO_BRUTO}: {br_txt}', largura))
    return saida


def linhas_eventos(eventos, largura):
    saida = [secao('EVENTOS RECENTES', largura)]
    for hora, nivel, msg in list(eventos)[:EVENTOS_VISIVEIS]:
        simbolo, cor = NIVEIS[nivel]
        saida.append(cortar(f'  {colorir(hora, DIM)} ' + colorir(f'{SIM[simbolo]} {msg}', cor), largura))
    return saida


AJUDA = [
    ('q', 'sair'),
    ('r', 'atualizar agora (o Colab segue limitado a 1 consulta por 60 s)'),
    ('p ou espaço', 'pausar ou retomar a atualização automática'),
    ('setas ou k j', 'selecionar worker'),
    ('enter ou d', 'mostrar ou ocultar o detalhe do worker selecionado'),
    ('+ e -', 'aumentar ou diminuir o intervalo em 5 s'),
    ('n', 'ligar ou desligar as notificações'),
    ('esc', 'fechar ajuda e detalhe'),
    ('?', 'mostrar ou ocultar esta ajuda'),
]


def linhas_ajuda(largura):
    saida = [secao('TECLAS', largura)]
    saida += [cortar(f'  {colorir(tecla, NEGRITO)}{" " * (13 - len(tecla))}{texto}', largura) for tecla, texto in AJUDA]
    return saida


def renderizar_linhas(c, args, ui=None, eventos=(), largura=LARGURA_PADRAO):
    saida = [cortar(cabecalho(c, args), largura)]
    if ui and ui.erro:
        saida.append(colorir(cortar(f'  falha na última coleta: {ui.erro}', largura), VERMELHO))
    if c is None:
        return saida
    saida.append('')
    saida += linhas_alertas(c, largura)
    saida.append('')
    saida += linhas_processos(c, args, ui, largura)
    sel = processo_selecionado(c, ui)
    if ui and ui.detalhes and sel:
        saida.append('')
        saida += linhas_detalhe(sel, largura)
    saida.append('')
    saida += linhas_relatorios(c, largura)
    saida.append('')
    saida += linhas_colab(c, args, largura)
    saida.append('')
    saida += linhas_conversas(c, largura)
    if eventos:
        saida.append('')
        saida += linhas_eventos(eventos, largura)
    if ui and ui.ajuda:
        saida.append('')
        saida += linhas_ajuda(largura)
    return saida


def renderizar(c, args, ui=None, eventos=(), largura=LARGURA_PADRAO):
    return '\n'.join(renderizar_linhas(c, args, ui, eventos, largura))


def registrar(caminho, c):
    pasta = os.path.dirname(os.path.abspath(caminho))
    os.makedirs(pasta, exist_ok=True)
    # argv guarda o prompt inteiro dos workers; fica de fora do registro.
    processos = [{k: v for k, v in p.items() if k != 'argv'} for p in c['processos']]
    registro = dict(c, processos=processos,
                    colab={k: v for k, v in c['colab'].items() if k != 'quando'})
    with open(caminho, 'a', encoding='utf-8') as f:
        f.write(json.dumps(registro, ensure_ascii=False) + '\n')


# ---------------------------------------------------------------- interativo

class Interface:
    def __init__(self, notificar=True):
        self.sel = None            # (pid, start) do worker selecionado
        self.detalhes = False
        self.ajuda = False
        self.pausado = False
        self.notificar = notificar
        self.coletando = False
        self.proxima = None        # relógio monotônico da próxima coleta
        self.erro = None
        self.msg = None            # (texto, validade monotônica)

    def avisar(self, texto, duracao=3.0):
        self.msg = (texto, time.monotonic() + duracao)


class Coletor:
    """Roda executar_ciclo em outra thread: o painel segue respondendo às teclas
    mesmo quando o Colab ou o git demoram."""

    def __init__(self, args, estado):
        self.args, self.estado = args, estado
        self.thread = None
        self.resultado = None
        self.erro = None

    def ativo(self):
        return self.thread is not None

    def pronto(self):
        return self.thread is not None and not self.thread.is_alive()

    def iniciar(self):
        self.resultado = self.erro = None

        def alvo():
            try:
                self.resultado = executar_ciclo(self.args, self.estado)
            except Exception as e:  # o painel não deve cair por falha de uma coleta
                self.erro = f'{e.__class__.__name__}: {e}'
        self.thread = threading.Thread(target=alvo, daemon=True)
        self.thread.start()

    def recolher(self):
        self.thread = None
        return self.resultado, self.erro


def parse_teclas(dados):
    """Converte bytes lidos do terminal em nomes de tecla."""
    setas = {b'A': 'cima', b'B': 'baixo'}
    teclas, i = [], 0
    while i < len(dados):
        b = dados[i:i + 1]
        if b == b'\x1b':
            if dados[i + 1:i + 2] in (b'[', b'O') and dados[i + 2:i + 3] in setas:
                teclas.append(setas[dados[i + 2:i + 3]])
                i += 3
                continue
            teclas.append('esc')
            break                  # outra sequência de escape: descarta o resto
        if b in (b'\r', b'\n'):
            teclas.append('enter')
        else:
            teclas.append(b.decode('utf-8', 'replace').lower())
        i += 1
    return teclas


class Terminal:
    """Modo cbreak e tela alternativa; restaura o terminal ao sair, mesmo com erro."""

    def __enter__(self):
        self.fd = sys.stdin.fileno()
        self.antigo = termios.tcgetattr(self.fd)
        tty.setcbreak(self.fd)
        sys.stdout.write('\033[?1049h\033[?25l')
        sys.stdout.flush()
        return self

    def __exit__(self, *exc):
        sys.stdout.write('\033[?25h\033[?1049l')
        sys.stdout.flush()
        termios.tcsetattr(self.fd, termios.TCSADRAIN, self.antigo)
        return False

    def ler_teclas(self, timeout):
        pronto, _, _ = select.select([self.fd], [], [], timeout)
        if not pronto:
            return []
        return parse_teclas(os.read(self.fd, 64))


def tratar_tecla(tecla, ui, args, ciclo):
    """Aplica a tecla. Devolve 'sair', 'atualizar' ou None."""
    if tecla == 'q':
        return 'sair'
    if tecla == 'r':
        return 'atualizar'
    if tecla in ('p', ' '):
        ui.pausado = not ui.pausado
        ui.avisar('atualização pausada' if ui.pausado else 'atualização retomada')
    elif tecla in ('cima', 'k'):
        mover_selecao(ciclo, ui, -1)
    elif tecla in ('baixo', 'j'):
        mover_selecao(ciclo, ui, 1)
    elif tecla in ('enter', 'd'):
        ui.detalhes = not ui.detalhes
    elif tecla in ('+', '='):
        args.intervalo = min(args.intervalo + 5, 300)
        ui.avisar(f'intervalo: {args.intervalo:g} s')
    elif tecla in ('-', '_'):
        args.intervalo = max(args.intervalo - 5, 1)
        ui.avisar(f'intervalo: {args.intervalo:g} s')
    elif tecla == 'n':
        ui.notificar = not ui.notificar
        ui.avisar('notificações ligadas' if ui.notificar else 'notificações desligadas')
    elif tecla in ('?', 'h'):
        ui.ajuda = not ui.ajuda
    elif tecla == 'esc':
        ui.ajuda = ui.detalhes = False
    return None


def rodape(ui, args, largura):
    agora = time.monotonic()
    if ui.coletando:
        estado = colorir(f"{SIM['andando']} atualizando", AMARELO)
    elif ui.pausado:
        estado = colorir('PAUSADO (r atualiza uma vez)', AMARELO)
    elif ui.proxima is not None:
        estado = f'próxima em {int(max(0.0, ui.proxima - agora))}s'
    else:
        estado = ''
    if ui.msg and ui.msg[1] > agora:
        dica = colorir(ui.msg[0], NEGRITO)
    else:
        dica = f"intervalo {args.intervalo:g}s {SIM['sep']} [?] teclas {SIM['sep']} [q] sair"
        if not ui.notificar:
            dica = colorir('notificações desligadas', AMARELO) + f" {SIM['sep']} " + dica
    return cortar(f" {estado}  {SIM['sep']}  {dica}", largura)


def montar_tela(corpo, rodape_txt, linhas_term):
    disponivel = max(linhas_term - 1, 1)
    if len(corpo) > disponivel:
        ocultas = len(corpo) - disponivel + 1
        corpo = corpo[:disponivel - 1] + [colorir(f"{SIM['ret']} +{ocultas} linhas ocultas (aumente o terminal)", DIM)]
    return ('\033[H' + '\033[K\n'.join(corpo) + '\033[J'
            + f'\033[{linhas_term};1H' + rodape_txt + '\033[K')


def laco_interativo(args, estado):
    ui = Interface(notificar=not args.sem_notificar)
    coletor = Coletor(args, estado)
    ciclo = None
    ultimo_fim = None              # relógio monotônico do fim da última coleta
    forcar = True                  # a primeira coleta é imediata
    ultima_tela = None
    with Terminal() as term:
        while True:
            agora = time.monotonic()
            if coletor.pronto():
                resultado, erro = coletor.recolher()
                ui.coletando = False
                ultimo_fim = time.monotonic()
                ui.erro = erro
                if resultado is not None:
                    ciclo = resultado
                    eventos_de_processos(ciclo['processos'], estado)
                    anunciar_novos(ciclo['alertas'], estado, ui.notificar)
                    if args.registro:
                        try:
                            registrar(args.registro, ciclo)
                        except OSError as e:
                            ui.erro = f'registro: {e.__class__.__name__}: {e}'
            proxima = None if ultimo_fim is None else ultimo_fim + args.intervalo
            if not coletor.ativo() and (forcar or (not ui.pausado and (proxima is None or agora >= proxima))):
                forcar = False
                coletor.iniciar()
                ui.coletando = True
            ui.proxima = proxima

            tamanho = shutil.get_terminal_size((LARGURA_PADRAO + 1, 24))
            largura = largura_painel()
            corpo = renderizar_linhas(ciclo, args, ui, estado.eventos, largura)
            tela = montar_tela(corpo, rodape(ui, args, largura), tamanho.lines)
            if tela != ultima_tela:
                sys.stdout.write(tela)
                sys.stdout.flush()
                ultima_tela = tela

            for tecla in term.ler_teclas(0.2):
                acao = tratar_tecla(tecla, ui, args, ciclo)
                if acao == 'sair':
                    return
                if acao == 'atualizar':
                    if coletor.ativo():
                        ui.avisar('coleta já em andamento')
                    else:
                        forcar = True


def laco_simples(args, estado):
    """Sem terminal interativo (--uma-vez, pipe, redirecionamento): saída em texto."""
    tty_saida = sys.stdout.isatty()
    while True:
        ciclo = executar_ciclo(args, estado)
        eventos_de_processos(ciclo['processos'], estado)
        anunciar_novos(ciclo['alertas'], estado, not args.sem_notificar)
        if not args.uma_vez and tty_saida:
            sys.stdout.write('\033[2J\033[H')
        print(renderizar(ciclo, args, eventos=estado.eventos, largura=largura_painel()), flush=True)
        if args.registro:
            registrar(args.registro, ciclo)
        if args.uma_vez:
            break
        if not tty_saida:
            print()
        time.sleep(args.intervalo)


def main(argv=None):
    p = argparse.ArgumentParser(description='Painel de terminal para workers de IA (agy, codex exec) e Colab.')
    p.add_argument('--intervalo', type=float, default=15.0, help='segundos entre atualizações (padrão 15)')
    p.add_argument('--uma-vez', action='store_true', help='imprime uma vez e sai (sem modo interativo)')
    p.add_argument('--parado-min', type=float, default=10.0, help='minutos sem atividade para POSSÍVEL TRAVA (padrão 10)')
    p.add_argument('--saldo-inicial', type=float, default=None, help='saldo do Colab no início, em CU')
    p.add_argument('--teto', type=float, default=None, help='gasto em CU que dispara alerta')
    p.add_argument('--worker', action='append', default=[], type=parse_worker,
                   help='NOME=CAMINHO_RELATORIO[,CAMINHO_ERROLOG] (repetível)')
    p.add_argument('--registro', default=None, help='arquivo JSONL com uma linha por ciclo')
    p.add_argument('--sem-notificar', action='store_true',
                   help='começa sem notify-send nem bipe (a tecla n liga de novo)')
    p.add_argument('--sem-producao-min', type=float, default=15,
                   help='minutos sem arquivo novo (mesmo com o modelo respondendo) para o aviso amarelo (padrão 15)')
    p.add_argument('--ignorar', action='append', default=[], metavar='PADRAO',
                   help='nome de arquivo (glob) que não conta como atividade, além de consumo*.json (repetível)')
    args = p.parse_args(argv)
    IGNORAR.extend(args.ignorar)
    if args.intervalo <= 0:
        p.error('--intervalo deve ser positivo')

    estado = Estado()
    interativo = not args.uma_vez and sys.stdin.isatty() and sys.stdout.isatty()
    try:
        if interativo:
            laco_interativo(args, estado)
        else:
            laco_simples(args, estado)
    except KeyboardInterrupt:
        print()
    return 0


if __name__ == '__main__':
    sys.exit(main())
