"""PC local (Pillow + NumPy): transforma as candidatas FLUX escolhidas em atlas de textura com desgaste, e gera as
texturas procedurais pequenas (tela, teclas, deck do notebook, fita). Deterministico (seeds fixas).

python3 texturas_moveis.py <pasta com tex_*.png escolhidas> <pasta de saida>

Layout do atlas (N x N): as linhas de cima (6%) sao a faixa de borda gasta, usada pelos chanfros; o resto (94%) e a
textura FLUX, mapeada em metros pela funcao de UV do moveis_blender.py (nunca repete, para nao aparecer emenda).
"""
import sys
from pathlib import Path
import numpy as np
from PIL import Image, ImageDraw, ImageFilter

FAIXA = 0.06


def ruido(rng, n, escala, amp=1.0):
    """Ruido suave em [-amp, amp] (n x n), de escala em pixels."""
    pequeno = max(2, n // escala)
    r = rng.standard_normal((pequeno, pequeno)).astype(np.float32)
    img = Image.fromarray(r).resize((n, n), Image.BICUBIC)
    a = np.asarray(img)
    return a / (np.abs(a).max() + 1e-6) * amp


def achatar_luz(img, n):
    """Divide pela iluminacao de baixa frequencia para nao assar sombra do FLUX na textura."""
    a = np.asarray(img, dtype=np.float32)
    baixa = np.asarray(img.filter(ImageFilter.GaussianBlur(n / 6)), dtype=np.float32)
    media = baixa.reshape(-1, 3).mean(0)
    saida = a / np.maximum(baixa, 8) * media
    return np.clip(0.35 * a + 0.65 * saida, 0, 255)


def riscos(img, rng, quantos, claro, largura=(1, 2), comprimento=(40, 260), alfa=(0.25, 0.7), angulo=(-25, 25)):
    n = img.size[0]
    camada = Image.new('L', img.size, 0)
    d = ImageDraw.Draw(camada)
    for _ in range(quantos):
        x, y = rng.uniform(0, n), rng.uniform(0, img.size[1])
        c = rng.uniform(*comprimento) * rng.uniform(0.3, 1.0) ** 2
        ang = np.radians(rng.uniform(*angulo) + (90 if rng.random() < 0.3 else 0))
        pts = [(x, y)]
        for _k in range(3):
            ang += np.radians(rng.normal(0, 4))
            x, y = x + c / 3 * np.cos(ang), y + c / 3 * np.sin(ang)
            pts.append((x, y))
        d.line(pts, fill=int(255 * rng.uniform(*alfa)), width=int(rng.integers(largura[0], largura[1] + 1)), joint='curve')
    m = np.asarray(camada.filter(ImageFilter.GaussianBlur(0.6)), dtype=np.float32)[..., None] / 255
    a = np.asarray(img, dtype=np.float32)
    return Image.fromarray(np.clip(a * (1 - m) + np.array(claro, dtype=np.float32) * m, 0, 255).astype(np.uint8))


def aneis(img, rng, quantos, cor, raio=(25, 55)):
    camada = Image.new('L', img.size, 0)
    d = ImageDraw.Draw(camada)
    for _ in range(quantos):
        x, y, r = rng.uniform(0, img.size[0]), rng.uniform(0, img.size[1]), rng.uniform(*raio)
        d.ellipse([x - r, y - r * 0.92, x + r, y + r * 0.92], outline=int(255 * rng.uniform(0.2, 0.4)), width=int(rng.integers(3, 7)))
    m = np.asarray(camada.filter(ImageFilter.GaussianBlur(2)), dtype=np.float32)[..., None] / 255
    a = np.asarray(img, dtype=np.float32)
    return Image.fromarray(np.clip(a * (1 - m) + np.array(cor, dtype=np.float32) * m, 0, 255).astype(np.uint8))


def atlas(origem, n, tipo, seed, cor_borda, recorte=None, tom=(1, 1, 1), girar=0):
    rng = np.random.default_rng(seed)
    altura = int(round(n * (1 - FAIXA)))
    base = Image.open(origem).convert('RGB')
    if recorte:
        base = base.crop(recorte)
    if girar:
        base = base.rotate(girar, expand=True)
    base = Image.fromarray(np.clip(np.asarray(base, np.float32) * np.array(tom, np.float32), 0, 255).astype(np.uint8))
    a = achatar_luz(base, base.size[0])
    img = Image.fromarray(a.astype(np.uint8)).resize((n, altura), Image.LANCZOS)
    # manchas de baixa e media frequencia
    forca = {'mdf_carvalho': 0.9, 'mdf_branco': 0.75, 'plastico': 1.0, 'papelao': 2.0, 'tecido': 0.5}.get(tipo, 1)
    r = ruido(rng, n, n // 5, 1)[:altura] * 0.10 * forca + ruido(rng, n, n // 24, 1)[:altura] * 0.05 * forca + ruido(rng, n, n // 90, 1)[:altura] * 0.025 * forca
    arr = np.asarray(img, dtype=np.float32) * (1 + r[..., None])
    img = Image.fromarray(np.clip(arr, 0, 255).astype(np.uint8))
    escala = n / 1024
    if tipo.startswith('mdf'):
        branco = 'branco' in tipo
        img = riscos(img, rng, int(170 * escala), (240, 232, 214) if not branco else (150, 146, 136), alfa=(0.1, 0.4))
        img = riscos(img, rng, int(45 * escala), (70, 52, 34) if not branco else (110, 100, 84), alfa=(0.1, 0.3), comprimento=(60, 380))
        img = aneis(img, rng, 4 if not branco else 5, (88, 64, 40) if not branco else (160, 150, 118))
        # amarelado e sujeira de uso: manchas de media escala
        suj = np.clip(ruido(rng, n, n // 14, 1)[:altura], 0, 1)[..., None]
        arr = np.asarray(img, dtype=np.float32)
        arr = arr * (1 - suj * (0.16 if not branco else 0.26)) + suj * np.array([60, 48, 20] if branco else [40, 28, 10], np.float32) * (0.10 if branco else 0.08)
        img = Image.fromarray(np.clip(arr, 0, 255).astype(np.uint8))
    elif tipo == 'tecido':
        img = riscos(img, rng, int(60 * escala), (255, 255, 250), alfa=(0.05, 0.15), comprimento=(40, 160))
        suj = np.clip(ruido(rng, n, n // 10, 1)[:altura], 0, 1)[..., None]
        arr = np.asarray(img, dtype=np.float32) * (1 - suj * 0.12)
        img = Image.fromarray(np.clip(arr, 0, 255).astype(np.uint8))
    elif tipo == 'plastico':
        img = riscos(img, rng, int(150 * escala), (120, 120, 124), alfa=(0.1, 0.35), comprimento=(20, 160))
        # graxa: manchas mais claras de media frequencia
        g = np.clip(ruido(rng, n, n // 9, 1)[:altura], 0, 1)[..., None]
        arr = np.asarray(img, dtype=np.float32) + g * 22
        img = Image.fromarray(np.clip(arr, 0, 255).astype(np.uint8))
    elif tipo == 'papelao':
        img = riscos(img, rng, int(90 * escala), (225, 200, 160), alfa=(0.1, 0.35), comprimento=(30, 220))
        img = riscos(img, rng, int(40 * escala), (80, 55, 30), alfa=(0.15, 0.4), largura=(2, 4), comprimento=(80, 420))
        img = riscos(img, rng, int(60 * escala), (236, 214, 176), alfa=(0.15, 0.4), largura=(2, 3), comprimento=(40, 200))
        img = aneis(img, rng, 5, (110, 80, 50), raio=(40, 130))
    # faixa de borda gasta
    faixa_h = n - altura
    cor = np.array(cor_borda, dtype=np.float32)
    fa = np.tile(cor, (faixa_h, n, 1)) * (1 + ruido(rng, n, 6, 1)[:faixa_h, :, None] * 0.18 + ruido(rng, n, 40, 1)[:faixa_h, :, None] * 0.12)
    faixa = Image.fromarray(np.clip(fa, 0, 255).astype(np.uint8))
    saida = Image.new('RGB', (n, n))
    saida.paste(faixa, (0, 0))
    saida.paste(img, (0, faixa_h))
    return saida


def tela(n=512, seed=5):
    rng = np.random.default_rng(seed)
    y, x = np.mgrid[0:n, 0:n].astype(np.float32) / n
    base = np.zeros((n, n, 3), np.float32) + np.array([14, 17, 21], np.float32)
    reflexo = np.clip(1 - np.abs((x + y * 0.6) - 0.55) * 4, 0, 1) * 14  # faixa de reflexo suave na diagonal
    arr = base + reflexo[..., None] + ruido(rng, n, 64, 1)[..., None] * 3
    img = Image.fromarray(np.clip(arr, 0, 255).astype(np.uint8))
    img = riscos(img, rng, 40, (70, 74, 80), alfa=(0.1, 0.3), comprimento=(20, 120))
    pó = (rng.random((n, n)) > 0.9985)[..., None] * 90
    return Image.fromarray(np.clip(np.asarray(img, np.float32) + pó, 0, 255).astype(np.uint8))


def teclas(n=512, seed=7):
    """Retalhos de cinza escuro em varios tons de desgaste; cada tecla usa um retalho diferente."""
    rng = np.random.default_rng(seed)
    arr = np.zeros((n, n, 3), np.float32) + np.array([34, 34, 36], np.float32)
    arr += ruido(rng, n, 24, 1)[..., None] * 9
    # blocos de cor por celula 8x8: algumas teclas mais lisas e brilhantes (muito usadas)
    cel = n // 8
    for i in range(8):
        for j in range(8):
            gasto = rng.uniform(-6, 26)
            arr[i * cel:(i + 1) * cel, j * cel:(j + 1) * cel] += gasto
    img = Image.fromarray(np.clip(arr, 0, 255).astype(np.uint8))
    return riscos(img, rng, 60, (150, 150, 152), alfa=(0.1, 0.3), comprimento=(10, 60))


def deck_notebook(n=1024, seed=9):
    """Deck de teclado de notebook: fundo cinza escuro com grade de teclas sem letras e trackpad."""
    rng = np.random.default_rng(seed)
    img = Image.new('RGB', (n, n), (38, 39, 42))
    d = ImageDraw.Draw(img)
    # u,v em [0,1] cobrem o deck 0.31 x 0.23 m
    teclado = (0.06, 0.04, 0.94, 0.62)
    linhas = [14, 14, 14, 13, 12, 8]
    alt = (teclado[3] - teclado[1]) / len(linhas)
    for i, qtd in enumerate(linhas):
        largura = (teclado[2] - teclado[0]) / qtd
        for j in range(qtd):
            x0 = teclado[0] + j * largura + 0.004
            y0 = teclado[1] + i * alt + 0.006
            if i == len(linhas) - 1 and 2 <= j <= 5:
                continue
            tom = int(rng.integers(14, 30))
            d.rounded_rectangle([x0 * n, y0 * n, (x0 + largura - 0.008) * n, (y0 + alt - 0.012) * n], radius=5, fill=(tom, tom, tom + 2))
    # barra de espaco
    x0 = teclado[0] + 2 * (teclado[2] - teclado[0]) / 8 + 0.004
    d.rounded_rectangle([x0 * n, (teclado[1] + 5 * alt + 0.006) * n, (x0 + 4 * (teclado[2] - teclado[0]) / 8 - 0.008) * n, (teclado[1] + 6 * alt - 0.006) * n], radius=5, fill=(20, 20, 22))
    # trackpad
    d.rounded_rectangle([0.34 * n, 0.70 * n, 0.66 * n, 0.95 * n], radius=8, fill=(30, 31, 34), outline=(55, 56, 60), width=3)
    img = img.filter(ImageFilter.GaussianBlur(0.8))
    img = riscos(img, rng, 120, (110, 110, 114), alfa=(0.1, 0.3), comprimento=(15, 90), angulo=(-180, 180))
    arr = np.asarray(img, np.float32) + ruido(rng, n, 30, 1)[..., None] * 4
    return Image.fromarray(np.clip(arr, 0, 255).astype(np.uint8))


def fita(n=256, seed=11):
    rng = np.random.default_rng(seed)
    arr = np.zeros((n, n, 3), np.float32) + np.array([176, 140, 82], np.float32)
    arr += ruido(rng, n, 10, 1)[..., None] * 14
    y = np.linspace(0, 1, n)[:, None]
    arr += (np.exp(-((y - 0.3) ** 2) / 0.004) * 38)[..., None]
    return Image.fromarray(np.clip(arr, 0, 255).astype(np.uint8))


def fronha(n=512, seed=13):
    rng = np.random.default_rng(seed)
    arr = np.zeros((n, n, 3), np.float32) + np.array([232, 228, 218], np.float32)
    arr *= 1 + ruido(rng, n, n // 5, 1)[..., None] * 0.05 + ruido(rng, n, n // 30, 1)[..., None] * 0.025
    arr += ruido(rng, n, 3, 1)[..., None] * 3
    img = Image.fromarray(np.clip(arr, 0, 255).astype(np.uint8))
    return aneis(img, rng, 2, (190, 170, 120), raio=(30, 70))


CAPAS = [(196, 52, 52), (46, 128, 214), (34, 158, 120), (226, 226, 220), (238, 172, 24), (46, 168, 92), (42, 46, 62), (112, 176, 200), (250, 186, 120), (170, 60, 90)]


def capas_livros(n=1024, seed=17):
    """10 colunas de cor (capas e lombadas lisas, desgastadas), cada uma com uma faixa mais clara; sem texto."""
    rng = np.random.default_rng(seed)
    img = np.zeros((n, n, 3), np.float32)
    larg = n // 10
    for i, cor in enumerate(CAPAS):
        bloco = np.zeros((n, larg, 3), np.float32) + np.array(cor, np.float32)
        bloco *= 1 + ruido(rng, n, n // 6, 1)[:, :larg, None] * 0.10 + ruido(rng, n, 5, 1)[:, :larg, None] * 0.03
        y = np.linspace(0, 1, n)[:, None, None]
        bloco *= 1 - 0.18 * (y > 0.94) - 0.12 * (y < 0.05)              # topo e pe mais gastos
        faixa = ((y > 0.70) & (y < 0.76)) | ((y > 0.20) & (y < 0.22))     # faixas de titulo sem letras
        bloco = np.where(faixa, np.minimum(bloco * 1.25 + 25, 255), bloco)
        img[:, i * larg:(i + 1) * larg] = bloco
    im = Image.fromarray(np.clip(img, 0, 255).astype(np.uint8))
    return riscos(im, rng, 80, (230, 230, 225), alfa=(0.1, 0.35), comprimento=(10, 80))


def papel(n=256, seed=19):
    rng = np.random.default_rng(seed)
    arr = np.zeros((n, n, 3), np.float32) + np.array([226, 214, 186], np.float32)
    arr *= 1 + (np.sin(np.arange(n) * 1.9)[:, None, None] * 0.04) + ruido(rng, n, 8, 1)[..., None] * 0.03
    return Image.fromarray(np.clip(arr, 0, 255).astype(np.uint8))


# nome -> (tipo, tamanho, cor da faixa de borda, seed)
ATLAS = {
    # recorte tira a emenda de tabua da candidata FLUX; tom envelhece (menos amarelo, mais cinza)
    'tex_mdf_mesa': ('mdf_carvalho', 2048, (214, 192, 156), 21, (0, 0, 1024, 690), (0.80, 0.74, 0.66), 0),
    'tex_mdf_estante': ('mdf_branco', 2048, (150, 120, 84), 22, None, (0.93, 0.92, 0.88), 0),
    'tex_plastico_preto': ('plastico', 1024, (78, 78, 80), 23, None, (1.15, 1.15, 1.15), 0),
    'tex_lencol': ('tecido', 2048, (200, 190, 170), 25, None, (0.95, 0.93, 0.90), 0),
    'tex_manta': ('tecido', 1024, (120, 40, 40), 26, None, (0.92, 0.88, 0.90), 0),
    'tex_papelao': ('papelao', 1024, (222, 196, 150), 24, (24, 24, 1000, 1000), (0.82, 0.74, 0.66), 0),
}

if __name__ == '__main__':
    entrada, saida = Path(sys.argv[1]), Path(sys.argv[2])
    saida.mkdir(parents=True, exist_ok=True)
    for nome, (tipo, n, borda, seed, recorte, tom, girar) in ATLAS.items():
        arquivo = entrada / f'{nome}.png'
        if not arquivo.exists():
            print('FALTA', arquivo)
            continue
        atlas(arquivo, n, tipo, seed, borda, recorte, tom, girar).save(saida / f'{nome}.png')
        print('OK', nome)
    for nome, funcao in {'tex_fronha': fronha, 'tex_capas_livros': capas_livros, 'tex_papel': papel, 'tex_tela': tela, 'tex_teclas': teclas, 'tex_deck_notebook': deck_notebook, 'tex_fita': fita}.items():
        funcao().save(saida / f'{nome}.png')
        print('OK', nome)
    # Tampa do notebook: recorte de proporcao da tampa (0,33 x 0,192), 1024 px de largura.
    tampa = entrada / 'tex_tampa_notebook.png'
    if tampa.exists():
        im = Image.open(tampa).convert('RGB')
        w, h = im.size
        # candidata com a tampa inteira e bordas de dobradica/fundo branco: recorta o miolo na proporcao da tampa (0,33 x 0,192)
        im.crop((30, 190, 994, 190 + int(964 * 0.192 / 0.33))).resize((1024, 596), Image.LANCZOS).save(saida / 'tex_tampa_notebook.png')
        print('OK tex_tampa_notebook')
