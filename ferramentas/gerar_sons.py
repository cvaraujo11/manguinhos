"""Gera os efeitos sonoros e ambientes da demo (obra própria, CC0) em game/assets/sons/.

Todos os sinais são sintetizados matematicamente sem amostras de terceiros.
Os ambientes usam harmônicos periódicos no tamanho exato do buffer para fazer loop sem estalo.
Uso: python3 ferramentas/gerar_sons.py game/assets/sons
"""
import math
import os
import random
import struct
import sys
import wave

TAXA = 22050


def gravar_wav(caminho, amostras, volume=0.85):
    os.makedirs(os.path.dirname(caminho), exist_ok=True)
    pico = max((abs(a) for a in amostras), default=1.0) or 1.0
    escala = (volume / pico) * 32767.0
    dados = b"".join(
        struct.pack("<h", max(-32768, min(32767, int(a * escala))))
        for a in amostras
    )
    with wave.open(caminho, "wb") as w:
        w.setnchannels(1)
        w.setsampwidth(2)
        w.setframerate(TAXA)
        w.writeframes(dados)


def passa_baixa(amostras, alfa):
    saida = []
    y = 0.0
    for x in amostras:
        y = y + alfa * (x - y)
        saida.append(y)
    return saida


def passa_alta(amostras, alfa):
    saida = []
    y = 0.0
    x_ant = 0.0
    for x in amostras:
        y = alfa * (y + x - x_ant)
        x_ant = x
        saida.append(y)
    return saida


def loop_suave(amostras, janela=2205):
    """Faz crossfade entre o final e o começo para loop contínuo sem clique."""
    n = len(amostras)
    saida = list(amostras[: n - janela])
    for i in range(janela):
        t = i / janela
        peso = 0.5 - 0.5 * math.cos(math.pi * t)
        saida[i] = amostras[i] * peso + amostras[n - janela + i] * (1.0 - peso)
    return saida


def som_tecla():
    """Toque curto e seco de teclado de membrana/escritório (~42 ms)."""
    random.seed(101)
    n = int(0.042 * TAXA)
    ruido = [random.uniform(-1, 1) for _ in range(n)]
    filtrado = passa_baixa(passa_alta(ruido, 0.72), 0.35)
    saida = []
    for i in range(n):
        t = i / TAXA
        impacto = math.exp(-t * 140) * (
            0.65 * filtrado[i]
            + 0.35 * math.sin(2 * math.pi * (420 - 180 * min(1.0, t * 40)) * t)
        )
        fundo = 0.22 * math.exp(-max(0.0, t - 0.008) * 180) * math.sin(2 * math.pi * 185 * t)
        saida.append(impacto + fundo)
    return saida


def som_clique():
    """Clique limpo de interface (~35 ms)."""
    random.seed(102)
    n = int(0.035 * TAXA)
    saida = []
    for i in range(n):
        t = i / TAXA
        env = min(1.0, t / 0.0015) * math.exp(-t * 130)
        freq = 1150 - 450 * min(1.0, t * 50)
        s = 0.75 * math.sin(2 * math.pi * freq * t) + 0.25 * math.sin(2 * math.pi * (freq * 1.9) * t)
        saida.append(env * s)
    return saida


def som_porta():
    """Porta / interação física: destrava metálica suave seguida de batida de madeira (~320 ms)."""
    random.seed(103)
    n = int(0.32 * TAXA)
    ruido = passa_baixa([random.uniform(-1, 1) for _ in range(n)], 0.22)
    saida = []
    for i in range(n):
        t = i / TAXA
        trinca = 0.0
        if t < 0.06:
            trinca = math.exp(-t * 65) * (
                0.45 * math.sin(2 * math.pi * 540 * t)
                + 0.35 * math.sin(2 * math.pi * 820 * t)
                + 0.20 * ruido[i]
            )
        t2 = max(0.0, t - 0.075)
        batida = (1.0 if t >= 0.075 else 0.0) * math.exp(-t2 * 22) * (
            0.70 * math.sin(2 * math.pi * (95 + 60 * math.exp(-t2 * 40)) * t2)
            + 0.30 * ruido[i] * math.exp(-t2 * 35)
        )
        saida.append(trinca + batida)
    return saida


def som_vibracao():
    """Dois pulsos curtos de motor de vibração de celular sobre a mesa (~380 ms)."""
    random.seed(104)
    n = int(0.38 * TAXA)
    ruido = passa_baixa([random.uniform(-1, 1) for _ in range(n)], 0.14)
    saida = []
    for i in range(n):
        t = i / TAXA
        pulso = 0.0
        if 0.01 <= t <= 0.15:
            pulso = math.sin(math.pi * (t - 0.01) / 0.14) ** 0.6
        elif 0.20 <= t <= 0.35:
            pulso = math.sin(math.pi * (t - 0.20) / 0.15) ** 0.6
        motor = (
            0.55 * math.sin(2 * math.pi * 138 * t)
            + 0.28 * math.sin(2 * math.pi * 276 * t)
            + 0.17 * ruido[i]
        )
        saida.append(pulso * motor)
    return saida


def som_chamado():
    """Aviso de chamado novo: dois tons claros ascendentes (Lá4 -> Mi5, ~420 ms)."""
    n = int(0.42 * TAXA)
    saida = []
    for i in range(n):
        t = i / TAXA
        s = 0.0
        if t < 0.22:
            env = min(1.0, t / 0.008) * math.exp(-t * 10)
            s += env * (0.75 * math.sin(2 * math.pi * 440.0 * t) + 0.25 * math.sin(2 * math.pi * 880.0 * t))
        if t >= 0.13:
            t2 = t - 0.13
            env2 = min(1.0, t2 / 0.008) * math.exp(-t2 * 8.5)
            s += env2 * (0.75 * math.sin(2 * math.pi * 659.25 * t2) + 0.25 * math.sin(2 * math.pi * 1318.5 * t2))
        saida.append(s)
    return saida


def ambiente_quarto():
    """Ventilador de mesa/parede + rumor abafado da rua de Manguinhos (loop de 6 s)."""
    random.seed(201)
    n = int(6.5 * TAXA)
    bruto = [random.uniform(-1, 1) for _ in range(n)]
    ar = passa_baixa(bruto, 0.045)
    rua = passa_baixa(bruto, 0.012)
    saida = []
    for i in range(n):
        t = i / TAXA
        # Giro das pás do ventilador (~4,5 Hz) modulando o sopro
        pas = 0.78 + 0.22 * math.sin(2 * math.pi * 4.5 * t)
        motor = 0.08 * math.sin(2 * math.pi * 60.0 * t) + 0.04 * math.sin(2 * math.pi * 120.0 * t)
        saida.append(0.55 * ar[i] * pas + 0.33 * rua[i] + motor)
    return loop_suave(saida, int(0.5 * TAXA))


def ambiente_grafica():
    """Porta de enrolar aberta para a rua + ventilador de parede + standby da multifuncional (loop de 6 s)."""
    random.seed(202)
    n = int(6.5 * TAXA)
    bruto = [random.uniform(-1, 1) for _ in range(n)]
    rua = passa_baixa(bruto, 0.085)
    vento = passa_baixa(bruto, 0.03)
    saida = []
    for i in range(n):
        t = i / TAXA
        # Oscilação lenta do movimento da rua lá fora + ventilador de parede + transformador 60/180 Hz
        movimento = 0.75 + 0.25 * math.sin(2 * math.pi * (t / 6.0))
        ventilador = 0.82 + 0.18 * math.sin(2 * math.pi * 5.0 * t)
        standby = 0.06 * math.sin(2 * math.pi * 60.0 * t) + 0.045 * math.sin(2 * math.pi * 180.0 * t)
        saida.append(0.52 * rua[i] * movimento + 0.36 * vento[i] * ventilador + standby)
    return loop_suave(saida, int(0.5 * TAXA))


def ambiente_laboratorio():
    """Ar-condicionado de janela/split + coolers das bancadas e do switch + rua distante (loop de 6 s)."""
    random.seed(203)
    n = int(6.5 * TAXA)
    bruto = [random.uniform(-1, 1) for _ in range(n)]
    duto = passa_baixa(passa_alta(bruto, 0.88), 0.07)
    fundo = passa_baixa(bruto, 0.018)
    saida = []
    for i in range(n):
        t = i / TAXA
        compressor = (
            0.09 * math.sin(2 * math.pi * 60.0 * t)
            + 0.07 * math.sin(2 * math.pi * 120.0 * t)
            + 0.035 * math.sin(2 * math.pi * 240.0 * t)
        )
        saida.append(0.50 * duto[i] + 0.32 * fundo[i] + compressor)
    return loop_suave(saida, int(0.5 * TAXA))


def main():
    pasta = sys.argv[1] if len(sys.argv) > 1 else "game/assets/sons"
    arquivos = {
        "tecla.wav": (som_tecla(), 0.55),
        "clique.wav": (som_clique(), 0.60),
        "porta.wav": (som_porta(), 0.75),
        "vibracao.wav": (som_vibracao(), 0.70),
        "chamado.wav": (som_chamado(), 0.75),
        "ambiente_quarto.wav": (ambiente_quarto(), 0.35),
        "ambiente_grafica.wav": (ambiente_grafica(), 0.38),
        "ambiente_laboratorio.wav": (ambiente_laboratorio(), 0.35),
    }
    for nome, (amostras, vol) in arquivos.items():
        caminho = os.path.join(pasta, nome)
        gravar_wav(caminho, amostras, volume=vol)
        print(f"{nome}: {len(amostras) / TAXA:.2f} s gravados em {caminho}")


if __name__ == "__main__":
    main()
