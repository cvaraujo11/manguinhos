using Manguinhos.Motor;

/// <summary>Testes do dia de jogo (Calendario.cs e Rotina: dormir, simulado e horários, M4). Registrados pelo Program.cs.</summary>
static class TestesDia
{
    static void Igual<T>(T esperado, T obtido, string? msg = null)
    {
        if (!EqualityComparer<T>.Default.Equals(esperado, obtido))
            throw new Exception($"{msg ?? "valor"}: esperado <{esperado}>, obtido <{obtido}>");
    }

    static void Verdade(bool cond, string msg) { if (!cond) throw new Exception(msg); }

    static int Em(int dia, int hora, int minuto = 0) => Calendario.MinutoDe(dia, hora, minuto);

    static Mundo Em(Local l) => Homelab.CriarMundo() with { Local = l };

    /// <summary>A agenda inteira do jogo, com o tutorial concluído, andada até o minuto pedido.</summary>
    static Rotina Ate(int minuto, Mundo m)
    {
        var r = Rotina.Nova(AgendaHomelab.Itens, m).ConcluirTutorial(m);
        return r.Avancar(minuto - r.Minuto, m);
    }

    public static void Registrar(Action<string, Action> teste)
    {
        teste("demo: do sábado ao balanço, com prova e restauração do save final", () =>
        {
            var casa = Em(Local.Quarto);
            var colegio = Em(Local.Colegio);
            var r = Ate(Em(1, 9), casa);
            foreach (var dia in new[] { Calendario.Sabado, Calendario.Domingo })
            {
                r = r.Esperar(casa);
                Igual(Em(dia, 18), r.Minuto);
                Igual(r, r.Esperar(casa));
                r = r.Dormir(casa).Rotina;
                Igual(Em(dia + 1, 6, 30), r.Minuto);
            }
            r = r.Esperar(casa);
            Igual(Em(3, 7), r.Minuto);
            Igual(r, r.Esperar(casa), "pulou a prova");
            r = r.FazerSimulado(colegio).Rotina.Esperar(casa);
            Igual(Em(3, 18), r.Minuto);
            var final = r.Dormir(casa).Rotina;
            var salvo = Save.Restaurar(Save.Serializar(EstadoJogo.Novo() with { Rotina = final }));
            Verdade(salvo.Estado?.Rotina is { FimDaDemo: true, SimuladoFeito: true }, salvo.Mensagem);
        });

        teste("demo: esperar preserva horários de entrega, vencimentos e reputação", () =>
        {
            var casa = Em(Local.Quarto);
            var r = Rotina.Nova(AgendaHomelab.Itens, casa).ConcluirTutorial(casa);
            var espera = r.Esperar(casa);
            while (r.Minuto < Em(1, 18)) r = r.Avancar(1, casa);
            Verdade(r.Chamados.Any() && r.Chamados.SequenceEqual(espera.Chamados), "chamados diferentes");
            Igual(r.Reputacao, espera.Reputacao);
        });

        teste("demo: limite do simulado e encerramento tardio após virar a noite", () =>
        {
            var casa = Em(Local.Quarto);
            var limite = Ate(Em(3, 8, 15), casa);
            Igual(limite, limite.Esperar(casa));
            var falta = limite.Avancar(1, casa).Esperar(casa);
            Verdade(falta.SimuladoPerdido && falta.PodeEncerrar(), "falta não registrada");
            var tarde = Ate(Em(4, 9), casa);
            Verdade(!tarde.Dormir(Em(Local.Grafica)).Aceita, "encerrou fora do quarto");
            Verdade(tarde.Dormir(casa).Rotina.FimDaDemo, "ficou sem final na terça");
        });

        teste("calendário: colégio só em dia útil, das 7h às 18h; gráfica fecha no domingo e à noite", () =>
        {
            Verdade(Calendario.Fechado(Local.Colegio, Em(Calendario.Sabado, 10)) is not null, "colégio aberto no sábado");
            Verdade(Calendario.Fechado(Local.Colegio, Em(Calendario.Domingo, 10)) is not null, "colégio aberto no domingo");
            Verdade(Calendario.Fechado(Local.Colegio, Em(Calendario.Segunda, 6, 59)) is not null, "colégio aberto antes das 7h");
            Igual<string?>(null, Calendario.Fechado(Local.Colegio, Em(Calendario.Segunda, 7)), "colégio às 7h da segunda");
            Verdade(Calendario.Fechado(Local.Colegio, Em(Calendario.Segunda, 18)) is not null, "colégio aberto às 18h");
            Igual<string?>(null, Calendario.Fechado(Local.Grafica, Em(Calendario.Sabado, 9)), "gráfica no sábado de manhã");
            Verdade(Calendario.Fechado(Local.Grafica, Em(Calendario.Domingo, 9)) is not null, "gráfica aberta no domingo");
            Verdade(Calendario.Fechado(Local.Grafica, Em(Calendario.Sabado, 19, 30)) is not null, "gráfica aberta à noite");
            Igual<string?>(null, Calendario.Fechado(Local.Quarto, Em(Calendario.Domingo, 3)), "casa nunca fecha");
            Igual("Seg, dia 3 · 07:00", (new Rotina() with { Minuto = Em(Calendario.Segunda, 7) }).Relogio);
        });

        teste("dormir: só em casa e depois das 18h; do sábado acorda no domingo, e do domingo na segunda com o recado da mãe", () =>
        {
            var casa = Em(Local.Quarto);
            Verdade(!Ate(Em(Calendario.Sabado, 10), casa).Dormir(casa).Aceita, "dormiu às 10h");
            var noite = Ate(Em(Calendario.Sabado, 19), casa);
            Verdade(!noite.Dormir(Em(Local.Grafica)).Aceita, "dormiu fora de casa");
            var r = noite.Dormir(casa);
            Verdade(r.Aceita, r.Saida);
            Igual(Em(Calendario.Domingo, 6, 30), r.Rotina.Minuto, "acordou no domingo");
            Verdade(!r.Rotina.FimDaDemo, "a demo terminou no sábado");
            var domingo = r.Rotina.Avancar(Em(Calendario.Domingo, 20) - r.Rotina.Minuto, casa).Dormir(casa);
            Igual(Em(Calendario.Segunda, 6, 30), domingo.Rotina.Minuto, "acordou na segunda");
            Verdade(domingo.Rotina.Caixa.Any(m => m.Id == "mae-segunda"), "recado da mãe da segunda não chegou");
        });

        teste("dormir: de madrugada também vale; o que vence durante a noite expira e custa reputação", () =>
        {
            var casa = Em(Local.Quarto);
            var r = Ate(Em(Calendario.Domingo, 1), casa);
            var dormiu = r.Dormir(casa);
            Verdade(dormiu.Aceita, dormiu.Saida);
            Igual(Em(Calendario.Domingo, 6, 30), dormiu.Rotina.Minuto, "madrugada de domingo acorda no próprio domingo");
            var pendente = Ate(Em(Calendario.Sabado, 18), casa);
            var chamado = pendente.Chamados.First(c => c.Id == GraficaBairro.ChamadoInternet);
            Verdade(chamado.Pendente, "o chamado da internet devia estar aberto às 18h");
            var depois = pendente.Dormir(casa).Rotina;
            Igual(EstadoChamado.Expirado, depois.Chamados.First(c => c.Id == chamado.Id).Estado, "chamado depois da noite");
            Verdade(depois.Reputacao < pendente.Reputacao, "reputação não caiu");
        });

        teste("dormir na noite da segunda encerra a demo; depois disso, não dorme de novo", () =>
        {
            var casa = Em(Local.Quarto);
            var r = Ate(Em(Calendario.Segunda, 20), casa).Dormir(casa);
            Verdade(r.Aceita && r.Rotina.FimDaDemo, "a demo não terminou");
            Verdade(!r.Rotina.Dormir(casa).Aceita, "dormiu depois do fim da demo");
        });

        teste("simulado: só na segunda, no colégio, até 8h15; ela sai ao meio-dia", () =>
        {
            var colegio = Em(Local.Colegio);
            Verdade(!Ate(Em(Calendario.Sabado, 9), colegio).FazerSimulado(colegio).Aceita, "simulado no sábado");
            var cedo = Ate(Em(Calendario.Segunda, 7, 30), colegio);
            Verdade(!cedo.FazerSimulado(Em(Local.Quarto)).Aceita, "simulado de casa");
            var r = cedo.FazerSimulado(colegio);
            Verdade(r.Aceita && r.Rotina.SimuladoFeito, r.Saida);
            Igual(Em(Calendario.Segunda, 12), r.Rotina.Minuto, "saída do simulado");
            Verdade(!r.Rotina.SimuladoPerdido && r.Rotina.Caixa.All(m => m.Id != Rotina.IdSimuladoPerdido), "falta registrada com simulado feito");
            Verdade(!r.Rotina.FazerSimulado(colegio).Aceita, "simulado duas vezes");
            Verdade(!Ate(Em(Calendario.Segunda, 8, 20), colegio).FazerSimulado(colegio).Aceita, "entrou depois das 8h15");
        });

        teste("simulado perdido: passou das 8h15 sem fazer, a secretaria avisa uma vez", () =>
        {
            var casa = Em(Local.Quarto);
            var r = Ate(Em(Calendario.Segunda, 9), casa);
            Verdade(r.SimuladoPerdido, "falta não registrada");
            Igual(1, r.Caixa.Count(m => m.Id == Rotina.IdSimuladoPerdido), "aviso de falta");
            Igual(1, r.Avancar(60, casa).Caixa.Count(m => m.Id == Rotina.IdSimuladoPerdido), "aviso repetido");
        });

        teste("save do dia: simulado, fim da demo e o horário dos chamados do laboratório voltam como estavam", () =>
        {
            var colegio = Em(Local.Colegio);
            var r = Ate(Em(Calendario.Segunda, 7, 30), colegio).FazerSimulado(colegio).Rotina;
            var e = new EstadoJogo(colegio, r, PrimeirosPassos.Novo(colegio).Pular());
            var l = Save.Restaurar(Save.Serializar(e));
            Verdade(l.Aceito, l.Mensagem);
            Igual(true, l.Estado!.Rotina.SimuladoFeito, "simulado feito");
            var cabo = l.Estado.Rotina.Agenda.First(i => i.Id == LaboratorioColegio.ChamadoCabo).Gatilho;
            Igual<Gatilho>(new Gatilho.NoLocal(Local.Colegio, Em(Calendario.Segunda, 13)), cabo, "gatilho do cabo");
        });
    }
}
