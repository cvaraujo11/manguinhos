using System.Text;

namespace Manguinhos.Motor;

/// <summary>
/// Subconjunto educativo de comandos sobre o mundo simulado.
/// Não executa shell, pipes, scripts nem programas do sistema real.
/// </summary>
public static class Terminal
{
    public const string Ajuda =
        "Comandos: help, pwd, ls [DIR], cat CAMINHO, ip addr,\n" +
        "getent hosts NOME, host NOME, dig NOME, ping DESTINO, curl URL,\n" +
        "systemctl status|start|stop|restart portal, journalctl -u portal (no servidor),\n" +
        "echo 'TEXTO' > CAMINHO";

    public static Resultado Executar(Mundo mundo, MaquinaId maquina, string texto)
    {
        var entrada = texto.Trim();
        var r = Interpretar(mundo, maquina, entrada);
        var hist = r.Mundo.Historico.Add(new Evento(maquina, entrada, r.Saida));
        if (hist.Count > Mundo.LimiteHistorico) hist = hist.RemoveRange(0, hist.Count - Mundo.LimiteHistorico);
        return r with { Mundo = r.Mundo with { Historico = hist } };
    }

    static Resultado Interpretar(Mundo m, MaquinaId maq, string entrada)
    {
        if (GraficaBairro.EhDaGrafica(maq)) return TerminalGrafica.Interpretar(m, maq, entrada);
        if (LaboratorioColegio.EhDoLaboratorio(maq)) return TerminalLaboratorio.Interpretar(m, maq, entrada);
        if (entrada.Length == 0) return new Resultado(m, "");
        // A estação acessa o roteador e o servidor pela rede, a partir do computador.
        if (!Homelab.Alcanca(m, maq)) return Homelab.SemAcesso(m, maq);
        if (entrada.StartsWith("echo ")) return Echo(m, maq, entrada);

        var p = entrada.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        string Arg(int i) => i < p.Length ? p[i] : "";

        switch (p[0])
        {
            case "help" or "ajuda": return new Resultado(m, Ajuda);
            case "pwd": return new Resultado(m, "/root");
            case "ls": return new Resultado(m, Listar(m, maq, p.Length > 1 ? Arg(1) : "/"));
            case "cat":
                return m.Ler(maq, Arg(1)) is { } c
                    ? new Resultado(m, c.TrimEnd('\n'))
                    : new Resultado(m, $"cat: {Arg(1)}: arquivo não encontrado", false);
            case "ip" when Arg(1) is "addr" or "a":
                var eu = Homelab.DaMaquina(maq);
                return new Resultado(m, Homelab.SemRede(m, maq)
                    ? "1: lo: inet 127.0.0.1/8\n2: eth0: <NO-CARRIER,BROADCAST,MULTICAST,UP> state DOWN (sem endereço IPv4)"
                    : $"1: lo: inet 127.0.0.1/8\n2: eth0: inet {eu.Ip}/24");
            case "getent" when Arg(1) == "hosts":
                return Homelab.ResolverLocal(m, maq, Arg(2)) is { } ip
                    ? new Resultado(m, $"{ip}       {Arg(2)}")
                    : new Resultado(m, "", false);
            case "host" or "dig" when Homelab.SemRede(m, maq):
                return new Resultado(m, $";; communications error to {Homelab.DaMaquina(MaquinaId.Roteador).Ip}#53: network unreachable", false);
            case "host":
                return Homelab.ResolverDns(m, Arg(1)) is { } ipd
                    ? new Resultado(m, $"{Arg(1)} has address {ipd}")
                    : new Resultado(m, $"Host {Arg(1)} not found: 3(NXDOMAIN)", false);
            case "dig":
                var ipg = Homelab.ResolverDns(m, Arg(1));
                return new Resultado(m, $";; QUESTION SECTION:\n;{Arg(1)}. IN A\n\n;; ANSWER SECTION:\n" +
                    (ipg is null ? "" : $"{Arg(1)}. 300 IN A {ipg}\n") + $";; SERVER: {Homelab.DaMaquina(MaquinaId.Roteador).Ip}#53");
            case "ping":
                var alvo = Arg(1).All(c => char.IsDigit(c) || c == '.') ? Arg(1) : Homelab.ResolverLocal(m, maq, Arg(1));
                if (alvo is null) return new Resultado(m, $"ping: {Arg(1)}: Nome ou serviço desconhecido", false);
                var local = alvo == "127.0.0.1" || alvo == Homelab.DaMaquina(maq).Ip;
                if (!local && Homelab.SemRede(m, maq)) return new Resultado(m, "ping: connect: Network is unreachable", false);
                var existe = local || Homelab.Maquinas.Any(x => x.Ip == alvo);
                return new Resultado(m, existe
                    ? $"PING {Arg(1)} ({alvo}): 64 bytes from {alvo}: icmp_seq=1 ttl=64 time=0.4 ms"
                    : $"PING {Arg(1)} ({alvo}): Destination Host Unreachable", existe);
            case "curl":
                if (!Arg(1).StartsWith("http://")) return new Resultado(m, "Use curl http://ENDEREÇO", false);
                var (novo, resp) = Homelab.Testar(m, maq, Arg(1));
                return new Resultado(novo, resp.Status == 0 ? resp.Corpo : $"HTTP {resp.Status}\n{resp.Corpo}", resp.Status == 200);
            case "systemctl" when maq == MaquinaId.Servidor && Arg(2) == "portal":
                return Homelab.Servico(m, Arg(1));
            case "journalctl" when maq == MaquinaId.Servidor && Arg(1) == "-u" && Arg(2) == "portal":
                return new Resultado(m, m.Journal.Count == 0 ? "-- Sem registros --" : string.Join('\n', m.Journal));
            case "systemctl" or "journalctl":
                return new Resultado(m, "O serviço portal existe apenas no servidor.", false);
            default:
                return new Resultado(m, $"{p[0]}: comando não disponível neste laboratório. Digite help.", false);
        }
    }

    internal static Resultado Echo(Mundo m, MaquinaId maq, string entrada)
    {
        var i = entrada.LastIndexOf('>');
        if (i < 0) return new Resultado(m, entrada["echo ".Length..].Trim().Trim('\'', '"'));
        var conteudo = entrada["echo ".Length..i].Trim();
        var caminho = entrada[(i + 1)..].Trim();
        if (conteudo.Length < 2 || conteudo[0] != conteudo[^1] || conteudo[0] is not ('\'' or '"'))
            return new Resultado(m, "Use echo 'CONTEÚDO' > CAMINHO, com o texto entre aspas.", false);
        return Homelab.Editar(m, maq, caminho, conteudo[1..^1] + "\n");
    }

    internal static string Listar(Mundo m, MaquinaId maq, string dir)
    {
        var prefixo = $"{maq}:" + (dir.EndsWith('/') ? dir : dir + "/");
        var nomes = new SortedSet<string>();
        foreach (var chave in m.Arquivos.Keys.Where(k => k.StartsWith(prefixo)))
            nomes.Add(chave[prefixo.Length..].Split('/')[0]);
        if (nomes.Count == 0) return $"ls: {dir}: diretório vazio ou inexistente";
        var sb = new StringBuilder();
        foreach (var n in nomes) sb.Append(n).Append("  ");
        return sb.ToString().TrimEnd();
    }
}
