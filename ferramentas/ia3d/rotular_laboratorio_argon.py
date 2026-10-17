"""Converte as prévias do quadro branco (Argon) para JPEG, gera a comparação lado a lado com a versão antiga e atualiza detalhes.jpg."""
import json
from pathlib import Path
import shutil
from PIL import Image, ImageDraw, ImageFont

PASTA = Path(__file__).resolve().parent
REPO = PASTA.parents[1]
PREVIAS = PASTA / 'previas/laboratorio'
FONT_BOLD = '/usr/share/fonts/truetype/dejavu/DejaVuSans-Bold.ttf'
FONT_REG = '/usr/share/fonts/truetype/dejavu/DejaVuSans.ttf'


def font(n, bold=False):
    caminho = FONT_BOLD if bold and Path(FONT_BOLD).exists() else FONT_REG
    return ImageFont.truetype(caminho, n) if Path(caminho).exists() else ImageFont.load_default()


def recortar_centro(im: Image.Image, largura: int, altura: int) -> Image.Image:
    cx, cy = im.width // 2, im.height // 2
    x0 = max(0, cx - largura // 2)
    y0 = max(0, cy - altura // 2)
    return im.crop((x0, y0, x0 + largura, y0 + altura))


def processar(pasta_extraida: Path):
    prev_src = pasta_extraida / 'previas'
    mod_src = pasta_extraida / 'modelos'
    ent_src = pasta_extraida / 'entradas'

    # 1. Copiar GLB novo e textura assada para game/assets/modelos/ia/laboratorio/
    destino_mod = REPO / 'game/assets/modelos/ia/laboratorio'
    shutil.copy2(mod_src / 'quadro_branco.glb', destino_mod / 'quadro_branco.glb')
    if (mod_src / 'quadro_branco_cor_final.png').exists():
        Image.open(mod_src / 'quadro_branco_cor_final.png').convert('RGB').save(
            destino_mod / 'quadro_branco_cor_final.jpg', quality=90, subsampling=0
        )

    # 2. Copiar textura de entrada quadro.png para ferramentas/ia3d/entradas/laboratorio/
    if (ent_src / 'quadro.png').exists():
        shutil.copy2(ent_src / 'quadro.png', PASTA / 'entradas/laboratorio/quadro.png')

    # 3. Converter prévias novas para JPEG em ferramentas/ia3d/previas/laboratorio/
    PREVIAS.mkdir(parents=True, exist_ok=True)
    for sufixo in ('frente', 'tres_quartos', 'alta', '4m'):
        arq_png = prev_src / f'quadro_branco_{sufixo}.png'
        if arq_png.exists():
            Image.open(arq_png).convert('RGB').save(
                PREVIAS / f'quadro_branco_{sufixo}.jpg', quality=92, subsampling=0
            )
    if (prev_src / 'quadro_branco_dados.json').exists():
        shutil.copy2(prev_src / 'quadro_branco_dados.json', PREVIAS / 'quadro_branco_dados.json')

    # 4. Montar comparação lado a lado: versão antiga (HEAD) vs versão nova (ia3d-argon)
    ant_frente = Image.open(prev_src / 'quadro_branco_antigo_frente.png').convert('RGB')
    nov_frente = Image.open(prev_src / 'quadro_branco_frente.png').convert('RGB')
    ant_4m = Image.open(prev_src / 'quadro_branco_antigo_4m.png').convert('RGB')
    nov_4m = Image.open(prev_src / 'quadro_branco_4m.png').convert('RGB')

    W, H = 1660, 1740
    comp = Image.new('RGB', (W, H), (244, 243, 238))
    d = ImageDraw.Draw(comp)

    d.text((36, 22), 'COLÉGIO IMPERIAL · QUADRO BRANCO DO LABORATÓRIO — Antes (HEAD) vs Depois (Argon)',
           font=font(28, bold=True), fill=(28, 32, 36))
    d.text((36, 62), 'Esquerda: versão anterior (traços apagados, ilegível de longe)   |   Direita: nova versão (diagrama de rede 4–6 mm, UV frontal otimizado)',
           font=font(19), fill=(70, 74, 78))

    # Linha 1: Enquadramento frontal próximo (760 x 570 cada)
    f_ant_crop = recortar_centro(ant_frente, 760, 570)
    f_nov_crop = recortar_centro(nov_frente, 760, 570)
    comp.paste(f_ant_crop, (40, 110))
    comp.paste(f_nov_crop, (860, 110))
    d.rectangle((40, 110, 800, 680), outline=(160, 160, 155), width=2)
    d.rectangle((860, 110, 1620, 680), outline=(40, 90, 160), width=2)
    d.text((45, 688), '1A. Versão antiga (HEAD) — vista frontal próxima', font=font(20, bold=True), fill=(60, 60, 60))
    d.text((865, 688), '1B. Nova versão (Argon) — vista frontal próxima', font=font(20, bold=True), fill=(20, 55, 130))

    # Linha 2: Vista completa a 4 metros de distância (FOV 70° vertical, escala 1080p)
    v4_ant = ant_4m.resize((760, 570), resample=Image.Resampling.LANCZOS)
    v4_nov = nov_4m.resize((760, 570), resample=Image.Resampling.LANCZOS)
    comp.paste(v4_ant, (40, 735))
    comp.paste(v4_nov, (860, 735))
    d.rectangle((40, 735, 800, 1305), outline=(160, 160, 155), width=2)
    d.rectangle((860, 735, 1620, 1305), outline=(40, 90, 160), width=2)
    d.text((45, 1313), '2A. Versão antiga a 4,0 m de distância (FOV 70° / 1080p)', font=font(20, bold=True), fill=(60, 60, 60))
    d.text((865, 1313), '2B. Nova versão a 4,0 m de distância (FOV 70° / 1080p)', font=font(20, bold=True), fill=(20, 55, 130))

    # Linha 3: Zoom 2x do recorte central renderizado a 4,0 m (mostra os pixels reais vistos a 4 m)
    z_ant = recortar_centro(ant_4m, 380, 175).resize((760, 350), resample=Image.Resampling.NEAREST)
    z_nov = recortar_centro(nov_4m, 380, 175).resize((760, 350), resample=Image.Resampling.NEAREST)
    comp.paste(z_ant, (40, 1355))
    comp.paste(z_nov, (860, 1355))
    d.rectangle((40, 1355, 800, 1705), outline=(160, 160, 155), width=2)
    d.rectangle((860, 1355, 1620, 1705), outline=(40, 90, 160), width=2)
    d.text((45, 1710), '3A. Ampliação 2× dos pixels a 4,0 m (antigo: superfície parece vazia)', font=font(18), fill=(80, 80, 80))
    d.text((865, 1710), '3B. Ampliação 2× dos pixels a 4,0 m (novo: diagrama, IPs e aviso legíveis)', font=font(18, bold=True), fill=(20, 55, 130))

    comp.save(PREVIAS / 'quadro_branco_comparacao.jpg', quality=92, subsampling=0)

    # 5. Atualizar detalhes.jpg com o novo quadro_branco_tres_quartos.jpg
    cfg = json.loads((PASTA / 'laboratorio.json').read_text())['pecas']
    nomes = ['Bancada para três PCs', 'Cadeira escolar azul', 'Gabinete de 2010', 'LCD 17 polegadas',
             'Estabilizador bivolt', 'Quadro branco', 'Samambaia no vaso']
    detalhe = Image.new('RGB', (1500, 1730), (246, 245, 239))
    dd = ImageDraw.Draw(detalhe)
    dd.text((25, 18), 'Laboratório · detalhes (enquadramento individual)', font=font(29), fill=(35, 40, 40))
    for i, (nome, c) in enumerate(cfg.items()):
        x = (i % 3) * 500
        y = 70 + (i // 3) * 550
        mini = Image.open(PREVIAS / f'{nome}_tres_quartos.jpg').resize((490, 490), resample=Image.Resampling.LANCZOS)
        detalhe.paste(mini, (x + 5, y))
        dd.text((x + 15, y + 490), nomes[i], font=font(22), fill=(35, 40, 40))
        medidas = ' × '.join(f'{m:.2f}' for m in c['alvo_m_LxAxP']) + ' m'
        dd.text((x + 15, y + 518), medidas, font=font(18), fill=(70, 70, 65))
    detalhe.save(PREVIAS / 'detalhes.jpg', quality=91, subsampling=0)
    print('ROTULAR_ARGON_OK', str(PREVIAS / 'quadro_branco_comparacao.jpg'), flush=True)


if __name__ == '__main__':
    import sys
    processar(Path(sys.argv[1]))
