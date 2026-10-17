"""CLI Colab no sandbox: só o estado e os logs vão a /tmp; não muda HOME.
Copia somente token OAuth e estado de sessões. Nunca inclui credenciais na entrega.
Uso: python3 CAMINHO_ABSOLUTO/adaptar_cli_colegio.py; depois o controlador.
"""
from pathlib import Path
import shutil
p=Path('/tmp/ia3d-colegio-bin');p.mkdir(exist_ok=True)
c=Path('/tmp/ia3d-colegio-config');c.mkdir(mode=0o700,exist_ok=True)
orig=Path('/home/eu/.config/colab-cli')
for n in ['token.json','sessions.json']:
    if (orig/n).exists() and not (c/n).exists():shutil.copy2(orig/n,c/n)
f=p/'colab'
f.write_text('''#!/home/eu/.local/share/uv/tools/google-colab-cli/bin/python
import os
_original=os.path.expanduser
def expandir(p):
    if p == "~/.config/colab-cli" or p.startswith("~/.config/colab-cli/"):
        return p.replace("~/.config/colab-cli", "/tmp/ia3d-colegio-config", 1)
    return _original(p)
os.path.expanduser=expandir
import sys,signal
from pathlib import Path
if Path('/tmp/ia3d-colegio-bruto/vigia_encerrada').exists():
    pai=os.getppid()
    try:
        args=Path(f'/proc/{pai}/cmdline').read_bytes().split(b'\\0')
        if b'/home/eu/Documentos/GitHub/manguinhos-codex-colegio/ferramentas/ia3d/controlar_colab_colegio.py' in args and b'vigiar' in args:
            os.kill(pai,signal.SIGTERM);sys.exit(0)
    except FileNotFoundError:pass
from colab_cli.cli import app
app()
''');f.chmod(0o700)
