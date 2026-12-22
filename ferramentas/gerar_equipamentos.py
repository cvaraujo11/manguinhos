"""Efeitos originais CC0. Execute python3 ferramentas/gerar_equipamentos.py."""
from math import exp, pi, sin, tau
from gerar_bairro import Faixa, PASTA
from gerar_sons import TAXA, gravar_wav, loop_suave


def salvar(f, nome, continuo=False):
    pcm = loop_suave(f.pcm, TAXA // 2) if continuo else f.pcm
    gravar_wav(str(PASTA / f"{nome}.wav"), pcm, .65)


def ventilacao(servidor):
    f = Faixa(6.5, 301 + servidor)
    vento = f.ruido(6.5, .19 if servidor else .075)
    for i, ruido in enumerate(vento):
        t = i / TAXA
        giro = tau * (49 if servidor else 27) * t + .32*sin(2*t)
        pas = (9 if servidor else 7)*giro
        f.pcm[i] = ruido*(.7+.1*sin(giro)) + .055*sin(pas) + .065*sin(2*giro)
        if servidor:
            f.pcm[i] += .035*sin(1.017*pas) + .025*sin(2*pas)
    salvar(f, "servidor" if servidor else "ventoinha", True)


def motivo(nome, notas):
    # A mesma voz de sino em três contornos diferentes.
    f = Faixa(notas[-1][0] + .45, 310)
    for inicio, hz in notas:
        f.evento(inicio, .44, lambda t, i: min(1, 80*t)*exp(-10*t)*(
            sin(tau*hz*t) + .25*sin(tau*2*hz*t) + .08*sin(tau*3.01*hz*t)))
    salvar(f, nome)


def estalo(f, inicio, hz, volume):
    ar = f.ruido(.075, .65)
    f.evento(inicio, .075, lambda t, i: volume*exp(-85*t)*(ar[i]+.42*sin(tau*hz*t)))


def mecanica():
    for conectado in (True, False):
        f = Faixa(.25, 320 + conectado)
        ar = f.ruido(.12, .35)
        f.evento(0 if conectado else .05, .12, lambda t, i: .26*ar[i]*sin(pi*t/.12))
        estalo(f, .104 if conectado else .008, 1420 if conectado else 760, 1)
        estalo(f, .125 if conectado else .055, 1950 if conectado else 390, .55)
        salvar(f, "encaixe" if conectado else "desencaixe")
    f = Faixa(5.5, 330)
    for inicio in [.6, 1.1, 3.8]:
        estalo(f, inicio, 530, 1)
        estalo(f, inicio+.055, 820, .48)
    salvar(f, "disco_falhando", True)
    for falha in (False, True):
        f = Faixa(.88 if falha else 1.65, 340 + falha)
        estalo(f, .01, 240, 1)
        d = .64 if falha else 1.45
        ar = f.ruido(d, .23)
        def roletes(t, i):
            fase = tau*(195*t + 14*t*t + .16*sin(37*t))
            return min(1, 22*t, 22*(d-t)) * (.12*sin(fase) + .05*sin(2*fase)
                + ar[i]*(.38+.15*sin(69*t)))
        f.evento(.05, d, roletes)
        if falha:
            for j in range(6):
                estalo(f, .43+j*.061, 180, .9)
        else:
            folha = f.ruido(.55, .72)
            f.evento(1.04, .55, lambda t, i: .4*folha[i]*sin(pi*t/.55)**2)
            estalo(f, 1.52, 310, .65)
        salvar(f, "atolamento" if falha else "impressao")


if __name__ == "__main__":
    ventilacao(False)
    ventilacao(True)
    motivo("mourisco_inicio", [(0, 392), (.14, 493.88), (.30, 587.33), (.49, 784)])
    motivo("mourisco_sucesso", [(0, 587.33), (.11, 784)])
    motivo("mourisco_falha", [(0, 392), (.14, 293.66)])
    mecanica()
