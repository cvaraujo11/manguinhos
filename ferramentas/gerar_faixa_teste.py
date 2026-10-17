"""Gera a faixa de teste do player do celular: um loop boom bap sintetizado, sem amostra de ninguém (obra própria, CC0).

Serve só para o player ter o que tocar até chegarem faixas licenciadas (game/assets/musica/LICENCAS.md).
Uso: python3 ferramentas/gerar_faixa_teste.py game/assets/musica/faixa_teste.wav  (depois oggenc -q 4)
"""
import math
import random
import struct
import sys
import wave

TAXA = 22050
BPM = 88
COMPASSOS = 8
BATIDA = 60 / BPM
DURACAO = COMPASSOS * 4 * BATIDA

random.seed(17)
amostras = [0.0] * int(DURACAO * TAXA)


def somar(inicio, sinal):
    i0 = int(inicio * TAXA)
    for k, v in enumerate(sinal):
        if 0 <= i0 + k < len(amostras):
            amostras[i0 + k] += v


def bumbo():
    n = int(0.35 * TAXA)
    return [0.9 * math.sin(2 * math.pi * (55 + 90 * math.exp(-t / TAXA * 30)) * t / TAXA) * math.exp(-t / TAXA * 8) for t in range(n)]


def caixa():
    n = int(0.22 * TAXA)
    return [(random.uniform(-1, 1) * 0.5 + 0.25 * math.sin(2 * math.pi * 190 * t / TAXA)) * math.exp(-t / TAXA * 18) for t in range(n)]


def chimbal(forte):
    n = int(0.05 * TAXA)
    return [random.uniform(-1, 1) * (0.22 if forte else 0.12) * math.exp(-t / TAXA * 70) for t in range(n)]


def nota(freq, duracao, volume, brilho=2):
    n = int(duracao * TAXA)
    saida = []
    for t in range(n):
        env = min(1, t / (0.02 * TAXA)) * math.exp(-t / TAXA * 1.6)
        s = sum(math.sin(2 * math.pi * freq * h * t / TAXA) / h for h in range(1, brilho + 1))
        saida.append(volume * env * s)
    return saida


# Progressão menor (Dm7, Bbmaj7, Gm7, A7), um acorde por compasso.
acordes = [(146.83, 174.61, 220.00, 261.63), (116.54, 146.83, 174.61, 220.00),
           (98.00, 116.54, 146.83, 174.61), (110.00, 138.59, 164.81, 196.00)]
for c in range(COMPASSOS):
    base = c * 4 * BATIDA
    raiz = acordes[c % 4]
    for f in raiz[1:]:
        somar(base, nota(f * 2, 4 * BATIDA, 0.05, brilho=3))
    for b, f in ((0, raiz[0] / 2), (1.5, raiz[0] / 2), (2.5, raiz[0])):
        somar(base + b * BATIDA, nota(f, 0.6 * BATIDA, 0.28, brilho=2))
    for b in (0, 1.75, 2.5):
        somar(base + b * BATIDA, bumbo())
    for b in (1, 3):
        somar(base + b * BATIDA, caixa())
    for b in range(8):
        # Balanço: o contratempo atrasa um pouco, como numa MPC.
        somar(base + (b * 0.5 + (0.06 if b % 2 else 0)) * BATIDA, chimbal(b % 2 == 0))

pico = max(abs(a) for a in amostras) or 1
with wave.open(sys.argv[1], 'wb') as w:
    w.setnchannels(1)
    w.setsampwidth(2)
    w.setframerate(TAXA)
    w.writeframes(b''.join(struct.pack('<h', int(a / pico * 0.85 * 32767)) for a in amostras))
print(f'{DURACAO:.1f} s gravados em {sys.argv[1]}')
