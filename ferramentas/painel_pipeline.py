#!/usr/bin/env python3
"""Painel de terminal para acompanhar os workers de IA que geram assets 3D.

Mostra os processos `agy -p ...` e `codex exec ...` em execução, a última
atividade de cada um, o estado dos relatórios dos workers, o saldo e as
sessões do Colab, e avisa quando um worker parece travado.

Só biblioteca padrão. Somente leitura: não envia sinais a processos, não
altera worktrees nem sessões do Colab. A CLI do Colab é chamada no máximo
a cada 60 s, com timeout de 30 s.

Uso (detalhes em ferramentas/ia3d/LEIAME.md, seção "Painel do pipeline"):
    python3 ferramentas/painel_pipeline.py --uma-vez
    python3 ferramentas/painel_pipeline.py --worker quadro=REL.md,ERR.log
"""
import argparse
import glob
import json
import os
import re
import shutil
import subprocess
import sys
import textwrap
import time
from datetime import datetime

LARGURA = 100
CPU_BAIXA_PCT = 5.0            # abaixo disso, um worker sem atividade é tido como travado
COLAB_MIN_INTERVALO_S = 60
COLAB_TIMEOUT_S = 30
GIT_TIMEOUT_S = 10
LIMITE_ENTRADAS = 20000        # teto ao percorrer árvores de arquivos
TICK = os.sysconf('SC_CLK_TCK')
PASTA_CONVERSAS = os.path.expanduser('~/.gemini/antigravity-cli/conversations')
PADRAO_BRUTO = '/tmp/ia3d-*-bruto'

USAR_COR = sys.stdout.isatty() and 'NO_COLOR' not in os.environ
VERDE, AMARELO, VERMELHO, NEGRITO, RESET = '\033[32m', '\033[33m', '\033[31m', '\033[1m', '\033[0m'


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

def mtime_maximo(caminho, limite=LIMITE_ENTRADAS):
    """Maior mtime de um arquivo ou de uma árvore. Devolve (mtime, caminho)."""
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
        return m, os.path.basename(caminho)
    except (subprocess.TimeoutExpired, OSError) as e:
        return None, f'git falhou: {e.__class__.__name__}'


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
        novo = {'saldo': None, 'taxa': None, 'sessoes': None, 'sessoes_linhas': [],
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
            elif erro is None:
                linhas = [l.strip() for l in sessoes.splitlines() if l.strip()]
                novo['sessoes'] = bool(linhas)
                novo['sessoes_linhas'] = linhas[:3]
        estado.clear()
        estado.update(novo)
    return estado


# ---------------------------------------------------------------- ciclo

class Estado:
    def __init__(self):
        self.cpu_anterior = {}     # (pid, starttime) -> (ticks, monotonic)
        self.colab = {}
        self.ativos = set()        # chaves de alerta já anunciadas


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
        if bruto[0] is not None:
            fontes.append((bruto[0], f'bruto: {os.path.basename(bruto[1])}'))
        if fontes:
            ativ_ts, ativ_fonte = max(fontes)
        else:
            ativ_ts, ativ_fonte = agora - tempo, 'sem sinal; desde o início'
        processos.append({
            'pid': pid, 'tipo': tipo, 'start': inicio, 'cwd': cwd,
            'worktree': os.path.basename(cwd.rstrip('/')) if cwd else '?',
            'tempo_s': round(tempo), 'ativ_ts': ativ_ts, 'ativ_fonte': ativ_fonte,
            'ativ_idade_s': max(0, round(agora - ativ_ts)),
        })
    amostrar_cpu(processos, estado)
    return processos


def montar_alertas(processos, workers, colab, parado_min, teto, saldo_inicial):
    alertas = []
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
        gasto = saldo_inicial - colab['saldo']
        if gasto > teto:
            alertas.append({'nivel': 'vermelho', 'chave': 'teto',
                            'msg': f'gasto de {gasto:.2f} CU acima do teto de {teto:.2f} CU'})
    return alertas


def anunciar_novos(alertas, estado):
    """notify-send (ou bip, sem ele) uma vez por transição de alerta."""
    atuais = {a['chave'] for a in alertas}
    novos = [a for a in alertas if a['chave'] not in estado.ativos]
    estado.ativos = atuais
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
    alertas = montar_alertas(processos, workers, colab, args.parado_min, args.teto, args.saldo_inicial)
    return {'ts': datetime.fromtimestamp(agora).isoformat(timespec='seconds'),
            'processos': processos, 'workers': workers, 'colab': colab,
            'conversas_agy': {'ultima_escrita_s': None if conversas[0] is None else max(0, round(agora - conversas[0])),
                              'arquivo': conversas[1]},
            'bruto': {'ultima_escrita_s': None if bruto[0] is None else max(0, round(agora - bruto[0])),
                      'arquivo': bruto[1]},
            'alertas': alertas}


# ---------------------------------------------------------------- saída

def linha_cortada(texto):
    return texto if len(texto) <= LARGURA else texto[:LARGURA - 3] + '...'


def renderizar(c, args):
    saida = []
    saida.append(colorir(f"PAINEL DO PIPELINE  {c['ts']}  (atualiza a cada {args.intervalo:g} s)", NEGRITO))
    saida.append('')
    saida.append(colorir('ALERTAS', NEGRITO))
    if not c['alertas']:
        saida.append('  nenhum')
    for a in c['alertas']:
        cor = VERMELHO if a['nivel'] == 'vermelho' else VERDE
        for parte in textwrap.wrap(a['msg'], LARGURA - 4) or ['']:
            saida.append('  ' + colorir(parte, cor))
    saida.append('')
    saida.append(colorir('WORKERS AGY / CODEX EM EXECUÇÃO', NEGRITO))
    if not c['processos']:
        saida.append('  nenhum processo agy -p ou codex exec encontrado')
    else:
        saida.append(f"  {'PID':>7}  {'WORKTREE':<24} {'TIPO':<10} {'TEMPO':>9} {'CPU%':>6}  ÚLTIMA ATIVIDADE")
        for p in c['processos']:
            ociosa = p['ativ_idade_s'] > args.parado_min * 60
            cpu = '  n/d' if p['cpu_pct'] is None else f"{p['cpu_pct']:6.1f}"
            cor = AMARELO if ociosa else VERDE
            ativ = colorir(f"há {idade(p['ativ_idade_s'])}", cor)
            saida.append(linha_cortada(
                f"  {p['pid']:>7}  {p['worktree'][:24]:<24} {p['tipo']:<10} "
                f"{idade(p['tempo_s']):>9} {cpu:>6}  {ativ} ({p['ativ_fonte']})"))
    saida.append('')
    saida.append(colorir('RELATÓRIOS DOS WORKERS', NEGRITO))
    if not c['workers']:
        saida.append('  nenhum (use --worker NOME=RELATORIO[,ERRLOG])')
    for w in c['workers']:
        if w['terminou']:
            if w['exit'] is None:
                estado_txt, cor = 'terminou', VERDE
            else:
                estado_txt = f"terminou exit={w['exit']}"
                cor = VERDE if w['exit'] == 0 else VERMELHO
        elif w['relatorio'] and not os.path.exists(w['relatorio']):
            estado_txt, cor = 'arquivo de relatório ausente', AMARELO
        else:
            estado_txt, cor = 'em andamento', AMARELO
        rel = f"relatório {w['relatorio_bytes']} bytes" if w['relatorio_bytes'] is not None else 'relatório ausente'
        saida.append(linha_cortada(f"  {w['nome']:<12} " + colorir(estado_txt, cor) + f"  ({rel})"))
    saida.append('')
    saida.append(colorir('CONVERSAS AGY E BRUTOS', NEGRITO))
    cv = c['conversas_agy']
    cv_txt = 'nenhuma .db-wal encontrada' if cv['ultima_escrita_s'] is None else \
        f"última escrita há {idade(cv['ultima_escrita_s'])} ({cv['arquivo']})"
    saida.append(f'  conversas agy: {cv_txt} (não atribuível a um worker)')
    br = c['bruto']
    br_txt = f"nenhum arquivo em {PADRAO_BRUTO}" if br['ultima_escrita_s'] is None else \
        f"última escrita há {idade(br['ultima_escrita_s'])} ({os.path.basename(br['arquivo'])})"
    saida.append(f'  brutos {PADRAO_BRUTO}: {br_txt}')
    saida.append('')
    saida.append(colorir('COLAB', NEGRITO))
    col = c['colab']
    if col.get('quando') is not None:
        if col['saldo'] is not None:
            linha = f"  saldo {col['saldo']:.2f} CU"
            if col['taxa'] is not None:
                linha += f" | taxa {col['taxa']:.2f}/hr"
            if args.saldo_inicial is not None:
                linha += f" | gasto desde {args.saldo_inicial:.2f}: {args.saldo_inicial - col['saldo']:.2f} CU"
            saida.append(linha + f"  (consultado há {idade(time.time() - col['quando'])})")
        if col['sessoes'] is None:
            saida.append(colorir('  sessões: desconhecido', AMARELO))
        elif col['sessoes']:
            saida.append(colorir('  sessões ativas:', AMARELO))
            for l in col['sessoes_linhas']:
                saida.append(linha_cortada(f'    {l}'))
        else:
            saida.append('  sessões ativas: nenhuma')
        for e in col['erros']:
            saida.append(colorir(linha_cortada(f'  {e}'), AMARELO))
    else:
        saida.append('  sem consulta ainda')
    return '\n'.join(saida)


def registrar(caminho, c):
    pasta = os.path.dirname(os.path.abspath(caminho))
    os.makedirs(pasta, exist_ok=True)
    registro = dict(c, colab={k: v for k, v in c['colab'].items() if k != 'quando'})
    with open(caminho, 'a', encoding='utf-8') as f:
        f.write(json.dumps(registro, ensure_ascii=False) + '\n')


def main(argv=None):
    p = argparse.ArgumentParser(description='Painel de terminal para workers de IA (agy, codex exec) e Colab.')
    p.add_argument('--intervalo', type=float, default=15.0, help='segundos entre atualizações (padrão 15)')
    p.add_argument('--uma-vez', action='store_true', help='imprime uma vez e sai')
    p.add_argument('--parado-min', type=float, default=10.0, help='minutos sem atividade para POSSÍVEL TRAVA (padrão 10)')
    p.add_argument('--saldo-inicial', type=float, default=None, help='saldo do Colab no início, em CU')
    p.add_argument('--teto', type=float, default=None, help='gasto em CU que dispara alerta')
    p.add_argument('--worker', action='append', default=[], type=parse_worker,
                   help='NOME=CAMINHO_RELATORIO[,CAMINHO_ERROLOG] (repetível)')
    p.add_argument('--registro', default=None, help='arquivo JSONL com uma linha por ciclo')
    args = p.parse_args(argv)
    if args.intervalo <= 0:
        p.error('--intervalo deve ser positivo')

    estado = Estado()
    try:
        while True:
            ciclo = executar_ciclo(args, estado)
            anunciar_novos(ciclo['alertas'], estado)
            if not args.uma_vez:
                sys.stdout.write('\033[2J\033[H')
            print(renderizar(ciclo, args), flush=True)
            if args.registro:
                registrar(args.registro, ciclo)
            if args.uma_vez:
                break
            time.sleep(args.intervalo)
    except KeyboardInterrupt:
        print()
    return 0


if __name__ == '__main__':
    sys.exit(main())
