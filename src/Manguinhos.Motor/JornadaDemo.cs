namespace Manguinhos.Motor;

public enum AlvoGuia { Computador, Roteador, Cama, Simulado, Impressora, Pc05, Pc07, Wifi, Tela }

/// <summary>O objetivo da história independe do chamado escolhido. Não grava uma segunda progressão.</summary>
public sealed record JornadaDemo(string Titulo, string Instrucao, Local? Destino = null, AlvoGuia? Alvo = null)
{
    public static JornadaDemo? Atual(Rotina r, Mundo m, PrimeirosPassos passos)
    {
        if (r.FimDaDemo) return null;
        if (!passos.Concluido)
        {
            var texto = PrimeirosPassos.TextoDe(passos.Atual);
            AlvoGuia? alvo = passos.Atual switch
            {
                Passo.Computador or Passo.Diagnosticar or Passo.Comprovar => AlvoGuia.Computador,
                Passo.Cabo => AlvoGuia.Roteador,
                _ => null,
            };
            return new(texto.Titulo, texto.Instrucao, alvo is null ? null : Local.Quarto, alvo);
        }

        var hora = Calendario.HoraDoDia(r.Minuto);
        if (r.PodeEncerrar() || hora is >= Calendario.HoraDeDormir or < 5 * 60)
        {
            var instrucao = m.Local != Local.Quarto ? "Volte para casa pelo Mapa do celular."
                : r.PodeEncerrar() ? "Use E na cama para encerrar a demo e ver seu balanço."
                : "Confira os prazos e use E na cama para acordar às 6h30.";
            return new(r.PodeEncerrar() ? "Balanço dos três dias" : "Uma noite de descanso", instrucao, Local.Quarto, AlvoGuia.Cama);
        }

        if (r.Dia == Calendario.Segunda)
        {
            if (!r.SimuladoFeito && !r.SimuladoPerdido)
            {
                var instrucao = hora < 7 * 60 ? "O colégio abre às 7h. Você pode esperar pelo menu de pausa."
                    : m.Local == Local.Colegio ? "Use E no aviso da sala 204 perto da porta. Entrada até 8h15."
                    : "Vá ao Colégio Imperial pelo Mapa. Entrada até 8h15.";
                return new("Simulado das 8h", instrucao, Local.Colegio, AlvoGuia.Simulado);
            }
            var titulo = r.SimuladoFeito ? "Simulado concluído" : "O portão fechou";
            if (hora < 13 * 60)
                return new(titulo, "Os chamados do laboratório começam às 13h no Colégio Imperial.", Local.Colegio);
            if (m.Local != Local.Colegio)
                return new(titulo, "Visite o laboratório pelo Mapa para atender o colégio ou volte para casa às 18h.", Local.Colegio);
            return new("Laboratório do colégio", r.Chamados.Any(c => c.Pendente && Rotina.EhDoLaboratorio(c.Requisito))
                ? "Abra Chamados com J e escolha um atendimento do laboratório."
                : "Confira o correio no celular. A partir das 18h, durma em casa para ver seu balanço.");
        }

        if (r.Dia == Calendario.Domingo && r.Chamados.Any(c => c.Pendente && Rotina.EhDoServidor(c.Requisito)))
            return new("Servidor de casa", "Abra Chamados com J e confira os pedidos para o servidor.", Local.Quarto);

        if (m.Etapa != Etapa.Concluido)
        {
            var titulo = m.Etapa switch
            {
                Etapa.Operacao => "Portal no ar",
                Etapa.Incidente => "Recupere o portal",
                _ => "Seu primeiro portal",
            };
            var instrucao = m.Local != Local.Quarto ? "Volte para casa pelo Mapa para trabalhar no portal."
                : m.Etapa == Etapa.Operacao ? "No computador, abra Objetivos e inicie o incidente quando quiser."
                : Homelab.EvidenciaAtual(m) ? "Na janela Objetivos, escolha Verificar resultado."
                : Homelab.ObjetivoAtual(m);
            return new(titulo, instrucao, Local.Quarto, AlvoGuia.Computador);
        }
        if (Narrativa.OfereceReflexao(m, passos.Resposta))
            return new("Portal recuperado", "Abra o Papo no celular e conte à gráfica o que você aprendeu.");
        return new(r.Dia == Calendario.Sabado ? "Sábado no bairro" : "Amanhã tem simulado",
            r.Chamados.Any(c => c.Pendente) ? "Confira os chamados com J. Você pode dormir a partir das 18h."
            : "Confira seu correio. Para avançar até as 18h, use a pausa.");
    }

    public static AlvoGuia? AlvoDoChamado(Orientacao guia, Mundo m)
    {
        if (!guia.NoLocal || guia.Pronto) return null;
        if (m.Local == Local.Quarto) return AlvoGuia.Computador;
        return guia.Chamado.Requisito switch
        {
            Requisito.FilaLiberada when m.Grafica.PapelAtolado => AlvoGuia.Impressora,
            Requisito.RedeNoPc07 => AlvoGuia.Pc07,
            Requisito.WifiDoLab => AlvoGuia.Wifi,
            Requisito.ProjetorComImagem => AlvoGuia.Tela,
            Requisito.DiscoPc05 => AlvoGuia.Pc05,
            _ => AlvoGuia.Computador,
        };
    }
}
