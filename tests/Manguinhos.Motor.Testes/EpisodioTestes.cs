using Manguinhos.Motor;
using static Manguinhos.Motor.MaquinaId;

/// <summary>
/// Testes do episódio "Um serviço para chamar de seu" de ponta a ponta: implantar, operar, o incidente em
/// portal.lab, a recuperação com evidência atual, a conversa com a gráfica e a reflexão final.
/// </summary>
static class EpisodioTestes
{
    static void Igual<T>(T esperado, T obtido, string? msg = null)
    {
        if (!EqualityComparer<T>.Default.Equals(esperado, obtido))
            throw new Exception($"{msg ?? "valor"}: esperado <{esperado}>, obtido <{obtido}>");
    }

    static void Verdade(bool cond, string msg) { if (!cond) throw new Exception(msg); }

    static Mundo A(Mundo m, Acao a) => Homelab.Aplicar(m, a).Mundo;
    static Mundo Cmd(Mundo m, MaquinaId maq, string t) => A(m, new Acao.Comando(maq, t));
    static Mundo Curl(Mundo m) => Cmd(m, Pc, "curl http://portal.lab");

    static Mundo Implantado()
    {
        var m = A(Homelab.CriarMundo(), new Acao.Editar(Servidor, "/etc/portal.conf", "root=/srv/portal\n"));
        return A(Curl(A(m, new Acao.Servico("start"))), new Acao.Verificar());
    }

    /// <summary>Recuperado pela ferramenta Rede, que reescreve a entrada de portal.lab no /etc/hosts.</summary>
    static Mundo Recuperado() =>
        A(Curl(A(A(Implantado(), new Acao.IniciarIncidente()), new Acao.Dns("192.168.10.20"))), new Acao.Verificar());

    static List<string> Textos(Mundo m, string? resposta = "organizar") =>
        Narrativa.ConversaGrafica(m, resposta).Select(f => f.Texto).ToList();

    public static void Registrar(Action<string, Action> teste)
    {
        teste("episódio: implantar, operar, incidente, recuperar e refletir", () =>
        {
            var m = Implantado();
            Igual(Etapa.Operacao, m.Etapa);
            Verdade(Homelab.Aplicar(m, new Acao.Verificar()).Aceita, "verificar na operação");

            m = A(m, new Acao.IniciarIncidente());
            var falso = Homelab.Aplicar(Curl(m), new Acao.Verificar());
            Verdade(!falso.Aceita, "HTTP 200 da manutenção comprovou a recuperação");
            Igual(Recusa.PaginaErrada, Homelab.Recusar(falso.Mundo));
            Verdade(falso.Mundo.Cobra.Historico.Last().Texto.Contains("HTTP 200"), "Cobra não comentou a página errada");

            m = A(Curl(A(falso.Mundo, new Acao.Dns("192.168.10.20"))), new Acao.Verificar());
            Igual(Etapa.Concluido, m.Etapa);
            var r = Homelab.Aplicar(m, new Acao.Refletir("caminho"));
            Verdade(r.Aceita, r.Saida);
            Igual("caminho", r.Mundo.Reflexao);
            Igual(Narrativa.Reflexoes[0].Retorno, Textos(r.Mundo).Last());
        });

        teste("operação: o incidente só começa por ação explícita, nunca com o tempo", () =>
        {
            var m = Implantado();
            var rotina = Rotina.Nova(AgendaHomelab.Itens, m).Avancar(12 * 60, m);
            Igual(Etapa.Operacao, m.Etapa);
            Verdade(rotina.Chamados.All(c => c.Id != AgendaHomelab.ChamadoIncidente), "chamado do incidente sem incidente");
            // Mexer no ambiente durante a operação não volta a implantação, mas exige novo teste.
            var reiniciado = A(m, new Acao.Servico("restart"));
            Igual(Etapa.Operacao, reiniciado.Etapa);
            Verdade(!Homelab.EvidenciaAtual(reiniciado), "evidência antiga valeu após reiniciar");
        });

        teste("recuperação: remover a entrada pela ferramenta Rede também vale, com teste novo", () =>
        {
            var m = A(Curl(A(Implantado(), new Acao.IniciarIncidente())), new Acao.Dns(null));
            Verdade(!Homelab.Aplicar(m, new Acao.Verificar()).Aceita, "teste anterior à correção comprovou");
            Igual(Etapa.Concluido, A(Curl(m), new Acao.Verificar()).Etapa);
        });

        teste("reflexão só depois da recuperação comprovada com evidência atual", () =>
        {
            foreach (var m in new[] { Homelab.CriarMundo(), Implantado(), A(Implantado(), new Acao.IniciarIncidente()) })
            {
                var r = Homelab.Aplicar(m, new Acao.Refletir("caminho"));
                Verdade(!r.Aceita, $"reflexão aceita na etapa {m.Etapa}");
                Verdade(r.Mundo.Reflexao is null, "reflexão gravada antes da hora");
            }
            Verdade(Homelab.PodeRefletir(Recuperado()), "recuperado não pode refletir");
            var antiga = A(Recuperado(), new Acao.Servico("restart"));
            antiga = antiga with { Etapa = Etapa.Concluido };
            Verdade(!Homelab.PodeRefletir(antiga), "evidência antiga liberou a reflexão");
        });

        teste("reflexão é registrada uma vez; escolha desconhecida é recusada", () =>
        {
            var m = Recuperado();
            var desconhecida = Homelab.Aplicar(m, new Acao.Refletir("inventada"));
            Verdade(!desconhecida.Aceita, "reflexão desconhecida aceita");
            Verdade(desconhecida.Mundo.Reflexao is null, "reflexão desconhecida gravada");
            m = A(m, new Acao.Refletir("registrar"));
            var outra = Homelab.Aplicar(m, new Acao.Refletir("caminho"));
            Verdade(!outra.Aceita, "segunda reflexão aceita");
            Igual("registrar", outra.Mundo.Reflexao);
            Verdade(!Homelab.PodeRefletir(m), "pede reflexão de novo");
        });

        teste("reflexão não avança a geração nem invalida a evidência", () =>
        {
            var m = Recuperado();
            var depois = A(m, new Acao.Refletir("caminho"));
            Igual(m.Geracao, depois.Geracao);
            Verdade(Homelab.EvidenciaAtual(depois), "reflexão invalidou a evidência");
            Igual(Etapa.Concluido, depois.Etapa);
            Igual(m.Arquivos, depois.Arquivos, "arquivos");
        });

        teste("reflexão fica guardada quando o ambiente reabre a recuperação", () =>
        {
            var m = A(Recuperado(), new Acao.Refletir("caminho"));
            m = A(m, new Acao.Servico("restart"));
            Igual(Etapa.Incidente, m.Etapa);
            Igual("caminho", m.Reflexao);
            m = A(Curl(m), new Acao.Verificar());
            Igual(Etapa.Concluido, m.Etapa);
            Verdade(!Homelab.Aplicar(m, new Acao.Refletir("registrar")).Aceita, "trocou a reflexão ao concluir de novo");
        });

        teste("etapa alcançada acompanha o episódio e nunca regride", () =>
        {
            Igual(Etapa.Implantacao, Homelab.CriarMundo().EtapaAlcancada);
            Igual(Etapa.Operacao, Implantado().EtapaAlcancada);
            Igual(Etapa.Incidente, A(Implantado(), new Acao.IniciarIncidente()).EtapaAlcancada);
            var reaberto = A(Recuperado(), new Acao.Roteador(false));
            Igual(Etapa.Incidente, reaberto.Etapa);
            Igual(Etapa.Concluido, reaberto.EtapaAlcancada);
        });

        teste("conversa da gráfica acompanha o episódio e não regride ao reabrir a recuperação", () =>
        {
            var inicio = Textos(Homelab.CriarMundo());
            Igual(3, inicio.Count, "abertura, resposta e retorno");
            Igual(Narrativa.MensagemGrafica, inicio[0]);
            Igual(Narrativa.RespostasGrafica[0].Texto, inicio[1]);
            Igual(Narrativa.GraficaViuPortal, Textos(Implantado()).Last());
            Igual(Narrativa.GraficaIncidente, Textos(A(Implantado(), new Acao.IniciarIncidente())).Last());
            var fim = Textos(Recuperado());
            Igual(Narrativa.GraficaRecuperado, fim.Last());
            Igual(string.Join("\n", fim), string.Join("\n", Textos(A(Recuperado(), new Acao.Servico("restart")))), "conversa mudou ao reabrir");
            var refletido = Narrativa.ConversaGrafica(A(Recuperado(), new Acao.Refletir("registrar")), "organizar");
            Igual(AutorFala.Jogador, refletido[^2].Autor);
            Igual(Narrativa.Reflexoes[1].Texto, refletido[^2].Texto);
        });

        teste("conversa da gráfica sem resposta (tutorial pulado) segue o episódio", () =>
        {
            var m = Recuperado();
            var semResposta = Narrativa.ConversaGrafica(m, null);
            Verdade(semResposta.All(f => f.Autor == AutorFala.Grafica), "fala do jogador sem resposta");
            Igual(4, semResposta.Count, "abertura e três recados");
            Igual(semResposta.Count, Narrativa.ConversaGrafica(m, "inventada").Count, "resposta desconhecida entrou");
        });
    }
}
