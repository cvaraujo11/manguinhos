"""Paisagem sonora original (CC0). Execute python3 ferramentas/gerar_bairro.py na raiz."""
from math import exp, pi, sin, tau
from pathlib import Path
from random import Random

from gerar_sons import TAXA, gravar_wav, passa_baixa

PASTA = Path(__file__).resolve().parents[1] / "game/assets/sons"


class Faixa:
    def __init__(self, segundos, semente):
        self.sorte = Random(semente)
        self.pcm = [0.] * int(segundos * TAXA)

    def evento(self, inicio, duracao, sinal):
        # As caudas que cruzam o fim voltam ao início sem cortar a forma de onda.
        for i in range(int(duracao * TAXA)):
            t = i / TAXA
            borda = min(1, t * 200, (duracao - t) * 200)
            self.pcm[(int(inicio * TAXA) + i) % len(self.pcm)] += borda * sinal(t, i)

    def ruido(self, duracao, alfa):
        return passa_baixa([self.sorte.uniform(-1, 1) for _ in range(int(duracao * TAXA))], alfa)

    def salvar(self, nome):
        gravar_wav(str(PASTA / f"bairro_{nome}.wav"), self.pcm, .68)


def transito():
    f = Faixa(17, 42)
    for inicio, hz, ganho in [(0, 72, .7), (6, 98, .48), (10.3, 52, 1)]:
        ar = f.ruido(8, .095)
        def passagem(t, i):
            fase = tau * hz * (1.09*t - .011*t*t)
            motor = sin(fase) + .5*sin(2*fase) + .2*sin(4*fase)
            return ganho * sin(pi*t/8)**3 * (ar[i] + .125*motor)
        f.evento(inicio, 8, passagem)
    f.salvar("transito")


def vozes(f, inicio, duracao, tom, ganho):
    # Sílabas sem palavras, com dois formantes e inflexão de frase.
    r = f.sorte
    t0 = inicio
    while t0 < inicio + duracao:
        d = r.uniform(.09, .24)
        hz = tom * r.uniform(.89, 1.14)
        a, b = r.choice([(720, 1160), (450, 1850), (310, 2150), (490, 900)])
        pesos = [(n, (.18/n + exp(-((hz*n-a)/125)**2) + .35*exp(-((hz*n-b)/180)**2)))
                 for n in range(1, 1 + int(2500/hz))]
        def silaba(t, i):
            fase = tau*hz*t*(1.045-.06*t/d)
            return ganho*sin(pi*t/d)**1.4 * sum(p*sin(n*fase) for n, p in pesos)
        f.evento(t0, d, silaba)
        t0 += d + r.uniform(-.025, .065)


def vizinhos():
    f = Faixa(19, 12)
    for t, d, hz in [(1, 2, 125), (3.2, 1.4, 191), (6, .6, 134), (12, 3, 175), (14, 2, 118)]:
        vozes(f, t, d, hz, .7)
        vozes(f, t+.3, d, 155, .22)
    f.salvar("conversas")
    f = Faixa(14, 17)
    for t, hz in [(0, 144), (3.4, 211), (9, 155)]:
        vozes(f, t, 2.6, hz, .6)
    for t, hz in [(6.6, 330), (6.8, 494), (7.2, 587)]:
        f.evento(t, 1, lambda x, i: .7*sin(tau*hz*x)*exp(-4*x))
    f.salvar("tv")
    f = Faixa(16, 28)
    # Frase sincopada de cordas, com baixo e chocalho.
    for compasso, baixo in enumerate([110, 98, 82.41, 98, 110, 130.81, 98, 82.41]):
        for batida, razao in [(0, 1), (.375, 3), (.75, 4), (1, 1.5), (1.625, 3)]:
            hz = baixo * razao
            f.evento(2*compasso+batida, .55, lambda t, i:
                     exp(-8*t)*(sin(tau*hz*t)+.33*sin(2*tau*hz*t)))
        for j in range(8):
            ar = f.ruido(.12, .68)
            f.evento(2*compasso+j*.25, .12, lambda t, i: ar[i]*exp(-32*t)*.4)
    f.salvar("radio")


def fauna():
    f = Faixa(13, 7)
    for inicio, base in [(.4, 2100), (2.6, 2950), (8, 1770), (9.3, 2400)]:
        for j in range(f.sorte.randint(2, 5)):
            d = f.sorte.uniform(.08, .19)
            hz = base * f.sorte.uniform(.85, 1.1)
            f.evento(inicio+j*.23, d, lambda t, i:
                     sin(pi*t/d)**2 * sin(tau*hz*t*(1+.28*t/d-.34*(t/d)**2)))
    f.salvar("passaros")
    f = Faixa(11, 16)
    for hz in [3120, 4270]:
        inicio = 0
        while inicio < 11:
            inicio += f.sorte.uniform(.32, 1.6)
            for j in range(4):
                f.evento(inicio+j*.045, .032, lambda t, i: sin(pi*t/.032)**2*sin(tau*hz*t))
    f.salvar("grilos")


def comercio():
    f = Faixa(23, 19)
    for inicio in [.7, 12.5]:
        # Sineta da entrada, passos e pacotes pousados no balcão.
        for dt, hz in [(0, 1120), (.13, 1470)]:
            f.evento(inicio+dt, .85, lambda t, i: .32*exp(-6*t)*(sin(tau*hz*t)+.3*sin(tau*2.68*hz*t)))
        for j in range(6):
            ar = f.ruido(.32, .27)
            f.evento(inicio+.3+.42*j, .32, lambda t, i: exp(-28*t)*(ar[i]+.32*sin(620*t)))
        for j in range(3):
            ar = f.ruido(.6, .5)
            f.evento(inicio+3+j*.36, .6, lambda t, i: .65*ar[i]*sin(pi*t/.6)**3)
    f.salvar("comercio")


if __name__ == "__main__":
    transito()
    vizinhos()
    fauna()
    comercio()
