import sys
from PIL import Image, ImageDraw, ImageFont

K = sys.argv[1]
out = sys.argv[2]
itens = [
    ('01-moldura-camera-e-cartela-1920x1080.png', '1. Moldura OBS (janelas transparentes)'),
    ('02-tarja-lower-third-apresentador.png', '2. Tarja do apresentador (fundo transparente)'),
    ('03-cartela-abertura-manguinhos-1920x1080.png', '3. Cartela de abertura — Manguinhos'),
    ('04-cartela-fases-carreira-1920x1080.png', '4. Cartela das 4 etapas da carreira'),
    ('05-cartela-o-que-e-e-nao-e-1920x1080.png', '5. Cartela o que é e o que não é'),
    ('06-thumbnail-video-01-1280x720.png', '6. Thumbnail do vídeo 01 (1280x720)'),
]
W, H = 560, 315
fn = ImageFont.truetype('/usr/share/fonts/truetype/dejavu/DejaVuSans-Bold.ttf', 17)
o = Image.new('RGB', (2 * W + 60, 3 * (H + 50) + 20), (10, 20, 16))
d = ImageDraw.Draw(o)
for i, (fname, title) in enumerate(itens):
    x = 20 + (i % 2) * (W + 20)
    y = 10 + (i // 2) * (H + 50)
    d.text((x, y), title, fill=(140, 242, 166), font=fn)
    im = Image.open(f'{K}/{fname}').convert('RGBA').resize((W, H), Image.LANCZOS)
    bg = Image.new('RGBA', (W, H), (52, 58, 68, 255))
    bg.alpha_composite(im)
    o.paste(bg.convert('RGB'), (x, y + 28))
o.save(out)
