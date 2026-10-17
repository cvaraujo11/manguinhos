"""Executa reconstrução TRELLIS (tentativa 0 ou 1) ou reserva procedural para kit_crimpagem e patch_cord_enrolado."""
import argparse
import json
from pathlib import Path
import shutil
import subprocess
import time

RAIZ_IA = Path('/content/ia3d')
ARQ_CFG = Path('/content/chamados_lab.json')
SAIDA = Path('/content/saida_chamados')


def preparar_escolhas(cfg, nomes):
    escolhas = json.loads((RAIZ_IA / 'escolhas.json').read_text()) if (RAIZ_IA / 'escolhas.json').exists() else {}
    for nome in nomes:
        pasta = RAIZ_IA / nome
        pasta.mkdir(parents=True, exist_ok=True)
        esc = cfg['flux'][nome]['escolha']
        fonte = Path(f'/content/ia3d/chamados_lab/{nome}/{esc["seed"]}.png')
        shutil.copy2(fonte, pasta / 'entrada.png')
        escolhas[nome] = dict(
            arquivo=str(pasta / 'entrada.png'),
            seed=esc['seed'],
            prompt=cfg['flux'][nome]['prompt'],
        )
    (RAIZ_IA / 'escolhas.json').write_text(json.dumps(escolhas, indent=2, ensure_ascii=False))


def rodar_tentativa(nome, tentativa):
    pasta = RAIZ_IA / nome
    arq_t = pasta / 'tentativas.json'
    tentativas = json.loads(arq_t.read_text()) if arq_t.exists() else []
    assert len(tentativas) < 2, f'{nome}: limite de 2 tentativas TRELLIS já atingido'
    assert not any(t['tentativa'] == tentativa for t in tentativas), f'{nome}: tentativa {tentativa} já consumida'

    reg = {'tentativa': tentativa, 'inicio': time.time()}
    tentativas.append(reg)
    arq_t.write_text(json.dumps(tentativas, indent=2))
    with (pasta / f'tentativa_{tentativa}.log').open('w') as log:
        try:
            r = subprocess.run(
                ['/content/ia3d-env/bin/python', '-u', '/content/gerar_3d.py', nome, '--tentativa', str(tentativa)],
                stdout=log,
                stderr=subprocess.STDOUT,
                timeout=1200,
            )
            reg['codigo'] = r.returncode
        except subprocess.TimeoutExpired:
            reg['codigo'] = 124
    reg['segundos'] = round(time.time() - reg['inicio'], 2)
    glb = pasta / f'original_{tentativa}.glb'
    reg['sucesso'] = reg['codigo'] == 0 and glb.exists()
    arq_t.write_text(json.dumps(tentativas, indent=2))
    print('TRELLIS_TENTATIVA', nome, tentativa, reg, flush=True)
    return str(glb) if reg['sucesso'] else None


def main():
    p = argparse.ArgumentParser()
    p.add_argument('nomes', nargs='*')
    p.add_argument('--tentativa', type=int, choices=[0, 1], default=0)
    p.add_argument('--procedural', action='store_true')
    args = p.parse_args()

    nomes = args.nomes or ['kit_crimpagem', 'patch_cord_enrolado']
    cfg = json.loads(ARQ_CFG.read_text())
    preparar_escolhas(cfg, nomes)

    for nome in nomes:
        if args.procedural:
            cfg['pecas'][nome]['entrada_trellis'] = None
            ARQ_CFG.write_text(json.dumps(cfg, indent=2, ensure_ascii=False))
            subprocess.run(['/usr/local/bin/python', '-u', '/content/finalizar_chamados_vm.py', nome], check=True)
        else:
            glb = rodar_tentativa(nome, args.tentativa)
            cfg['pecas'][nome]['entrada_trellis'] = glb
            ARQ_CFG.write_text(json.dumps(cfg, indent=2, ensure_ascii=False))
            if glb:
                subprocess.run(['/usr/local/bin/python', '-u', '/content/finalizar_chamados_vm.py', nome], check=True)
                rejeitadas = SAIDA / 'rejeitadas'
                rejeitadas.mkdir(parents=True, exist_ok=True)
                for ang in ('frente', 'tres_quartos', 'alta'):
                    src = SAIDA / 'previas' / f'{nome}_{ang}.png'
                    if src.exists():
                        shutil.copy2(src, rejeitadas / f'{nome}_trellis{args.tentativa}_{ang}.png')
    print('TRELLIS_CHAMADOS_OK', flush=True)


if __name__ == '__main__':
    main()
