"""Converte prévias para JPEG e monta a folha conjunta com gabinete de referência e a folha de detalhes."""
from pathlib import Path
import json
from PIL import Image, ImageDraw, ImageFont

PASTA = Path(__file__).resolve().parent
PREVIAS = PASTA / 'previas/chamados_lab'
NOMES = {
    'gabinete_ref': 'Ref: Gabinete lab (0,18×0,40×0,42 m)',
    'ponto_acesso_teto': 'Access point de teto',
    'projetor_teto': 'Projetor de teto c/ suporte',
    'tela_projecao': 'Tela de projeção retrátil',
    'caixa_ferramentas': 'Caixa de ferramentas',
    'kit_crimpagem': 'Kit de crimpagem RJ45',
    'caixa_cabo_rede': 'Caixa de cabo de rede',
    'patch_cord_enrolado': 'Patch cord enrolado',
    'hd_sata_avulso': 'HD SATA 3,5" avulso',
}
FONT = '/usr/share/fonts/truetype/dejavu/DejaVuSans.ttf'


def font(n):
    return ImageFont.truetype(FONT, n)


if __name__ == '__main__':
    cfg = json.loads((PASTA / 'chamados_lab.json').read_text())['pecas']
    for p in PREVIAS.glob('*.png'):
        if p.stem == 'todas_pecas':
            continue
        Image.open(p).convert('RGB').save(p.with_suffix('.jpg'), quality=90, subsampling=0)
        p.unlink()

    im = Image.open(PREVIAS / 'todas_pecas.png').convert('RGB')
    folha = Image.new('RGB', (2800, 1270), (246, 245, 239))
    folha.paste(im, (0, 0))
    d = ImageDraw.Draw(folha)
    pos = json.loads((PREVIAS / 'folha_posicoes.json').read_text())

    chaves = ['gabinete_ref', *cfg.keys()]
    for i, nome in enumerate(chaves):
        rotulo_curto = 'R' if nome == 'gabinete_ref' else str(i)
        x = 1400 + pos['centros_x_m'][nome] / pos['ortho_scale'] * 2800
        d.text((int(x) - 10, 940), rotulo_curto, font=font(28), fill=(35, 40, 40))
        lx = 45 + (i % 3) * 910
        ly = 1015 + (i // 3) * 65
        d.text((lx, ly), f'{rotulo_curto}. {NOMES[nome]}', font=font(25), fill=(35, 40, 40))

    d.text(
        (40, 20),
        'COLÉGIO IMPERIAL · CHAMADOS DO LABORATÓRIO (M3) · mesma escala (R = gabinete de referência)',
        font=font(30),
        fill=(35, 40, 40),
    )
    folha.save(PREVIAS / 'todas_pecas.jpg', quality=92, subsampling=0)
    (PREVIAS / 'todas_pecas.png').unlink()

    detalhe = Image.new('RGB', (1500, 1730), (246, 245, 239))
    d = ImageDraw.Draw(detalhe)
    d.text((25, 18), 'Chamados do laboratório · detalhes (enquadramento individual)', font=font(29), fill=(35, 40, 40))
    for i, (nome, c) in enumerate(cfg.items()):
        x = (i % 3) * 500
        y = 70 + (i // 3) * 550
        mini = Image.open(PREVIAS / f'{nome}_tres_quartos.jpg').resize((490, 490))
        detalhe.paste(mini, (x + 5, y))
        d.text((x + 15, y + 490), NOMES[nome], font=font(22), fill=(35, 40, 40))
        medidas = ' × '.join(f'{m:.3f}'.rstrip('0').rstrip('.').replace('.', ',') if m < 0.1 else f'{m:.2f}'.replace('.', ',') for m in c['alvo_m_LxAxP']) + ' m'
        d.text((x + 15, y + 518), f'{medidas} · {c.get("triangulos", "")} tri', font=font(18), fill=(70, 70, 65))
    detalhe.save(PREVIAS / 'detalhes.jpg', quality=91, subsampling=0)
