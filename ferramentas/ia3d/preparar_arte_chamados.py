"""Arte própria em Pillow e preparação da textura FLUX para os chamados do laboratório."""
from pathlib import Path
import random
import sys
import numpy as np
from PIL import Image, ImageDraw, ImageFilter, ImageFont
from preparar_texturas_sede import preparar

PASTA = Path('/content/texturas_chamados')
FONTES = [
    Path('/content/AdwaitaSans-Regular.ttf'),
    Path('/usr/share/fonts/truetype/dejavu/DejaVuSans.ttf'),
]
FONTES += [p / 'game/fontes/AdwaitaSans-Regular.ttf' for p in Path(__file__).resolve().parents]
FONTE = next((str(p) for p in FONTES if p.exists()), None)


def fonte(n):
    assert FONTE, 'Envie game/fontes/AdwaitaSans-Regular.ttf para /content'
    return ImageFont.truetype(FONTE, n)


def criar(seed_plastico=17107002):
    PASTA.mkdir(parents=True, exist_ok=True)
    origem_flux = Path(f'/content/ia3d/chamados_lab/plastico_bege/{seed_plastico}.png')
    if origem_flux.exists():
        preparar(origem_flux, PASTA)
        gerado = PASTA / f'{seed_plastico}.png'
        if gerado.exists():
            gerado.replace(PASTA / 'plastico_bege.png')

    rr = random.Random(17107300)

    # 1. Etiqueta de patrimônio e identificação do Colégio Imperial
    im = Image.new('RGB', (1024, 512), (206, 204, 182))
    d = ImageDraw.Draw(im)
    d.rectangle((12, 12, 1011, 499), outline=(66, 70, 64), width=8)
    d.text((512, 85), 'COLÉGIO IMPERIAL', font=fonte(72), anchor='mm', fill=(36, 40, 38))
    d.text((512, 185), 'PATRIMÔNIO  CI-0490', font=fonte(60), anchor='mm', fill=(42, 46, 42))
    for i in range(108):
        x = 75 + i * 8
        d.line((x, 265, x, 435), fill=(44, 45, 42), width=rr.choice([1, 2, 3, 5]))
    im.resize((1024, 1024)).save(PASTA / 'etiqueta_patrimonio.png')

    # 2. Etiqueta técnica genérica do HD SATA 3,5" (sem marca real)
    im = Image.new('RGB', (1024, 1024), (232, 229, 216))
    d = ImageDraw.Draw(im)
    d.rectangle((28, 28, 996, 996), outline=(52, 56, 58), width=8)
    d.rectangle((28, 28, 996, 190), fill=(36, 58, 86))
    d.text((512, 110), 'DISCO RÍGIDO SATA 3,5"', font=fonte(66), anchor='mm', fill=(242, 240, 232))
    d.text((80, 265), 'CAPACIDADE: 500 GB', font=fonte(56), fill=(32, 36, 38))
    d.text((80, 345), 'ROTAÇÃO: 7200 RPM · CACHE 16 MB', font=fonte(44), fill=(45, 50, 52))
    d.text((80, 415), 'INTERFACE: SATA II 3.0 Gb/s', font=fonte(44), fill=(45, 50, 52))
    d.text((80, 485), 'LBA: 976.773.168 SETORES', font=fonte(42), fill=(60, 64, 66))
    d.line((65, 555, 959, 555), fill=(90, 95, 98), width=4)
    d.text((80, 585), 'ALIMENTAÇÃO: +5V 0.65A / +12V 0.50A', font=fonte(38), fill=(50, 54, 56))
    d.text((80, 645), 'SÉRIE: CI-HD-2010-08 · LAB. 2', font=fonte(42), fill=(32, 36, 38))
    for i in range(112):
        x = 75 + i * 7.8
        d.line((x, 720, x, 855), fill=(35, 38, 40), width=rr.choice([1, 2, 3, 4]))
    d.rectangle((70, 885, 954, 960), outline=(140, 55, 45), width=4)
    d.text((512, 922), 'NÃO COBRIR O FURO DE RESPIRO', font=fonte(40), anchor='mm', fill=(135, 45, 38))
    im.save(PASTA / 'etiqueta_hd.png')

    # 3. Caixa de bobina de cabo de rede (azul e cinza industrial, sem marca real)
    im = Image.new('RGB', (1024, 1024), (42, 82, 134))
    d = ImageDraw.Draw(im)
    d.rectangle((0, 0, 1024, 230), fill=(182, 188, 192))
    d.rectangle((0, 790, 1024, 1024), fill=(168, 174, 178))
    d.rectangle((24, 24, 1000, 1000), outline=(26, 46, 78), width=10)
    d.text((512, 95), 'CABO DE REDE UTP', font=fonte(84), anchor='mm', fill=(24, 42, 72))
    d.text((512, 175), 'CATEGORIA 5e · 4 PARES TRANÇADOS', font=fonte(46), anchor='mm', fill=(40, 58, 86))
    d.text((512, 310), '24 AWG · 305 METROS', font=fonte(60), anchor='mm', fill=(238, 240, 242))
    # Desenho do bocal dispensador no centro da face frontal
    d.ellipse((352, 390, 672, 710), fill=(28, 44, 68), outline=(210, 214, 218), width=10)
    d.ellipse((392, 430, 632, 670), fill=(16, 22, 32), outline=(140, 150, 162), width=6)
    d.text((512, 750), 'PUXE O CABO PELO CENTRO', font=fonte(42), anchor='mm', fill=(230, 234, 238))
    d.text((512, 855), 'USO INTERNO · CMX · 100 OHM', font=fonte(46), anchor='mm', fill=(32, 44, 58))
    d.text((512, 930), 'COLÉGIO IMPERIAL · SETOR DE TI', font=fonte(42), anchor='mm', fill=(45, 58, 72))
    im.save(PASTA / 'caixa_cabo_frente.png')

    # 4. Etiqueta da caixa de ferramentas do técnico
    im = Image.new('RGB', (1024, 512), (224, 216, 188))
    d = ImageDraw.Draw(im)
    d.rectangle((18, 18, 1006, 494), outline=(140, 42, 36), width=10)
    d.rectangle((18, 18, 1006, 150), fill=(140, 42, 36))
    d.text((512, 84), 'MANUTENÇÃO · INFORMÁTICA', font=fonte(58), anchor='mm', fill=(245, 242, 232))
    d.text((512, 250), 'FERRAMENTAS DE REDE', font=fonte(66), anchor='mm', fill=(38, 40, 42))
    d.text((512, 375), 'COLÉGIO IMPERIAL · LAB. 2', font=fonte(54), anchor='mm', fill=(62, 65, 68))
    im.resize((1024, 1024)).save(PASTA / 'etiqueta_ferramentas.png')

    # 5. Painel de botões do projetor multimídia
    im = Image.new('RGB', (1024, 1024), (174, 166, 142))
    d = ImageDraw.Draw(im)
    d.rectangle((36, 36, 988, 988), outline=(92, 88, 74), width=8)
    d.text((512, 130), 'PROJETOR MULTIMÍDIA · XGA', font=fonte(54), anchor='mm', fill=(48, 46, 40))
    botoes = [
        (230, 380, 'LIGA / DESL', (145, 52, 44)),
        (512, 380, 'FONTE / VGA', (62, 74, 92)),
        (794, 380, 'AUTO AJUSTE', (68, 68, 64)),
        (230, 660, 'MENU', (68, 68, 64)),
        (512, 660, 'TRAPEZOIDE', (68, 68, 64)),
        (794, 660, 'CONGELAR', (68, 68, 64)),
    ]
    for bx, by, rotulo, cor_b in botoes:
        d.rounded_rectangle((bx - 115, by - 70, bx + 115, by + 70), radius=22, fill=cor_b, outline=(36, 36, 34), width=6)
        d.text((bx, by + 115), rotulo, font=fonte(34), anchor='mm', fill=(40, 38, 34))
    d.ellipse((240, 860, 290, 910), fill=(48, 148, 62), outline=(30, 40, 32), width=4)
    d.text((385, 885), 'SINAL', font=fonte(36), anchor='mm', fill=(44, 42, 38))
    d.ellipse((580, 860, 630, 910), fill=(186, 92, 36), outline=(40, 32, 28), width=4)
    d.text((740, 885), 'LÂMPADA', font=fonte(36), anchor='mm', fill=(44, 42, 38))
    im.save(PASTA / 'painel_projetor.png')

    # 6. Superfície da tela de projeção retrátil (branco mate levemente encardido, bordas pretas e vincos sutis de rolo)
    rng = np.random.default_rng(17107303)
    base = np.full((2048, 2048, 3), [226, 222, 206], dtype=np.float32)
    yy, xx = np.mgrid[0:2048, 0:2048]
    # Amarelamento/encardido maior perto da barra inferior e das bordas laterais
    encardido = 14.0 * ((yy / 2048.0) ** 1.6) + 8.0 * (np.abs(xx - 1024.0) / 1024.0) ** 2
    base[:, :, 0] -= encardido * 0.7
    base[:, :, 1] -= encardido * 0.9
    base[:, :, 2] -= encardido * 1.4
    # Ondulações horizontais leves de enrolamento no estojo
    ondas = 3.5 * np.sin(yy / 2048.0 * 22.0 * np.pi)[:, :, None]
    ruido = rng.normal(0, 1.8, (2048, 2048, 1))
    arr = np.clip(base + ondas + ruido, 0, 255).astype(np.uint8)
    im = Image.fromarray(arr).convert('RGBA')
    manchas = Image.new('RGBA', (2048, 2048), (0, 0, 0, 0))
    dm = ImageDraw.Draw(manchas)
    for _ in range(35):
        cx, cy = rr.randrange(140, 1900), rr.randrange(180, 1920)
        rx, ry = rr.randrange(30, 140), rr.randrange(20, 90)
        dm.ellipse((cx - rx, cy - ry, cx + rx, cy + ry), fill=(168, 156, 128, rr.randrange(8, 20)))
    manchas = manchas.filter(ImageFilter.GaussianBlur(18))
    im = Image.alpha_composite(im, manchas).convert('RGB')
    d = ImageDraw.Draw(im)
    # Bordas pretas foscas de enquadramento (masking) da tela de projeção
    borda_lat = 56
    borda_topo = 96
    borda_base = 64
    d.rectangle((0, 0, 2048, borda_topo), fill=(26, 28, 30))
    d.rectangle((0, 2048 - borda_base, 2048, 2048), fill=(26, 28, 30))
    d.rectangle((0, 0, borda_lat, 2048), fill=(26, 28, 30))
    d.rectangle((2048 - borda_lat, 0, 2048, 2048), fill=(26, 28, 30))
    im.save(PASTA / 'superficie_tela.png')
    print('ARTE_CHAMADOS_OK', flush=True)


if __name__ == '__main__':
    seed = int(sys.argv[1]) if len(sys.argv) > 1 else 17107002
    criar(seed)
