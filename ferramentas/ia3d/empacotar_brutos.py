"""Empacota candidatas, malhas brutas e logs, sem incluir pesos dos modelos."""
from pathlib import Path
import tarfile
import sys

if __name__=='__main__':
    raiz=Path('/content/ia3d')
    assert (raiz/'lote_3d_ok').exists()
    if '--com-repeticoes' in sys.argv:
        assert (raiz/'repeticoes_ok').exists()
    temporario=Path('/content/ia3d_brutos.tar.gz.part')
    def filtrar(item):
        return None if item.name.startswith('ia3d/modelo_trellis') else item
    with tarfile.open(temporario,'w:gz',compresslevel=1) as arquivo:
        arquivo.add(raiz,arcname='ia3d',filter=filtrar)
    saida=Path('/content/ia3d_brutos.tar.gz')
    temporario.replace(saida)
    print('BRUTOS_EMPACOTADOS',saida.stat().st_size,flush=True)
