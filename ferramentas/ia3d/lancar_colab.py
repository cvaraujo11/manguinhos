"""Envia um script desta pasta e o inicia no ambiente correto, com log persistente.

python3 ferramentas/ia3d/lancar_colab.py gerar_imagens.py
"""
from pathlib import Path
import os
import subprocess
import sys

PASTA=Path(__file__).resolve().parent
SESSAO=os.environ.get('IA3D_SESSAO','ia3d-sol')

if __name__=='__main__':
    nome=Path(sys.argv[1]).name
    script=PASTA/nome
    assert script.is_file() and script.suffix=='.py'
    dependencias={'gerar_imagens_moveis.py':['gerar_imagens.py','moveis_quarto_flux.json','pecas.json'],'gerar_extras_quarto.py':['pecas.json','gerar_imagens.py','extras_quarto.json'],'gerar_imagens_quarto.py':['pecas.json','gerar_imagens.py','pecas_quarto.json'],'lote_3d_quarto.py':['gerar_3d.py'],'gerar_imagens.py':['pecas.json'],'gerar_extras.py':['pecas.json','extras.json','gerar_imagens.py'],'lote_3d.py':['gerar_3d.py'],
        'repetir_3d.py':['gerar_3d.py']}.get(nome,[])
    for arquivo in [*dependencias,nome]:
        subprocess.run(['colab','upload','-s',SESSAO,str(PASTA/arquivo),'/content/'+arquivo],check=True)
    python='/usr/local/bin/python' if nome=='preparar_colab.py' else '/content/ia3d-env/bin/python'
    log={'gerar_imagens.py':'imagens','repetir_3d.py':'lote_3d'}.get(nome,script.stem)
    modo='a' if nome=='repetir_3d.py' else 'w'
    argumentos=[python,'-u','/content/'+nome,*sys.argv[2:]]
    codigo=f"import subprocess\np=subprocess.Popen({argumentos!r},stdout=open('/content/{log}.log',{modo!r}),stderr=subprocess.STDOUT,start_new_session=True)\nprint('JOB_PID',p.pid)\n"
    subprocess.run(['colab','exec','-s',SESSAO,'--timeout','30'],input=codigo,text=True,check=True)
