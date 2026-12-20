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
        "getent hosts NOME, host NOME, dig NOME, ping DESTINO, curl URL, sha256sum /srv/portal/index.html,\n" +
        "systemctl status|start|stop|restart|enable|is-enabled portal, journalctl -u portal (no servidor),\n" +
        "no servidor: reboot, firewall-cmd, getenforce, setenforce, ausearch -m avc, ls -Z, restorecon -R, mv, cp -r,\n" +
        "echo 'TEXTO' > CAMINHO";

    public static Resultado Executar(Mundo mundo, MaquinaId maquina, string texto, MaquinaId? estacao = null)
    {
        var entrada = texto.Trim();
        var r = Interpretar(mundo, maquina, entrada);
        var hist = r.Mundo.Historico.Add(new Evento(maquina, entrada, r.Saida, estacao));
        // Cada estação conserva seu próprio limite, inclusive quando o alvo é remoto.
        var excesso = hist.Count(e => e.Estacao == estacao) - Mundo.LimiteHistorico;
        while (excesso-- > 0) hist = hist.RemoveAt(hist.FindIndex(e => e.Estacao == estacao));
        return r with { Mundo = r.Mundo with { Historico = hist } };
    }

    static Resultado Interpretar(Mundo m, MaquinaId maq, string entrada)
    {
        var web = entrada.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        if (maq == MaquinaId.Servidor && web is ["sha256sum", Seguranca.Portal])
        {
            if (!Homelab.Alcanca(m, maq)) return Homelab.SemAcesso(m, maq);
            var resumo = Seguranca.Inspecionar(m, MaquinaId.Pc, maq, Seguranca.Portal);
            if (resumo is null) return new(m, "Página indisponível.", false);
            var confere = resumo.Sha256 == resumo.Referencia;
            return new(m with { Seguranca = m.Seguranca with { HashPortal = confere ? m.Geracao : null } },
                $"{resumo.Sha256}  {Seguranca.Portal}\n{resumo.Estado}", confere);
        }
        if (web.Length >= 2 && web[0] == "curl" && web.Any(a => a.StartsWith("https://portal.lab")))
        {
            if (maq != MaquinaId.Pc || web.Length != 2 || web[1] is not ("https://portal.lab" or "https://portal.lab/"))
                return new(m, "Use curl https://portal.lab pelo PC, sem ignorar a validação TLS.", false);
            // O certificado local só pertence ao servidor do homelab. A simulação não abre conexões.
            var resposta = Homelab.Http(m, maq, web[1]);
            var valido = resposta.Ip == Homelab.DaMaquina(MaquinaId.Servidor).Ip && resposta.Status == 200
                && m.RaizAtiva == "/srv/portal" && resposta.Corpo == Homelab.PaginaPortal;
            return new(m with { Seguranca = m.Seguranca with { TlsPortal = valido ? m.Geracao : null } },
                valido ? "TLS · Certificado local de portal.lab válido\nHTTP 200\n" + resposta.Corpo
                    : resposta.Status == 0 ? resposta.Corpo : "Não foi possível validar o servidor e a página de portal.lab. Confira o nome, o serviço e a raiz.", valido);
        }
        if (web.Length == 2 && web[0] == "curl")
        {
            if (!Homelab.Alcanca(m, maq)) return Homelab.SemAcesso(m, maq);
            if (WebSimulada.Endereco(web[1], out var uri) && Computadores.Perfil(maq).Rede == "casa" && uri.AbsolutePath == "/" &&
                (uri.Host == Homelab.Nome || uri.Host == "localhost" || uri.Host.StartsWith("127.") || Homelab.Maquinas.Any(x => x.Ip == uri.Host)))
            {
                var (novo, r) = Homelab.Testar(m, maq, web[1]);
                if (maq == MaquinaId.Pc && web[1].TrimEnd('/') == Homelab.UrlPortal && m.Seguranca.RecuperacaoAutomatica)
                    novo = novo with { Seguranca = m.Seguranca with { CurlRecuperacao = r.Status == 200 ? m.Geracao : null } };
                return new(novo, r.Status == 0 ? r.Corpo : $"HTTP {r.Status}\n{r.Corpo}", r.Status == 200);
            }
            var pagina = WebSimulada.Consultar(m, maq, web[1]);
            return new(m, $"HTTP {pagina.Status}\n{pagina.Corpo}", pagina.Status == 200);
        }
        if (web.Length >= 2 && WebSimulada.Sites.Any(s => s.Host == web[^1]) &&
            (web.Length == 2 && web[0] is "host" or "dig" || web.Length == 3 && web[0] == "getent" && web[1] == "hosts"))
        {
            var nome = web[^1];
            var ip = web[0] == "getent" ? WebSimulada.Resolver(m, maq, nome) : Computadores.RedeDisponivel(m, maq) ? WebSimulada.Sites.First(s => s.Host == nome).Ip : null;
            if (web[0] is "getent" or "host" or "dig")
            {
                if (!Homelab.Alcanca(m, maq)) return Homelab.SemAcesso(m, maq);
                var saida = ip is null ? "Falha na resolução de nomes." : web[0] switch
                {
                    "getent" => $"{ip}       {nome}",
                    "host" => $"{nome} has address {ip}",
                    _ => $";; ANSWER SECTION:\n{nome}. 300 IN A {ip}",
                };
                return new(m, saida, ip is not null);
            }
        }
        if (GraficaBairro.EhDaGrafica(maq)) return TerminalGrafica.Interpretar(m, maq, entrada);
        if (LaboratorioColegio.EhDoLaboratorio(maq)) return TerminalLaboratorio.Interpretar(m, maq, entrada);
        if (RedeTelecentro.Contem(maq)) return RedeTelecentro.Terminal(m, maq, entrada);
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
            case "ls" when Arg(1) is not ("-Z" or "-lZ" or "-dZ"): return new Resultado(m, Listar(m, maq, p.Length > 1 ? Arg(1) : "/"));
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
            case "systemctl" when maq == MaquinaId.Servidor && Arg(1) == "enable" && Arg(2) == "--now" && Arg(3) == "portal":
                var habilitado = ServidorCasa.Habilitar(m, true);
                var iniciado = Homelab.Servico(habilitado.Mundo, "start");
                return new Resultado(iniciado.Mundo with { Seguranca = m.Seguranca with { RecuperacaoAutomatica = true, CurlRecuperacao = null } }, string.Join('\n', new[] { habilitado.Saida, iniciado.Saida }.Where(s => s.Length > 0)));
            case "systemctl" when maq == MaquinaId.Servidor && Arg(1) is "enable" or "disable" && Arg(2) == "portal":
                return ServidorCasa.Habilitar(m, Arg(1) == "enable");
            case "systemctl" when maq == MaquinaId.Servidor && Arg(1) == "is-enabled" && Arg(2) == "portal":
                return new Resultado(m, m.Servidor.Habilitado ? "enabled" : "disabled");
            case "systemctl" when maq == MaquinaId.Servidor && Arg(2) == "portal":
                return Homelab.Servico(m, Arg(1));
            case "reboot" when maq == MaquinaId.Servidor:
                return new Resultado(ServidorCasa.Reiniciar(m, "reboot"), "Connection to 192.168.10.20 closed by remote host.\nO servidor reiniciou e você reconectou.");
            case "firewall-cmd" when maq == MaquinaId.Servidor:
                return ServidorCasa.FirewallCmd(m, p[1..]);
            case "getenforce" when maq == MaquinaId.Servidor:
                return new Resultado(m, m.Servidor.Enforcing ? "Enforcing" : "Permissive");
            case "setenforce" when maq == MaquinaId.Servidor:
                return ServidorCasa.SetEnforce(m, Arg(1));
            case "ausearch" when maq == MaquinaId.Servidor && Arg(1) == "-m" && Arg(2).Equals("avc", StringComparison.OrdinalIgnoreCase):
                var avc = (m.Ler(maq, ServidorCasa.Audit) ?? "").TrimEnd('\n');
                return new Resultado(m, avc.Length == 0 ? "<no matches>" : avc);
            case "ls" when maq == MaquinaId.Servidor && Arg(1) is "-Z" or "-lZ" or "-dZ":
                return ServidorCasa.ListarContextos(m, p.Length > 2 ? Arg(2) : "/");
            case "restorecon" when maq == MaquinaId.Servidor && Arg(1) is "-R" or "-Rv" or "-v":
                return ServidorCasa.Restorecon(m, Arg(2));
            case "restorecon" when maq == MaquinaId.Servidor && p.Length > 1:
                return ServidorCasa.Restorecon(m, Arg(1));
            case "mv" when maq == MaquinaId.Servidor && p.Length == 3:
                return ServidorCasa.MoverOuCopiar(m, Arg(1), Arg(2), mover: true, recursivo: false);
            case "cp" when maq == MaquinaId.Servidor && p.Length >= 3:
                var recursivo = Arg(1) is "-r" or "-R" or "-a";
                return ServidorCasa.MoverOuCopiar(m, Arg(recursivo ? 2 : 1), Arg(recursivo ? 3 : 2), mover: false, recursivo);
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
