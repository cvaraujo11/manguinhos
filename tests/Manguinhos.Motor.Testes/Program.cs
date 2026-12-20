using Manguinhos.Motor;
using static Manguinhos.Motor.MaquinaId;

// Executor mínimo de testes, sem dependências externas. Saída diferente de zero indica falha.
var testes = new List<(string Nome, Action Corpo)>();
void Teste(string nome, Action corpo) => testes.Add((nome, corpo));
void Igual<T>(T esperado, T obtido, string? msg = null)
{
    if (!EqualityComparer<T>.Default.Equals(esperado, obtido))
        throw new Exception($"{msg ?? "valor"}: esperado <{esperado}>, obtido <{obtido}>");
}
void Verdade(bool cond, string msg) { if (!cond) throw new Exception(msg); }

Mundo A(Mundo m, Acao a) => Homelab.Aplicar(m, a).Mundo;
Mundo Cmd(Mundo m, MaquinaId maq, string t) => A(m, new Acao.Comando(maq, t));

Mundo Implantado()
{
    var m = Homelab.CriarMundo();
    m = A(m, new Acao.Editar(Servidor, "/etc/portal.conf", "root=/srv/portal\n"));
    m = A(m, new Acao.Servico("start"));
    m = Cmd(m, Pc, "curl http://portal.lab");
    m = A(m, new Acao.Verificar());
    return m;
}

Mundo EmIncidente() => A(Implantado(), new Acao.IniciarIncidente());

Teste("percurso completo: implantação, incidente e recuperação", () =>
{
    var m = Implantado();
    Igual(Etapa.Operacao, m.Etapa, "etapa após implantação");
    m = A(m, new Acao.IniciarIncidente());
    Igual(Etapa.Incidente, m.Etapa);
    m = A(m, new Acao.Dns("192.168.10.20"));
    m = Cmd(m, Pc, "curl http://portal.lab/");
    m = A(m, new Acao.Verificar());
    Igual(Etapa.Concluido, m.Etapa, "etapa final");
});

Teste("serviço precisa ser reiniciado para ler a nova configuração", () =>
{
    var m = Homelab.CriarMundo();
    m = A(m, new Acao.Servico("start"));
    m = A(m, new Acao.Editar(Servidor, "/etc/portal.conf", "root=/srv/portal\n"));
    m = Cmd(m, Pc, "curl http://portal.lab");
    var r = Homelab.Aplicar(m, new Acao.Verificar());
    Verdade(!r.Aceita, "página padrão não deveria comprovar");
    m = A(m, new Acao.Servico("restart"));
    m = Cmd(m, Pc, "curl http://portal.lab");
    Igual(Etapa.Operacao, A(m, new Acao.Verificar()).Etapa);
});

Teste("HTTP 200 da manutenção do roteador não comprova a recuperação", () =>
{
    var m = Cmd(EmIncidente(), Pc, "curl http://portal.lab");
    Igual(200, m.UltimaEvidencia!.Status);
    var r = Homelab.Aplicar(m, new Acao.Verificar());
    Verdade(!r.Aceita, "manutenção foi aceita");
    Igual(Etapa.Incidente, r.Mundo.Etapa);
});

Teste("getent mostra a sobrescrita local; host e dig consultam o DNS do roteador", () =>
{
    var m = EmIncidente();
    Verdade(Homelab.Aplicar(m, new Acao.Comando(Pc, "getent hosts portal.lab")).Saida.StartsWith("192.168.10.1 "), "getent");
    Verdade(Homelab.Aplicar(m, new Acao.Comando(Pc, "host portal.lab")).Saida.EndsWith("192.168.10.20"), "host");
    Verdade(Homelab.Aplicar(m, new Acao.Comando(Pc, "dig portal.lab")).Saida.Contains("IN A 192.168.10.20"), "dig");
});

Teste("IP direto não comprova", () =>
{
    var m = Cmd(EmIncidente(), Pc, "curl http://192.168.10.20");
    Verdade(!Homelab.Aplicar(m, new Acao.Verificar()).Aceita, "IP direto aceito");
});

Teste("teste a partir do servidor não comprova", () =>
{
    var m = Homelab.CriarMundo();
    m = A(m, new Acao.Editar(Servidor, "/etc/portal.conf", "root=/srv/portal\n"));
    m = A(m, new Acao.Servico("start"));
    m = Cmd(m, Servidor, "curl http://portal.lab");
    Verdade(!Homelab.Aplicar(m, new Acao.Verificar()).Aceita, "origem servidor aceita");
});

Teste("evidência anterior a uma alteração deixa de valer", () =>
{
    var m = EmIncidente();
    m = A(m, new Acao.Dns("192.168.10.20"));
    m = Cmd(m, Pc, "curl http://portal.lab");
    m = A(m, new Acao.Editar(Servidor, "/srv/portal/index.html", "<h1>Portal</h1> " + Mundo.MarcadorPortal));
    var r = Homelab.Aplicar(m, new Acao.Verificar());
    Verdade(!r.Aceita, "evidência antiga aceita");
    Verdade(r.Saida.Contains("mudou"), "motivo deveria citar mudança");
});

Teste("conteúdo trocado sem o marcador não comprova", () =>
{
    var m = Homelab.CriarMundo();
    m = A(m, new Acao.Editar(Servidor, "/srv/portal/index.html", "<h1>outra coisa</h1>"));
    m = A(m, new Acao.Editar(Servidor, "/etc/portal.conf", "root=/srv/portal\n"));
    m = A(m, new Acao.Servico("start"));
    m = Cmd(m, Pc, "curl http://portal.lab");
    Verdade(!Homelab.Aplicar(m, new Acao.Verificar()).Aceita, "conteúdo trocado aceito");
});

Teste("incidente só começa depois da implantação comprovada", () =>
{
    var r = Homelab.Aplicar(Homelab.CriarMundo(), new Acao.IniciarIncidente());
    Verdade(!r.Aceita, "incidente começou cedo");
    Igual(Etapa.Implantacao, r.Mundo.Etapa);
});

Teste("alterar o ambiente após concluir reabre a recuperação", () =>
{
    var m = EmIncidente();
    m = A(m, new Acao.Dns(null));
    m = Cmd(m, Pc, "curl http://portal.lab");
    m = A(m, new Acao.Verificar());
    Igual(Etapa.Concluido, m.Etapa);
    m = A(m, new Acao.Servico("stop"));
    Igual(Etapa.Incidente, m.Etapa);
    Verdade(!Homelab.EvidenciaAtual(m), "evidência deveria expirar");
});

Teste("echo pelo terminal equivale à edição visual", () =>
{
    var a = Cmd(Homelab.CriarMundo(), Servidor, "echo 'root=/srv/portal' > /etc/portal.conf");
    var b = A(Homelab.CriarMundo(), new Acao.Editar(Servidor, "/etc/portal.conf", "root=/srv/portal\n"));
    Igual(b.Ler(Servidor, "/etc/portal.conf"), a.Ler(Servidor, "/etc/portal.conf"));
    Igual(b.Geracao, a.Geracao);
});

Teste("os-release do MouriscoOS é somente leitura", () =>
{
    var m = Homelab.CriarMundo();
    Verdade(Homelab.Aplicar(m, new Acao.Comando(Pc, "cat /etc/os-release")).Saida.Contains("MouriscoOS"), "cat");
    var r = Homelab.Aplicar(m, new Acao.Editar(Pc, "/etc/os-release", "x"));
    Verdade(!r.Aceita, "escrita aceita");
    Igual(m.Geracao, r.Mundo.Geracao);
});

Teste("aplicar uma ação não altera o mundo de entrada", () =>
{
    var m = Homelab.CriarMundo();
    var antes = m.Ler(Servidor, "/etc/portal.conf");
    A(m, new Acao.Editar(Servidor, "/etc/portal.conf", "root=/srv/portal\n"));
    Igual(antes, m.Ler(Servidor, "/etc/portal.conf"));
    Igual(1L, m.Geracao);
});

Teste("o mundo é determinístico", () =>
{
    var a = Implantado();
    var b = Implantado();
    Igual(a.Geracao, b.Geracao);
    Igual(a.Etapa, b.Etapa);
    Igual(a.UltimaEvidencia, b.UltimaEvidencia);
});

Teste("histórico do terminal guarda no máximo 30 eventos", () =>
{
    var m = Homelab.CriarMundo();
    for (var i = 0; i < 40; i++) m = Cmd(m, Pc, "pwd");
    Igual(Mundo.LimiteHistorico, m.Historico.Count);
});

Teste("systemctl só existe no servidor", () =>
{
    var r = Homelab.Aplicar(Homelab.CriarMundo(), new Acao.Comando(Pc, "systemctl start portal"));
    Verdade(!r.Aceita, "systemctl no pc aceito");
    Verdade(!r.Mundo.ServicoAtivo, "serviço iniciou");
});

Teste("dicas são graduais", () =>
{
    var m = EmIncidente();
    var d1 = Homelab.Aplicar(m, new Acao.Dica());
    var d2 = Homelab.Aplicar(d1.Mundo, new Acao.Dica());
    Verdade(d1.Saida.StartsWith("Observe"), "primeira dica");
    Verdade(d2.Saida.StartsWith("Interprete"), "segunda dica");
    Igual(m.Geracao, d2.Mundo.Geracao, "dica não altera o ambiente");
});

// ---------- Primeiros passos (tutorial de abertura) ----------

PrimeirosPassos Obs(PrimeirosPassos t, ref Mundo m, Acao a)
{
    var r = Homelab.Aplicar(m, a);
    m = r.Mundo;
    return t.Observar(a, r);
}

Teste("abertura começa com o computador sem rede", () =>
{
    var m = PrimeirosPassos.MundoInicial();
    Verdade(Homelab.Aplicar(m, new Acao.Comando(Pc, "ip addr")).Saida.Contains("NO-CARRIER"), "ip addr");
    Verdade(!Homelab.Aplicar(m, new Acao.Comando(Pc, "ping 192.168.10.1")).Aceita, "ping ao roteador");
    Verdade(!Homelab.Aplicar(m, new Acao.Comando(Pc, "host portal.lab")).Aceita, "host");
    Verdade(Homelab.Aplicar(m, new Acao.Comando(Pc, "curl http://192.168.10.20")).Saida.Contains("unreachable"), "curl");
    Verdade(!Homelab.Aplicar(m, new Acao.Comando(Servidor, "systemctl status portal")).Aceita, "servidor alcançado sem rede");
});

Teste("religar o cabo avança a geração e devolve a rede", () =>
{
    var m = PrimeirosPassos.MundoInicial();
    var r = Homelab.Aplicar(m, new Acao.Cabo(true));
    Igual(m.Geracao + 1, r.Mundo.Geracao);
    Verdade(Homelab.Aplicar(r.Mundo, new Acao.Comando(Pc, "ping 192.168.10.1")).Aceita, "ping depois do cabo");
    Igual(r.Mundo.Geracao, Homelab.Aplicar(r.Mundo, new Acao.Cabo(true)).Mundo.Geracao, "religar de novo não muda nada");
});

Teste("tutorial completo na ordem", () =>
{
    var m = PrimeirosPassos.MundoInicial();
    var t = PrimeirosPassos.Novo(m);
    Igual(Passo.Olhar, t.Atual);
    t = t.Olhar(0.6).Olhar(-0.6);
    Igual(Passo.Andar, t.Atual);
    t = t.Andar(2.5);
    Igual(Passo.Celular, t.Atual);
    t = t.Responder("conversar");
    Igual(Passo.Computador, t.Atual);
    t = t.SentarAoComputador();
    Igual(Passo.Diagnosticar, t.Atual);
    t = Obs(t, ref m, new Acao.Comando(Pc, "ip addr"));
    Igual(Passo.Cabo, t.Atual);
    t = Obs(t, ref m, new Acao.Cabo(true));
    Igual(Passo.Comprovar, t.Atual);
    t = Obs(t, ref m, new Acao.Comando(Pc, "ping 192.168.10.1"));
    Igual(Passo.Concluido, t.Atual);
    Verdade(t.Concluido && !t.Pulado, "concluído sem pular");
});

Teste("olhar e andar um pouquinho não contam", () =>
{
    var t = PrimeirosPassos.Novo(PrimeirosPassos.MundoInicial()).Olhar(0.2).Andar(0.5);
    Igual(Passo.Olhar, t.Atual);
    Verdade(!t.Cumprido(Passo.Andar), "andar meio metro contou");
});

Teste("ping ao próprio computador não comprova a rede", () =>
{
    var m = PrimeirosPassos.MundoInicial();
    var t = PrimeirosPassos.Novo(m);
    Verdade(Homelab.Aplicar(m, new Acao.Comando(Pc, "ping 127.0.0.1")).Aceita, "loopback deveria responder");
    t = Obs(t, ref m, new Acao.Comando(Pc, "ping 127.0.0.1"));
    t = Obs(t, ref m, new Acao.Cabo(true));
    t = Obs(t, ref m, new Acao.Comando(Pc, "ping 192.168.10.10"));
    Verdade(!t.Cumprido(Passo.Comprovar), "ping ao próprio IP comprovou");
});

Teste("ping a partir do servidor não comprova a rede do computador", () =>
{
    var m = Homelab.CriarMundo();
    var t = PrimeirosPassos.Novo(m);
    t = Obs(t, ref m, new Acao.Comando(Servidor, "ping 192.168.10.1"));
    Verdade(!t.Cumprido(Passo.Comprovar), "ping do servidor comprovou");
    t = Obs(t, ref m, new Acao.Comando(Pc, "ping portal.lab"));
    Verdade(t.Cumprido(Passo.Comprovar), "ping por nome ao servidor deveria comprovar");
});

Teste("mexer no cabo depois do ping invalida a comprovação", () =>
{
    var m = PrimeirosPassos.MundoInicial();
    var t = PrimeirosPassos.Novo(m);
    t = Obs(t, ref m, new Acao.Cabo(true));
    t = Obs(t, ref m, new Acao.Comando(Pc, "ping 192.168.10.1"));
    Verdade(t.Cumprido(Passo.Comprovar), "ping deveria comprovar");
    t = Obs(t, ref m, new Acao.Cabo(false));
    t = Obs(t, ref m, new Acao.Cabo(true));
    Verdade(!t.Cumprido(Passo.Comprovar), "comprovação antiga continuou valendo");
});

Teste("religar o cabo antes do ip addr não obriga a refazer o diagnóstico", () =>
{
    var m = PrimeirosPassos.MundoInicial();
    var t = PrimeirosPassos.Novo(m).Olhar(2).Andar(3).Responder("organizar").SentarAoComputador();
    t = Obs(t, ref m, new Acao.Cabo(true));
    Igual(Passo.Comprovar, t.Atual);
});

Teste("passos feitos fora de ordem valem quando chega a vez deles", () =>
{
    var m = PrimeirosPassos.MundoInicial();
    var t = PrimeirosPassos.Novo(m).Andar(3).SentarAoComputador();
    t = Obs(t, ref m, new Acao.Cabo(true));
    t = Obs(t, ref m, new Acao.Comando(Pc, "ping 192.168.10.1"));
    Igual(Passo.Olhar, t.Atual);
    t = t.Olhar(2);
    Igual(Passo.Celular, t.Atual);
    t = t.Responder("conversar");
    Igual(Passo.Concluido, t.Atual);
});

Teste("resposta desconhecida à gráfica é ignorada e a primeira escolha fica", () =>
{
    var t = PrimeirosPassos.Novo(PrimeirosPassos.MundoInicial());
    Igual<string?>(null, t.Responder("xingar").Resposta);
    Igual<string?>("organizar", t.Responder("organizar").Responder("conversar").Resposta);
});

Teste("tutorial concluído não regride", () =>
{
    var m = PrimeirosPassos.MundoInicial();
    var t = PrimeirosPassos.Novo(m).Pular();
    Verdade(t.Pulado, "pulado");
    t = Obs(t, ref m, new Acao.Cabo(false));
    Igual(Passo.Concluido, t.Atual);
});

Teste("desconectar o cabo depois do episódio reabre a recuperação", () =>
{
    var m = EmIncidente();
    m = A(m, new Acao.Dns(null));
    m = Cmd(m, Pc, "curl http://portal.lab");
    m = A(m, new Acao.Verificar());
    Igual(Etapa.Concluido, m.Etapa);
    m = A(m, new Acao.Cabo(false));
    Igual(Etapa.Incidente, m.Etapa);
    m = Cmd(m, Pc, "curl http://portal.lab");
    Verdade(!Homelab.Aplicar(m, new Acao.Verificar()).Aceita, "sem cabo comprovou");
});

// ---------- Rotina: relógio, caixa de entrada e chamados ----------

Rotina NovaRotina(Mundo m) => Rotina.Nova(AgendaHomelab.Itens, m);
Chamado Ch(Rotina r, string id) => r.Chamados.Single(c => c.Id == id);

Teste("rotina começa no sábado às 08:00 só com o aviso do colégio", () =>
{
    var r = NovaRotina(Homelab.CriarMundo());
    Igual("Sáb, dia 1 · 08:00", r.Relogio);
    Igual(1, r.Caixa.Count, "mensagens");
    Igual(0, r.Chamados.Count, "chamados antes das 9h");
    Igual(1, r.NaoLidas);
});

Teste("o tempo entrega a agenda uma vez só e nunca volta", () =>
{
    var m = Homelab.CriarMundo();
    var r = NovaRotina(m).Avancar(60, m);
    Igual(1, r.Chamados.Count, "chamado das 9h");
    r = r.Avancar(5 * 60, m).Avancar(60, m);
    Igual(2, r.Caixa.Count, "aviso do colégio e almoço");
    Igual(1, r.Chamados.Count, "chamado repetido");
    Igual(r, r.Avancar(-30, m), "tempo voltou");
    Igual("Sáb, dia 1 · 15:00", r.Relogio);
    Igual("Dom, dia 2 · 00:30", r.Avancar(9 * 60 + 30, m).Relogio);
});

Teste("ler marca a mensagem e não altera a rotina de entrada", () =>
{
    var r = NovaRotina(Homelab.CriarMundo());
    var lida = r.Ler("colegio-simulado");
    Igual(0, lida.NaoLidas);
    Igual(1, r.NaoLidas, "entrada alterada");
});

Teste("chamado precisa ser assumido antes de concluir", () =>
{
    var m = Implantado();
    var r = NovaRotina(m).Avancar(60, m);
    Verdade(!r.Concluir(AgendaHomelab.ChamadoPortal, m).Aceita, "concluiu sem assumir");
    r = r.Aceitar(AgendaHomelab.ChamadoPortal).Rotina;
    Igual(EstadoChamado.EmAndamento, Ch(r, AgendaHomelab.ChamadoPortal).Estado);
});

Teste("chamado não fecha sem evidência atual (falso sucesso recusado)", () =>
{
    var m = Homelab.CriarMundo();
    var r = NovaRotina(m).Avancar(60, m).Aceitar(AgendaHomelab.ChamadoPortal).Rotina;
    var semTeste = r.Concluir(AgendaHomelab.ChamadoPortal, m);
    Verdade(!semTeste.Aceita, "fechou sem teste");
    Igual(r, semTeste.Rotina, "rotina mudou na recusa");

    // Teste pelo IP direto não comprova o nome.
    var porIp = Cmd(A(A(m, new Acao.Editar(Servidor, "/etc/portal.conf", "root=/srv/portal\n")), new Acao.Servico("start")), Pc, "curl http://192.168.10.20");
    Verdade(!r.Concluir(AgendaHomelab.ChamadoPortal, porIp).Aceita, "IP direto fechou o chamado");

    // Evidência boa que fica velha quando o ambiente muda.
    var bom = Cmd(porIp, Pc, "curl http://portal.lab");
    var velho = A(bom, new Acao.Editar(Servidor, "/etc/portal.conf", "root=/srv/portal\n# nota\n"));
    Verdade(!r.Concluir(AgendaHomelab.ChamadoPortal, velho).Aceita, "evidência antiga fechou o chamado");
});

Teste("diário: recompensa efetiva no teto e mudança de nível", () =>
{
    var m = Cmd(Cmd(Implantado(), Servidor, "sha256sum /srv/portal/index.html"), Pc, "curl https://portal.lab");
    var r = NovaRotina(m).Avancar(60, m).Aceitar(AgendaHomelab.ChamadoPortal).Rotina
        with { Experiencia = 40, Reputacao = 98 };
    var fim = r.Concluir(AgendaHomelab.ChamadoPortal, m).Rotina;
    var a = Diario.Mudancas(r, fim).Single();
    Igual(TipoAviso.Conclusao, a.Tipo);
    Igual(20, a.XP);
    Igual(2, a.Reputacao);
    Verdade(a.Detalhe().Contains("Nível 2"), "faltou o nível");
    Igual(0, Diario.Mudancas(fim, fim).Count);
});

Teste("diário: perda limitada e resumo na virada sem premiar ofertas", () =>
{
    var m = Implantado() with { Local = Local.Quarto };
    var r = NovaRotina(m).Avancar(60, m).Aceitar(AgendaHomelab.ChamadoPortal).Rotina with { Reputacao = 3 };
    var lote = Diario.Mudancas(r, r.Esperar(m).Dormir(m).Rotina);
    Igual(-3, lote.Single(a => a.Tipo == TipoAviso.Atraso).Reputacao);
    Verdade(lote.Single(a => a.Tipo == TipoAviso.Resumo).Texto.Contains("Reputação -3"), "perda fora do resumo");
    Igual(TipoAviso.Atraso, lote.MaxBy(a => a.Prioridade())!.Tipo);
});

Teste("diário: limite, leitura, persistência e retrocompatibilidade", () =>
{
    var e = EstadoJogo.Novo();
    var diario = new Diario().Adicionar(new(Rotina.Inicio, TipoAviso.Conclusao, "Portal", 20, 5));
    for (int i = 0; i < Diario.Limite; i++)
        diario = diario.Adicionar(new(Rotina.Inicio, TipoAviso.Atividade, $"Atividade {i}"));
    Igual(Diario.Limite, diario.Novos);
    Igual(20, diario.Balanco(1).XP);
    var atual = e with { Rotina = e.Rotina with { Diario = diario } };
    var lida = atual with { Rotina = atual.Rotina with { Diario = diario with { Novos = 0 } } };
    Verdade(Save.PontoSeguro(atual, lida), "leitura não marcou gravação");
    var json = Save.Serializar(lida);
    var salvo = Save.Restaurar(json).Estado!.Rotina.Diario;
    Igual(0, salvo.Novos);
    Igual(Diario.Limite, salvo.Itens.Count);
    Igual(20, salvo.Balanco(1).XP);
    var raiz = System.Text.Json.Nodes.JsonNode.Parse(json)!;
    raiz["rotina"]!["diario"]!["novos"] = -1;
    Verdade(!Save.Restaurar(raiz.ToJsonString()).Aceito, "contador inválido");
    raiz["rotina"]!.AsObject().Remove("diario");
    Igual(0, Save.Restaurar(raiz.ToJsonString()).Estado!.Rotina.Diario.Itens.Count);
});

Teste("chamado comprovado dá experiência e reputação", () =>
{
    var m = Cmd(Cmd(Implantado(), Servidor, "sha256sum /srv/portal/index.html"), Pc, "curl https://portal.lab");
    var r = NovaRotina(m).Avancar(60, m).Aceitar(AgendaHomelab.ChamadoPortal).Rotina;
    var fim = r.Concluir(AgendaHomelab.ChamadoPortal, m);
    Verdade(fim.Aceita, fim.Saida);
    Igual(EstadoChamado.Resolvido, Ch(fim.Rotina, AgendaHomelab.ChamadoPortal).Estado);
    Igual(20, fim.Rotina.Experiencia);
    Igual(Rotina.ReputacaoInicial + Rotina.GanhoReputacao, fim.Rotina.Reputacao);
    Verdade(!fim.Rotina.Concluir(AgendaHomelab.ChamadoPortal, m).Aceita, "resolveu duas vezes");
});

Teste("chamado vencido expira, custa reputação e não pode mais ser fechado", () =>
{
    var m = Implantado();
    var r = NovaRotina(m).Avancar(60, m).Aceitar(AgendaHomelab.ChamadoPortal).Rotina;
    r = r.Avancar(9 * 60 + 1, m);
    Igual(EstadoChamado.Expirado, Ch(r, AgendaHomelab.ChamadoPortal).Estado);
    Igual(Rotina.ReputacaoInicial - Rotina.PerdaPorExpirar, r.Reputacao);
    Verdade(!r.Concluir(AgendaHomelab.ChamadoPortal, m).Aceita, "fechou vencido");
    Igual(r.Reputacao, r.Avancar(60, m).Reputacao, "expirou de novo");
});

Teste("o incidente abre o chamado da gráfica e a recuperação o resolve", () =>
{
    var m = Implantado();
    var r = NovaRotina(m).Observar(m);
    Verdade(r.Chamados.All(c => c.Id != AgendaHomelab.ChamadoIncidente), "chamado antes do incidente");
    m = A(m, new Acao.IniciarIncidente());
    r = r.Observar(m).Aceitar(AgendaHomelab.ChamadoIncidente).Rotina;
    m = Cmd(m, Pc, "curl http://portal.lab");
    Verdade(!r.Concluir(AgendaHomelab.ChamadoIncidente, m).Aceita, "página de manutenção fechou o chamado");
    m = Cmd(A(m, new Acao.Editar(Pc, "/etc/hosts", "127.0.0.1 localhost\n")), Pc, "curl http://portal.lab");
    var fim = r.Concluir(AgendaHomelab.ChamadoIncidente, m);
    Verdade(fim.Aceita, fim.Saida);
    Igual(30, fim.Rotina.Experiencia);
});

Teste("nível sobe a cada 50 de experiência", () =>
{
    Igual(1, new Rotina { Experiencia = 49 }.Nivel);
    Igual(2, new Rotina { Experiencia = 50 }.Nivel);
});

Teste("editar arquivo do servidor sem cabo é recusado, como no terminal", () =>
{
    var m = A(Homelab.CriarMundo(), new Acao.Cabo(false));
    var r = Homelab.Aplicar(m, new Acao.Editar(Servidor, "/etc/portal.conf", "root=/srv/portal\n"));
    Verdade(!r.Aceita, "editou sem rede");
    Igual(m, r.Mundo, "mundo mudou");
    Verdade(Homelab.Aplicar(m, new Acao.Editar(Pc, "/etc/hosts", "127.0.0.1 localhost\n# teste\n")).Aceita, "PC sem cabo não editou o próprio arquivo");
    Verdade(!Homelab.Alcanca(m, Roteador), "alcança roteador sem cabo");
    Verdade(Homelab.Alcanca(Homelab.CriarMundo(), Servidor), "não alcança servidor com cabo");
});

Teste("explorador lista os arquivos de cada máquina em ordem", () =>
{
    var m = Homelab.CriarMundo();
    Igual("/etc/hosts,/etc/os-release", string.Join(",", m.ArquivosDe(Pc)));
    Igual("/etc/hosts,/etc/portal.conf,/etc/selinux/config,/srv/portal/index.html,/var/log/audit/audit.log,/var/log/dnf.log,/var/www/html/index.html", string.Join(",", m.ArquivosDe(Servidor)));
});

Teste("o nome NODO não aparece nos textos do motor; o sistema é o MouriscoOS", () =>
{
    var textos = new List<string> { Mundo.MarcadorPortal, Narrativa.Sistema, Narrativa.Abertura, Narrativa.Motivacao };
    textos.AddRange(Homelab.CriarMundo().Arquivos.Values);
    foreach (var p in Enum.GetValues<Passo>())
    {
        var t = PrimeirosPassos.TextoDe(p);
        textos.Add(t.Titulo);
        textos.Add(t.Instrucao);
    }
    foreach (var t in textos)
        Verdade(!t.Contains("nodo", StringComparison.OrdinalIgnoreCase), $"texto ainda cita NODO: {t}");
    Verdade(Mundo.MarcadorPortal.Contains("mouriscoos"), "marcador do portal deveria citar o MouriscoOS");
});

// ---------- Cobra: conversa, dicas graduais e comentário no falso sucesso ----------

Teste("falar com a Cobra e pedir dica não avançam a geração nem invalidam a evidência", () =>
{
    var m = Homelab.CriarMundo();
    m = A(m, new Acao.Editar(Servidor, "/etc/portal.conf", "root=/srv/portal\n"));
    m = A(m, new Acao.Servico("start"));
    m = Cmd(m, Pc, "curl http://portal.lab");
    var geracao = m.Geracao;
    m = A(m, new Acao.FalarComCobra("Oi, Cobra!", CanalCobra.Celular));
    m = A(m, new Acao.PedirDicaCobra(CanalCobra.Pc));
    m = A(m, new Acao.FalarComCobra("me ajuda", CanalCobra.Pc, Passo.Comprovar));
    Igual(geracao, m.Geracao, "geração");
    Verdade(Homelab.EvidenciaAtual(m), "evidência deixou de valer depois da conversa");
    Igual(Etapa.Operacao, A(m, new Acao.Verificar()).Etapa);
});

Teste("PC e celular compartilham um histórico só, em ordem e com ids crescentes", () =>
{
    var m = Homelab.CriarMundo();
    m = A(m, new Acao.FalarComCobra("Oi pelo celular", CanalCobra.Celular));
    m = A(m, new Acao.PedirDicaCobra(CanalCobra.Pc));
    var h = m.Cobra.Historico;
    Igual(4, h.Count, "mensagens");
    Igual("1,2,3,4", string.Join(",", h.Select(x => x.Id)));
    Igual("Jogador,Cobra,Jogador,Cobra", string.Join(",", h.Select(x => x.Autor)));
    Igual("Celular,Celular,Pc,Pc", string.Join(",", h.Select(x => x.Canal)));
    Igual("Oi pelo celular", h[0].Texto);
    Verdade(h.All(x => x.Geracao == m.Geracao), "geração registrada nas mensagens");
});

Teste("mensagem vazia para a Cobra é recusada e nada muda", () =>
{
    var m = Homelab.CriarMundo();
    var r = Homelab.Aplicar(m, new Acao.FalarComCobra("   ", CanalCobra.Pc));
    Verdade(!r.Aceita, "mensagem vazia aceita");
    Igual(m, r.Mundo, "mundo mudou");
});

Teste("conversar com a Cobra não altera o mundo de entrada", () =>
{
    var m = Homelab.CriarMundo();
    A(m, new Acao.FalarComCobra("oi", CanalCobra.Pc));
    Igual(0, m.Cobra.Historico.Count);
});

Teste("histórico da Cobra guarda no máximo 100 mensagens e os ids continuam", () =>
{
    var m = Homelab.CriarMundo();
    for (var i = 0; i < 60; i++) m = A(m, new Acao.FalarComCobra($"oi {i}", CanalCobra.Pc));
    Igual(Cobra.LimiteHistorico, m.Cobra.Historico.Count);
    Igual(120, m.Cobra.Historico[^1].Id);
});

Teste("dicas da Cobra são graduais e param na última", () =>
{
    var m = EmIncidente();
    Verdade(Cobra.DicaAtual(m).StartsWith("Observe"), "DicaAtual não deveria consumir");
    var d1 = Homelab.Aplicar(m, new Acao.PedirDicaCobra(CanalCobra.Celular));
    var d2 = Homelab.Aplicar(d1.Mundo, new Acao.PedirDicaCobra(CanalCobra.Celular));
    var d3 = Homelab.Aplicar(d2.Mundo, new Acao.PedirDicaCobra(CanalCobra.Celular));
    var d4 = Homelab.Aplicar(d3.Mundo, new Acao.PedirDicaCobra(CanalCobra.Celular));
    Verdade(d1.Saida.StartsWith("Observe"), "primeira");
    Verdade(d2.Saida.StartsWith("Interprete"), "segunda");
    Verdade(d3.Saida.StartsWith("Aja"), "terceira");
    Igual(d3.Saida, d4.Saida, "depois da última");
    Igual(Cobra.PedidoDeDica, d1.Mundo.Cobra.Historico[0].Texto);
    Igual(d1.Saida, d1.Mundo.Cobra.Historico[1].Texto);
});

Teste("dicas recomeçam quando muda a etapa ou o passo", () =>
{
    var m = Homelab.CriarMundo();
    m = A(m, new Acao.PedirDicaCobra(CanalCobra.Pc));
    m = A(m, new Acao.PedirDicaCobra(CanalCobra.Pc));
    Verdade(Cobra.DicaAtual(m).StartsWith("Aja"), "implantação na terceira");
    Verdade(Cobra.DicaAtual(m, Passo.Cabo).StartsWith("Observe"), "passo novo deveria recomeçar");
    var i = A(Implantado(), new Acao.IniciarIncidente());
    i = i with { Cobra = m.Cobra };
    Verdade(Cobra.DicaAtual(i).StartsWith("Observe"), "incidente deveria recomeçar");
});

Teste("dicas do tutorial seguem o passo informado", () =>
{
    var m = PrimeirosPassos.MundoInicial();
    var r = Homelab.Aplicar(m, new Acao.PedirDicaCobra(CanalCobra.Celular, Passo.Diagnosticar));
    Verdade(r.Saida.Contains("placa de rede"), r.Saida);
    r = Homelab.Aplicar(r.Mundo, new Acao.PedirDicaCobra(CanalCobra.Celular, Passo.Diagnosticar));
    Verdade(r.Saida.Contains("ip addr"), r.Saida);
    Verdade(Cobra.DicaAtual(r.Mundo, Passo.Comprovar).Contains("não prova"), "comprovar");
    foreach (var p in PrimeirosPassos.Ordem)
        Verdade(Cobra.DicaAtual(m, p).Length > 0, $"sem dica para {p}");
});

Teste("sem o passo, a Cobra percebe pelo mundo o cabo solto e o roteador caído", () =>
{
    var m = PrimeirosPassos.MundoInicial();
    Verdade(Cobra.DicaAtual(m).Contains("sem rede"), "cabo solto");
    var caido = A(Homelab.CriarMundo(), new Acao.Roteador(false));
    Verdade(Cobra.DicaAtual(caido).Contains("Wi-Fi"), "roteador caído");
    Verdade(Cobra.DicaAtual(Homelab.CriarMundo()).Contains("portal.conf"), "implantação");
});

Teste("pedido de ajuda na conversa vira dica; outra fala recebe o objetivo atual", () =>
{
    var m = Homelab.CriarMundo();
    var ajuda = Homelab.Aplicar(m, new Acao.FalarComCobra("Travei, me dá uma DICA", CanalCobra.Celular));
    Verdade(ajuda.Saida.StartsWith("Observe"), ajuda.Saida);
    Igual(1, ajuda.Mundo.Cobra.DicasNoTopico);
    var papo = Homelab.Aplicar(m, new Acao.FalarComCobra("bom dia", CanalCobra.Pc));
    Verdade(papo.Saida.Contains(Homelab.ObjetivoAtual(m)), papo.Saida);
    Igual(0, papo.Mundo.Cobra.DicasNoTopico);
});

Teste("texto longo para a Cobra é cortado", () =>
{
    var m = A(Homelab.CriarMundo(), new Acao.FalarComCobra(new string('a', 900), CanalCobra.Pc));
    Igual(Cobra.LimiteTexto, m.Cobra.Historico[0].Texto.Length);
});

Teste("verificação recusada: a Cobra comenta cada falso sucesso sem avançar a geração", () =>
{
    void Comenta(Mundo m, string trecho)
    {
        var r = Homelab.Aplicar(m, new Acao.Verificar());
        Verdade(!r.Aceita, $"falso sucesso aceito ({trecho})");
        Igual(m.Geracao, r.Mundo.Geracao, "geração");
        var ultima = r.Mundo.Cobra.Historico.LastOrDefault();
        Verdade(ultima is { Autor: AutorCobra.Cobra, Canal: CanalCobra.Pc }, $"sem comentário da Cobra ({trecho})");
        Verdade(ultima!.Texto.Contains(trecho), $"comentário: {ultima.Texto}");
    }
    var pronto = A(A(Homelab.CriarMundo(), new Acao.Editar(Servidor, "/etc/portal.conf", "root=/srv/portal\n")), new Acao.Servico("start"));
    Comenta(Homelab.CriarMundo(), "teste nenhum");
    Comenta(Cmd(EmIncidente(), Pc, "curl http://portal.lab"), "HTTP 200");
    Comenta(Cmd(pronto, Pc, "curl http://192.168.10.20"), "IP");
    Comenta(Cmd(pronto, Servidor, "curl http://portal.lab"), "servidor");
    Comenta(A(Cmd(pronto, Pc, "curl http://portal.lab"), new Acao.Servico("restart")), "antes da última mudança");
    Comenta(Cmd(Homelab.CriarMundo(), Pc, "curl http://portal.lab"), "nem deu certo");
});

Teste("verificar de novo a mesma recusa não repete o comentário da Cobra", () =>
{
    var m = A(Homelab.CriarMundo(), new Acao.Verificar());
    m = A(m, new Acao.Verificar());
    Igual(1, m.Cobra.Historico.Count);
});

Teste("verificação aceita não gera comentário de recusa", () =>
{
    Igual(0, Implantado().Cobra.Historico.Count);
});

// ---------- Rede: roteador e Wi-Fi do celular ----------

Teste("Wi-Fi do celular segue o roteador; o cabo do computador não importa", () =>
{
    var m = Homelab.CriarMundo();
    Verdade(Rede.WifiConectado(m), "Wi-Fi com roteador ligado");
    Igual(Rede.SinalMaximo, Rede.SinalWifi(m));
    var semCabo = A(m, new Acao.Cabo(false));
    Verdade(Rede.WifiConectado(semCabo), "cabo solto derrubou o Wi-Fi");
    var caido = A(m, new Acao.Roteador(false));
    Verdade(!Rede.WifiConectado(caido), "Wi-Fi com roteador desligado");
    Igual(0, Rede.SinalWifi(caido));
});

Teste("reflexão final só aparece no Papo depois da primeira resposta à gráfica", () =>
{
    var m = Cmd(A(EmIncidente(), new Acao.Dns(null)), Pc, "curl http://portal.lab");
    m = A(m, new Acao.Verificar());
    Verdade(Homelab.PodeRefletir(m), "recuperado não pode refletir");
    Verdade(!Narrativa.OfereceReflexao(m, null), "reflexão oferecida sem resposta à gráfica (tutorial pulado)");
    Verdade(!Narrativa.OfereceReflexao(m, "inventada"), "resposta desconhecida liberou a reflexão");
    Verdade(Narrativa.OfereceReflexao(m, Narrativa.RespostasGrafica[0].Id), "respondeu e não pode refletir");
    Verdade(!Narrativa.OfereceReflexao(Implantado(), Narrativa.RespostasGrafica[0].Id), "reflexão antes da recuperação");
});

// ---------- Lugares: Mapa do celular ----------

Teste("o jogo começa no quarto", () =>
{
    Igual(Local.Quarto, Homelab.CriarMundo().Local);
    Igual(Local.Quarto, EstadoJogo.Novo().Mundo.Local);
});

Teste("ir a outro lugar troca o Local sem avançar a geração nem mexer no homelab", () =>
{
    var m = Implantado();
    var r = Homelab.Aplicar(m, new Acao.IrPara(Local.Colegio));
    Verdade(r.Aceita, r.Saida);
    Igual(Local.Colegio, r.Mundo.Local);
    Igual(m.Geracao, r.Mundo.Geracao, "geração");
    Igual(m.Etapa, r.Mundo.Etapa, "etapa");
    Verdade(ReferenceEquals(m.Arquivos, r.Mundo.Arquivos), "arquivos mudaram");
    Igual(m.UltimaEvidencia, r.Mundo.UltimaEvidencia, "evidência");
    var volta = A(A(r.Mundo, new Acao.IrPara(Local.Grafica)), new Acao.IrPara(Local.Quarto));
    Igual(Local.Quarto, volta.Local);
    Igual(m, volta, "ida e volta mudou o mundo");
});

Teste("evidência continua atual depois de ir e voltar, e antiga continua antiga", () =>
{
    var m = Cmd(EmIncidente(), Pc, "curl http://portal.lab");
    var fora = A(m, new Acao.IrPara(Local.Grafica));
    var r = Homelab.Aplicar(A(fora, new Acao.IrPara(Local.Quarto)), new Acao.Verificar());
    Verdade(!r.Aceita, "a página de manutenção passou a valer depois da viagem");
    var corrigido = Cmd(A(m, new Acao.Dns(null)), Pc, "curl http://portal.lab");
    var ida = A(A(corrigido, new Acao.IrPara(Local.Colegio)), new Acao.IrPara(Local.Quarto));
    Verdade(Homelab.EvidenciaAtual(ida), "a viagem invalidou a evidência atual");
    Igual(Etapa.Concluido, A(ida, new Acao.Verificar()).Etapa);
});

Teste("ir para onde já se está é recusado e não muda nada", () =>
{
    var m = Homelab.CriarMundo();
    var r = Homelab.Aplicar(m, new Acao.IrPara(Local.Quarto));
    Verdade(!r.Aceita, "aceitou ir para o próprio lugar");
    Verdade(ReferenceEquals(m, r.Mundo), "o mundo mudou");
    Verdade(!Homelab.Aplicar(m, new Acao.IrPara((Local)99)).Aceita, "aceitou um lugar que não existe");
});

Teste("Wi-Fi de casa só existe no quarto; no colégio, o celular pega o do laboratório", () =>
{
    var m = Homelab.CriarMundo();
    var grafica = A(m, new Acao.IrPara(Local.Grafica));
    Verdade(!Rede.WifiConectado(grafica), "Wi-Fi de casa na gráfica");
    Igual(0, Rede.SinalWifi(grafica), "sinal na gráfica");
    var colegio = A(A(m, new Acao.Roteador(false)), new Acao.IrPara(Local.Colegio));
    Verdade(Rede.WifiConectado(colegio), "sem o Wi-Fi do laboratório no colégio");
    var apCaido = colegio with { Laboratorio = colegio.Laboratorio with { PortaApBloqueada = true } };
    Verdade(!Rede.WifiConectado(apCaido), "Wi-Fi no colégio com o access point apagado");
    var volta = A(A(m, new Acao.IrPara(Local.Grafica)), new Acao.IrPara(Local.Quarto));
    Verdade(Rede.WifiConectado(volta), "Wi-Fi não voltou em casa");
    var caido = A(A(m, new Acao.Roteador(false)), new Acao.IrPara(Local.Grafica));
    Verdade(!Rede.WifiConectado(A(caido, new Acao.IrPara(Local.Quarto))), "Wi-Fi em casa com roteador desligado");
});

Teste("roteador caído derruba a rede, avança a geração e reabre a recuperação", () =>
{
    var m = EmIncidente();
    m = A(m, new Acao.Dns(null));
    m = Cmd(m, Pc, "curl http://portal.lab");
    m = A(m, new Acao.Verificar());
    Igual(Etapa.Concluido, m.Etapa);
    var r = Homelab.Aplicar(m, new Acao.Roteador(false));
    Igual(m.Geracao + 1, r.Mundo.Geracao);
    Igual(Etapa.Incidente, r.Mundo.Etapa);
    var caido = r.Mundo;
    Verdade(!Homelab.Aplicar(caido, new Acao.Comando(Pc, "ping 192.168.10.1")).Aceita, "ping sem roteador");
    Verdade(!Homelab.Aplicar(caido, new Acao.Comando(Pc, "curl http://portal.lab")).Aceita, "curl sem roteador");
    Verdade(!Homelab.Alcanca(caido, Servidor), "estação alcança o servidor sem roteador");
    Igual(caido.Geracao, A(caido, new Acao.Roteador(false)).Geracao, "desligar de novo não muda nada");
    var volta = A(caido, new Acao.Roteador(true));
    volta = Cmd(volta, Pc, "curl http://portal.lab");
    Igual(Etapa.Concluido, A(volta, new Acao.Verificar()).Etapa);
});

EpisodioTestes.Registrar(Teste);
TestesSave.Registrar(Teste);
TestesGrafica.Registrar(Teste);
TestesLaboratorio.Registrar(Teste);
TestesDia.Registrar(Teste);
TestesServidor.Registrar(Teste);
TestesComputadores.Registrar(Teste);
TestesTelecentro.Registrar(Teste);
TestesCorreioInstitucional.Registrar(Teste);
TestesTerminal.Registrar(Teste);
TestesArquivos.Registrar(Teste);
Teste("SI: portal exige hash e TLS da mesma geração, sem aceitar HTTP ou -k", () =>
{
    var m = Implantado();
    bool Pronto(Mundo mundo) => Rotina.Atende(Requisito.PortalSeguro, mundo);
    Verdade(!Pronto(m) && !Pronto(Cmd(m, Pc, "curl https://portal.lab")), "aceitou sem hash");
    var hash = Cmd(m, Servidor, "sha256sum /srv/portal/index.html");
    Verdade(!Pronto(hash) && !Pronto(Cmd(hash, Pc, "curl -k https://portal.lab")), "aceitou sem TLS");
    var invalido = hash with { Servidor = hash.Servidor with { CertificadoConfiavel = false } };
    Verdade(!Pronto(Cmd(invalido, Pc, "curl https://portal.lab")), "certificado inválido");
    var ok = Cmd(hash, Pc, "curl https://portal.lab");
    Verdade(Pronto(ok) && Homelab.EvidenciaAtual(ok), "interferência no tutorial");
    Verdade(!Pronto(ok with { Geracao = ok.Geracao + 1 }), "teste vencido");
    var errado = A(m, new Acao.Editar(Servidor, Seguranca.Portal, "outra página"));
    var resultado = Seguranca.Inspecionar(errado, Pc, Servidor, Seguranca.Portal)!;
    Verdade(resultado.Sha256 != resultado.Referencia, "arquivo adulterado");
    Verdade(Seguranca.Inspecionar(m, Pc, PcGrafica, GraficaBairro.Printers) is null, "arquivo remoto");
    Verdade(!Seguranca.Incidentes(ok with { Geracao = ok.Geracao + 1 }, Pc, Pc).Any(i => i.Atual), "consulta vencida");
});

Teste("SI: migra o chamado pendente de um save anterior sem atribuir comprovação", () =>
{
    var m = Implantado();
    var r = NovaRotina(m).Avancar(60, m).Aceitar(AgendaHomelab.ChamadoPortal).Rotina;
    var e = EstadoJogo.Novo() with { Mundo = m, Rotina = r };
    var raiz = System.Text.Json.Nodes.JsonNode.Parse(Save.Serializar(e))!;
    raiz["versaoConteudo"] = "correio-extensao-1";
    raiz["mundo"]!.AsObject().Remove("seguranca");
    var salvo = Save.Restaurar(raiz.ToJsonString().Replace("PortalSeguro", "PortalComprovado")).Estado!;
    Igual(Requisito.PortalSeguro, Ch(salvo.Rotina, AgendaHomelab.ChamadoPortal).Requisito);
    Verdade(!salvo.Rotina.Concluir(AgendaHomelab.ChamadoPortal, salvo.Mundo).Aceita, "aceitou HTTP legado");
    Igual(13, salvo.Rotina.Agenda.Count(i => i.TopicoEdital != null));
});

Teste("SI: log local disponível com a saída da gráfica bloqueada", () =>
{
    var m = Homelab.CriarMundo() with { Local = Local.Grafica, Grafica = new EstadoGrafica { RoteadorTravado = true } };
    Verdade(!Homelab.Aplicar(m, new Acao.ReiniciarRoteadorGrafica()).Aceita, "perdeu o log");
    m = A(m, new Acao.Comando(RoteadorGrafica, "logread", PcGrafica));
    Verdade(m.Seguranca.LogAntesDoReinicio, "não consultou pela LAN");
    Verdade(!Computadores.Acessivel(m with { Local = Local.Quarto }, Pc, RoteadorGrafica), "permitiu remoto");
});

TestesIntegracao.Registrar(Teste);
TestesPorteSI.Registrar(Teste);
TestesMentoria.Registrar(Teste);

var falhas = 0;
foreach (var (nome, corpo) in testes)
{
    try { corpo(); Console.WriteLine($"ok    {nome}"); }
    catch (Exception e) { falhas++; Console.WriteLine($"FALHA {nome}\n      {e.Message}"); }
}
Console.WriteLine($"\n{testes.Count - falhas}/{testes.Count} testes aprovados");
return falhas == 0 ? 0 : 1;
