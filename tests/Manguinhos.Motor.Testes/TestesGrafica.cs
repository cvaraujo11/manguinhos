using System.Text.Json.Nodes;
using Manguinhos.Motor;
using static Manguinhos.Motor.MaquinaId;

/// <summary>Testes da gráfica do bairro (Grafica.cs, TerminalGrafica.cs, M2b). Registrados pelo Program.cs no mesmo executor.</summary>
static class TestesGrafica
{
    static void Igual<T>(T esperado, T obtido, string? msg = null)
    {
        if (!EqualityComparer<T>.Default.Equals(esperado, obtido))
            throw new Exception($"{msg ?? "valor"}: esperado <{esperado}>, obtido <{obtido}>");
    }

    static void Verdade(bool cond, string msg) { if (!cond) throw new Exception(msg); }

    static Mundo A(Mundo m, Acao a) => Homelab.Aplicar(m, a).Mundo;
    static Resultado R(Mundo m, Acao a) => Homelab.Aplicar(m, a);
    static Mundo Cmd(Mundo m, MaquinaId maq, string t) => A(m, new Acao.Comando(maq, t));
    static Resultado RCmd(Mundo m, MaquinaId maq, string t) => R(m, new Acao.Comando(maq, t));

    const string Teste = "lp " + GraficaBairro.PaginaTeste;

    /// <summary>Rotina só com os chamados pedidos, tutorial concluído às 08:00 e o dia andado até todos chegarem.</summary>
    static Rotina RotinaCom(Mundo m, params string[] ids) =>
        Rotina.Nova(AgendaHomelab.Itens.Where(i => ids.Contains(i.Id)), m).ConcluirTutorial(m).Avancar(7 * 60, m);

    /// <summary>Mundo na gráfica com as falhas dos chamados pedidos já aplicadas.</summary>
    static Mundo NaGrafica(params string[] ids)
    {
        var m = Homelab.CriarMundo() with { Local = Local.Grafica };
        return GraficaBairro.Sincronizar(m, RotinaCom(m, ids));
    }

    static Mundo PortalComprovado()
    {
        var m = Homelab.CriarMundo();
        m = A(m, new Acao.Editar(Servidor, "/etc/portal.conf", "root=/srv/portal\n"));
        m = A(m, new Acao.Servico("start"));
        return Cmd(m, Pc, "curl http://portal.lab");
    }

    static Mundo FilaConsertada(Mundo m)
    {
        m = A(m, new Acao.DesatolarImpressora());
        var travado = m.Grafica.Fila.First(t => t.Travado).Id;
        return Cmd(m, PcGrafica, $"cancel {travado}");
    }

    public static void Registrar(Action<string, Action> teste)
    {
        teste("multifuncional: somente saída física conta, inclusive teste retido e painel", () =>
        {
            var m = NaGrafica(GraficaBairro.ChamadoFila);
            m = A(m, new Acao.PaginaConfiguracao());
            m = Cmd(m, PcGrafica, Teste);
            Igual(0L, m.Grafica.FolhasEmitidas);
            var quantidade = m.Grafica.Fila.Count - 1;
            m = FilaConsertada(m);
            Igual((long)quantidade, m.Grafica.FolhasEmitidas);
            m = A(m, new Acao.PaginaConfiguracao());
            m = Cmd(m, PcGrafica, Teste);
            Igual(quantidade + 2L, m.Grafica.FolhasEmitidas);
            var save = Save.Serializar(EstadoJogo.Novo() with { Mundo = m });
            Igual(0L, Save.Restaurar(save).Estado!.Mundo.Grafica.FolhasEmitidas);
        });

        teste("orientação: fixação explícita, troca, save e vencimento", () =>
        {
            var m = Homelab.CriarMundo();
            var r = RotinaCom(m, AgendaHomelab.ChamadoPortal, GraficaBairro.ChamadoImpressora);
            var portal = AgendaHomelab.ChamadoPortal;
            var imp = GraficaBairro.ChamadoImpressora;
            Igual(r, r.Fixar(portal));
            r = r.Aceitar(imp).Rotina.Aceitar(portal).Rotina;
            Igual(imp, r.ChamadoFixado);
            Igual(1, r.Acompanhamento(m)!.Passo);
            Igual(2, r.Acompanhamento(m with { Local = Local.Grafica })!.Passo);
            var e = EstadoJogo.Novo() with { Rotina = r };
            var trocado = e with { Rotina = r.Fixar(portal) };
            Verdade(Save.PontoSeguro(e, trocado), "fixação não gera ponto seguro");
            Igual(portal, Save.Restaurar(Save.Serializar(trocado)).Estado!.Rotina.ChamadoFixado);
            Verdade(r.Fixar(null).Acompanhamento(m) is null, "não desafixou");
            var prazo = r.Chamados.Single(c => c.Id == imp).Prazo;
            r = r.Avancar(prazo - r.Minuto, m);
            Igual("Último minuto", r.Acompanhamento(m)!.Tempo);
            Verdade(r.Avancar(1, m).ChamadoFixado is null, "vencido ficou fixado");
        });

        teste("orientação: portal usa evidência atual e some ao comprovar", () =>
        {
            var m = Cmd(Cmd(PortalComprovado(), Servidor, "sha256sum /srv/portal/index.html"), Pc, "curl https://portal.lab");
            var id = AgendaHomelab.ChamadoPortal;
            var r = RotinaCom(m, id).Aceitar(id).Rotina;
            Igual(3, r.Acompanhamento(m)!.Passo);
            var antigo = m with { Geracao = m.Geracao + 1 };
            Igual(2, r.Acompanhamento(antigo)!.Passo);
            Igual(id, r.Concluir(id, antigo).Rotina.ChamadoFixado);
            Verdade(r.Concluir(id, m).Rotina.ChamadoFixado is null, "resolvido ficou fixado");
        });

        teste("orientação: todos os requisitos, local fechado e acesso remoto", () =>
        {
            var m = Homelab.CriarMundo();
            var r = RotinaCom(m, GraficaBairro.ChamadoImpressora);
            var x = r.Chamados.Single();
            foreach (var req in Enum.GetValues<Requisito>())
            {
                var c = x with { Requisito = req };
                var destino = Orientacao.Criar(c, r, m).Destino;
                var guia = Orientacao.Criar(c, r, m with { Local = destino });
                Verdade(guia.NoLocal && guia.Instrucao.Length > 0, req.ToString());
                Verdade(JornadaDemo.AlvoDoChamado(guia, m with { Local = destino }) is not null, "sem alvo para " + req);
                Verdade(JornadaDemo.AlvoDoChamado(guia with { Pronto = true }, m) is null, "marcador após a comprovação");
                Verdade(JornadaDemo.AlvoDoChamado(guia with { NoLocal = false }, m) is null, "marcador em outro lugar");
            }
            var domingo = r with { Minuto = Calendario.MinutoDe(2, 10) };
            Igual(domingo.MotivoFechado(Local.Grafica), Orientacao.Criar(x, domingo, m).Instrucao);
            var remoto = m with { Grafica = m.Grafica with { AcessoRemoto = true, PapelAtolado = true } };
            Verdade(Orientacao.Criar(x, r, remoto).NoLocal, "ignorou o acesso remoto");
            Verdade(!Orientacao.Criar(x with { Requisito = Requisito.FilaLiberada }, r, remoto).NoLocal, "papel atolado exige visita");
        });

        // ---------- Máquinas e alcance ----------

        teste("gráfica: três máquinas com nome e IP próprios, e a estação de casa continua com as três de casa", () =>
        {
            Igual(3, GraficaBairro.Maquinas.Length);
            Igual("192.168.0.10", Homelab.DaMaquina(PcGrafica).Ip);
            Igual("192.168.0.30", Homelab.DaMaquina(ImpressoraGrafica).Ip);
            Igual("192.168.0.1", Homelab.DaMaquina(RoteadorGrafica).Ip);
            Verdade(Homelab.Maquinas.All(x => !GraficaBairro.EhDaGrafica(x.Id)), "máquina da gráfica no seletor de casa");
            Verdade(Homelab.CriarMundo().ArquivosDe(PcGrafica).Contains(GraficaBairro.Printers), "printers.conf ausente");
        });

        teste("gráfica: de casa, comando, edição e ações físicas na gráfica são recusados", () =>
        {
            var m = Homelab.CriarMundo();
            var r = RCmd(m, PcGrafica, "lpstat -p");
            Verdade(!r.Aceita && r.Saida.Contains("na gráfica"), r.Saida);
            Verdade(!R(m, new Acao.Editar(PcGrafica, GraficaBairro.Printers, "x")).Aceita, "edição de casa aceita");
            var d = R(m, new Acao.DesatolarImpressora());
            Verdade(!d.Aceita && d.Saida.Contains("com a mão"), d.Saida);
            Verdade(!R(m, new Acao.PaginaConfiguracao()).Aceita, "painel de casa aceito");
            Verdade(!R(m, new Acao.ReiniciarRoteadorGrafica()).Aceita, "tomada de casa aceita");
            Igual(m, r.Mundo with { Historico = m.Historico }, "recusa mudou o mundo");
        });

        teste("gráfica: a multifuncional não tem terminal", () =>
        {
            var r = RCmd(NaGrafica(), ImpressoraGrafica, "ls");
            Verdade(!r.Aceita && r.Saida.Contains("painel"), r.Saida);
        });

        // ---------- Agenda ----------

        teste("gráfica: chamados só chegam depois do tutorial, ao longo do dia", () =>
        {
            var m = Homelab.CriarMundo();
            var r = Rotina.Nova(AgendaHomelab.Itens, m).Avancar(10 * 60, m);
            Verdade(!r.Chamados.Any(c => GraficaBairro.EhChamado(c.Id)), "chamado da gráfica antes do tutorial");
            r = r.ConcluirTutorial(m);
            Igual(18 * 60, r.FimTutorial, "fim do tutorial");
            Verdade(!r.Chamados.Any(c => c.Id == GraficaBairro.ChamadoImpressora), "chegou na hora do fim do tutorial");
            r = r.Avancar(20, m);
            Verdade(r.Chamados.Any(c => c.Id == GraficaBairro.ChamadoImpressora), "impressora não chegou com +20 min");
            Verdade(!r.Chamados.Any(c => c.Id == GraficaBairro.ChamadoFila), "fila chegou cedo");
            r = r.Avancar(100, m);
            Verdade(r.Chamados.Any(c => c.Id == GraficaBairro.ChamadoFila), "fila não chegou com +2 h");
            r = r.Avancar(6 * 60, m);
            Igual(4, r.Chamados.Count(c => GraficaBairro.EhChamado(c.Id)), "chamados da gráfica no dia");
        });

        teste("gráfica: o fim do tutorial é marcado uma vez só", () =>
        {
            var m = Homelab.CriarMundo();
            var r = Rotina.Nova(AgendaHomelab.Itens, m).ConcluirTutorial(m).Avancar(30, m);
            Igual(Rotina.Inicio, r.ConcluirTutorial(m).FimTutorial);
        });

        teste("gráfica: a falha de cada chamado entra uma vez, quando ele chega, sem mexer na geração de casa", () =>
        {
            var m = Homelab.CriarMundo();
            var rotina = Rotina.Nova(AgendaHomelab.Itens, m).ConcluirTutorial(m);
            Igual(m, GraficaBairro.Sincronizar(m, rotina), "falha antes do chamado");
            rotina = rotina.Avancar(30, m);
            var m1 = GraficaBairro.Sincronizar(m, rotina);
            Igual(GraficaBairro.IpImpressoraNovo, m1.Grafica.IpImpressora, "IP novo da impressora");
            Igual(m.Geracao, m1.Geracao, "geração de casa");
            Igual(m.Grafica.Geracao + 1, m1.Grafica.Geracao, "geração da gráfica");
            Igual(m1, GraficaBairro.Sincronizar(m1, rotina), "falha aplicada duas vezes");
        });

        // ---------- Chamado 1: impressora fora da rede ----------

        teste("chamado impressora: a fila aponta para o IP antigo; corrigir o DeviceURI e imprimir pelo PC comprova", () =>
        {
            var m = NaGrafica(GraficaBairro.ChamadoImpressora);
            Verdade(RCmd(m, PcGrafica, "lpstat -p").Saida.Contains("192.168.0.30"), "lpstat não mostra o destino");
            Verdade(RCmd(m, RoteadorGrafica, "cat " + GraficaBairro.Leases).Saida.Contains("192.168.0.57"), "leases sem o IP novo");
            var falhou = RCmd(m, PcGrafica, Teste);
            Verdade(!falhou.Aceita, "página de teste saiu com a fila errada");
            Igual(RecusaGrafica.NaoSaiu, GraficaBairro.Recusar(Requisito.ImpressaoPeloPc, falhou.Mundo));
            var conf = m.Ler(PcGrafica, GraficaBairro.Printers)!.Replace("192.168.0.30", "192.168.0.57");
            m = A(m, new Acao.Editar(PcGrafica, GraficaBairro.Printers, conf));
            Verdade(m.Grafica.Impressos.Contains(GraficaBairro.PedidoOrcamento), "orçamento parado na fila");
            m = Cmd(m, PcGrafica, Teste);
            Verdade(!Rotina.Atende(Requisito.ImpressaoPeloPc, m), "impressão sem ACL");
            m = Cmd(m, PcGrafica, "lpadmin -p multifuncional -u allow:balcao");
            Verdade(!Rotina.Atende(Requisito.ImpressaoPeloPc, m), "teste anterior à ACL");
            Verdade(Rotina.Atende(Requisito.ImpressaoPeloPc, Cmd(m, PcGrafica, Teste)), "impressão restrita não comprovou");
        });

        teste("chamado impressora: página de configuração pelo painel é falso sucesso, e a Cobra explica", () =>
        {
            var m = NaGrafica(GraficaBairro.ChamadoImpressora);
            m = Cmd(m, PcGrafica, "lpadmin -p multifuncional -u allow:balcao");
            var painel = R(m, new Acao.PaginaConfiguracao());
            Verdade(painel.Aceita && painel.Saida.Contains("192.168.0.57"), painel.Saida);
            Igual(RecusaGrafica.PeloPainel, GraficaBairro.Recusar(Requisito.ImpressaoPeloPc, painel.Mundo));
            Igual(painel.Mundo.Geracao, m.Geracao, "teste mudou a geração");
            var c = R(painel.Mundo, new Acao.ComentarRecusa(Requisito.ImpressaoPeloPc));
            Verdade(c.Mundo.Cobra.Historico.Last().Texto.Contains("própria multifuncional"), c.Saida);
            Igual(1, R(c.Mundo, new Acao.ComentarRecusa(Requisito.ImpressaoPeloPc)).Mundo.Cobra.Historico.Count, "comentário repetido");
        });

        teste("chamado impressora: mudança na gráfica depois do teste deixa a evidência antiga", () =>
        {
            var m = NaGrafica();
            m = Cmd(m, PcGrafica, "lpadmin -p multifuncional -u allow:balcao");
            m = Cmd(m, PcGrafica, Teste);
            Verdade(GraficaBairro.Atende(Requisito.ImpressaoPeloPc, m), "teste não valeu");
            m = Cmd(m, PcGrafica, "rm -r " + GraficaBairro.Downloads);
            Igual(RecusaGrafica.Antiga, GraficaBairro.Recusar(Requisito.ImpressaoPeloPc, m));
        });

        teste("folha na bandeja: só existe se saiu, mostra o endereço e fica antiga depois de mudar a gráfica", () =>
        {
            var m = NaGrafica();
            Igual(null, GraficaBairro.Folha(m), "folha sem impressão");
            m = A(m, new Acao.PaginaConfiguracao());
            var folha = GraficaBairro.Folha(m);
            Verdade(folha is { Atual: true } && folha.Texto.Contains(m.Grafica.IpImpressora), $"folha atual: {folha}");
            m = A(m, new Acao.ReiniciarRoteadorGrafica());
            folha = GraficaBairro.Folha(m);
            Verdade(folha is { Atual: false } && folha.Texto.Contains("antes da última mudança"), $"folha antiga: {folha}");
            m = Cmd(m, PcGrafica, Teste);
            Verdade(GraficaBairro.Folha(m) is { Atual: true } f && f.Texto.Contains("PC do balcão"), "página de teste da fila");
            var atolada = A(NaGrafica(GraficaBairro.ChamadoFila), new Acao.PaginaConfiguracao());
            Igual(null, GraficaBairro.Folha(atolada), "folha com papel atolado");
        });

        // ---------- Chamado 2: fila travada, presencial ----------

        teste("chamado fila: é presencial; desatolar, cancelar só o travado e imprimir pelo PC comprova", () =>
        {
            var m = NaGrafica(GraficaBairro.ChamadoFila);
            Verdade(RCmd(m, PcGrafica, "lpstat -p").Saida.Contains("papel atolado"), "lpstat sem atolamento");
            Verdade(!R(m with { Local = Local.Quarto }, new Acao.DesatolarImpressora()).Aceita, "desatolou de casa");
            m = A(m, new Acao.DesatolarImpressora());
            Igual(false, m.Grafica.PapelAtolado);
            Verdade(RCmd(m, PcGrafica, "lpstat -p").Saida.Contains("deu erro"), "lpstat sem o trabalho travado");
            m = FilaConsertada(m);
            Verdade(GraficaBairro.PedidosDaFila.All(m.Grafica.Impressos.Contains), "pedidos não saíram");
            m = Cmd(m, PcGrafica, Teste);
            Verdade(GraficaBairro.Atende(Requisito.FilaLiberada, m), "fila liberada não comprovou");
        });

        teste("chamado fila: recusa cancelamento em massa e preserva o trabalho isolado", () =>
        {
            var m = NaGrafica(GraficaBairro.ChamadoFila);
            var todos = RCmd(m, PcGrafica, "cancel -a");
            Verdade(!todos.Aceita && todos.Mundo.Grafica.Fila == m.Grafica.Fila, "apagou pedidos");
            var isolado = FilaConsertada(m);
            Verdade(isolado.Seguranca.Isolado?.Arquivo == GraficaBairro.CartaoCouche, "perdeu o artefato");
            Verdade(Rotina.Atende(Requisito.FilaLiberada, Cmd(isolado, PcGrafica, Teste)), "pedidos não preservados");
        });

        teste("chamado fila: reimprimir o cartão no couché atola de novo", () =>
        {
            var m = FilaConsertada(NaGrafica(GraficaBairro.ChamadoFila));
            m = Cmd(m, PcGrafica, "lp " + GraficaBairro.CartaoCouche);
            Igual(true, m.Grafica.PapelAtolado);
            Verdade(GraficaBairro.Problemas(m).Contains(ProblemaGrafica.FilaParada), "fila não parou");
        });

        // ---------- Chamado 3: disco cheio ----------

        teste("chamado disco: df do pendrive é falso sucesso; limpar Downloads e conferir o / comprova", () =>
        {
            var m = NaGrafica(GraficaBairro.ChamadoDisco);
            m = Cmd(m, PcGrafica, "du -sh /home/balcao/*");
            m = Cmd(m, PcGrafica, "df -h " + GraficaBairro.Pendrive);
            Igual(RecusaGrafica.OutroDisco, GraficaBairro.Recusar(Requisito.EspacoLivre, m));
            Verdade(R(m, new Acao.ComentarRecusa(Requisito.EspacoLivre)).Saida.Contains("pendrive do cliente"), "comentário da Cobra");
            m = Cmd(m, PcGrafica, "df -h");
            Igual(RecusaGrafica.DiscoCheio, GraficaBairro.Recusar(Requisito.EspacoLivre, m));
            Verdade(!RCmd(m, PcGrafica, "rm -r " + GraficaBairro.Pedidos).Aceita, "apagou os pedidos");
            Verdade(RCmd(m, PcGrafica, "du -sh /home/balcao/*").Saida.Contains("16G"), "du sem Downloads");
            m = Cmd(m, PcGrafica, "rm -r " + GraficaBairro.Downloads);
            Verdade(!Rotina.Atende(Requisito.EspacoLivre, Cmd(m, PcGrafica, "df -h")), "limpeza parcial");
            m = Cmd(m, PcGrafica, "gio trash --empty");
            Igual(0, m.ArquivosDe(PcGrafica).Count(a => a.StartsWith(GraficaBairro.Downloads)), "arquivos de Downloads");
            m = Cmd(m, PcGrafica, "df -h");
            Verdade(Rotina.Atende(Requisito.EspacoLivre, m), "espaço livre não comprovou");
        });

        teste("chamado disco: só esvaziar a Lixeira não basta", () =>
        {
            var m = NaGrafica(GraficaBairro.ChamadoDisco);
            m = Cmd(m, PcGrafica, "du -sh /home/balcao/*");
            m = Cmd(m, PcGrafica, "gio trash --empty");
            m = Cmd(m, PcGrafica, "df -h");
            Igual(RecusaGrafica.DiscoCheio, GraficaBairro.Recusar(Requisito.EspacoLivre, m));
        });

        // ---------- Chamado 4: internet ----------

        teste("chamado internet: ping no roteador é falso sucesso; reiniciar o roteador e pingar fora comprova", () =>
        {
            var m = NaGrafica(GraficaBairro.ChamadoInternet);
            Verdade(!RCmd(m, RoteadorGrafica, "reboot").Aceita, "reinício antes do log");
            m = Cmd(m, RoteadorGrafica, "logread");
            m = Cmd(m, PcGrafica, "ping 192.168.0.1");
            Igual(true, m.Grafica.UltimoPing!.Respondeu);
            Igual(RecusaGrafica.SoRedeLocal, GraficaBairro.Recusar(Requisito.InternetNoBalcao, m));
            Verdade(R(m, new Acao.ComentarRecusa(Requisito.InternetNoBalcao)).Saida.Contains("do roteador para fora"), "comentário da Cobra");
            m = Cmd(m, PcGrafica, "ping 8.8.8.8");
            Igual(RecusaGrafica.SemInternet, GraficaBairro.Recusar(Requisito.InternetNoBalcao, m));
            Verdade(RCmd(m, RoteadorGrafica, "logread").Saida.Contains("table full"), "log sem conntrack");
            m = A(m, new Acao.ReiniciarRoteadorGrafica());
            m = Cmd(m, PcGrafica, "ping 8.8.8.8");
            Verdade(GraficaBairro.Atende(Requisito.InternetNoBalcao, m), "internet não comprovou");
        });

        teste("chamado internet: reboot pelo terminal do roteador também conserta; ping a partir do roteador não vale", () =>
        {
            var m = NaGrafica(GraficaBairro.ChamadoInternet);
            Verdade(!RCmd(m, RoteadorGrafica, "reboot").Aceita, "reinício antes do log");
            m = Cmd(m, RoteadorGrafica, "logread");
            m = Cmd(m, RoteadorGrafica, "reboot");
            Igual(false, m.Grafica.RoteadorTravado);
            m = Cmd(m, RoteadorGrafica, "ping 8.8.8.8");
            Igual(RecusaGrafica.OutraMaquina, GraficaBairro.Recusar(Requisito.InternetNoBalcao, m));
        });

        // ---------- Gerações separadas (decisão do Claudio, 17/10/2026) ----------

        teste("gerações: comprovar o portal, consertar a impressora, e o portal continua comprovado", () =>
        {
            var m = PortalComprovado();
            Verdade(Homelab.EvidenciaAtual(m), "portal não comprovado");
            m = GraficaBairro.Sincronizar(m with { Local = Local.Grafica }, RotinaCom(m, GraficaBairro.ChamadoImpressora));
            m = A(m, new Acao.Editar(PcGrafica, GraficaBairro.Printers, m.Ler(PcGrafica, GraficaBairro.Printers)!.Replace("192.168.0.30", "192.168.0.57")));
            m = Cmd(m, PcGrafica, "lpadmin -p multifuncional -u allow:balcao");
            m = Cmd(m, PcGrafica, Teste);
            Verdade(GraficaBairro.Atende(Requisito.ImpressaoPeloPc, m), "impressora não comprovou");
            Verdade(Homelab.EvidenciaAtual(m), "consertar a impressora invalidou o portal");
        });

        teste("gerações: mexer em casa não invalida evidência da gráfica, nem reabre o homelab", () =>
        {
            var m = NaGrafica(GraficaBairro.ChamadoInternet);
            m = Cmd(Cmd(m, RoteadorGrafica, "logread"), RoteadorGrafica, "reboot");
            m = Cmd(m, PcGrafica, "ping 8.8.8.8");
            m = A(m with { Local = Local.Quarto }, new Acao.Cabo(false));
            Verdade(GraficaBairro.Atende(Requisito.InternetNoBalcao, m), "mudança em casa invalidou a gráfica");
            var concluido = PortalComprovado() with { Etapa = Etapa.Concluido, Local = Local.Grafica };
            Igual(Etapa.Concluido, Cmd(concluido, PcGrafica, "rm -r " + GraficaBairro.Downloads).Etapa, "gráfica reabriu o homelab");
        });

        // ---------- Rotina e Cobra ----------

        teste("gráfica: o chamado fecha com evidência atual e recusa com o motivo da gráfica sem ela", () =>
        {
            var m = NaGrafica(GraficaBairro.ChamadoInternet);
            Verdade(!RCmd(m, RoteadorGrafica, "reboot").Aceita, "reinício antes do log");
            m = Cmd(m, RoteadorGrafica, "logread");
            var rotina = RotinaCom(m, GraficaBairro.ChamadoInternet).Aceitar(GraficaBairro.ChamadoInternet).Rotina;
            var recusa = rotina.Concluir(GraficaBairro.ChamadoInternet, Cmd(m, PcGrafica, "ping 192.168.0.1"));
            Verdade(!recusa.Aceita && recusa.Saida.Contains("rede da gráfica"), recusa.Saida);
            m = Cmd(A(m, new Acao.ReiniciarRoteadorGrafica()), PcGrafica, "ping 8.8.8.8");
            Igual(EstadoChamado.Resolvido, rotina.Concluir(GraficaBairro.ChamadoInternet, m).Rotina.Chamados.Single().Estado);
        });

        teste("gráfica: com o requisito atendido, a Cobra não tem recusa para comentar", () =>
        {
            var m = Cmd(Cmd(NaGrafica(), PcGrafica, "lpadmin -p multifuncional -u allow:balcao"), PcGrafica, Teste);
            var r = R(m, new Acao.ComentarRecusa(Requisito.ImpressaoPeloPc));
            Verdade(!r.Aceita && r.Mundo.Cobra.Historico.Count == 0, r.Saida);
        });

        teste("gráfica: na gráfica, a Cobra dá dicas do primeiro problema ativo, sem mudar geração", () =>
        {
            var m = NaGrafica(GraficaBairro.ChamadoDisco, GraficaBairro.ChamadoInternet);
            Verdade(Cobra.DicaAtual(m).Contains("df -h"), Cobra.DicaAtual(m));
            var r = R(m, new Acao.PedirDicaCobra(CanalCobra.Celular));
            Igual(m.Grafica.Geracao, r.Mundo.Grafica.Geracao);
            Verdade(Cobra.DicaAtual(r.Mundo).StartsWith("Interprete"), "dica não avançou");
            Verdade(Cobra.DicaAtual(m with { Local = Local.Quarto }).Contains("portal"), "em casa, dica da gráfica");
        });

        // ---------- Acesso remoto (aprovado pelo Claudio, 17/10/2026) ----------

        teste("remoto: só se instala na gráfica, depois que a fila voltou a andar sem perder pedido", () =>
        {
            var m = NaGrafica(GraficaBairro.ChamadoFila);
            Verdade(!R(m, new Acao.InstalarAcessoRemoto()).Aceita, "instalou com a fila parada");
            m = FilaConsertada(m);
            Verdade(!R(m with { Local = Local.Quarto }, new Acao.InstalarAcessoRemoto()).Aceita, "instalou de casa");
            var r = R(m, new Acao.InstalarAcessoRemoto());
            Verdade(r.Aceita && r.Mundo.Grafica.AcessoRemoto, r.Saida);
            Igual(m.Grafica.Geracao, r.Mundo.Grafica.Geracao, "instalar mudou a geração");
        });

        teste("remoto: de casa, comandos no PC do balcão valem e ficam registrados; papel atolado continua presencial", () =>
        {
            var m = A(FilaConsertada(NaGrafica(GraficaBairro.ChamadoFila)), new Acao.InstalarAcessoRemoto());
            m = GraficaBairro.Sincronizar(m, RotinaCom(m, GraficaBairro.ChamadoFila, GraficaBairro.ChamadoDisco)) with { Local = Local.Quarto };
            m = Cmd(m, PcGrafica, "du -sh /home/balcao/*");
            m = Cmd(m, PcGrafica, "rm -r " + GraficaBairro.Downloads);
            m = Cmd(m, PcGrafica, "gio trash --empty");
            m = Cmd(m, PcGrafica, "df -h");
            Verdade(Rotina.Atende(Requisito.EspacoLivre, m), "remoto não comprovou");
            Verdade(m.Ler(PcGrafica, GraficaBairro.LogRemoto)!.Contains("df -h"), "sessão remota sem registro");
            m = Cmd(m with { Local = Local.Grafica }, PcGrafica, "lp " + GraficaBairro.CartaoCouche) with { Local = Local.Quarto };
            Verdade(!R(m, new Acao.DesatolarImpressora()).Aceita, "desatolou remoto");
        });

        teste("remoto: sem internet na gráfica ou em casa, não conecta; revogado, volta a exigir ir lá", () =>
        {
            var m = A(FilaConsertada(NaGrafica(GraficaBairro.ChamadoFila)), new Acao.InstalarAcessoRemoto());
            var travado = GraficaBairro.Sincronizar(m, RotinaCom(m, GraficaBairro.ChamadoFila, GraficaBairro.ChamadoInternet)) with { Local = Local.Quarto };
            Verdade(RCmd(travado, PcGrafica, "df -h").Saida.Contains("sem conexão"), "remoto com a gráfica sem internet");
            var casa = m with { Local = Local.Quarto, RoteadorLigado = false };
            Verdade(!RCmd(casa, PcGrafica, "df -h").Aceita, "remoto com o roteador de casa desligado");
            var revogado = A(m with { Local = Local.Quarto }, new Acao.RevogarAcessoRemoto());
            Verdade(RCmd(revogado, PcGrafica, "df -h").Saida.Contains("só se mexe lá"), "revogado ainda conecta");
        });

        // ---------- Save ----------

        teste("save gráfica: ida e volta guarda a gráfica, a geração dela, o acesso remoto e o fim do tutorial", () =>
        {
            var m = A(FilaConsertada(NaGrafica(GraficaBairro.ChamadoFila)), new Acao.InstalarAcessoRemoto());
            m = GraficaBairro.Sincronizar(m, RotinaCom(m, GraficaBairro.ChamadoFila, GraficaBairro.ChamadoImpressora));
            m = Cmd(m, PcGrafica, "ping 192.168.0.1");
            Verdade(m.Grafica.AcessoRemoto && m.Grafica.Fila.Count > 0, "estado de partida");
            var e = new EstadoJogo(m, RotinaCom(m, GraficaBairro.ChamadoFila, GraficaBairro.ChamadoImpressora), PrimeirosPassos.Novo(m).Pular());
            var texto = Save.Serializar(e);
            var l = Save.Restaurar(texto);
            Verdade(l.Aceito, l.Mensagem);
            Igual(texto, Save.Serializar(l.Estado!), "texto mudou na ida e volta");
            Igual(m.Grafica.Geracao, l.Estado!.Mundo.Grafica.Geracao);
            Igual(true, l.Estado.Mundo.Grafica.AcessoRemoto);
            Igual(e.Rotina.FimTutorial, l.Estado.Rotina.FimTutorial);
            Igual(m.Grafica.UltimoPing, l.Estado.Mundo.Grafica.UltimoPing);
        });

        teste("save gráfica: save do homelab ganha a agenda e os arquivos da gráfica, e o tutorial feito libera os chamados", () =>
        {
            var novo = EstadoJogo.Novo();
            var e = novo with { PrimeirosPassos = novo.PrimeirosPassos.Pular() };
            var raiz = JsonNode.Parse(Save.Serializar(e))!.AsObject();
            raiz["versaoConteudo"] = "homelab-1";
            var mundo = raiz["mundo"]!.AsObject();
            mundo.Remove("grafica");
            var arquivos = mundo["arquivos"]!.AsObject();
            foreach (var k in arquivos.Select(p => p.Key).Where(k => k.Contains("Grafica:")).ToList()) arquivos.Remove(k);
            var rotina = raiz["rotina"]!.AsObject();
            rotina.Remove("fimTutorial");
            var agenda = rotina["agenda"]!.AsArray();
            foreach (var item in agenda.Where(i => GraficaBairro.EhChamado(i!["id"]!.GetValue<string>())).ToList()) agenda.Remove(item);

            var l = Save.Restaurar(raiz.ToJsonString());
            Verdade(l.Aceito, l.Mensagem);
            var s = l.Estado!;
            Igual(AgendaHomelab.Itens.Count, s.Rotina.Agenda.Count, "agenda migrada");
            Igual(Rotina.Inicio, s.Rotina.FimTutorial, "fim do tutorial");
            Verdade(s.Mundo.ArquivosDe(PcGrafica).Contains(GraficaBairro.Printers), "arquivos da gráfica");
            Igual(1L, s.Mundo.Grafica.Geracao, "geração da gráfica");
            var depois = s.Rotina.Avancar(30, s.Mundo);
            Verdade(depois.Chamados.Any(c => c.Id == GraficaBairro.ChamadoImpressora), "chamado não chegou depois da migração");
        });

        teste("save gráfica: evidência da gráfica de geração futura é recusada", () =>
        {
            var m = Cmd(NaGrafica(), PcGrafica, Teste);
            m = m with { Grafica = m.Grafica with { UltimaImpressao = m.Grafica.UltimaImpressao! with { Geracao = m.Grafica.Geracao + 3 } } };
            var l = Save.Restaurar(Save.Serializar(new EstadoJogo(m, new Rotina(), PrimeirosPassos.Novo(m))));
            Verdade(!l.Aceito && l.Mensagem.Contains("gráfica"), l.Mensagem);
        });

        teste("save gráfica: falha nova na gráfica é ponto seguro", () =>
        {
            var m = Homelab.CriarMundo();
            var r = RotinaCom(m, GraficaBairro.ChamadoInternet);
            var antes = new EstadoJogo(m, r, PrimeirosPassos.Novo(m));
            Verdade(Save.PontoSeguro(antes, antes with { Mundo = GraficaBairro.Sincronizar(m, r) }), "falha nova não grava");
        });
    }
}
