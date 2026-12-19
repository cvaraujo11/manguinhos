using System.Text.Json.Nodes;
using Manguinhos.Motor;
using static Manguinhos.Motor.MaquinaId;

/// <summary>Testes do save (Save.cs). Registrados pelo Program.cs no mesmo executor.</summary>
static class TestesSave
{
    static void Igual<T>(T esperado, T obtido, string? msg = null)
    {
        if (!EqualityComparer<T>.Default.Equals(esperado, obtido))
            throw new Exception($"{msg ?? "valor"}: esperado <{esperado}>, obtido <{obtido}>");
    }

    static void Verdade(bool cond, string msg) { if (!cond) throw new Exception(msg); }

    static Mundo A(Mundo m, Acao a) => Homelab.Aplicar(m, a).Mundo;

    static EstadoJogo Ida(EstadoJogo e)
    {
        var l = Save.Restaurar(Save.Serializar(e));
        Verdade(l.Aceito, l.Mensagem);
        return l.Estado!;
    }

    /// <summary>Um jogo no meio do episódio: tutorial feito, portal implantado, incidente aberto, Cobra e rotina com histórico.</summary>
    static EstadoJogo MeioDoJogo()
    {
        var e = EstadoJogo.Novo();
        var m = e.Mundo;
        var p = e.PrimeirosPassos.Olhar(2).Andar(3).Responder(Narrativa.RespostasGrafica[0].Id).SentarAoComputador();
        foreach (var acao in new Acao[]
        {
            new Acao.Comando(Pc, "ip addr"),
            new Acao.Cabo(true),
            new Acao.Comando(Pc, "ping 192.168.10.1"),
            new Acao.FalarComCobra("oi, Cobra", CanalCobra.Celular),
            new Acao.PedirDicaCobra(CanalCobra.Pc),
            new Acao.Editar(Servidor, "/etc/portal.conf", "root=/srv/portal\n"),
            new Acao.Servico("start"),
            new Acao.Comando(Pc, "curl http://portal.lab"),
            new Acao.Verificar(),
            new Acao.IniciarIncidente(),
            new Acao.Comando(Pc, "curl http://portal.lab"),
            new Acao.Verificar(),
        })
        {
            var r = Homelab.Aplicar(m, acao);
            p = p.Observar(acao, r);
            m = r.Mundo;
        }
        var rotina = e.Rotina.Avancar(120, m).Ler("colegio-simulado");
        rotina = rotina.Aceitar(AgendaHomelab.ChamadoPortal).Rotina;
        return new EstadoJogo(m, rotina, p);
    }

    public static void Registrar(Action<string, Action> teste)
    {
        teste("save: ida e volta gera o mesmo texto, no jogo novo e no meio do episódio", () =>
        {
            foreach (var e in new[] { EstadoJogo.Novo(), MeioDoJogo() })
            {
                var texto = Save.Serializar(e);
                Igual(texto, Save.Serializar(Ida(e)), "texto depois da ida e volta");
            }
        });

        teste("save: mundo, rotina, primeiros passos e Cobra voltam como estavam", () =>
        {
            var e = MeioDoJogo();
            var v = Ida(e);
            Igual(e.Mundo.Etapa, v.Mundo.Etapa, "etapa");
            Igual(Etapa.Incidente, v.Mundo.Etapa, "o meio do jogo está no incidente");
            Igual(e.Mundo.Ler(Pc, "/etc/hosts"), v.Mundo.Ler(Pc, "/etc/hosts"), "/etc/hosts do incidente");
            Igual(e.Mundo.ServicoAtivo, v.Mundo.ServicoAtivo, "serviço");
            Igual(e.Mundo.RaizAtiva, v.Mundo.RaizAtiva, "raiz ativa");
            Igual(e.Mundo.Historico.Count, v.Mundo.Historico.Count, "histórico do terminal");
            Igual(e.Mundo.Journal.Last(), v.Mundo.Journal.Last(), "journal");
            Verdade(e.Mundo.Historico.SequenceEqual(v.Mundo.Historico), "eventos do terminal");
            Verdade(e.Mundo.Cobra.Historico.SequenceEqual(v.Mundo.Cobra.Historico), "histórico da Cobra");
            Verdade(v.Mundo.Cobra.Historico.Any(x => x.Canal == CanalCobra.Celular), "fala do celular");
            Igual(e.Mundo.Cobra with { Historico = v.Mundo.Cobra.Historico }, v.Mundo.Cobra, "estado da Cobra");
            Igual(e.PrimeirosPassos, v.PrimeirosPassos, "primeiros passos");
            Verdade(v.PrimeirosPassos.Concluido, "tutorial concluído");
            Igual(e.Rotina.Minuto, v.Rotina.Minuto, "relógio");
            Igual(e.Rotina.Relogio, v.Rotina.Relogio, "relógio na tela");
            Verdade(e.Rotina.Caixa.SequenceEqual(v.Rotina.Caixa), "caixa de entrada");
            Verdade(e.Rotina.Chamados.SequenceEqual(v.Rotina.Chamados), "chamados");
            Verdade(e.Rotina.Agenda.SequenceEqual(v.Rotina.Agenda), "agenda, com gatilhos de horário e de etapa");
            Verdade(e.Rotina.Entregues.SetEquals(v.Rotina.Entregues), "itens entregues");
            Igual(EstadoChamado.EmAndamento, v.Rotina.Chamados.First(c => c.Id == AgendaHomelab.ChamadoPortal).Estado, "chamado assumido");
        });

        teste("save: Geracao e evidência atual são preservadas e continuam comprovando", () =>
        {
            var m = EstadoJogo.Novo().Mundo;
            m = A(m, new Acao.Cabo(true));
            m = A(m, new Acao.Editar(Servidor, "/etc/portal.conf", "root=/srv/portal\n"));
            m = A(m, new Acao.Servico("start"));
            m = A(m, new Acao.Comando(Pc, "curl http://portal.lab"));
            Verdade(Homelab.EvidenciaAtual(m), "evidência atual antes do save");
            var e = EstadoJogo.Novo() with { Mundo = m, PrimeirosPassos = PrimeirosPassos.Novo(m) };
            var v = Ida(e).Mundo;
            Igual(m.Geracao, v.Geracao, "geração");
            Igual(m.UltimaEvidencia, v.UltimaEvidencia, "evidência");
            Verdade(Homelab.EvidenciaAtual(v), "evidência atual depois do save");
            Igual(Etapa.Operacao, A(v, new Acao.Verificar()).Etapa, "a evidência restaurada comprova a implantação");
        });

        teste("save: evidência antiga continua antiga depois de restaurar", () =>
        {
            var e = MeioDoJogo();
            var m = A(e.Mundo, new Acao.Dns("192.168.10.20"));
            m = A(m, new Acao.Comando(Pc, "curl http://portal.lab"));
            m = A(m, new Acao.Editar(Servidor, "/srv/portal/index.html", "<h1>Portal</h1> " + Mundo.MarcadorPortal));
            var v = Ida(e with { Mundo = m }).Mundo;
            Igual(m.Geracao, v.Geracao, "geração");
            Verdade(v.UltimaEvidencia!.Geracao < v.Geracao, "evidência é de geração anterior");
            var r = Homelab.Aplicar(v, new Acao.Verificar());
            Verdade(!r.Aceita, "evidência antiga aceita depois do save");
            Igual(Recusa.Antiga, Homelab.Recusar(v), "motivo da recusa");
        });

        teste("save: o jogo restaurado segue igual ao original nas mesmas ações", () =>
        {
            var e = MeioDoJogo();
            var v = Ida(e);
            var acoes = new Acao[]
            {
                new Acao.Comando(Pc, "getent hosts portal.lab"),
                new Acao.Dns(null),
                new Acao.Comando(Pc, "curl http://portal.lab"),
                new Acao.Verificar(),
                new Acao.FalarComCobra("deu certo?", CanalCobra.Pc),
            };
            Mundo a = e.Mundo, b = v.Mundo;
            foreach (var acao in acoes) { a = A(a, acao); b = A(b, acao); }
            Igual(Etapa.Concluido, b.Etapa, "recuperação no mundo restaurado");
            var ra = e.Rotina.Avancar(30, a).Concluir(AgendaHomelab.ChamadoPortal, a).Rotina;
            var rb = v.Rotina.Avancar(30, b).Concluir(AgendaHomelab.ChamadoPortal, b).Rotina;
            Igual(Save.Serializar(e with { Mundo = a, Rotina = ra }), Save.Serializar(v with { Mundo = b, Rotina = rb }), "estados depois das mesmas ações");
        });

        teste("save: EtapaAlcancada e Reflexao voltam como estavam, com a recuperação reaberta", () =>
        {
            var e = MeioDoJogo();
            var m = A(e.Mundo, new Acao.Dns(null));
            m = A(m, new Acao.Comando(Pc, "curl http://portal.lab"));
            m = A(m, new Acao.Verificar());
            Igual(Etapa.Concluido, m.Etapa, "recuperação comprovada");
            m = A(m, new Acao.Refletir(Narrativa.Reflexoes[0].Id));
            Igual(Narrativa.Reflexoes[0].Id, m.Reflexao, "reflexão escolhida");
            m = A(m, new Acao.Roteador(false));
            Igual(Etapa.Incidente, m.Etapa, "roteador desligado reabre a recuperação");
            var antes = e with { Mundo = m };
            var v = Ida(antes);
            Igual(Save.Serializar(antes), Save.Serializar(v), "texto depois da ida e volta");
            Igual(Etapa.Concluido, v.Mundo.EtapaAlcancada, "etapa alcançada");
            Igual(Etapa.Incidente, v.Mundo.Etapa, "etapa atual");
            Igual(m.Reflexao, v.Mundo.Reflexao, "reflexão");
            Verdade(!Homelab.Aplicar(v.Mundo, new Acao.Refletir(Narrativa.Reflexoes[^1].Id)).Aceita, "reflexão escolhida de novo depois do save");
            var conversa = Narrativa.ConversaGrafica(m, e.PrimeirosPassos.Resposta);
            Verdade(conversa.SequenceEqual(Narrativa.ConversaGrafica(v.Mundo, v.PrimeirosPassos.Resposta)), "conversa com a gráfica no Papo");
        });

        teste("save: versão de formato ou de conteúdo desconhecida é recusada com mensagem", () =>
        {
            var texto = Save.Serializar(MeioDoJogo());
            string Trocar(string chave, JsonNode? valor)
            {
                var raiz = JsonNode.Parse(texto)!.AsObject();
                raiz[chave] = valor;
                return raiz.ToJsonString();
            }
            foreach (var (save, trecho) in new[]
            {
                (Trocar("versaoFormato", Save.VersaoFormato + 1), "mais novo"),
                (Trocar("versaoFormato", 0), "não lê mais"),
                (Trocar("versaoFormato", "um"), "versaoFormato"),
                (Trocar("versaoFormato", null), "versaoFormato"),
                (Trocar("versaoConteudo", "homelab-99"), "homelab-99"),
                (Trocar("versaoConteudo", null), "versaoConteudo"),
            })
            {
                var l = Save.Restaurar(save);
                Verdade(!l.Aceito, $"save aceito: {trecho}");
                Verdade(l.Mensagem.StartsWith("Não foi possível carregar o save") && l.Mensagem.Contains(trecho), $"mensagem: {l.Mensagem}");
            }
        });

        teste("save: arquivo vazio, corrompido ou de outra coisa é recusado sem exceção", () =>
        {
            var texto = Save.Serializar(MeioDoJogo());
            var raiz = JsonNode.Parse(texto)!.AsObject();
            raiz["mundo"]!["geracao"] = "muitas";
            var semRotina = JsonNode.Parse(texto)!.AsObject();
            semRotina.Remove("rotina");
            foreach (var save in new[] { null, "", "   ", "{", "[]", "42", texto[..(texto.Length / 2)], raiz.ToJsonString(), semRotina.ToJsonString(), new string('x', Save.TamanhoMaximo + 1) })
            {
                var l = Save.Restaurar(save);
                Verdade(!l.Aceito, $"save aceito: {save?[..Math.Min(save.Length, 30)]}");
                Verdade(l.Mensagem.StartsWith("Não foi possível carregar o save"), $"mensagem: {l.Mensagem}");
            }
        });

        teste("save: estruturas incompletas e valores inválidos não impedem a recuperação", () =>
        {
            var texto = Save.Serializar(MeioDoJogo());
            foreach (var (grupo, chave) in new[] { ("rotina", "chamados"), ("rotina", "agenda"), ("rotina", "caixa"),
                ("mundo", "cobra"), ("mundo", "grafica"), ("mundo", "laboratorio"), ("mundo", "arquivos") })
            {
                var raiz = JsonNode.Parse(texto)!;
                raiz[grupo]![chave] = null;
                Verdade(!Save.Restaurar(raiz.ToJsonString()).Aceito, chave);
            }
            var incompleto = JsonNode.Parse(texto)!;
            incompleto["mundo"]!["grafica"]!["fila"] = null;
            Verdade(!Save.Restaurar(incompleto.ToJsonString()).Aceito, "fila ausente");
            var e = EstadoJogo.Novo();
            Verdade(!Save.Restaurar(Save.Serializar(e with { Mundo = e.Mundo with { Local = (Local)999 } })).Aceito, "local inválido");
            Verdade(!Save.Restaurar(Save.Serializar(e with { Rotina = e.Rotina with { Reputacao = -1 } })).Aceito, "reputação inválida");
            Verdade(!Save.Restaurar("{\"versaoFormato\":1," + texto[1..]).Aceito, "campo duplicado");
        });

        teste("save: evidência ou fala de geração futura é recusada (save forjado)", () =>
        {
            var e = MeioDoJogo();
            var forjado = e with { Mundo = e.Mundo with { UltimaEvidencia = e.Mundo.UltimaEvidencia! with { Geracao = e.Mundo.Geracao + 5 } } };
            var l = Save.Restaurar(Save.Serializar(forjado));
            Verdade(!l.Aceito && l.Mensagem.Contains("evidência"), l.Mensagem);
            var fala = e with { PrimeirosPassos = e.PrimeirosPassos with { GeracaoComprovada = e.Mundo.Geracao + 1 } };
            Verdade(!Save.Restaurar(Save.Serializar(fala)).Aceito, "comprovação futura aceita");
        });

        teste("save: pontos seguros são os marcos do jogo, não cada minuto", () =>
        {
            var e = EstadoJogo.Novo();
            Verdade(!Save.PontoSeguro(e, e), "nada mudou");
            Verdade(!Save.PontoSeguro(e, e with { PrimeirosPassos = e.PrimeirosPassos.Olhar(0.1) }), "olhar um pouco não é marco");
            Verdade(Save.PontoSeguro(e, e with { PrimeirosPassos = e.PrimeirosPassos.Olhar(2) }), "passo do tutorial mudou");
            Verdade(!Save.PontoSeguro(e, e with { Rotina = e.Rotina.Avancar(5, e.Mundo) }), "cinco minutos sem novidade");
            Verdade(Save.PontoSeguro(e, e with { Rotina = e.Rotina.Avancar(60, e.Mundo) }), "chamado novo às 09:00");
            Verdade(Save.PontoSeguro(e, e with { Rotina = e.Rotina.Ler("colegio-simulado") }), "mensagem lida");
            Verdade(Save.PontoSeguro(e, e with { Mundo = A(e.Mundo, new Acao.Cabo(true)) }), "cabo encaixado");
            var meio = MeioDoJogo();
            Verdade(Save.PontoSeguro(meio, meio with { Rotina = meio.Rotina.Aceitar(AgendaHomelab.ChamadoIncidente).Rotina }), "chamado assumido");
            var editado = A(meio.Mundo, new Acao.Editar(Servidor, "/srv/portal/index.html", "x"));
            Verdade(!Save.PontoSeguro(meio, meio with { Mundo = editado }), "editar arquivo sozinho não é marco");
            Verdade(Save.PontoSeguro(meio, meio with { Mundo = meio.Mundo with { Etapa = Etapa.Concluido } }), "etapa mudou");
        });

        teste("save: o texto traz versaoFormato e versaoConteudo e nenhum campo calculado", () =>
        {
            var raiz = JsonNode.Parse(Save.Serializar(MeioDoJogo()))!.AsObject();
            Igual(Save.VersaoFormato, raiz["versaoFormato"]!.GetValue<int>(), "versaoFormato");
            Igual(Save.VersaoConteudo, raiz["versaoConteudo"]!.GetValue<string>(), "versaoConteudo");
            Verdade(raiz["rotina"]!["relogio"] is null && raiz["primeirosPassos"]!["atual"] is null, "campo calculado gravado");
            Verdade(raiz["mundo"]!["cobra"]!["historico"]!.AsArray().Count > 0, "histórico da Cobra no texto");
            Igual("Incidente", raiz["mundo"]!["etapa"]!.GetValue<string>(), "enum gravado pelo nome");
        });

        teste("save: o lugar volta como estava, e Continuar sabe onde abrir", () =>
        {
            var e = MeioDoJogo();
            var fora = e with { Mundo = A(e.Mundo, new Acao.IrPara(Local.Grafica)) };
            var texto = Save.Serializar(fora);
            Igual("Grafica", JsonNode.Parse(texto)!["mundo"]!["local"]!.GetValue<string>(), "local gravado pelo nome");
            var volta = Ida(fora);
            Igual(Local.Grafica, volta.Mundo.Local);
            Igual(fora.Mundo.Geracao, volta.Mundo.Geracao, "geração");
            Verdade(!Rede.WifiConectado(volta.Mundo), "Wi-Fi de casa na gráfica depois de restaurar");
        });

        teste("save: save sem o lugar (de antes do Mapa) abre no quarto; lugar desconhecido é recusado", () =>
        {
            var raiz = JsonNode.Parse(Save.Serializar(MeioDoJogo()))!.AsObject();
            raiz["mundo"]!.AsObject().Remove("local");
            var antigo = Save.Restaurar(raiz.ToJsonString());
            Verdade(antigo.Aceito, antigo.Mensagem);
            Igual(Local.Quarto, antigo.Estado!.Mundo.Local);
            raiz["mundo"]!["local"] = "Lua";
            var r = Save.Restaurar(raiz.ToJsonString());
            Verdade(!r.Aceito && r.Mensagem.Contains("corrompido"), $"lugar desconhecido aceito: {r.Mensagem}");
        });

        teste("save: trocar de lugar é ponto seguro", () =>
        {
            var e = MeioDoJogo();
            Verdade(Save.PontoSeguro(e, e with { Mundo = A(e.Mundo, new Acao.IrPara(Local.Colegio)) }), "ir ao colégio não gravou");
        });
    }
}
