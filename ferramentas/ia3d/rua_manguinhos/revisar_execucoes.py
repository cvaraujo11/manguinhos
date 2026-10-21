"""Executa revisão E local; ablações só em árvore temporária de runtime."""
import argparse
import datetime
import json
import os
from pathlib import Path
import subprocess
import tempfile
import time

RAIZ = Path(__file__).resolve().parents[3]
SAIDA = RAIZ / 'docs/rua_manguinhos/qualidade'
HORA = lambda: datetime.datetime.now(datetime.timezone.utc).isoformat()
HARNESS = '''extends SceneTree

func _initialize():
    call_deferred("abrir")

func abrir():
    change_scene_to_file("res://cenas/poc/RuaManguinhos.tscn")
    await scene_changed
    await process_frame
    var args = OS.get_cmdline_user_args()
    var cena = current_scene
    var alterados = []
    if "--e-sem-nevoa" in args:
        cena.get_node("AtmosferaFimDeTarde").environment.fog_enabled = false
        alterados.append("fog_enabled=false")
    var planta = JSON.parse_string(FileAccess.get_file_as_string("res://cenas/poc/RuaManguinhos.planta.json"))
    var fundos = ["Colina", "Castelo", "VegetacaoDistante", "SoloDeFundo", "TelhadosAtrasDaQuadra", "MatoRasteiroDeFundo"]
    for f in planta.fundo:
        fundos.append(f.id)
        fundos.append(f.id + "_casario")
    for no in cena.get_children():
        if "--e-sem-fundo" in args and str(no.name) in fundos and no is Node3D:
            no.visible = false
            alterados.append(str(no.name))
        if "--e-sem-vegetacao" in args and no is MultiMeshInstance3D:
            var caminho = no.multimesh.mesh.resource_path
            if "rua_arvore_calcada" in caminho or "rua_touceira" in caminho or "rua_vaso_espada" in caminho:
                no.visible = false
                alterados.append(str(no.name) + ":" + caminho)
    print("E_ABLACAO ", JSON.stringify(alterados))
'''


def executar(nome, argumentos, script=None, limite=160):
    env = dict(os.environ, DISPLAY=':10.0', XAUTHORITY=str(Path.home()/'.Xauthority'))
    cmd = ['godot', '--path', str(RAIZ/'game'), '--resolution', '1920x1080']
    cmd += ['--script', str(script)] if script else ['--scene', 'res://cenas/poc/RuaManguinhos.tscn']
    cmd += ['--', *argumentos]
    inicio = HORA()
    pico = {}
    status, erro = 'ok', None
    with (SAIDA/f'{nome}.log').open('w') as log:
        p = subprocess.Popen(cmd, cwd=RAIZ, env=env, stdout=log, stderr=subprocess.STDOUT)
        relogio = time.monotonic()
        while p.poll() is None:
            if time.monotonic()-relogio > limite:
                p.terminate()
                try:
                    p.wait(10)
                except subprocess.TimeoutExpired:
                    p.kill()
                    p.wait()
                status, erro = 'erro', 'Tempo limite; somente PID próprio encerrado'
                break
            r = subprocess.run(['nvidia-smi', '--query-gpu=index,memory.used', '--format=csv,noheader,nounits'], capture_output=True, text=True)
            for linha in r.stdout.splitlines():
                i, memoria = map(int, linha.split(','))
                pico[i] = max(pico.get(i, 0), memoria)
            time.sleep(.8)
    if p.returncode != 0:
        status, erro = 'erro', erro or f'Exit {p.returncode}'
    texto = (SAIDA/f'{nome}.log').read_text()
    if 'SCRIPT ERROR:' in texto or '\nERROR:' in texto:
        status, erro = 'erro', 'Erro no log Godot; exit 0 não valida esta execução'
    registro = dict(agente='E', tarefa=nome, gpu='Godot: seleção do driver', pid=p.pid, inicio=inicio, fim=HORA(),
                    vram_pico_gib=max(pico.values(), default=0)/1024, arquivos=[str(SAIDA/f'{nome}.log')],
                    status=status, erro=erro, vram_gpu_mib=pico, comando=cmd)
    recursos = Path.home()/'rua_poc/recursos.jsonl'
    recursos.parent.mkdir(parents=True, exist_ok=True)
    with recursos.open('a') as f:
        f.write(json.dumps(registro, ensure_ascii=False)+'\n')
    if 'RUA_MEDICAO ' in texto:
        trecho = texto.split('RUA_MEDICAO ', 1)[1]
        dado, _ = json.JSONDecoder().raw_decode(trecho)
        dado['revisao_E'] = registro
        dado['medicao_valida_E'] = status == 'ok'
        (SAIDA/f'{nome}.json').write_text(json.dumps(dado, indent=2, ensure_ascii=False)+'\n')
        print(nome, f"exit={p.returncode} fps={dado['fps_medio']:.1f} ms={dado['quadro_ms_medio']:.3f} percurso={dado['percurso']['completo']}", flush=True)
    else:
        print(nome, f'exit={p.returncode}; sem medição JSON', flush=True)
    return registro


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument('--somente', nargs='*')
    args = parser.parse_args()
    casos = [('capturas_padrao', ['--capturas='+str(SAIDA/'capturas_padrao')], False)]
    casos += [(f'desempenho_{q}', [f'--qualidade={q}', '--medir=95'], False) for q in ['alta', 'media', 'baixa']]
    casos += [('comparacao_base', ['--qualidade=alta', '--medir=35'], True)]
    for nome, flag in [('sombras', '--sem-sombras'), ('ssao', '--sem-ssao'), ('msaa', '--sem-msaa'),
                       ('nevoa', '--e-sem-nevoa'), ('fundo', '--e-sem-fundo'), ('vegetacao', '--e-sem-vegetacao')]:
        casos.append(('comparacao_sem_'+nome, ['--qualidade=alta', '--medir=35', flag], True))
    registros = []
    with tempfile.TemporaryDirectory(prefix='revisao_E_') as pasta:
        script = Path(pasta)/'revisao_runtime.gd'
        script.write_text(HARNESS)
        for nome, argumentos, harness in casos:
            if args.somente and nome not in args.somente:
                continue
            registros.append(executar(nome, argumentos, script if harness else None))
    (SAIDA/('execucoes_'+datetime.datetime.now().strftime('%H%M%S')+'.json')).write_text(json.dumps(registros, indent=2, ensure_ascii=False)+'\n')


if __name__ == '__main__':
    main()
