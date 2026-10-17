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

var falhas = 0;
foreach (var (nome, corpo) in testes)
{
    try { corpo(); Console.WriteLine($"ok    {nome}"); }
    catch (Exception e) { falhas++; Console.WriteLine($"FALHA {nome}\n      {e.Message}"); }
}
Console.WriteLine($"\n{testes.Count - falhas}/{testes.Count} testes aprovados");
return falhas == 0 ? 0 : 1;
