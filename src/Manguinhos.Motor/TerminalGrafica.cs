namespace Manguinhos.Motor;

/// <summary>
/// Comandos do terminal nas máquinas da gráfica: o PC do balcão (fila de impressão e disco) e o roteador (log e reboot).
/// Mesmo espírito do <see cref="Terminal"/>: subconjunto educativo, nada de shell real.
/// </summary>
public static class TerminalGrafica
{
    public const string AjudaPc =
        "Comandos: help, pwd, ls [DIR], cat CAMINHO, ip addr, ping DESTINO,\n" +
        "lpstat [-p|-o|-v], lp ARQUIVO, cancel NÚMERO, lpadmin -p multifuncional -u allow:balcao,\n" +
        "df -h [CAMINHO], du -sh CAMINHO, rm -r CAMINHO, gio trash --empty,\n" +
        "echo 'TEXTO' > CAMINHO";

    public const string AjudaRoteador =
        "Comandos: help, ls [DIR], cat CAMINHO, ip addr, ping DESTINO, logread, uptime, reboot";

    internal static Resultado Interpretar(Mundo m, MaquinaId maq, string entrada)
    {
        if (entrada.Length == 0) return new Resultado(m, "");
        if (!GraficaBairro.Alcanca(m, maq)) return GraficaBairro.SemAcesso(m, maq);
        var r = Comando(m, maq, entrada);
        return r with { Mundo = GraficaBairro.RegistrarRemoto(r.Mundo, maq, entrada) };
    }

    static Resultado Comando(Mundo m, MaquinaId maq, string entrada)
    {
        if (entrada.StartsWith("echo ")) return Terminal.Echo(m, maq, entrada);
        var p = entrada.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        string Arg(int i) => i < p.Length ? p[i] : "";
        var pc = maq == MaquinaId.PcGrafica;

        switch (p[0])
        {
            case "help" or "ajuda": return new Resultado(m, pc ? AjudaPc : AjudaRoteador);
            case "pwd": return new Resultado(m, pc ? "/home/balcao" : "/root");
            case "ls": return new Resultado(m, Terminal.Listar(m, maq, p.Length > 1 ? Arg(1) : "/"));
            case "cat":
                return m.Ler(maq, Arg(1)) is { } c
                    ? new Resultado(m, c.TrimEnd('\n'))
                    : new Resultado(m, $"cat: {Arg(1)}: arquivo não encontrado", false);
            case "ip" when Arg(1) is "addr" or "a":
                return new Resultado(m, $"1: lo: inet 127.0.0.1/8\n2: {(pc ? "eth0" : "br-lan")}: inet {Homelab.DaMaquina(maq).Ip}/24");
            case "ping" when p.Length > 1: return GraficaBairro.Ping(m, maq, Arg(1));
        }

        if (pc)
            switch (p[0])
            {
                case "lpadmin" when p is ["lpadmin", "-p", GraficaBairro.Fila, "-u", "allow:balcao"]:
                    return new(GraficaBairro.Alterado(m with { Seguranca = m.Seguranca with { AcessoBalcao = true } }),
                        "Fila restrita à conta balcao.");
                case "lpstat" when Arg(1) == "-p": return new Resultado(m, GraficaBairro.EstadoFila(m) + (m.Seguranca.AcessoBalcao ? "\nAcesso: balcao" : "\nAcesso irrestrito"));
                case "lpstat" when Arg(1) == "-v": return new Resultado(m, $"dispositivo para {GraficaBairro.Fila}: ipp://{GraficaBairro.DestinoDaFila(m) ?? "?"}/ipp/print");
                case "lpstat" when Arg(1) is "" or "-o": return new Resultado(m, GraficaBairro.ListarFila(m));
                case "lp" when p.Length > 1:
                    // lp -d multifuncional ARQUIVO ou lp ARQUIVO: a fila é uma só.
                    var arquivo = Arg(1) == "-d" ? Arg(3) : Arg(1);
                    if (Arg(1) == "-d" && Arg(2) != GraficaBairro.Fila) return new Resultado(m, $"lp: O destino {Arg(2)} não existe.", false);
                    return GraficaBairro.Imprimir(m, arquivo);
                case "cancel" when p.Length > 1: return GraficaBairro.Cancelar(m, Arg(1));
                case "df" when Arg(1) == "-h": return GraficaBairro.Df(m, p.Length > 2 ? Arg(2) : null);
                case "du" when Arg(1) == "-sh" && p.Length > 2: return GraficaBairro.Du(m, Arg(2));
                case "rm" when Arg(1) is "-r" or "-rf" && p.Length > 2: return GraficaBairro.Remover(m, string.Join(' ', p[2..]));
                case "rm": return new Resultado(m, "Use rm -r CAMINHO.", false);
                case "gio" when Arg(1) == "trash" && Arg(2) == "--empty": return GraficaBairro.EsvaziarLixeira(m);
            }
        else
            switch (p[0])
            {
                case "logread":
                    return new(m.Grafica.RoteadorTravado ? m with { Seguranca = m.Seguranca with { LogAntesDoReinicio = true } } : m,
                        GraficaBairro.Log(m));
                case "uptime": return new Resultado(m, m.Grafica.RoteadorTravado ? " up 213 days,  load average: 2.91" : " up 0 days,  load average: 0.08");
                case "reboot": return GraficaBairro.ReiniciarRoteador(m, peloTerminal: true);
            }

        return new Resultado(m, $"{p[0]}: comando não disponível nesta máquina. Digite help.", false);
    }
}
