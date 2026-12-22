using System.Collections.Immutable;

namespace Manguinhos.Motor;

/// <summary>Um trabalho na fila de impressão do PC do balcão. <c>Travado</c>: deu erro e segura a fila até ser cancelado.</summary>
public sealed record Trabalho(int Id, string Arquivo, bool Travado = false);

/// <summary>Uma impressão que pode servir de evidência. <c>Origem</c> é o PC (pela fila) ou a própria impressora (pelo painel).</summary>
public sealed record EvidenciaImpressao(MaquinaId Origem, bool Saiu, long Geracao);

/// <summary>A folha que ficou na bandeja da multifuncional depois do último teste de impressão. <c>Atual</c>: saiu na geração atual da gráfica.</summary>
public sealed record FolhaNaBandeja(string Texto, bool Atual);

/// <summary>Um <c>df -h</c> que pode servir de evidência: de qual ponto de montagem e quanto estava livre.</summary>
public sealed record EvidenciaDisco(MaquinaId Origem, string Ponto, int LivrePorCento, long Geracao);

/// <summary>Um <c>ping</c> que pode servir de evidência. <c>ForaDaRede</c>: o destino fica além do roteador da gráfica.</summary>
public sealed record EvidenciaPing(MaquinaId Origem, string Ip, bool Respondeu, bool ForaDaRede, long Geracao);

/// <summary>Problemas técnicos que os chamados da gráfica abrem, na ordem em que a Cobra olha para eles.</summary>
public enum ProblemaGrafica { ImpressoraForaDaRede, FilaParada, DiscoCheio, SemInternet }

/// <summary>Por que a comprovação de um chamado da gráfica foi recusada.</summary>
public enum RecusaGrafica { SemTeste, Antiga, OutraMaquina, PeloPainel, NaoSaiu, PedidosApagados, OutroDisco, DiscoCheio, SoRedeLocal, SemInternet }

/// <summary>
/// Estado técnico da gráfica do bairro: a multifuncional, a fila de impressão e o disco do PC do balcão, o roteador
/// e as evidências colhidas lá. Os arquivos das três máquinas ficam em <see cref="Mundo.Arquivos"/>, como os de casa.
/// </summary>
public sealed record EstadoGrafica
{
    /// <summary>
    /// Geração da rede da gráfica, separada da de casa (<see cref="Mundo.Geracao"/>): mexer na gráfica não invalida
    /// evidência de casa, nem o contrário. Evidências da gráfica guardam esta geração.
    /// </summary>
    public long Geracao { get; init; } = 1;
    public string IpImpressora { get; init; } = GraficaBairro.IpImpressoraOriginal;
    public bool PapelAtolado { get; init; }
    public ImmutableList<Trabalho> Fila { get; init; } = ImmutableList<Trabalho>.Empty;
    /// <summary>Saídas físicas desde a carga, inclusive testes e painel. Não é evidência nem progresso.</summary>
    [System.Text.Json.Serialization.JsonIgnore]
    public long FolhasEmitidas { get; init; }
    public int ProximoTrabalho { get; init; } = 40;
    /// <summary>Arquivos de clientes que já saíram impressos hoje (páginas de teste não entram).</summary>
    public ImmutableList<string> Impressos { get; init; } = ImmutableList<string>.Empty;
    /// <summary>GB ocupados em /home/balcao/Downloads e na Lixeira. Sistema e pedidos têm tamanho fixo.</summary>
    public int GbDownloads { get; init; } = 2;
    public int GbLixeira { get; init; }
    /// <summary>Roteador ligado há meses com a tabela de conexões cheia: a rede local funciona, a internet não.</summary>
    public bool RoteadorTravado { get; init; }
    /// <summary>Ids dos chamados cuja falha já foi aplicada ao mundo (<see cref="GraficaBairro.Sincronizar"/>).</summary>
    public ImmutableHashSet<string> Ocorridas { get; init; } = ImmutableHashSet<string>.Empty;
    /// <summary>A dona autorizou e o acesso remoto foi instalado no PC do balcão. Revogado, volta a false.</summary>
    public bool AcessoRemoto { get; init; }
    public EvidenciaImpressao? UltimaImpressao { get; init; }
    public EvidenciaDisco? UltimoDisco { get; init; }
    public EvidenciaPing? UltimoPing { get; init; }
}

/// <summary>
/// Regras da gráfica do bairro (M2b): três máquinas com estado próprio e os chamados curtos do dia. Tudo aqui só se faz
/// estando na gráfica (<see cref="Mundo.Local"/>): de casa, comando, edição ou ação física é recusado. Mexer na gráfica
/// avança <see cref="Mundo.Geracao"/>, mas não reabre o episódio do homelab.
/// </summary>
public static class GraficaBairro
{
    public const string IpPc = "192.168.0.10";
    public const string IpRoteador = "192.168.0.1";
    public const string IpImpressoraOriginal = "192.168.0.30";
    /// <summary>IP que o DHCP dá à multifuncional depois que a luz pisca.</summary>
    public const string IpImpressoraNovo = "192.168.0.57";
    /// <summary>Endereço que qualquer nome de fora resolve quando a internet funciona (faixa de documentação).</summary>
    public const string IpDeFora = "203.0.113.10";

    public const string Fila = "multifuncional";
    public const string Printers = "/etc/cups/printers.conf";
    public const string Leases = "/tmp/dhcp.leases";
    public const string PaginaTeste = "/usr/share/cups/data/testprint";
    public const string Pedidos = "/home/balcao/pedidos";
    public const string Downloads = "/home/balcao/Downloads";
    public const string Lixeira = "/home/balcao/.local/share/Trash";
    public const string Pendrive = "/media/balcao/PENDRIVE";
    public const string LogRemoto = "/var/log/acesso-remoto.log";
    /// <summary>Cartão de visita no papel couché 300 g pela bandeja comum: atola toda vez.</summary>
    public const string CartaoCouche = Pedidos + "/cartao-visita-couche.pdf";

    public const int GbDisco = 60, GbSistema = 22, GbPedidos = 12, GbPendrive = 32, GbPendriveUsado = 1;
    /// <summary>Livre mínimo no / para o PC voltar a salvar com folga.</summary>
    public const int LivreMinimoPorCento = 20;

    public const string ChamadoImpressora = "grafica-impressora";
    public const string ChamadoFila = "grafica-fila";
    public const string ChamadoDisco = "grafica-disco";
    public const string ChamadoInternet = "grafica-internet";

    /// <summary>O id é de um dos chamados curtos da gráfica (os do portal do homelab não contam).</summary>
    public static bool EhChamado(string id) => id is ChamadoImpressora or ChamadoFila or ChamadoDisco or ChamadoInternet;

    public static readonly ImmutableArray<Maquina> Maquinas = ImmutableArray.Create(
        new Maquina(MaquinaId.PcGrafica, "PC do balcão", IpPc),
        new Maquina(MaquinaId.RoteadorGrafica, "Roteador da gráfica", IpRoteador),
        new Maquina(MaquinaId.ImpressoraGrafica, "Multifuncional", IpImpressoraOriginal));

    public static bool EhDaGrafica(MaquinaId id) => id is MaquinaId.PcGrafica or MaquinaId.RoteadorGrafica or MaquinaId.ImpressoraGrafica;

    /// <summary>Pedidos que o chamado da fila precisa ver impressos.</summary>
    public static readonly ImmutableArray<string> PedidosDaFila = ImmutableArray.Create(
        Pedidos + "/convite-aniversario.pdf", Pedidos + "/cardapio-lanchonete.pdf", Pedidos + "/apostila-reforco.pdf");
    public const string PedidoOrcamento = Pedidos + "/orcamento-padaria.pdf";

    static readonly string[] ArquivosDownloads =
    {
        "clientes-cpf-antigos.csv", "video-aniversario-final.mp4", "video-aniversario-final (1).mp4", "video-aniversario-final (2).mp4", "MouriscoOS-instalador.iso",
    };

    public static readonly ImmutableHashSet<string> SomenteLeitura = ImmutableHashSet.Create(
        new[] { "/etc/os-release", PaginaTeste }.Select(p => Mundo.Chave(MaquinaId.PcGrafica, p))
            .Concat(new[] { PedidoOrcamento, CartaoCouche }.Concat(PedidosDaFila).Select(p => Mundo.Chave(MaquinaId.PcGrafica, p)))
            .Append(Mundo.Chave(MaquinaId.RoteadorGrafica, Leases))
            .Append(Mundo.Chave(MaquinaId.PcGrafica, LogRemoto))
            .ToArray());

    /// <summary>Arquivos das máquinas da gráfica num dia sem problema nenhum.</summary>
    public static IEnumerable<KeyValuePair<string, string>> ArquivosIniciais()
    {
        KeyValuePair<string, string> F(MaquinaId m, string p, string c) => new(Mundo.Chave(m, p), c);
        yield return F(MaquinaId.PcGrafica, "/etc/hosts", "127.0.0.1 localhost\n");
        yield return F(MaquinaId.PcGrafica, "/etc/os-release", "NAME=\"MouriscoOS\"\nID=mouriscoos\nPRETTY_NAME=\"MouriscoOS\"\n");
        yield return F(MaquinaId.PcGrafica, Printers, PrintersConf(IpImpressoraOriginal));
        yield return F(MaquinaId.PcGrafica, PaginaTeste, "Página de teste da impressora\n");
        foreach (var p in PedidosDaFila.Append(PedidoOrcamento).Append(CartaoCouche))
            yield return F(MaquinaId.PcGrafica, p, $"%PDF-1.7 pedido de cliente: {Path.GetFileName(p)}\n");
        yield return F(MaquinaId.PcGrafica, Downloads + "/fontes-convite.zip", "(arquivo compactado)\n");
        yield return F(MaquinaId.RoteadorGrafica, Leases, LeasesConf(IpImpressoraOriginal));
    }

    static string PrintersConf(string ip) =>
        $"<Printer {Fila}>\nInfo Multifuncional do balcão\nDeviceURI ipp://{ip}/ipp/print\n</Printer>\n";

    static string LeasesConf(string ipImpressora) =>
        $"1760680000 a4:5d:36:12:9e:01 {ipImpressora} multifuncional *\n1760680100 3c:52:82:aa:10:0a {IpPc} pc-balcao *\n";

    // ---------- Alcance ----------

    /// <summary>
    /// Na gráfica, o PC do balcão e o roteador aceitam comandos (o roteador pela rede, a partir do PC). A impressora não tem
    /// terminal. Com o acesso remoto instalado, os dois também respondem de longe, desde que a internet funcione nas duas
    /// pontas: roteador de casa ligado e roteador da gráfica sem travar.
    /// </summary>
    public static bool Alcanca(Mundo m, MaquinaId maquina) =>
        maquina is MaquinaId.PcGrafica or MaquinaId.RoteadorGrafica && (m.Local == Local.Grafica || RemotoDisponivel(m));

    /// <summary>O acesso remoto está instalado e, agora, alcança a gráfica.</summary>
    public static bool RemotoDisponivel(Mundo m) => m.Grafica.AcessoRemoto && !m.Grafica.RoteadorTravado && m.RoteadorLigado;

    internal static Resultado SemAcesso(Mundo m, MaquinaId maquina)
    {
        if (maquina == MaquinaId.ImpressoraGrafica)
            return new(m, "A multifuncional não tem terminal. Use o painel dela, no balcão da gráfica.", false);
        if (m.Grafica.AcessoRemoto)
            return new(m, $"acesso remoto: sem conexão com {Homelab.DaMaquina(maquina).Nome}. A internet de casa ou a da gráfica está fora.", false);
        return new(m, $"Você está em {Homelab.NomeDe(m.Local)}. {Homelab.DaMaquina(maquina).Nome} só se mexe lá, na gráfica.", false);
    }

    static Resultado ForaDaGrafica(Mundo m, string oQue) =>
        new(m, $"Você está em {Homelab.NomeDe(m.Local)}. {oQue}: vá até a gráfica pelo Mapa.", false);

    /// <summary>Linha no registro de acesso remoto do PC do balcão, que a dona vê. Registro não é alteração: a geração fica.</summary>
    internal static Mundo RegistrarRemoto(Mundo m, MaquinaId maquina, string entrada)
    {
        if (m.Local == Local.Grafica) return m;
        var chave = Mundo.Chave(MaquinaId.PcGrafica, LogRemoto);
        var linhas = (m.Ler(MaquinaId.PcGrafica, LogRemoto) ?? "").Split('\n', StringSplitOptions.RemoveEmptyEntries).ToList();
        linhas.Add($"sessão remota em {Homelab.DaMaquina(maquina).Nome}: {entrada}");
        if (linhas.Count > Mundo.LimiteHistorico) linhas.RemoveRange(0, linhas.Count - Mundo.LimiteHistorico);
        return m with { Arquivos = m.Arquivos.SetItem(chave, string.Join('\n', linhas) + "\n") };
    }

    /// <summary>
    /// A dona confia depois que a fila voltou a andar sem perder pedido: aí ela autoriza e o acesso é instalado no PC do
    /// balcão, numa visita. Instalar é presencial e não muda a geração.
    /// </summary>
    public static bool PodeInstalarRemoto(Mundo m) =>
        m.Grafica.Ocorridas.Contains(ChamadoFila) && !Problemas(m).Contains(ProblemaGrafica.FilaParada)
        && PedidosDaFila.All(m.Grafica.Impressos.Contains);

    internal static Resultado InstalarRemoto(Mundo m)
    {
        if (m.Grafica.AcessoRemoto) return new Resultado(m, "O acesso remoto já está instalado no PC do balcão.");
        if (m.Local != Local.Grafica) return ForaDaGrafica(m, "O acesso remoto se instala no PC do balcão, com a dona do lado");
        if (!PodeInstalarRemoto(m))
            return new Resultado(m, "A dona ainda não autorizou acesso remoto. Primeiro a fila de impressão tem de voltar a andar, sem perder pedido.", false);
        var chave = Mundo.Chave(MaquinaId.PcGrafica, LogRemoto);
        return new Resultado(m with
        {
            Grafica = m.Grafica with { AcessoRemoto = true },
            Arquivos = m.Arquivos.SetItem(chave, (m.Ler(MaquinaId.PcGrafica, LogRemoto) ?? "") + "acesso remoto instalado com autorização da dona\n"),
        }, "Acesso remoto instalado. Comandos no PC do balcão e no roteador passam a valer de casa; papel atolado e tomada continuam sendo aqui.");
    }

    internal static Resultado RevogarRemoto(Mundo m)
    {
        if (!m.Grafica.AcessoRemoto) return new Resultado(m, "Não há acesso remoto instalado.");
        return new Resultado(m with { Grafica = m.Grafica with { AcessoRemoto = false } }, "Acesso remoto revogado.");
    }

    // ---------- Alterações ----------

    /// <summary>Mudança na gráfica: avança a geração da gráfica e faz a fila andar. A geração e a etapa de casa ficam.</summary>
    internal static Mundo Alterado(Mundo m) => m with { Grafica = Processar(m, m.Grafica) with { Geracao = m.Grafica.Geracao + 1 } };

    /// <summary>Host para onde a fila do PC manda os trabalhos, lido do DeviceURI em /etc/cups/printers.conf.</summary>
    public static string? DestinoDaFila(Mundo m)
    {
        foreach (var linha in (m.Ler(MaquinaId.PcGrafica, Printers) ?? "").Split('\n'))
        {
            var t = linha.Trim();
            if (!t.StartsWith("DeviceURI ")) continue;
            var uri = t["DeviceURI ".Length..].Trim();
            var i = uri.IndexOf("://", StringComparison.Ordinal);
            if (i < 0) return null;
            var host = uri[(i + 3)..];
            var fim = host.IndexOfAny(new[] { '/', ':' });
            return fim < 0 ? host : host[..fim];
        }
        return null;
    }

    public static bool FilaAlcancaImpressora(Mundo m) => DestinoDaFila(m) == m.Grafica.IpImpressora;

    /// <summary>A fila anda enquanto a impressora é alcançável, sem papel atolado e sem trabalho travado na frente.</summary>
    static EstadoGrafica Processar(Mundo m, EstadoGrafica g)
    {
        if (DestinoDaFila(m) != g.IpImpressora) return g;
        while (g.Fila.Count > 0 && !g.PapelAtolado && !g.Fila[0].Travado)
        {
            var t = g.Fila[0];
            if (t.Arquivo == CartaoCouche)
            {
                g = g with { PapelAtolado = true, Fila = g.Fila.SetItem(0, t with { Travado = true }) };
                break;
            }
            g = g with { Fila = g.Fila.RemoveAt(0), FolhasEmitidas = g.FolhasEmitidas + 1, Impressos = t.Arquivo == PaginaTeste ? g.Impressos : g.Impressos.Add(t.Arquivo) };
        }
        return g;
    }

    public static int GbUsados(EstadoGrafica g) => GbSistema + GbPedidos + g.GbDownloads + g.GbLixeira;
    public static int LivrePorCento(EstadoGrafica g) => (GbDisco - GbUsados(g)) * 100 / GbDisco;

    /// <summary>Problemas ativos agora, na ordem em que a Cobra olha para eles. A cena usa para a luz laranja e afins.</summary>
    public static IReadOnlyList<ProblemaGrafica> Problemas(Mundo m)
    {
        var g = m.Grafica;
        var lista = new List<ProblemaGrafica>();
        if (!FilaAlcancaImpressora(m)) lista.Add(ProblemaGrafica.ImpressoraForaDaRede);
        if (g.PapelAtolado || g.Fila.Any(t => t.Travado)) lista.Add(ProblemaGrafica.FilaParada);
        if (LivrePorCento(g) < LivreMinimoPorCento) lista.Add(ProblemaGrafica.DiscoCheio);
        if (g.RoteadorTravado) lista.Add(ProblemaGrafica.SemInternet);
        return lista;
    }

    // ---------- Falhas dos chamados ----------

    /// <summary>
    /// Aplica ao mundo a falha de cada chamado da gráfica que já chegou na rotina e ainda não aconteceu. Idempotente:
    /// o jogo chama sempre que a rotina muda, e um chamado que já ocorreu não ocorre de novo.
    /// </summary>
    public static Mundo Sincronizar(Mundo m, Rotina r)
    {
        var novos = r.Chamados.Select(c => c.Id).Where(id => Falhas.ContainsKey(id) && !m.Grafica.Ocorridas.Contains(id)).ToList();
        if (novos.Count == 0) return m;
        foreach (var id in novos)
        {
            m = Falhas[id](m);
            m = m with { Grafica = m.Grafica with { Ocorridas = m.Grafica.Ocorridas.Add(id) } };
        }
        return Alterado(m);
    }

    static readonly ImmutableDictionary<string, Func<Mundo, Mundo>> Falhas = new Dictionary<string, Func<Mundo, Mundo>>
    {
        // A luz piscou de madrugada: o DHCP deu outro IP à multifuncional, e a fila do PC continua apontando para o antigo.
        [ChamadoImpressora] = m => Enfileirar(m with
        {
            Grafica = m.Grafica with { IpImpressora = IpImpressoraNovo },
            Arquivos = m.Arquivos.SetItem(Mundo.Chave(MaquinaId.RoteadorGrafica, Leases), LeasesConf(IpImpressoraNovo)),
        }, PedidoOrcamento),
        // Cartão de visita no couché pela bandeja comum: papel atolado, trabalho travado na frente e os pedidos atrás.
        [ChamadoFila] = m =>
        {
            var g = m.Grafica;
            var cartao = new Trabalho(g.ProximoTrabalho, CartaoCouche, Travado: true);
            m = m with { Grafica = g with { PapelAtolado = true, Fila = g.Fila.Insert(0, cartao), ProximoTrabalho = g.ProximoTrabalho + 1 } };
            foreach (var p in PedidosDaFila) m = Enfileirar(m, p);
            return m;
        },
        // Vídeos baixados três vezes, um instalador esquecido e a Lixeira nunca esvaziada.
        [ChamadoDisco] = m => m with
        {
            Seguranca = m.Seguranca with { DadosIdentificados = false },
            Grafica = m.Grafica with { GbDownloads = 16, GbLixeira = 9 },
            Arquivos = m.Arquivos.SetItems(ArquivosDownloads.Select(a =>
                new KeyValuePair<string, string>(Mundo.Chave(MaquinaId.PcGrafica, $"{Downloads}/{a}"), "(arquivo grande)\n"))),
        },
        // Meses sem reiniciar: a tabela de conexões do roteador encheu e nada sai para a internet.
        [ChamadoInternet] = m => m with { Grafica = m.Grafica with { RoteadorTravado = true }, Seguranca = m.Seguranca with { LogAntesDoReinicio = false } },
    }.ToImmutableDictionary();

    static Mundo Enfileirar(Mundo m, string arquivo)
    {
        var g = m.Grafica;
        return m with { Grafica = g with { Fila = g.Fila.Add(new Trabalho(g.ProximoTrabalho, arquivo)), ProximoTrabalho = g.ProximoTrabalho + 1 } };
    }

    // ---------- Ações físicas (só na gráfica) ----------

    internal static Resultado Desatolar(Mundo m)
    {
        if (m.Local != Local.Grafica) return ForaDaGrafica(m, "Papel atolado só sai com a mão");
        if (!m.Grafica.PapelAtolado) return new Resultado(m, "Você abre a tampa da multifuncional: não tem papel preso.");
        return new Resultado(Alterado(m with { Grafica = m.Grafica with { PapelAtolado = false } }),
            "Você abre a tampa frontal e puxa com cuidado a folha de couché amassada. A luz laranja apaga.");
    }

    /// <summary>Página de configuração pelo painel: mostra o IP atual da impressora, mas não passa pela rede nem pela fila do PC.</summary>
    internal static Resultado PaginaConfiguracao(Mundo m)
    {
        if (m.Local != Local.Grafica) return ForaDaGrafica(m, "O painel da multifuncional fica no balcão");
        var g = m.Grafica;
        var ev = new EvidenciaImpressao(MaquinaId.ImpressoraGrafica, !g.PapelAtolado, g.Geracao);
        var novo = m with { Grafica = g with { UltimaImpressao = ev, FolhasEmitidas = g.FolhasEmitidas + (ev.Saiu ? 1 : 0) } };
        if (g.PapelAtolado) return new Resultado(novo, "A multifuncional apita: papel atolado. Nada sai.", false);
        return new Resultado(novo, TextoConfiguracao(g));
    }

    static string TextoConfiguracao(EstadoGrafica g) => $"Página de configuração\nNome: {Fila}\nEndereço IP: {g.IpImpressora} (DHCP)\nBandeja 1: A4 comum";

    /// <summary>
    /// A folha do último teste de impressão (pelo painel ou pela fila do PC), que a cena deixa na bandeja para ser lida;
    /// null se nada saiu. Folha de antes da última mudança na gráfica é antiga: o texto avisa, como a comprovação recusa.
    /// </summary>
    public static FolhaNaBandeja? Folha(Mundo m)
    {
        var g = m.Grafica;
        if (g.UltimaImpressao is not { Saiu: true } ev) return null;
        var pelaFila = ev.Origem == MaquinaId.PcGrafica;
        if (ev.Geracao != g.Geracao)
            return new FolhaNaBandeja(pelaFila
                ? "Página de teste da fila. Saiu antes da última mudança na gráfica: não diz como a impressão está agora."
                : "Página de configuração. Saiu antes da última mudança na gráfica: o endereço impresso pode não valer mais. Imprima outra pelo painel.", false);
        return new FolhaNaBandeja(pelaFila ? $"Página de teste\nFila: {Fila}\nEnviada pelo PC do balcão ({IpPc})" : TextoConfiguracao(g), true);
    }

    /// <summary>Na tomada é presencial; pelo terminal (reboot) vale onde o terminal alcança o roteador.</summary>
    internal static Resultado ReiniciarRoteador(Mundo m, bool peloTerminal = false)
    {
        if (!peloTerminal && m.Local != Local.Grafica) return ForaDaGrafica(m, "O roteador da gráfica fica atrás do balcão");
        if (m.Grafica.RoteadorTravado && !m.Seguranca.LogAntesDoReinicio)
            return new(m, "Preserve o diagnóstico antes de reiniciar. Use logread no roteador.", false);
        var novo = Alterado(m with { Grafica = m.Grafica with { RoteadorTravado = false } });
        return new Resultado(novo, peloTerminal
            ? "Reiniciando o roteador... a conexão caiu e voltou um minuto depois."
            : "Você tira o roteador da tomada, conta até dez e liga de novo. As luzes piscam e voltam.");
    }

    // ---------- Comandos (usados pelo terminal) ----------

    internal static Resultado Imprimir(Mundo m, string arquivo)
    {
        if (m.Ler(MaquinaId.PcGrafica, arquivo) is null) return new Resultado(m, $"lp: Erro - não foi possível acessar \"{arquivo}\"", false);
        var id = m.Grafica.ProximoTrabalho;
        var comTrabalho = Enfileirar(m, arquivo);
        var depois = comTrabalho with { Grafica = Processar(comTrabalho, comTrabalho.Grafica) };
        var saiu = !depois.Grafica.Fila.Any(t => t.Id == id) && !(arquivo == CartaoCouche && depois.Grafica.PapelAtolado);
        var pedido = $"o id da requisição é {Fila}-{id} (1 arquivo(s))";
        if (arquivo == PaginaTeste)
        {
            // Página de teste é teste: registra evidência e não muda a geração.
            var ev = new EvidenciaImpressao(MaquinaId.PcGrafica, saiu, m.Grafica.Geracao);
            var novo = depois with { Grafica = depois.Grafica with { UltimaImpressao = ev } };
            return new Resultado(novo, saiu ? $"{pedido}\nA página de teste saiu na multifuncional." : $"{pedido}\nA página de teste ficou na fila. Veja lpstat -p.", saiu);
        }
        var final = Alterado(depois);
        return new Resultado(final, saiu ? $"{pedido}\n{Path.GetFileName(arquivo)} saiu na multifuncional." : $"{pedido}\nO trabalho ficou na fila.");
    }

    internal static Resultado Cancelar(Mundo m, string alvo)
    {
        var g = m.Grafica;
        if (alvo == "-a")
        {
            if (g.Fila.Any(t => t.Travado || PedidosDaFila.Contains(t.Arquivo)))
                return new(m, "Cancelamento em massa recusado. Preserve os pedidos e isole apenas o PDF suspeito.", false);
            if (g.Fila.Count == 0) return new Resultado(m, "A fila já está vazia.");
            return new Resultado(Alterado(m with { Grafica = g with { Fila = ImmutableList<Trabalho>.Empty } }), "");
        }
        var numero = alvo.StartsWith(Fila + "-") ? alvo[(Fila.Length + 1)..] : alvo;
        if (!int.TryParse(numero, out var id) || g.Fila.FirstOrDefault(t => t.Id == id) is not { } t)
            return new Resultado(m, $"cancel: {alvo}: trabalho não encontrado", false);
        if (PedidosDaFila.Contains(t.Arquivo)) return new(m, "Preserve o pedido legítimo.", false);
        var seguranca = t.Travado && t.Arquivo == CartaoCouche ? m.Seguranca with { Isolado = t } : m.Seguranca;
        return new(Alterado(m with { Seguranca = seguranca, Grafica = g with { Fila = g.Fila.Remove(t) } }),
            t.Travado ? "PDF do pendrive isolado. Registro preservado." : "");
    }

    internal static string EstadoFila(Mundo m)
    {
        var g = m.Grafica;
        if (!FilaAlcancaImpressora(m))
            return $"a impressora {Fila} está tentando conectar a {DestinoDaFila(m) ?? "(sem destino)"}... sem resposta. A impressora está desligada ou fora da rede?";
        if (g.PapelAtolado) return $"a impressora {Fila} está parada: papel atolado na bandeja 1 (abra a tampa frontal).";
        if (g.Fila.FirstOrDefault() is { Travado: true } t) return $"a impressora {Fila} está parada: o trabalho {Fila}-{t.Id} deu erro.";
        return $"a impressora {Fila} está ociosa.";
    }

    internal static string ListarFila(Mundo m) =>
        m.Grafica.Fila.Count == 0 ? "" : string.Join('\n', m.Grafica.Fila.Select(t =>
            $"{Fila}-{t.Id}  balcao  {Path.GetFileName(t.Arquivo)}{(t.Travado ? "  (com erro)" : "")}"));

    /// <summary>df -h. Sem caminho, lista o / e o pendrive e vale como teste do /. Com caminho, vale para o ponto daquele caminho.</summary>
    internal static Resultado Df(Mundo m, string? caminho)
    {
        var g = m.Grafica;
        var ponto = caminho is null || !caminho.StartsWith(Pendrive) ? "/" : Pendrive;
        string Linha(string disp, int total, int usado, string montado) =>
            $"{disp,-10} {total,4}G {usado,4}G {total - usado,4}G {usado * 100 / total,3}% {montado}";
        var raiz = Linha("/dev/sda2", GbDisco, GbUsados(g), "/");
        var pen = Linha("/dev/sdb1", GbPendrive, GbPendriveUsado, Pendrive);
        var cabecalho = "Sist. Arq.  Tam. Usado Disp. Uso% Montado em";
        var saida = caminho is null ? $"{cabecalho}\n{raiz}\n{pen}" : $"{cabecalho}\n{(ponto == "/" ? raiz : pen)}";
        var livre = ponto == "/" ? LivrePorCento(g) : (GbPendrive - GbPendriveUsado) * 100 / GbPendrive;
        var ev = new EvidenciaDisco(MaquinaId.PcGrafica, ponto, livre, g.Geracao);
        return new Resultado(m with { Grafica = g with { UltimoDisco = ev } }, saida);
    }

    internal static Resultado Du(Mundo m, string caminho)
    {
        var g = m.Grafica;
        var tamanhos = new (string Caminho, int Gb)[] { (Downloads, g.GbDownloads), (Lixeira, g.GbLixeira), (Pedidos, GbPedidos) };
        if (caminho.TrimEnd('/') is "/home/balcao/*" or "/home/balcao" && caminho.EndsWith('*'))
        {
            var dados = g.Ocorridas.Contains(ChamadoDisco) && (g.GbDownloads > 0 || g.GbLixeira > 0);
            return new(m with { Seguranca = m.Seguranca with { DadosIdentificados = dados || m.Seguranca.DadosIdentificados } },
                string.Join('\n', tamanhos.Select(t => $"{t.Gb}G\t{t.Caminho}")) +
                (dados ? "\nInventário local · Planilhas antigas com CPFs em Downloads e na Lixeira." : ""));
        }
        var c = caminho.TrimEnd('/');
        if (c == "/home/balcao") return new Resultado(m, $"{tamanhos.Sum(t => t.Gb)}G\t{c}");
        if (c == Pendrive) return new Resultado(m, $"{GbPendriveUsado}G\t{c}");
        if (tamanhos.FirstOrDefault(t => t.Caminho == c) is { Caminho: not null } achado) return new Resultado(m, $"{achado.Gb}G\t{c}");
        return new Resultado(m, $"du: não foi possível acessar '{caminho}'", false);
    }

    internal static Resultado Remover(Mundo m, string caminho)
    {
        var c = caminho.TrimEnd('*').TrimEnd('/');
        if (c.StartsWith(Pedidos))
            return new Resultado(m, "rm: a pasta pedidos guarda o trabalho dos clientes de hoje. A dona da gráfica pediu para não apagar nada dela.", false);
        if (c == Downloads)
        {
            if (m.Grafica.Ocorridas.Contains(ChamadoDisco) && m.Grafica.GbDownloads > 0 && !m.Seguranca.DadosIdentificados)
                return new(m, "Identifique os dados antigos com du -sh /home/balcao/* antes de excluir.", false);
            var semDownloads = m.Arquivos.RemoveRange(m.Arquivos.Keys.Where(k => k.StartsWith(Mundo.Chave(MaquinaId.PcGrafica, Downloads + "/"))));
            if (m.Grafica.GbDownloads == 0 && semDownloads.Count == m.Arquivos.Count) return new Resultado(m, "Downloads já está vazia.");
            return new Resultado(Alterado(m with { Arquivos = semDownloads, Grafica = m.Grafica with { GbDownloads = 0 } }), "");
        }
        if (c == Lixeira) return EsvaziarLixeira(m);
        return new Resultado(m, $"rm: {caminho}: não permitido neste PC. Dá para limpar {Downloads} e a Lixeira.", false);
    }

    internal static Resultado EsvaziarLixeira(Mundo m) => m.Grafica.GbLixeira == 0
        ? new Resultado(m, "A Lixeira já está vazia.")
        : !m.Seguranca.DadosIdentificados ? new(m, "Identifique os dados antigos com du -sh /home/balcao/* antes de excluir.", false)
        : new Resultado(Alterado(m with { Grafica = m.Grafica with { GbLixeira = 0 } }), "");

    /// <summary>Ping a partir de uma máquina da gráfica. Registra a evidência; a rede local funciona com o roteador travado, a internet não.</summary>
    internal static Resultado Ping(Mundo m, MaquinaId origem, string destino)
    {
        var g = m.Grafica;
        var ehIp = destino.Length > 0 && destino.All(c => char.IsDigit(c) || c == '.');
        if (!ehIp && (g.RoteadorTravado || !destino.Contains('.')))
            return new Resultado(m, $"ping: {destino}: Falha temporária na resolução de nomes", false);
        var ip = ehIp ? destino : IpDeFora;
        var local = ip.StartsWith("192.168.0.") || ip.StartsWith("127.");
        var proprio = ip.StartsWith("127.") || ip == Homelab.DaMaquina(origem).Ip;
        var respondeu = local ? proprio || ip == IpRoteador || ip == IpPc || ip == g.IpImpressora : !g.RoteadorTravado;
        var ev = new EvidenciaPing(origem, ip, respondeu, !local, g.Geracao);
        var novo = m with { Grafica = g with { UltimoPing = ev } };
        return new Resultado(novo, respondeu
            ? $"PING {destino} ({ip}): 64 bytes from {ip}: icmp_seq=1 ttl=64 time={(local ? "0.6" : "18.2")} ms"
            : local ? $"PING {destino} ({ip}): Destination Host Unreachable" : $"PING {destino} ({ip}): 100% packet loss", respondeu);
    }

    internal static string Log(Mundo m) => m.Grafica.RoteadorTravado
        ? "kern.warn kernel: nf_conntrack: nf_conntrack: table full, dropping packet\n" +
          "kern.warn kernel: nf_conntrack: nf_conntrack: table full, dropping packet\n" +
          "kern.info kernel: net_ratelimit: 412 callbacks suppressed"
        : "daemon.info dnsmasq-dhcp: DHCPACK(br-lan) 192.168.0.10 pc-balcao";

    // ---------- Comprovação dos chamados ----------

    public static bool Atende(Requisito r, Mundo m) => Seguranca.Pendencia(r, m) is null && Recusar(r, m) is null;

    /// <summary>Motivo da recusa da comprovação, ou null se o requisito está atendido com evidência atual.</summary>
    public static RecusaGrafica? Recusar(Requisito r, Mundo m)
    {
        var g = m.Grafica;
        switch (r)
        {
            case Requisito.ImpressaoPeloPc or Requisito.FilaLiberada:
                if (g.UltimaImpressao is not { } i) return RecusaGrafica.SemTeste;
                if (i.Geracao != g.Geracao) return RecusaGrafica.Antiga;
                if (i.Origem != MaquinaId.PcGrafica) return RecusaGrafica.PeloPainel;
                if (!i.Saiu) return RecusaGrafica.NaoSaiu;
                if (r == Requisito.FilaLiberada && PedidosDaFila.Any(p => !g.Impressos.Contains(p))) return RecusaGrafica.PedidosApagados;
                return null;
            case Requisito.EspacoLivre:
                if (g.UltimoDisco is not { } d) return RecusaGrafica.SemTeste;
                if (d.Geracao != g.Geracao) return RecusaGrafica.Antiga;
                if (d.Origem != MaquinaId.PcGrafica) return RecusaGrafica.OutraMaquina;
                if (d.Ponto != "/") return RecusaGrafica.OutroDisco;
                return d.LivrePorCento < LivreMinimoPorCento ? RecusaGrafica.DiscoCheio : null;
            case Requisito.InternetNoBalcao:
                if (g.UltimoPing is not { } p) return RecusaGrafica.SemTeste;
                if (p.Geracao != g.Geracao) return RecusaGrafica.Antiga;
                if (p.Origem != MaquinaId.PcGrafica) return RecusaGrafica.OutraMaquina;
                if (!p.ForaDaRede) return RecusaGrafica.SoRedeLocal;
                return p.Respondeu ? null : RecusaGrafica.SemInternet;
            default:
                return RecusaGrafica.SemTeste;
        }
    }

    public static string MotivoRecusa(Requisito r, Mundo m) => Recusar(r, m) switch
    {
        null => "O requisito está comprovado.",
        RecusaGrafica.SemTeste => "Ainda não há teste registrado. " + ComoTestar(r),
        RecusaGrafica.Antiga => "Algo mudou na gráfica depois do último teste. Teste de novo.",
        RecusaGrafica.OutraMaquina => "O teste precisa partir do PC do balcão.",
        RecusaGrafica.PeloPainel => "A página saiu pelo painel da impressora, não pela fila do PC do balcão.",
        RecusaGrafica.NaoSaiu => "A última página de teste não saiu. Veja lpstat -p.",
        RecusaGrafica.PedidosApagados => "A fila esvaziou, mas há pedidos de clientes que não foram impressos.",
        RecusaGrafica.OutroDisco => $"Esse df é do pendrive ({Pendrive}), não do disco do PC.",
        RecusaGrafica.DiscoCheio => $"O / ainda está com menos de {LivreMinimoPorCento}% livre.",
        RecusaGrafica.SoRedeLocal => "O ping chegou só até a rede da gráfica, não à internet.",
        _ => "O último ping para fora não teve resposta.",
    };

    static string ComoTestar(Requisito r) => r switch
    {
        Requisito.ImpressaoPeloPc or Requisito.FilaLiberada => $"Imprima a página de teste pelo PC do balcão: lp {PaginaTeste}.",
        Requisito.EspacoLivre => "Confira o disco no PC do balcão com df -h.",
        _ => "Teste a internet pelo PC do balcão com ping para um endereço de fora.",
    };

    /// <summary>O que a Cobra diz quando a comprovação de um chamado da gráfica é recusada: um comentário por falso sucesso.</summary>
    public static string ComentarioCobra(Requisito r, Mundo m) => Recusar(r, m) switch
    {
        null => "Esse está comprovado. Pode fechar o chamado.",
        RecusaGrafica.SemTeste => "Dizer que resolveu não basta: preciso ver um teste. " + ComoTestar(r),
        RecusaGrafica.Antiga => "Esse teste é de antes da última mudança na gráfica. O que vale é o que acontece agora: testa de novo.",
        RecusaGrafica.OutraMaquina => "Quem sente o problema é o PC do balcão. O teste tem de partir dele.",
        RecusaGrafica.PeloPainel => "Essa página sai da própria multifuncional, sem passar pela rede. Quem manda imprimir é o PC do balcão: imprime a página de teste por ele.",
        RecusaGrafica.NaoSaiu => "A página de teste nem saiu. Antes de comprovar, vê o que segura a fila com lpstat.",
        RecusaGrafica.PedidosApagados => "Fila vazia não é fila andando: os pedidos dos clientes foram apagados junto. Reenvia os pedidos da pasta pedidos e cancela só o que travou.",
        RecusaGrafica.OutroDisco => "Esse espaço todo é do pendrive do cliente, não do PC. O que encheu foi o disco do sistema: olha o /.",
        RecusaGrafica.DiscoCheio => "Ainda está apertado. Vê com du -sh o que ocupa mais e limpa o que é lixo de verdade, sem tocar nos pedidos.",
        RecusaGrafica.SoRedeLocal => "Responder aqui dentro só prova a rede da gráfica, até o roteador. Internet é do roteador para fora: testa um endereço lá de fora, como 8.8.8.8.",
        _ => "O ping para fora não voltou. Antes de comprovar, descobre por que o roteador não deixa nada sair.",
    };

    // ---------- Dicas e objetivo ----------

    internal static readonly ImmutableDictionary<ProblemaGrafica, ImmutableArray<string>> Dicas = new Dictionary<ProblemaGrafica, ImmutableArray<string>>
    {
        [ProblemaGrafica.ImpressoraForaDaRede] = ImmutableArray.Create(
            "Observe: no PC do balcão, lpstat -p diz para onde a fila está mandando os trabalhos.",
            "Interprete: depois que a luz pisca, o roteador pode dar outro IP à impressora. Compare com /tmp/dhcp.leases no roteador ou com a página de configuração.",
            $"Aja: corrija o DeviceURI em {Printers}, restrinja a fila com lpadmin -p multifuncional -u allow:balcao e imprima a página de teste pelo PC: lp {PaginaTeste}."),
        [ProblemaGrafica.FilaParada] = ImmutableArray.Create(
            "Observe: a luz laranja e o lpstat -p contam o que parou a fila.",
            "Interprete: são duas coisas, o papel preso na impressora e o trabalho com erro na frente da fila. Os pedidos de trás precisam sair.",
            "Aja: tira o papel atolado na multifuncional, cancela só o trabalho travado (cancel NÚMERO) e imprime a página de teste pelo PC."),
        [ProblemaGrafica.DiscoCheio] = ImmutableArray.Create(
            "Observe: df -h no PC do balcão mostra quanto sobra no /.",
            "Interprete: du -sh /home/balcao/* mostra o que ocupa espaço. Pedidos de cliente não são lixo; identifique as planilhas antigas com CPFs em Downloads e na Lixeira.",
            $"Aja: limpe {Downloads} com rm -r, esvazie a Lixeira com gio trash --empty e confira de novo com df -h."),
        [ProblemaGrafica.SemInternet] = ImmutableArray.Create(
            "Observe: ping no roteador responde? E um endereço de fora, como 8.8.8.8?",
            "Interprete: se dentro funciona e fora não, o problema está no roteador. Leia o log dele com logread.",
            "Aja: table full é a tabela de conexões cheia. Reinicie o roteador e comprove com ping 8.8.8.8 pelo PC."),
    }.ToImmutableDictionary();

    public static string ObjetivoAtual(Mundo m) => Problemas(m).FirstOrDefault() switch
    {
        _ when Problemas(m).Count == 0 => "Tudo funcionando na gráfica por enquanto.",
        ProblemaGrafica.ImpressoraForaDaRede => "O PC do balcão não acha a impressora. Descubra para onde a fila manda e comprove imprimindo pelo PC.",
        ProblemaGrafica.FilaParada => "A fila parou. Libere a impressora sem perder os pedidos dos clientes e comprove com a página de teste.",
        ProblemaGrafica.DiscoCheio => "O disco do PC do balcão encheu. Libere espaço sem apagar pedidos e comprove com df -h.",
        _ => "A gráfica está sem internet. Descubra onde para e comprove com ping para fora, pelo PC do balcão.",
    };
}
