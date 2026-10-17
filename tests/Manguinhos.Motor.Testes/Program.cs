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
    m = A(m, new Acao.Editar(Servidor, "/srv/portal/index.html", "<h1>Portal</h1> app=nodo-homelab"));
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

Teste("os-release do Fedora é somente leitura", () =>
{
    var m = Homelab.CriarMundo();
    Verdade(Homelab.Aplicar(m, new Acao.Comando(Pc, "cat /etc/os-release")).Saida.Contains("Fedora"), "cat");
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

var falhas = 0;
foreach (var (nome, corpo) in testes)
{
    try { corpo(); Console.WriteLine($"ok    {nome}"); }
    catch (Exception e) { falhas++; Console.WriteLine($"FALHA {nome}\n      {e.Message}"); }
}
Console.WriteLine($"\n{testes.Count - falhas}/{testes.Count} testes aprovados");
return falhas == 0 ? 0 : 1;
