"""Vigia local: consulta saldo a cada peça e desliga ao gastar mais de 55 UC.

Execute em outro processo durante a produção. Encerra ao existir
/tmp/ia3d-bruto/vigia_encerrada. Limite adicional de três horas por execução.
"""
from pathlib import Path
import json
import re
import subprocess
import time

BRUTOS = Path('/tmp/ia3d-bruto')
DESTINO = Path(__file__).with_name('consumo.json')


def comando(argumentos):
    try:
        return subprocess.run(['colab',*argumentos],capture_output=True,text=True,timeout=45)
    except subprocess.TimeoutExpired:
        return subprocess.CompletedProcess(argumentos,124,stdout='',stderr='Tempo de conexão excedido')


def executar():
    inicio = time.monotonic()
    registros = json.loads(DESTINO.read_text()) if DESTINO.exists() else []
    vistos = {etapa for r in registros for etapa in r['etapas']}
    ultima_consulta=0
    while not (BRUTOS / 'vigia_encerrada').exists():
        etapas = set()
        for remoto in ['imagens.log','lote_3d.log']:
            local = BRUTOS / ('vigia_'+remoto)
            resultado = comando(['download','-s','ia3d-sol','/content/'+remoto,str(local)])
            if resultado.returncode==0:
                for linha in local.read_text(errors='replace').splitlines():
                    if 'IMAGENS_CONCLUIDAS' in linha or 'PECA_3D_TERMINADA' in linha:
                        etapas.add(linha.strip())
        novas = etapas-vistos
        if novas or not registros or time.monotonic()-inicio>10800 or time.monotonic()-ultima_consulta>60:
            uso = comando(['usage'])
            match = re.search(r'Current balance:\s*([\d.]+)',uso.stdout)
            if match:
                saldo = float(match.group(1))
                registros.append({'instante_utc':time.strftime('%Y-%m-%dT%H:%M:%SZ',time.gmtime()),
                    'etapas':sorted(novas),'saldo':saldo,'gasto_desde_198_50':round(198.5-saldo,2)})
                DESTINO.write_text(json.dumps(registros,indent=2,ensure_ascii=False))
                print(registros[-1],flush=True)
                ultima_consulta=time.monotonic()
                if 198.5-saldo>55 or time.monotonic()-inicio>10800:
                    print(comando(['stop','-s','ia3d-sol']).stdout,flush=True)
                    return
            vistos |= novas
        time.sleep(15)


if __name__=='__main__':
    executar()
