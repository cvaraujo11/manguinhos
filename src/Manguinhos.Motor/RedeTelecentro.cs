using System.Collections.Immutable;

namespace Manguinhos.Motor;

public sealed record PostoTelecentro(string Codigo, MaquinaId Id, string Funcao, string Rede, string Ip);

/// <summary>Identidades do telecentro; a planta posiciona os postos, mas não recria seus dados.</summary>
public static class RedeTelecentro
{
    public static readonly ImmutableArray<PostoTelecentro> Postos = Enumerable.Range(1, 10)
        .Select(i => new PostoTelecentro($"P{i:00}", (MaquinaId)((int)MaquinaId.Pc01Telecentro + i - 1),
            "Acesso público", "telecentro-publico", $"10.42.10.{9+i}"))
        .Concat(new[]
        {
            new PostoTelecentro("E01", MaquinaId.PcEquipe01Telecentro, "Extensão e pesquisa", "telecentro", "10.42.20.30"),
            new PostoTelecentro("E02", MaquinaId.PcEquipe02Telecentro, "Extensão e pesquisa", "telecentro", "10.42.20.31"),
            new PostoTelecentro("A01", MaquinaId.PcAtendimentoTelecentro, "Atendimento", "telecentro", "10.42.20.40"),
        }).ToImmutableArray();
    public static readonly ImmutableArray<Maquina> Maquinas = Postos.Select(p => new Maquina(p.Id, $"Telecentro · {p.Codigo} · {p.Funcao}", p.Ip)).ToImmutableArray();
    public static bool Contem(MaquinaId id) => Postos.Any(p => p.Id == id);
    public static PostoTelecentro Posto(MaquinaId id) => Postos.First(p => p.Id == id);
    public const string Objetivo = "Acesso comunitário, oficinas, extensão e pesquisa. Consulte http://telecentro.sistemas no navegador.";

    public static ImmutableDictionary<string, string> ArquivosIniciais()
    {
        var arquivos = ImmutableDictionary.CreateBuilder<string, string>();
        foreach (var posto in Postos)
        {
            arquivos[Mundo.Chave(posto.Id, "/etc/hosts")] = "127.0.0.1 localhost\n";
            arquivos[Mundo.Chave(posto.Id, "/etc/os-release")] = "NAME=\"MouriscoOS\"\nID=mouriscoos\n";
            arquivos[Mundo.Chave(posto.Id, "/home/telecentro/notas.txt")] = $"{posto.Codigo} · {posto.Funcao}\nFundação Manguinhos\n";
            arquivos[Mundo.Chave(posto.Id, "/home/telecentro/boas-vindas.txt")] = Objetivo + "\n\n" + WebSimulada.Credito + "\nCooperação: Colégio Imperial e Universidade Federal da Guanabara.\n";
        }
        return arquivos.ToImmutable();
    }

    public static ImmutableHashSet<string> SomenteLeitura => Postos.SelectMany(p => new[]
    {
        Mundo.Chave(p.Id, "/etc/os-release"), Mundo.Chave(p.Id, "/home/telecentro/boas-vindas.txt"),
    }).ToImmutableHashSet();

    internal static Resultado Terminal(Mundo m, MaquinaId id, string entrada)
    {
        if (m.Local != Local.Telecentro) return new(m, "Esta máquina fica no telecentro. Vá até lá pelo Mapa.", false);
        if (entrada.Length == 0) return new(m, "");
        var p = entrada.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        string Arg(int i) => i < p.Length ? p[i] : "";
        if (entrada.StartsWith("echo ")) return Motor.Terminal.Echo(m, id, entrada);
        switch (p[0])
        {
            case "help" or "ajuda": return new(m, "Comandos: pwd, ls [DIR], cat CAMINHO, ip addr, ping DESTINO, host NOME, dig NOME, getent hosts NOME, curl URL, echo 'TEXTO' > CAMINHO");
            case "pwd": return new(m, "/home/telecentro");
            case "ls": return new(m, Motor.Terminal.Listar(m, id, p.Length > 1 ? Arg(1) : "/home/telecentro"));
            case "cat": return m.Ler(id, Arg(1)) is { } texto ? new(m, texto.TrimEnd('\n')) : new(m, $"cat: {Arg(1)}: arquivo não encontrado", false);
            case "ip" when Arg(1) is "addr" or "a": return new(m, $"1: lo: inet 127.0.0.1/8\n2: eth0: inet {Posto(id).Ip}/24\nRede: {Posto(id).Rede}");
            case "ping":
                var ip = System.Net.IPAddress.TryParse(Arg(1), out _) ? Arg(1) : WebSimulada.Resolver(m, id, Arg(1));
                var mesmoSegmento = Maquinas.Any(a => a.Ip == ip && Posto(a.Id).Rede == Posto(id).Rede);
                var existe = ip == "127.0.0.1" || mesmoSegmento || WebSimulada.Sites.Any(s => s.Ip == ip);
                return new(m, existe ? $"PING {Arg(1)} ({ip}): 64 bytes from {ip}: icmp_seq=1 ttl=64 time=0.4 ms" : $"ping: {Arg(1)}: destino indisponível nesta rede", existe);
            default: return new(m, $"{p[0]}: comando não disponível nesta estação. Digite help.", false);
        }
    }
}
