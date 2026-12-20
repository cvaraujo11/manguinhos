namespace Manguinhos.Motor;

/// <summary>
/// Comandos do terminal nas máquinas do laboratório do Colégio Imperial: os PCs (rede, projetor e disco) e o switch
/// gerenciável, pelo cabo de console. Mesmo espírito do <see cref="Terminal"/>: subconjunto educativo, nada de shell real.
/// </summary>
public static class TerminalLaboratorio
{
    static Mundo InspecionarEnlace(Mundo m) => m.Laboratorio.PontaPc07Ruim
        ? m with { Seguranca = m.Seguranca with { EnlaceInspecionado = true } } : m;

    public const string AjudaPc =
        "Comandos: help, pwd, ls [DIR], cat CAMINHO, ip addr, ethtool eth0, ping DESTINO";
    public const string AjudaProfessor = AjudaPc + ", incidente notebook,\nxrandr, xrandr --output VGA-1 --auto|--off";
    public const string AjudaPc05 = AjudaPc + ",\ndmesg, smartctl -H|-A /dev/sda, mourisco-imagem restaurar IMAGEM";
    public const string AjudaSwitch =
        "Comandos: help, show interfaces, show logging, show running-config,\ninterface N shutdown, interface N no shutdown, ping DESTINO";

    internal static Resultado Interpretar(Mundo m, MaquinaId maq, string entrada)
    {
        if (entrada.Length == 0) return new Resultado(m, "");
        if (!LaboratorioColegio.Alcanca(m, maq)) return LaboratorioColegio.SemAcesso(m, maq);
        var p = entrada.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        string Arg(int i) => i < p.Length ? p[i] : "";
        var l = m.Laboratorio;

        if (maq == MaquinaId.SwitchLab)
            return p[0] switch
            {
                "help" or "ajuda" or "?" => new Resultado(m, AjudaSwitch),
                "show" when Arg(1) is "interfaces" or "int" => new Resultado(InspecionarEnlace(m), LaboratorioColegio.MostrarInterfaces(l)),
                "show" when Arg(1) is "logging" or "log" => new Resultado(m, LaboratorioColegio.Logging(l)),
                "show" when Arg(1) == "running-config" => new Resultado(m, m.Ler(maq, LaboratorioColegio.RunningConfig)!.TrimEnd('\n')),
                "interface" when Arg(2) == "shutdown" => LaboratorioColegio.Interface(m, Arg(1), desligar: true),
                "interface" when Arg(2) == "no" && Arg(3) == "shutdown" => LaboratorioColegio.Interface(m, Arg(1), desligar: false),
                "ping" when p.Length > 1 => LaboratorioColegio.Ping(m, maq, Arg(1)),
                _ => new Resultado(m, $"% Comando inválido: {p[0]}. Digite help.", false),
            };

        // O PC 05 com o disco novo e sem imagem dá boot pelo pendrive de imagem: só a ferramenta e o diagnóstico funcionam.
        var semSistema = maq == MaquinaId.Pc05Lab && !l.ImagemPc05;
        switch (p[0])
        {
            case "help" or "ajuda":
                return new Resultado(m, maq switch
                {
                    MaquinaId.PcProfessorLab => TerminalLaboratorio.AjudaProfessor,
                    MaquinaId.Pc05Lab => AjudaPc05,
                    _ => AjudaPc,
                });
            case "ip" when Arg(1) is "addr" or "a": return new Resultado(maq == MaquinaId.Pc07Lab ? InspecionarEnlace(m) : m, LaboratorioColegio.IpAddr(l, maq));
            case "incidente" when maq == MaquinaId.PcProfessorLab && p is ["incidente", "notebook"] && l.Ocorridas.Contains(LaboratorioColegio.ChamadoProjetor):
                return new(m with { Seguranca = m.Seguranca with { NotebookRegistrado = true } },
                    "Incidente registrado · Notebook sem inventário conectado ao projetor via HDMI.");
            case "ethtool": return new Resultado(m, LaboratorioColegio.Ethtool(l, maq));
            case "ping" when p.Length > 1: return LaboratorioColegio.Ping(m, maq, Arg(1));
        }

        if (maq == MaquinaId.Pc05Lab)
            switch (p[0])
            {
                case "dmesg": return new(l.DiscoPc05Novo && l.ImagemPc05
                    ? m with { Seguranca = m.Seguranca with { DmesgPc05 = l.Geracao } } : m, LaboratorioColegio.Dmesg(l));
                case "smartctl" when Arg(1) is "-H" or "-A" && Arg(2) == "/dev/sda": return LaboratorioColegio.Smart(m, Arg(1));
                case "smartctl": return new Resultado(m, "Use smartctl -H /dev/sda ou smartctl -A /dev/sda.", false);
                case "mourisco-imagem" when Arg(1) == "restaurar" && p.Length > 2: return LaboratorioColegio.AplicarImagem(m, Arg(2));
                case "mourisco-imagem": return new Resultado(m, $"Uso: mourisco-imagem restaurar IMAGEM (disponível: {LaboratorioColegio.Imagem})", false);
            }

        if (maq == MaquinaId.PcProfessorLab && p[0] == "xrandr")
        {
            if (p.Length == 1) return new Resultado(m, LaboratorioColegio.Xrandr(l));
            if (Arg(1) == "--output" && Arg(2) == "VGA-1" && Arg(3) is "--auto" or "--off")
                return LaboratorioColegio.AtivarVga(m, Arg(3) == "--auto");
            return new Resultado(m, "Use xrandr ou xrandr --output VGA-1 --auto.", false);
        }

        if (semSistema) return new Resultado(m, $"{p[0]}: o PC 05 está no pendrive de imagem, sem sistema no disco. Digite help.", false);

        return p[0] switch
        {
            "pwd" => new Resultado(m, maq == MaquinaId.PcProfessorLab ? "/home/professor" : "/home/aluno"),
            "ls" => new Resultado(m, Terminal.Listar(m, maq, p.Length > 1 ? Arg(1) : "/")),
            "cat" => m.Ler(maq, Arg(1)) is { } c
                ? new Resultado(m, c.TrimEnd('\n'))
                : new Resultado(m, $"cat: {Arg(1)}: arquivo não encontrado", false),
            _ => new Resultado(m, $"{p[0]}: comando não disponível nesta máquina. Digite help.", false),
        };
    }
}
