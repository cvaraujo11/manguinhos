using System.Collections.Immutable;
using System.Text.Json.Nodes;
using Manguinhos.Motor;
using static Manguinhos.Motor.MaquinaId;

/// <summary>Testes de produtividade do terminal: histórico, pesquisa reversa, autocompletar seguro e identidade.</summary>
static class TestesTerminal
{
    static void Verdade(bool cond, string msg) { if (!cond) throw new Exception(msg); }
    static void Igual<T>(T esperado, T obtido, string msg)
    {
        if (!EqualityComparer<T>.Default.Equals(esperado, obtido))
            throw new Exception($"{msg}: esperado <{esperado}>, obtido <{obtido}>");
    }

    public static void Registrar(Action<string, Action> Teste)
    {
        Teste("Terminal: histórico ignora vazios, deduplica consecutivos e respeita limite", () =>
        {
            var h = ImmutableList<string>.Empty;
            h = TerminalProdutividade.RegistrarComando(h, "   ");
            Igual(0, h.Count, "comando vazio ignorado");
            h = TerminalProdutividade.RegistrarComando(h, "pwd");
            h = TerminalProdutividade.RegistrarComando(h, "pwd");
            Igual(1, h.Count, "duplicata consecutiva ignorada");
            h = TerminalProdutividade.RegistrarComando(h, "ls /etc");
            h = TerminalProdutividade.RegistrarComando(h, "pwd");
            Igual(3, h.Count, "duplicata não consecutiva preservada");

            for (var i = 0; i < TerminalProdutividade.LimiteHistorico + 25; i++)
                h = TerminalProdutividade.RegistrarComando(h, $"cmd-{i}");
            Igual(TerminalProdutividade.LimiteHistorico, h.Count, "limite respeitado");
            Igual($"cmd-{TerminalProdutividade.LimiteHistorico + 24}", h[^1], "mais recente mantido");
        });

        Teste("Terminal: pesquisa reversa incremental e múltiplas ocorrências", () =>
        {
            var h = ImmutableList.Create("ip addr", "ls /etc", "ping 192.168.10.20", "cat /etc/hosts", "ping 192.168.10.1");
            var (i1, c1) = TerminalProdutividade.PesquisarReverso(h, "ping", h.Count - 1);
            Igual(4, i1, "primeira ocorrência reversa");
            Igual("ping 192.168.10.1", c1, "comando mais recente");
            var (i2, c2) = TerminalProdutividade.PesquisarReverso(h, "PING", i1 - 1);
            Igual(2, i2, "segunda ocorrência case-insensitive");
            Igual("ping 192.168.10.20", c2, "comando anterior");
            var (i3, c3) = TerminalProdutividade.PesquisarReverso(h, "inexistente", h.Count - 1);
            Igual(-1, i3, "sem correspondência retorna -1");
            Verdade(c3 is null, "sem correspondência retorna null");
        });

        Teste("Terminal: histórico persistido por computador e compatível com save antigo", () =>
        {
            var m = Homelab.CriarMundo();
            var ePc = Computadores.Estado(m, Pc) with { HistoricoTerminal = ImmutableList.Create("ip addr", "ls /etc") };
            var m2 = Computadores.Guardar(m, Pc, ePc).Mundo;
            var salvo = Save.Serializar(EstadoJogo.Novo() with { Mundo = m2 });
            var lido = Save.Restaurar(salvo);
            Verdade(lido.Estado is not null, lido.Mensagem ?? "");
            Igual(2, Computadores.Estado(lido.Estado!.Mundo, Pc).HistoricoTerminal!.Count, "histórico do PC restaurado");
            Verdade(Computadores.Estado(lido.Estado!.Mundo, Servidor).HistoricoTerminal is null, "outro computador isolado");

            // Save legado sem campo HistoricoTerminal
            var json = JsonNode.Parse(salvo)!.AsObject();
            var estacoes = json["mundo"]!["estacoes"]!.AsObject();
            estacoes["Pc"]!.AsObject().Remove("historicoTerminal");
            estacoes["Pc"]!.AsObject().Remove("HistoricoTerminal");
            var legado = Save.Restaurar(json.ToJsonString());
            Verdade(legado.Estado is not null, "save sem HistoricoTerminal deve continuar válido");
            Verdade(Computadores.Estado(legado.Estado!.Mundo, Pc).HistoricoTerminal is null, "campo ausente vira null");

            // Validação de histórico inválido
            var excesso = Enumerable.Range(0, TerminalProdutividade.LimiteHistorico + 1).Select(i => $"echo {i}").ToImmutableList();
            Verdade(Computadores.Problema(ePc with { HistoricoTerminal = excesso }) is not null, "excesso deve ser rejeitado");
            Verdade(Computadores.Problema(ePc with { HistoricoTerminal = ImmutableList.Create(" ") }) is not null, "entrada vazia deve ser rejeitada");
        });

        Teste("Terminal: autocompletar comandos, argumentos e caminhos com prefixo comum", () =>
        {
            var m = Homelab.CriarMundo();
            var unico = TerminalProdutividade.Autocompletar(m, Pc, Pc, "/root", "get", 3);
            Verdade(unico.Unica && unico.LinhaCompleta == "getent ", "comando único completa com espaço");

            var sys = TerminalProdutividade.Autocompletar(m, Pc, Servidor, "/root", "sys", 3);
            Verdade(sys.Unica && sys.LinhaCompleta == "systemctl ", "servidor inclui systemctl");
            var multi = TerminalProdutividade.Autocompletar(m, Pc, Servidor, "/root", "c", 1);
            Verdade(!multi.Unica && multi.Opcoes.Contains("cat") && multi.Opcoes.Contains("curl") && multi.Opcoes.Contains("cp"), "múltiplas correspondências para c");

            var sub = TerminalProdutividade.Autocompletar(m, Pc, Servidor, "/root", "systemctl st", 12);
            Verdade(sub.Opcoes.Contains("start") && sub.Opcoes.Contains("status") && sub.Opcoes.Contains("stop"), "subcomandos systemctl");
            Igual("systemctl st", sub.PrefixoComum == "st" ? "systemctl st" : sub.LinhaCompleta, "prefixo comum preservado");

            var vazio = TerminalProdutividade.Autocompletar(m, Pc, Pc, "/root", "zzzzzz", 6);
            Igual(0, vazio.Opcoes.Length, "sem correspondência retorna vazio");
            Igual("zzzzzz", vazio.LinhaCompleta, "sem correspondência mantém linha");

            var arq = TerminalProdutividade.Autocompletar(m, Pc, Pc, "/root", "cat /etc/h", 10);
            Verdade(arq.Opcoes.Contains("/etc/hosts"), "caminho de arquivo acessível é completado");
        });

        Teste("Terminal: autocompletar não expõe arquivos de máquina inacessível", () =>
        {
            var m = Homelab.CriarMundo();
            // Do PC de casa sem acesso ao laboratório do colégio (outro local).
            var semAcesso = TerminalProdutividade.Autocompletar(m, Pc, Pc05Lab, "/home/aluno", "cat /", 5);
            Igual(0, semAcesso.Opcoes.Length, "máquina inacessível não revela arquivos");
            Verdade(semAcesso.Bloqueado, "sinaliza acesso bloqueado");

            // Com a rede de casa caída, o servidor não pode vazar caminhos.
            var semRede = Homelab.Aplicar(m, new Acao.Cabo(false)).Mundo;
            var rem = TerminalProdutividade.Autocompletar(semRede, Pc, Servidor, "/root", "cat /", 5);
            Igual(0, rem.Opcoes.Length, "servidor sem rede não revela caminhos");
            Verdade(rem.Bloqueado, "sinaliza bloqueio sem rede");
        });

        Teste("Terminal: identidade de sessão, prompt remoto e resolução de diretório", () =>
        {
            var m = Homelab.CriarMundo();
            var promptLocal = TerminalProdutividade.Prompt(m, Pc, Pc, "/root");
            Igual("protagonista@pc-casa:~$", promptLocal, "prompt local com conta conectada");
            Verdade(!TerminalProdutividade.EhRemota(Pc, Pc), "PC local não é remoto");

            var promptRemoto = TerminalProdutividade.Prompt(m, Pc, Servidor, "/root");
            Igual("root@servidor:~#", promptRemoto, "prompt remoto no servidor");
            Verdade(TerminalProdutividade.EhRemota(Pc, Servidor), "servidor a partir do PC é remoto");

            var dirEtc = TerminalProdutividade.ResolverDiretorio(m, Pc, Pc, "/root", "/etc");
            Igual("/etc", dirEtc, "cd /etc válido");
            var dirRaiz = TerminalProdutividade.ResolverDiretorio(m, Pc, Pc, "/etc", "..");
            Igual("/", dirRaiz, "cd .. volta para raiz");
            var dirHome = TerminalProdutividade.ResolverDiretorio(m, Pc, Pc, "/etc", "~");
            Igual("/root", dirHome, "cd ~ volta para home");
            Verdade(TerminalProdutividade.ResolverDiretorio(m, Pc, Pc, "/root", "/nao-existe") is null, "diretório inexistente retorna null");
        });
    }
}
