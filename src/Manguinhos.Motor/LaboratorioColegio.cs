using System.Collections.Immutable;

namespace Manguinhos.Motor;

/// <summary>Um <c>ping</c> no laboratório que pode servir de evidência.</summary>
public sealed record EvidenciaPingLab(MaquinaId Origem, string Ip, bool Respondeu, long Geracao);

/// <summary>O celular tentou o Wi-Fi do laboratório: <c>Navegou</c> quando associou e saiu para a rede.</summary>
public sealed record EvidenciaWifi(bool Navegou, long Geracao);

/// <summary>O que aparece na tela de projeção quando a protagonista olha para ela.</summary>
public sealed record EvidenciaProjecao(bool Imagem, long Geracao);

/// <summary>Um <c>smartctl</c> no PC 05: de qual disco (número de série) e se os atributos estavam sãos.</summary>
public sealed record EvidenciaSmart(MaquinaId Origem, string Serie, bool Saudavel, long Geracao);

/// <summary>Problemas técnicos que os chamados do laboratório abrem, na ordem em que a Cobra olha para eles.</summary>
public enum ProblemaLab { CaboPc07, WifiFora, ProjetorSemSinal, DiscoPc05 }

/// <summary>Por que a comprovação de um chamado do laboratório foi recusada.</summary>
public enum RecusaLab { SemTeste, Antiga, OutraMaquina, OutroDestino, Falhou, PeloCabo, SemImagem, DiscoAntigo, SemSistema, DiscoDoente }

/// <summary>Entradas do projetor do laboratório, na ordem em que o botão SOURCE do controle passa por elas.</summary>
public enum EntradaProjetor { Hdmi1, Hdmi2, Vga }

/// <summary>
/// Estado técnico do laboratório de informática do Colégio Imperial (M3): o cabo do PC 07, a porta do access point no
/// switch, o projetor e o disco do PC 05, mais as evidências colhidas lá. Os arquivos das máquinas ficam em
/// <see cref="Mundo.Arquivos"/>, como os de casa e os da gráfica.
/// </summary>
public sealed record EstadoLaboratorio
{
    /// <summary>Geração da rede do laboratório, separada da de casa e da gráfica. Evidências do laboratório guardam esta.</summary>
    public long Geracao { get; init; } = 1;
    /// <summary>A ponta RJ45 do cabo do PC 07 foi pisada e perdeu contato: sem link.</summary>
    public bool PontaPc07Ruim { get; init; }
    /// <summary>A porta do access point no switch caiu em err-disabled e cortou a energia (PoE) do AP.</summary>
    public bool PortaApBloqueada { get; init; }
    /// <summary>A porta do AP foi desligada com shutdown e ainda não religada.</summary>
    public bool PortaApDesligada { get; init; }
    public EntradaProjetor Entrada { get; init; } = EntradaProjetor.Vga;
    /// <summary>Saída VGA do PC do professor ativa (xrandr).</summary>
    public bool SaidaVgaAtiva { get; init; } = true;
    /// <summary>O disco do PC 05 está com setores realocados e travando.</summary>
    public bool DiscoPc05Falhando { get; init; }
    /// <summary>O HD do PC 05 foi trocado pelo de reserva do armário.</summary>
    public bool DiscoPc05Novo { get; init; }
    /// <summary>A imagem padrão do laboratório foi gravada no disco atual do PC 05.</summary>
    public bool ImagemPc05 { get; init; } = true;
    /// <summary>Ids dos chamados cuja falha já foi aplicada ao mundo (<see cref="LaboratorioColegio.Sincronizar"/>).</summary>
    public ImmutableHashSet<string> Ocorridas { get; init; } = ImmutableHashSet<string>.Empty;
    public EvidenciaPingLab? UltimoPing { get; init; }
    public EvidenciaWifi? UltimoWifi { get; init; }
    public EvidenciaProjecao? UltimaProjecao { get; init; }
    public EvidenciaSmart? UltimoSmart { get; init; }
}

/// <summary>
/// Regras do laboratório de informática do Colégio Imperial (M3): quatro máquinas com terminal e os chamados da
/// professora e do técnico. Tudo é presencial: de fora do colégio, comando, edição ou ação física é recusado.
/// Mexer no laboratório avança só a geração do laboratório.
/// </summary>
public static class LaboratorioColegio
{
    public const string IpGateway = "192.168.10.1";
    public const string IpSwitch = "192.168.10.2";
    public const string IpAp = "192.168.10.3";
    public const string IpProfessor = "192.168.10.5";
    public const string IpPc07 = "192.168.10.107";
    public const string IpPc05 = "192.168.10.105";
    /// <summary>Porta do switch onde o access point de teto está ligado (com PoE).</summary>
    public const int PortaAp = 3;
    public const string SsidLab = "LAB-INFO-CI";
    public const string SerieDiscoAntigo = "WX31A8C4LK2P";
    public const string SerieDiscoNovo = "ZA4R7QF1";
    public const string Imagem = "lab-2026";
    public const string RunningConfig = "/config/running-config";

    public const string ChamadoCabo = "lab-cabo-pc07";
    public const string ChamadoWifi = "lab-wifi";
    public const string ChamadoProjetor = "lab-projetor";
    public const string ChamadoDisco = "lab-disco-pc05";

    public static bool EhChamado(string id) => id is ChamadoCabo or ChamadoWifi or ChamadoProjetor or ChamadoDisco;

    public static readonly ImmutableArray<Maquina> Maquinas = ImmutableArray.Create(
        new Maquina(MaquinaId.PcProfessorLab, "PC do professor", IpProfessor),
        new Maquina(MaquinaId.Pc07Lab, "PC 07", IpPc07),
        new Maquina(MaquinaId.Pc05Lab, "PC 05", IpPc05),
        new Maquina(MaquinaId.SwitchLab, "Switch do laboratório", IpSwitch));

    public static bool EhDoLaboratorio(MaquinaId id) => id is MaquinaId.PcProfessorLab or MaquinaId.Pc07Lab or MaquinaId.Pc05Lab or MaquinaId.SwitchLab;

    public static readonly ImmutableHashSet<string> SomenteLeitura = ImmutableHashSet.Create(
        new[] { MaquinaId.PcProfessorLab, MaquinaId.Pc07Lab, MaquinaId.Pc05Lab }.Select(m => Mundo.Chave(m, "/etc/os-release"))
            .Append(Mundo.Chave(MaquinaId.SwitchLab, RunningConfig)).ToArray());

    /// <summary>Arquivos das máquinas do laboratório num dia sem problema nenhum.</summary>
    public static IEnumerable<KeyValuePair<string, string>> ArquivosIniciais()
    {
        KeyValuePair<string, string> F(MaquinaId m, string p, string c) => new(Mundo.Chave(m, p), c);
        foreach (var m in new[] { MaquinaId.PcProfessorLab, MaquinaId.Pc07Lab, MaquinaId.Pc05Lab })
        {
            yield return F(m, "/etc/os-release", "NAME=\"MouriscoOS\"\nID=mouriscoos\nPRETTY_NAME=\"MouriscoOS\"\n");
            yield return F(m, "/etc/hosts", "127.0.0.1 localhost\n");
        }
        yield return F(MaquinaId.PcProfessorLab, "/home/professor/aula-redes.pdf", "%PDF-1.7 aula de redes do 3º ano\n");
        yield return F(MaquinaId.SwitchLab, RunningConfig,
            "hostname switch-lab2\n" +
            $"interface 1\n description uplink-coordenacao\ninterface {PortaAp}\n description ap-teto\n poe enable\n" +
            " port-security maximum 1\ninterface 5\n description pc-05\ninterface 7\n description pc-07\n");
    }

    // ---------- Alcance ----------

    /// <summary>As quatro máquinas só se mexem no laboratório; o switch pelo cabo de console, na bancada do técnico.</summary>
    public static bool Alcanca(Mundo m, MaquinaId maquina) => EhDoLaboratorio(maquina) && m.Local == Local.Colegio;

    internal static Resultado SemAcesso(Mundo m, MaquinaId maquina) =>
        new(m, $"Você está em {Homelab.NomeDe(m.Local)}. {Homelab.DaMaquina(maquina).Nome} só se mexe no laboratório do colégio.", false);

    static Resultado ForaDoColegio(Mundo m, string oQue) =>
        new(m, $"Você está em {Homelab.NomeDe(m.Local)}. {oQue}: vá até o colégio pelo Mapa.", false);

    // ---------- Alterações e problemas ----------

    /// <summary>Mudança no laboratório: avança só a geração do laboratório.</summary>
    internal static Mundo Alterado(Mundo m) => m with { Laboratorio = m.Laboratorio with { Geracao = m.Laboratorio.Geracao + 1 } };

    public static bool ApNoAr(EstadoLaboratorio l) => !l.PortaApBloqueada && !l.PortaApDesligada;

    public static bool ProjetorComImagem(EstadoLaboratorio l) => l.Entrada == EntradaProjetor.Vga && l.SaidaVgaAtiva;

    /// <summary>O PC 05 tem disco são e sistema: o disco velho trava, o novo sem imagem não dá boot.</summary>
    public static bool Pc05Funciona(EstadoLaboratorio l) => (!l.DiscoPc05Falhando || l.DiscoPc05Novo) && l.ImagemPc05;

    public static string SerieAtual(EstadoLaboratorio l) => l.DiscoPc05Novo ? SerieDiscoNovo : SerieDiscoAntigo;

    /// <summary>Problemas ativos agora, na ordem em que a Cobra olha para eles.</summary>
    public static IReadOnlyList<ProblemaLab> Problemas(Mundo m)
    {
        var l = m.Laboratorio;
        var lista = new List<ProblemaLab>();
        if (l.PontaPc07Ruim) lista.Add(ProblemaLab.CaboPc07);
        if (!ApNoAr(l)) lista.Add(ProblemaLab.WifiFora);
        if (!ProjetorComImagem(l)) lista.Add(ProblemaLab.ProjetorSemSinal);
        if (!Pc05Funciona(l)) lista.Add(ProblemaLab.DiscoPc05);
        return lista;
    }

    // ---------- Falhas dos chamados ----------

    /// <summary>
    /// Aplica ao mundo a falha de cada chamado do laboratório que já chegou na rotina e ainda não aconteceu. Idempotente,
    /// como <see cref="GraficaBairro.Sincronizar"/>.
    /// </summary>
    public static Mundo Sincronizar(Mundo m, Rotina r)
    {
        var novos = r.Chamados.Select(c => c.Id).Where(id => Falhas.ContainsKey(id) && !m.Laboratorio.Ocorridas.Contains(id)).ToList();
        if (novos.Count == 0) return m;
        foreach (var id in novos)
            m = m with { Laboratorio = Falhas[id](m.Laboratorio) with { Ocorridas = m.Laboratorio.Ocorridas.Add(id) } };
        return Alterado(m);
    }

    static readonly ImmutableDictionary<string, Func<EstadoLaboratorio, EstadoLaboratorio>> Falhas = new Dictionary<string, Func<EstadoLaboratorio, EstadoLaboratorio>>
    {
        // Alguém arrastou a cadeira por cima do cabo: a trava quebrou e a ponta perdeu contato.
        [ChamadoCabo] = l => l with { PontaPc07Ruim = true },
        // Um aluno ligou um roteador de bolso na tomada do AP; a porta com port-security caiu em err-disabled e levou o PoE junto.
        [ChamadoWifi] = l => l with { PortaApBloqueada = true },
        // A turma da manhã ligou um notebook no HDMI e o PC do professor desligou a saída VGA.
        [ChamadoProjetor] = l => l with { Entrada = EntradaProjetor.Hdmi1, SaidaVgaAtiva = false },
        // O disco velho do PC 05 começou a realocar setores aos milhares.
        [ChamadoDisco] = l => l with { DiscoPc05Falhando = true },
    }.ToImmutableDictionary();

    // ---------- Ações físicas (só no laboratório) ----------

    internal static Resultado Crimpar(Mundo m)
    {
        if (m.Local != Local.Colegio) return ForaDoColegio(m, "O cabo do PC 07 está no laboratório");
        if (!m.Laboratorio.PontaPc07Ruim)
            return new Resultado(m, "Você confere a ponta do cabo do PC 07 com o testador: os oito fios acendem em ordem. Não precisa refazer.");
        if (!m.Seguranca.EnlaceInspecionado)
            return new(m, "Confira o enlace antes do reparo com ip addr no PC 07 ou show interfaces no switch.", false);
        return new Resultado(Alterado(m with { Laboratorio = m.Laboratorio with { PontaPc07Ruim = false } }),
            "Você corta a ponta quebrada, desencapa, põe os fios na ordem T568B, crimpa um RJ45 novo e passa no testador: 1 a 8 acendem.");
    }

    /// <summary>Botão SOURCE do controle do projetor: passa para a próxima entrada.</summary>
    internal static Resultado TrocarEntrada(Mundo m)
    {
        if (m.Local != Local.Colegio) return ForaDoColegio(m, "O controle do projetor fica na mesa do professor");
        var l = m.Laboratorio;
        var proxima = (EntradaProjetor)(((int)l.Entrada + 1) % Enum.GetValues<EntradaProjetor>().Length);
        return new Resultado(Alterado(m with { Laboratorio = l with { Entrada = proxima } }), $"O projetor procura sinal em {NomeEntrada(proxima)}.");
    }

    static string NomeEntrada(EntradaProjetor e) => e switch { EntradaProjetor.Hdmi1 => "HDMI 1", EntradaProjetor.Hdmi2 => "HDMI 2", _ => "VGA" };

    /// <summary>Olhar a tela de projeção. É observação: registra a evidência e não muda a geração.</summary>
    internal static Resultado OlharProjecao(Mundo m)
    {
        if (m.Local != Local.Colegio) return ForaDoColegio(m, "A tela de projeção fica no laboratório");
        var l = m.Laboratorio;
        var imagem = ProjetorComImagem(l);
        var novo = m with { Laboratorio = l with { UltimaProjecao = new EvidenciaProjecao(imagem, l.Geracao) } };
        return new Resultado(novo, imagem
            ? "Na tela aparece a área de trabalho do PC do professor, com a aula de redes aberta."
            : $"O projetor está ligado, mas a tela mostra só um fundo azul: SEM SINAL · {NomeEntrada(l.Entrada)}.", imagem);
    }

    /// <summary>O celular tenta o Wi-Fi do laboratório. Registra a evidência; não muda a geração.</summary>
    internal static Resultado TestarWifi(Mundo m)
    {
        if (m.Local != Local.Colegio) return ForaDoColegio(m, $"A rede {SsidLab} só pega no laboratório");
        var l = m.Laboratorio;
        var ok = ApNoAr(l);
        var novo = m with { Laboratorio = l with { UltimoWifi = new EvidenciaWifi(ok, l.Geracao) } };
        return new Resultado(novo, ok
            ? $"Celular conectado a {SsidLab}. A página de teste abre."
            : $"A rede {SsidLab} não aparece na lista do celular. O LED do access point no teto está apagado.", ok);
    }

    /// <summary>Troca o HD do PC 05 pelo de reserva do armário. O disco novo vem vazio: precisa da imagem do laboratório.</summary>
    internal static Resultado TrocarDisco(Mundo m)
    {
        if (m.Local != Local.Colegio) return ForaDoColegio(m, "O PC 05 e o HD de reserva estão no laboratório");
        var l = m.Laboratorio;
        if (l.DiscoPc05Novo) return new Resultado(m, "O PC 05 já está com o HD novo.");
        return new Resultado(Alterado(m with { Laboratorio = l with { DiscoPc05Novo = true, ImagemPc05 = false } }),
            $"Você desliga o PC 05, abre o gabinete e troca o HD pelo de reserva (série {SerieDiscoNovo}). O disco novo está vazio.");
    }

    // ---------- Comandos (usados pelo terminal) ----------

    static string? IpDe(MaquinaId m) => Maquinas.FirstOrDefault(x => x.Id == m)?.Ip;

    /// <summary>A máquina tem link com o switch: o PC 07 sem a ponta boa, não; o PC 05 sem sistema, não.</summary>
    public static bool TemLink(EstadoLaboratorio l, MaquinaId m) => m switch
    {
        MaquinaId.Pc07Lab => !l.PontaPc07Ruim,
        _ => true,
    };

    internal static Resultado Ping(Mundo m, MaquinaId origem, string destino)
    {
        var l = m.Laboratorio;
        var ip = destino == "localhost" ? "127.0.0.1" : destino;
        if (!ip.All(c => char.IsDigit(c) || c == '.'))
            return new Resultado(m, $"ping: {destino}: Falha temporária na resolução de nomes", false);
        var proprio = ip.StartsWith("127.") || ip == IpDe(origem);
        bool respondeu;
        string saida;
        if (proprio) (respondeu, saida) = (true, $"64 bytes from {ip}: icmp_seq=1 ttl=64 time=0.04 ms");
        else if (!TemLink(l, origem)) (respondeu, saida) = (false, "connect: A rede está fora de alcance");
        else
        {
            respondeu = ip switch
            {
                IpGateway or IpSwitch or IpProfessor or IpPc05 => true,
                IpAp => ApNoAr(l),
                IpPc07 => TemLink(l, MaquinaId.Pc07Lab),
                _ => false,
            };
            saida = respondeu ? $"64 bytes from {ip}: icmp_seq=1 ttl=64 time=0.5 ms" : $"From {IpDe(origem)} icmp_seq=1 Destination Host Unreachable";
        }
        var novo = m with { Laboratorio = l with { UltimoPing = new EvidenciaPingLab(origem, ip, respondeu, l.Geracao) } };
        return new Resultado(novo, $"PING {destino} ({ip})\n{saida}", respondeu);
    }

    internal static string IpAddr(EstadoLaboratorio l, MaquinaId m) => TemLink(l, m)
        ? $"1: lo: inet 127.0.0.1/8\n2: eth0: <BROADCAST,MULTICAST,UP,LOWER_UP> inet {IpDe(m)}/24"
        : "1: lo: inet 127.0.0.1/8\n2: eth0: <NO-CARRIER,BROADCAST,MULTICAST,UP> state DOWN";

    internal static string Ethtool(EstadoLaboratorio l, MaquinaId m) => TemLink(l, m)
        ? "Settings for eth0:\n\tSpeed: 100Mb/s\n\tDuplex: Full\n\tLink detected: yes"
        : "Settings for eth0:\n\tSpeed: Unknown!\n\tDuplex: Unknown! (255)\n\tLink detected: no";

    internal static string Xrandr(EstadoLaboratorio l) =>
        "Screen 0: minimum 320 x 200, current 1366 x 768\n" +
        "eDP-1 connected primary 1366x768+0+0\n" +
        (l.SaidaVgaAtiva ? "VGA-1 connected 1024x768+0+0\n" : "VGA-1 connected (normal left inverted right x axis y axis)\n   1024x768      60.00\n") +
        "HDMI-1 disconnected";

    internal static Resultado AtivarVga(Mundo m, bool ativa)
    {
        var l = m.Laboratorio;
        if (l.SaidaVgaAtiva == ativa) return new Resultado(m, "");
        return new Resultado(Alterado(m with { Laboratorio = l with { SaidaVgaAtiva = ativa } }), "");
    }

    internal static string Dmesg(EstadoLaboratorio l) => l.DiscoPc05Falhando && !l.DiscoPc05Novo
        ? "ata1.00: exception Emask 0x0 SAct 0x0 SErr 0x0 action 0x0\n" +
          "ata1.00: failed command: READ DMA EXT\n" +
          "blk_update_request: I/O error, dev sda, sector 48213504 op 0x0:(READ)\n" +
          "EXT4-fs error (device sda2): ext4_find_entry: reading directory lblock 0"
        : "ata1.00: ATA-8: disco de 500 GB, max UDMA/133\nEXT4-fs (sda2): mounted filesystem with ordered data mode";

    /// <summary>smartctl -H (só o veredito) ou -A (atributos). O veredito do disco velho ainda diz PASSED; os atributos, não.</summary>
    internal static Resultado Smart(Mundo m, string opcao)
    {
        var l = m.Laboratorio;
        var serie = SerieAtual(l);
        var doente = l.DiscoPc05Falhando && !l.DiscoPc05Novo;
        var cabecalho = $"=== INFORMAÇÕES ===\nNúmero de série: {serie}\n";
        if (opcao == "-H")
        {
            var ev = new EvidenciaSmart(MaquinaId.Pc05Lab, serie, Saudavel: false, l.Geracao);
            return new Resultado(m with { Laboratorio = l with { UltimoSmart = ev } },
                cabecalho + "SMART overall-health self-assessment test result: PASSED");
        }
        var realocados = doente ? 1832 : 0;
        var pendentes = doente ? 64 : 0;
        var evA = new EvidenciaSmart(MaquinaId.Pc05Lab, serie, !doente, l.Geracao);
        return new Resultado(m with { Laboratorio = l with { UltimoSmart = evA } },
            cabecalho + "ID# ATRIBUTO                VALOR BRUTO\n" +
            $"  5 Reallocated_Sector_Ct   {realocados}\n197 Current_Pending_Sector  {pendentes}\n" +
            $"  9 Power_On_Hours          {(l.DiscoPc05Novo ? 12 : 41207)}");
    }

    internal static Resultado AplicarImagem(Mundo m, string nome)
    {
        var l = m.Laboratorio;
        if (nome != Imagem) return new Resultado(m, $"mourisco-imagem: imagem '{nome}' não encontrada no pendrive. Disponível: {Imagem}", false);
        if (l.DiscoPc05Falhando && !l.DiscoPc05Novo)
            return new Resultado(m, "mourisco-imagem: erro de leitura em /dev/sda no setor 48213504. Gravação abortada.", false);
        if (l.ImagemPc05) return new Resultado(m, $"mourisco-imagem: o disco já está com a imagem {Imagem}.");
        return new Resultado(Alterado(m with { Laboratorio = l with { ImagemPc05 = true } }),
            $"Gravando {Imagem} em /dev/sda... 100%\nImagem aplicada. Reinicie o PC 05.");
    }

    internal static string MostrarInterfaces(EstadoLaboratorio l)
    {
        var estadoAp = l.PortaApDesligada ? "disabled" : l.PortaApBloqueada ? "err-disabled" : "connected";
        return "Porta  Descrição            Estado        PoE\n" +
               "1      uplink-coordenacao   connected     -\n" +
               $"{PortaAp}      ap-teto              {estadoAp,-13} {(ApNoAr(l) ? "on" : "off")}\n" +
               "5      pc-05                connected     -\n" +
               $"7      pc-07                {(l.PontaPc07Ruim ? "notconnect" : "connected"),-13} -";
    }

    internal static string Logging(EstadoLaboratorio l) => l.PortaApBloqueada
        ? $"%PORT_SECURITY-2-PSECURE_VIOLATION: violação de segurança na porta {PortaAp}: endereço MAC 9a:3f:07:c1:22:e8\n" +
          $"%PM-4-ERR_DISABLE: psecure-violation na porta {PortaAp}, porta em err-disabled\n" +
          $"%ILPOWER-5-POWER_DENIED: porta {PortaAp}: energia PoE cortada"
        : "%LINK-3-UPDOWN: porta 1, estado up";

    /// <summary>interface N shutdown / no shutdown. Uma porta em err-disabled só volta com shutdown seguido de no shutdown.</summary>
    internal static Resultado Interface(Mundo m, string porta, bool desligar)
    {
        if (porta != PortaAp.ToString())
            return new Resultado(m, $"porta {porta}: o técnico pediu para mexer só na porta do access point ({PortaAp}).", false);
        var l = m.Laboratorio;
        if (desligar)
            return l.PortaApDesligada ? new Resultado(m, "") : new Resultado(Alterado(m with { Laboratorio = l with { PortaApDesligada = true } }), "");
        if (!l.PortaApDesligada)
            return new Resultado(m, l.PortaApBloqueada
                ? $"porta {PortaAp} continua em err-disabled. Desligue a porta (shutdown) antes de religar."
                : "");
        return new Resultado(Alterado(m with { Laboratorio = l with { PortaApDesligada = false, PortaApBloqueada = false } }),
            $"%LINK-3-UPDOWN: porta {PortaAp}, estado up\n%ILPOWER-5-POWER_GRANTED: porta {PortaAp}: PoE ligado");
    }

    // ---------- Comprovação dos chamados ----------

    public static bool Atende(Requisito r, Mundo m) => Seguranca.Pendencia(r, m) is null && Recusar(r, m) is null;

    public static RecusaLab? Recusar(Requisito r, Mundo m)
    {
        var l = m.Laboratorio;
        switch (r)
        {
            case Requisito.RedeNoPc07:
                if (l.UltimoPing is not { } p) return RecusaLab.SemTeste;
                if (p.Geracao != l.Geracao) return RecusaLab.Antiga;
                if (p.Origem != MaquinaId.Pc07Lab) return RecusaLab.OutraMaquina;
                if (p.Ip != IpGateway) return RecusaLab.OutroDestino;
                return p.Respondeu ? null : RecusaLab.Falhou;
            case Requisito.WifiDoLab:
                if (l.UltimoWifi is not { } w) return l.UltimoPing?.Ip == IpAp ? RecusaLab.PeloCabo : RecusaLab.SemTeste;
                if (w.Geracao != l.Geracao) return RecusaLab.Antiga;
                return w.Navegou ? null : RecusaLab.Falhou;
            case Requisito.ProjetorComImagem:
                if (l.UltimaProjecao is not { } pr) return RecusaLab.SemTeste;
                if (pr.Geracao != l.Geracao) return RecusaLab.Antiga;
                return pr.Imagem ? null : RecusaLab.SemImagem;
            case Requisito.DiscoPc05:
                if (l.UltimoSmart is not { } s) return RecusaLab.SemTeste;
                if (s.Geracao != l.Geracao) return RecusaLab.Antiga;
                if (s.Serie != SerieDiscoNovo) return RecusaLab.DiscoAntigo;
                if (!s.Saudavel) return RecusaLab.DiscoDoente;
                return l.ImagemPc05 ? null : RecusaLab.SemSistema;
            default:
                return RecusaLab.SemTeste;
        }
    }

    public static string MotivoRecusa(Requisito r, Mundo m) => Recusar(r, m) switch
    {
        null => "O requisito está comprovado.",
        RecusaLab.SemTeste => "Ainda não há teste registrado. " + ComoTestar(r),
        RecusaLab.Antiga => "Algo mudou no laboratório depois do último teste. Teste de novo.",
        RecusaLab.OutraMaquina => "O teste precisa partir do PC 07.",
        RecusaLab.OutroDestino => $"O teste precisa chegar ao gateway, {IpGateway}.",
        RecusaLab.Falhou => "O último teste não teve resposta.",
        RecusaLab.PeloCabo => "Ping pelo cabo não prova o Wi-Fi. Teste a rede sem fio pelo celular.",
        RecusaLab.SemImagem => "O projetor está ligado, mas sem imagem.",
        RecusaLab.DiscoAntigo => "Esse smartctl é do disco velho, não do de reserva.",
        RecusaLab.DiscoDoente => "O veredito -H não basta. Confira os atributos com smartctl -A.",
        _ => "O disco novo está sem sistema. Aplique a imagem do laboratório.",
    };

    static string ComoTestar(Requisito r) => r switch
    {
        Requisito.RedeNoPc07 => $"No PC 07, ping {IpGateway}.",
        Requisito.WifiDoLab => $"Conecte o celular à rede {SsidLab}.",
        Requisito.ProjetorComImagem => "Olhe a tela de projeção.",
        _ => "No PC 05, smartctl -A /dev/sda.",
    };

    public static string ComentarioCobra(Requisito r, Mundo m) => Recusar(r, m) switch
    {
        null => "Esse está comprovado. Pode fechar o chamado.",
        RecusaLab.SemTeste => "Dizer que resolveu não basta: preciso ver um teste. " + ComoTestar(r),
        RecusaLab.Antiga => "Esse teste é de antes da última mudança no laboratório. Testa de novo.",
        RecusaLab.OutraMaquina => "Quem está sem rede é o PC 07. Rede funcionando no PC ao lado não diz nada sobre o cabo dele.",
        RecusaLab.OutroDestino => "Pingar o próprio PC só prova a placa de rede. Rede é sair do PC: pinga o gateway.",
        RecusaLab.Falhou => "O teste não passou. Antes de comprovar, descobre o que ainda está no caminho.",
        RecusaLab.PeloCabo => "O access point responder pelo cabo não quer dizer que a turma navega. Quem reclamou usa Wi-Fi: testa pelo celular.",
        RecusaLab.SemImagem => "Projetor aceso com fundo azul é projetor sem sinal. A professora precisa ver a aula na tela.",
        RecusaLab.DiscoAntigo => "Esse é o disco velho. Troca pelo de reserva e confere o novo.",
        RecusaLab.DiscoDoente => "PASSED no -H engana: o disco velho também diz isso. Os setores realocados aparecem no -A.",
        _ => "Disco novo sem sistema não liga para a aula. Grava a imagem do laboratório nele.",
    };

    // ---------- Dicas e objetivo ----------

    internal static readonly ImmutableDictionary<ProblemaLab, ImmutableArray<string>> Dicas = new Dictionary<ProblemaLab, ImmutableArray<string>>
    {
        [ProblemaLab.CaboPc07] = ImmutableArray.Create(
            "Observe: no PC 07, ip addr e ethtool eth0 dizem se existe link com o switch.",
            "Interprete: NO-CARRIER e Link detected: no é problema físico. O cabo ou a ponta dele.",
            $"Aja: refaça a ponta do cabo com o kit de crimpagem e comprove com ping {IpGateway} pelo PC 07."),
        [ProblemaLab.WifiFora] = ImmutableArray.Create(
            "Observe: o LED do access point no teto está apagado. Ele recebe energia pelo cabo de rede (PoE).",
            $"Interprete: no switch, show interfaces e show logging contam o que aconteceu com a porta {PortaAp}.",
            $"Aja: err-disabled só volta com interface {PortaAp} shutdown e depois interface {PortaAp} no shutdown. Comprove pelo celular."),
        [ProblemaLab.ProjetorSemSinal] = ImmutableArray.Create(
            "Observe: a tela de projeção diz qual entrada o projetor está procurando.",
            "Interprete: o projetor está no cabo VGA. Confira também se o PC do professor manda imagem por ele, com xrandr.",
            "Aja: passe a entrada para VGA no controle, ative a saída com xrandr --output VGA-1 --auto e olhe a tela."),
        [ProblemaLab.DiscoPc05] = ImmutableArray.Create(
            "Observe: no PC 05, dmesg mostra erros de leitura do disco.",
            "Interprete: smartctl -H pode dizer PASSED num disco morrendo. Os setores realocados aparecem no smartctl -A.",
            $"Aja: troque o HD pelo de reserva, grave a imagem com mourisco-imagem restaurar {Imagem} e comprove com smartctl -A /dev/sda."),
    }.ToImmutableDictionary();

    public static string ObjetivoAtual(Mundo m) => Problemas(m).FirstOrDefault() switch
    {
        _ when Problemas(m).Count == 0 => "Tudo funcionando no laboratório por enquanto.",
        ProblemaLab.CaboPc07 => "O PC 07 está sem rede. Descubra onde para e comprove com ping ao gateway, pelo PC 07.",
        ProblemaLab.WifiFora => "O Wi-Fi do laboratório caiu. Descubra por que o access point apagou e comprove pelo celular.",
        ProblemaLab.ProjetorSemSinal => "O projetor está sem sinal. Faça a aula aparecer na tela de projeção.",
        _ => "O PC 05 trava com erro de disco. Troque o disco, devolva o sistema e comprove a saúde do disco novo.",
    };
}
