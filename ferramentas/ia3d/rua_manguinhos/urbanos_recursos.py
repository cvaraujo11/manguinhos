"""Executa Blender C e mede VRAM; registra somente o processo criado aqui."""
import argparse
import datetime
import json
import os
from pathlib import Path
import subprocess
import sys
import time


def agora():
    return datetime.datetime.now(datetime.timezone.utc).isoformat()


if __name__ == '__main__':
    argumentos=sys.argv[1:]
    repo = Path(__file__).resolve().parents[3]
    pasta = Path.home()/'rua_poc'
    inicio = agora()
    log = pasta/'logs'/('C_blender_'+datetime.datetime.now().strftime('%H%M%S')+'.log')
    ambiente = dict(os.environ, CUDA_VISIBLE_DEVICES='1', HF_HUB_OFFLINE='1')
    comando = ['blender','-b','-t','8','--python-exit-code','1','--python',str(Path(__file__).with_name('urbanos_gerar.py')),'--']+argumentos
    registro = dict(agente='C', tarefa='blender_urbanos '+ ' '.join(argumentos),gpu=1,inicio=inicio,
                    fim=None,vram_pico_gib=0,arquivos=[],status='iniciado',erro=None)
    def gravar():
        with (pasta/'recursos.jsonl').open('a') as arquivo:
            arquivo.write(json.dumps(registro,ensure_ascii=False)+'\n')
    with log.open('w') as saida:
        processo = subprocess.Popen(comando, cwd=repo, env=ambiente, stdout=saida, stderr=subprocess.STDOUT)
        registro['pid'] = processo.pid
        gravar()
        print(json.dumps(dict(pid=processo.pid,log=str(log))), flush=True)
        pico = 0
        try:
            while processo.poll() is None:
                dados = subprocess.check_output(['nvidia-smi','--query-gpu=index,memory.used','--format=csv,noheader,nounits'], text=True)
                for linha in dados.strip().splitlines():
                    gpu, memoria = [int(v.strip()) for v in linha.split(',')]
                    if gpu == 1:
                        pico=max(pico,memoria/1024)
                time.sleep(2)
        except BaseException:
            processo.terminate()
            try: processo.wait(timeout=20)
            except subprocess.TimeoutExpired:
                processo.kill(); processo.wait()
            raise
        finally:
            registro.update(fim=agora(),vram_pico_gib=round(pico,3),
                            arquivos=[str(p) for pasta,padrao in [('game/assets/modelos/ia/rua_manguinhos','*.glb'),('ferramentas/ia3d/previas/rua_manguinhos','*.png'),('ferramentas/ia3d/entradas/rua_manguinhos','*.png')]
                                      for p in (repo/pasta).glob(padrao) if p.stat().st_mtime>datetime.datetime.fromisoformat(inicio).timestamp()],
                            status='ok' if processo.returncode==0 else 'erro',erro=None if processo.returncode==0 else 'Ver '+str(log))
            gravar()
        print(json.dumps(registro,ensure_ascii=False),flush=True)
        raise SystemExit(processo.returncode)
