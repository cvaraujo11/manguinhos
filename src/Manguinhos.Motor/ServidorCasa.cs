using System.Collections.Immutable;

namespace Manguinhos.Motor;

/// <summary>Problemas do servidor de casa que os chamados do domingo abrem, na ordem em que a Cobra olha para eles.</summary>
public enum ProblemaServidor { NaoSobeSozinho, FirewallFechado, PedidosForaDoAr }

/// <summary>Por que a comprovação de um chamado do domingo foi recusada.</summary>
public enum RecusaServidor { SemTeste, Antiga, OutraMaquina, PeloIp, Falhou, PaginaErrada, NaoHabilitado, SoRuntime, Permissivo }

/// <summary>
/// Configuração do servidor de casa que o domingo (M4) exercita, no espírito do Fedora: o serviço habilitado no boot
/// (systemd), as zonas do firewalld em runtime e permanente, e o SELinux com contextos de arquivo.
/// </summary>
public sealed record EstadoServidor
{
    /// <summary><c>systemctl enable portal</c>: sobe sozinho depois de um reboot.</summary>
    public bool Habilitado { get; init; }
    // Identidade apresentada pelo serviço TLS local da simulação.
    public string? NomeCertificado { get; init; } = Homelab.Nome;
    public bool CertificadoConfiavel { get; init; } = true;
    public string ZonaPadrao { get; init; } = ServidorCasa.ZonaCasa;
    /// <summary>Serviços liberados por zona na configuração permanente (separados por espaço, em ordem).</summary>
    public ImmutableDictionary<string, string> FirewallPermanente { get; init; } = ServidorCasa.ZonasIniciais;
    /// <summary>Serviços liberados por zona agora. <c>--reload</c> e reboot trazem de volta a permanente.</summary>
    public ImmutableDictionary<string, string> FirewallRuntime { get; init; } = ServidorCasa.ZonasIniciais;
    /// <summary>SELinux em enforcing. <c>setenforce 0</c> vale só até o próximo reboot.</summary>
    public bool Enforcing { get; init; } = true;
    /// <summary>Contextos SELinux diferentes do padrão do lugar (o <c>mv</c> carrega o contexto de origem).</summary>
    public ImmutableDictionary<string, string> Contextos { get; init; } = ImmutableDictionary<string, string>.Empty;
    /// <summary>Ids dos chamados do domingo cuja falha já foi aplicada (<see cref="ServidorCasa.Sincronizar"/>).</summary>
    public ImmutableHashSet<string> Ocorridas { get; init; } = ImmutableHashSet<string>.Empty;
}

/// <summary>
/// Regras do domingo do homelab (M4): a queda de luz que reinicia o servidor, a atualização que troca a zona do
/// firewalld e a página de pedidos que o SELinux barra. Mexer aqui é mexer no homelab: avança <see cref="Mundo.Geracao"/>.
/// </summary>
public static class ServidorCasa
{
    public const string ZonaCasa = "home", ZonaPublica = "public";
    public const string Http = "http";
    public const string ContextoWeb = "httpd_sys_content_t";
    public const string Pedidos = "/srv/pedidos";
    public const string PedidosRecebidos = "/root/pedidos";
    public const string MarcadorPedidos = "app=mouriscoos-pedidos";
    public const string Audit = "/var/log/audit/audit.log";
    public const string DnfLog = "/var/log/dnf.log";

    public const string ChamadoQueda = "homelab-queda-de-luz";
    public const string ChamadoFirewall = "homelab-firewall";
    public const string ChamadoPedidos = "homelab-pedidos";

    public static bool EhChamado(string id) => id is ChamadoQueda or ChamadoFirewall or ChamadoPedidos;

    public static readonly ImmutableDictionary<string, string> ZonasIniciais = new Dictionary<string, string>
    {
        [ZonaCasa] = "http mdns ssh",
        [ZonaPublica] = "ssh",
    }.ToImmutableDictionary();

    const string PaginaPedidos = "<h1>Pedidos da gráfica</h1>\n<p>Convites, cartões e apostilas: faça seu pedido.</p>\n<!-- " + MarcadorPedidos + " -->";

    /// <summary>Arquivos do servidor que o domingo usa e que um mundo antigo talvez não tenha.</summary>
    public static IEnumerable<KeyValuePair<string, string>> ArquivosIniciais()
    {
        KeyValuePair<string, string> F(string p, string c) => new(Mundo.Chave(MaquinaId.Servidor, p), c);
        yield return F("/etc/hosts", "127.0.0.1 localhost\n");
        yield return F("/etc/selinux/config", "SELINUX=enforcing\nSELINUXTYPE=targeted\n");
        yield return F(Audit, "");
        yield return F(DnfLog, "");
    }

    public static readonly ImmutableHashSet<string> SomenteLeitura = ImmutableHashSet.Create(
        new[] { "/etc/selinux/config", Audit, DnfLog }.Select(p => Mundo.Chave(MaquinaId.Servidor, p)).ToArray());

    // ---------- SELinux ----------

    /// <summary>Contexto que o <c>restorecon</c> daria ao caminho, pela regra do lugar.</summary>
    public static string ContextoPadrao(string caminho) =>
        caminho.StartsWith("/srv/") || caminho.StartsWith("/var/www/") ? ContextoWeb
        : caminho.StartsWith("/root/") ? "admin_home_t"
        : caminho.StartsWith("/home/") ? "user_home_t"
        : caminho.StartsWith("/etc/") ? "etc_t"
        : caminho.StartsWith("/var/log/") ? "var_log_t"
        : "default_t";

    public static string ContextoDe(Mundo m, string caminho) =>
        m.Servidor.Contextos.TryGetValue(caminho, out var c) ? c : ContextoPadrao(caminho);

    static IEnumerable<string> CaminhosSob(Mundo m, string caminho)
    {
        var prefixo = Mundo.Chave(MaquinaId.Servidor, "");
        return m.Arquivos.Keys.Where(k => k.StartsWith(prefixo)).Select(k => k[prefixo.Length..])
            .Where(p => p == caminho || p.StartsWith(caminho.TrimEnd('/') + "/")).Order(StringComparer.Ordinal);
    }

    internal static Resultado ListarContextos(Mundo m, string caminho)
    {
        var lista = CaminhosSob(m, caminho).ToList();
        if (lista.Count == 0) return new Resultado(m, $"ls: não foi possível acessar '{caminho}': Arquivo ou diretório inexistente", false);
        return new Resultado(m, string.Join('\n', lista.Select(p => $"system_u:object_r:{ContextoDe(m, p)}:s0 {p}")));
    }

    internal static Resultado Restorecon(Mundo m, string caminho)
    {
        var lista = CaminhosSob(m, caminho).Where(m.Servidor.Contextos.ContainsKey).ToList();
        if (lista.Count == 0) return new Resultado(m, "");
        var novo = m with { Servidor = m.Servidor with { Contextos = m.Servidor.Contextos.RemoveRange(lista) } };
        return new Resultado(Homelab.Alterado(novo), string.Join('\n', lista.Select(p =>
            $"Relabeled {p} from system_u:object_r:{ContextoDe(m, p)}:s0 to system_u:object_r:{ContextoPadrao(p)}:s0")));
    }

    internal static Resultado SetEnforce(Mundo m, string valor)
    {
        bool? enforcing = valor switch { "0" or "Permissive" => false, "1" or "Enforcing" => true, _ => null };
        if (enforcing is not { } e) return new Resultado(m, "Uso: setenforce [ Enforcing | Permissive | 1 | 0 ]", false);
        if (m.Servidor.Enforcing == e) return new Resultado(m, "");
        return new Resultado(Homelab.Alterado(m with { Servidor = m.Servidor with { Enforcing = e } }), "");
    }

    /// <summary>Uma negação do SELinux registrada no audit.log (registro não é alteração: a geração fica).</summary>
    internal static Mundo RegistrarNegacao(Mundo m, string caminho)
    {
        var chave = Mundo.Chave(MaquinaId.Servidor, Audit);
        var linha = $"type=AVC msg=audit: avc:  denied  {{ read }} for comm=\"portal\" name=\"{Path.GetFileName(caminho)}\" " +
                    $"scontext=system_u:system_r:httpd_t:s0 tcontext=system_u:object_r:{ContextoDe(m, caminho)}:s0 tclass=file permissive=0";
        var linhas = (m.Ler(MaquinaId.Servidor, Audit) ?? "").Split('\n', StringSplitOptions.RemoveEmptyEntries).ToList();
        if (linhas.LastOrDefault() == linha) return m;
        linhas.Add(linha);
        if (linhas.Count > Mundo.LimiteHistorico) linhas.RemoveRange(0, linhas.Count - Mundo.LimiteHistorico);
        return m with { Arquivos = m.Arquivos.SetItem(chave, string.Join('\n', linhas) + "\n") };
    }

    /// <summary>O portal pode ler a página? Com SELinux em enforcing, só arquivo com o contexto web.</summary>
    public static bool PodeServir(Mundo m, string caminho) => !m.Servidor.Enforcing || ContextoDe(m, caminho) == ContextoWeb;

    // ---------- mv e cp ----------

    /// <summary>
    /// mv e cp no servidor, só para dentro de /srv (o resto do sistema fica protegido). O mv leva o contexto SELinux
    /// da origem; o cp cria arquivos novos, com o contexto do destino.
    /// </summary>
    internal static Resultado MoverOuCopiar(Mundo m, string origem, string destino, bool mover, bool recursivo)
    {
        origem = origem.TrimEnd('/');
        destino = destino.TrimEnd('/');
        if (!destino.StartsWith("/srv/")) return new Resultado(m, $"{(mover ? "mv" : "cp")}: neste laboratório, só dá para colocar arquivos em /srv.", false);
        var fontes = CaminhosSob(m, origem).ToList();
        if (fontes.Count == 0) return new Resultado(m, $"{(mover ? "mv" : "cp")}: não foi possível obter estado de '{origem}': Arquivo ou diretório inexistente", false);
        var ehDiretorio = !(fontes.Count == 1 && fontes[0] == origem);
        if (ehDiretorio && !mover && !recursivo) return new Resultado(m, $"cp: -r não especificado; omitindo o diretório '{origem}'", false);
        if (CaminhosSob(m, destino).Any()) return new Resultado(m, $"{(mover ? "mv" : "cp")}: '{destino}' já existe.", false);

        var arquivos = m.Arquivos;
        var contextos = m.Servidor.Contextos;
        foreach (var f in fontes)
        {
            var novoCaminho = destino + f[origem.Length..];
            arquivos = arquivos.SetItem(Mundo.Chave(MaquinaId.Servidor, novoCaminho), m.Ler(MaquinaId.Servidor, f)!);
            if (mover)
            {
                arquivos = arquivos.Remove(Mundo.Chave(MaquinaId.Servidor, f));
                var ctx = ContextoDe(m, f);
                contextos = contextos.Remove(f);
                contextos = ctx == ContextoPadrao(novoCaminho) ? contextos.Remove(novoCaminho) : contextos.SetItem(novoCaminho, ctx);
            }
        }
        return new Resultado(Homelab.Alterado(m with { Arquivos = arquivos, Servidor = m.Servidor with { Contextos = contextos } }), "");
    }

    // ---------- firewalld ----------

    static ImmutableSortedSet<string> Servicos(ImmutableDictionary<string, string> zonas, string zona) =>
        (zonas.TryGetValue(zona, out var s) ? s : "").Split(' ', StringSplitOptions.RemoveEmptyEntries).ToImmutableSortedSet(StringComparer.Ordinal);

    static ImmutableDictionary<string, string> ComServico(ImmutableDictionary<string, string> zonas, string zona, string servico, bool adicionar)
    {
        var s = Servicos(zonas, zona);
        s = adicionar ? s.Add(servico) : s.Remove(servico);
        return zonas.SetItem(zona, string.Join(' ', s));
    }

    /// <summary>A porta 80 passa pelo firewall agora (runtime da zona padrão).</summary>
    public static bool HttpLiberado(EstadoServidor s) => Servicos(s.FirewallRuntime, s.ZonaPadrao).Contains(Http);

    /// <summary>A porta 80 continua liberada depois de um reload ou reboot (permanente da zona padrão).</summary>
    public static bool HttpPermanente(EstadoServidor s) => Servicos(s.FirewallPermanente, s.ZonaPadrao).Contains(Http);

    /// <summary>firewall-cmd, com as opções que o domingo usa.</summary>
    internal static Resultado FirewallCmd(Mundo m, string[] args)
    {
        var s = m.Servidor;
        var permanente = args.Contains("--permanent");
        var zona = args.FirstOrDefault(a => a.StartsWith("--zone="))?["--zone=".Length..] ?? s.ZonaPadrao;
        if (!ZonasIniciais.ContainsKey(zona)) return new Resultado(m, $"Error: INVALID_ZONE: {zona}", false);
        var zonas = permanente ? s.FirewallPermanente : s.FirewallRuntime;
        string? Valor(string opcao) => args.FirstOrDefault(a => a.StartsWith(opcao + "="))?[(opcao.Length + 1)..];

        if (args.Contains("--state")) return new Resultado(m, "running");
        if (args.Contains("--get-default-zone")) return new Resultado(m, s.ZonaPadrao);
        if (args.Contains("--get-active-zones")) return new Resultado(m, $"{s.ZonaPadrao}\n  interfaces: eth0");
        if (args.Contains("--list-services")) return new Resultado(m, string.Join(' ', Servicos(zonas, zona)));
        if (args.Contains("--list-all"))
            return new Resultado(m, $"{zona}{(zona == s.ZonaPadrao ? " (active)" : "")}\n  interfaces: {(zona == s.ZonaPadrao ? "eth0" : "")}\n  services: {string.Join(' ', Servicos(zonas, zona))}");
        if (Valor("--set-default-zone") is { } nova)
        {
            if (!ZonasIniciais.ContainsKey(nova)) return new Resultado(m, $"Error: INVALID_ZONE: {nova}", false);
            if (nova == s.ZonaPadrao) return new Resultado(m, $"Warning: ZONE_ALREADY_SET: {nova}\nsuccess");
            return new Resultado(Homelab.Alterado(m with { Servidor = s with { ZonaPadrao = nova } }), "success");
        }
        foreach (var (opcao, adicionar) in new[] { ("--add-service", true), ("--remove-service", false) })
            if (Valor(opcao) is { } servico)
            {
                var antes = Servicos(zonas, zona).Contains(servico);
                if (antes == adicionar) return new Resultado(m, $"Warning: {(adicionar ? "ALREADY_ENABLED" : "NOT_ENABLED")}: {servico}\nsuccess");
                var mudado = ComServico(zonas, zona, servico, adicionar);
                var ns = permanente ? s with { FirewallPermanente = mudado } : s with { FirewallRuntime = mudado };
                return new Resultado(Homelab.Alterado(m with { Servidor = ns }), "success");
            }
        if (args.Contains("--reload"))
            return new Resultado(Homelab.Alterado(m with { Servidor = s with { FirewallRuntime = s.FirewallPermanente } }), "success");
        if (args.Contains("--runtime-to-permanent"))
            return new Resultado(Homelab.Alterado(m with { Servidor = s with { FirewallPermanente = s.FirewallRuntime } }), "success");
        return new Resultado(m, "Uso: firewall-cmd --get-default-zone | --list-services | --list-all | --add-service=SERVIÇO [--permanent] | " +
                                "--remove-service=SERVIÇO | --set-default-zone=ZONA | --reload | --runtime-to-permanent [--zone=ZONA]", false);
    }

    // ---------- systemd e reboot ----------

    internal static Resultado Habilitar(Mundo m, bool habilitar)
    {
        if (m.Servidor.Habilitado == habilitar) return new Resultado(m, "");
        return new Resultado(Homelab.Alterado(m with { Servidor = m.Servidor with { Habilitado = habilitar } }), habilitar
            ? "Created symlink /etc/systemd/system/multi-user.target.wants/portal.service → /usr/lib/systemd/system/portal.service."
            : "Removed \"/etc/systemd/system/multi-user.target.wants/portal.service\".");
    }

    /// <summary>
    /// O servidor reinicia (reboot ou queda de luz): o portal só volta se estiver habilitado, o firewall volta à
    /// configuração permanente e o SELinux volta a enforcing, como manda /etc/selinux/config.
    /// </summary>
    internal static Mundo Reiniciar(Mundo m, string motivo)
    {
        var s = m.Servidor;
        var raiz = s.Habilitado ? Homelab.LerRaiz(m) : null;
        var journal = m.Journal.Add($"-- Boot ({motivo}) --");
        if (s.Habilitado) journal = journal.Add($"portal iniciado com root={raiz ?? "(inválido)"}");
        if (journal.Count > Mundo.LimiteHistorico) journal = journal.RemoveRange(0, journal.Count - Mundo.LimiteHistorico);
        return Homelab.Alterado(m with
        {
            ServicoAtivo = s.Habilitado,
            RaizAtiva = raiz,
            Journal = journal,
            Servidor = s with { FirewallRuntime = s.FirewallPermanente, Enforcing = true },
        });
    }

    // ---------- Falhas dos chamados do domingo ----------

    /// <summary>Aplica ao mundo a falha de cada chamado do domingo que já chegou e ainda não aconteceu. Idempotente.</summary>
    public static Mundo Sincronizar(Mundo m, Rotina r)
    {
        var novos = r.Chamados.Select(c => c.Id).Where(id => Falhas.ContainsKey(id) && !m.Servidor.Ocorridas.Contains(id)).ToList();
        foreach (var id in novos)
        {
            m = m with { Servidor = m.Servidor with { Ocorridas = m.Servidor.Ocorridas.Add(id) } };
            m = Falhas[id](m);
        }
        return m;
    }

    static readonly ImmutableDictionary<string, Func<Mundo, Mundo>> Falhas = new Dictionary<string, Func<Mundo, Mundo>>
    {
        // A luz piscou de madrugada e o servidor reiniciou. O portal tinha sido iniciado à mão, sem enable.
        [ChamadoQueda] = m => Reiniciar(m with { Seguranca = m.Seguranca with { RecuperacaoAutomatica = false } }, "queda de energia às 05:12"),
        // A atualização automática trocou a zona padrão para public, onde só o ssh está liberado.
        [ChamadoFirewall] = m =>
        {
            var log = (m.Ler(MaquinaId.Servidor, DnfLog) ?? "") +
                      "Upgraded: firewalld-2.3.1-1.mc43.noarch\n" +
                      "firewalld: configuração padrão restaurada; zona padrão agora é 'public'\n";
            return Homelab.Alterado(m with
            {
                Arquivos = m.Arquivos.SetItem(Mundo.Chave(MaquinaId.Servidor, DnfLog), log),
                Servidor = m.Servidor with { ZonaPadrao = ZonaPublica },
            });
        },
        // A dona da gráfica mandou a página de pedidos; você baixou para /root/pedidos no servidor.
        [ChamadoPedidos] = m => m with
        {
            Arquivos = m.Arquivos.SetItem(Mundo.Chave(MaquinaId.Servidor, PedidosRecebidos + "/index.html"), PaginaPedidos),
        },
    }.ToImmutableDictionary();

    // ---------- Problemas, comprovação, dicas ----------

    static bool PedidosNoAr(Mundo m) => m.ServicoAtivo && m.RaizAtiva == Pedidos
        && m.Ler(MaquinaId.Servidor, Pedidos + "/index.html") is { } p && p.Contains(MarcadorPedidos)
        && PodeServir(m, Pedidos + "/index.html") && m.Servidor.Enforcing;

    public static IReadOnlyList<ProblemaServidor> Problemas(Mundo m)
    {
        var s = m.Servidor;
        var lista = new List<ProblemaServidor>();
        if (s.Ocorridas.Contains(ChamadoQueda) && (!m.ServicoAtivo || !s.Habilitado)) lista.Add(ProblemaServidor.NaoSobeSozinho);
        if (s.Ocorridas.Contains(ChamadoFirewall) && (!HttpLiberado(s) || !HttpPermanente(s))) lista.Add(ProblemaServidor.FirewallFechado);
        if (s.Ocorridas.Contains(ChamadoPedidos) && !PedidosNoAr(m)) lista.Add(ProblemaServidor.PedidosForaDoAr);
        return lista;
    }

    public static bool Atende(Requisito r, Mundo m) => Seguranca.Pendencia(r, m) is null && Recusar(r, m) is null;

    public static RecusaServidor? Recusar(Requisito r, Mundo m)
    {
        if (m.UltimaEvidencia is not { } e) return RecusaServidor.SemTeste;
        if (e.Geracao != m.Geracao) return RecusaServidor.Antiga;
        if (e.Origem != MaquinaId.Pc) return RecusaServidor.OutraMaquina;
        if (e.Url != Homelab.UrlPortal) return RecusaServidor.PeloIp;
        if (e.Status != 200) return RecusaServidor.Falhou;
        var s = m.Servidor;
        switch (r)
        {
            case Requisito.PortalSobeSozinho:
                if (!e.PortalIdentificado && !e.PedidosIdentificado) return RecusaServidor.PaginaErrada;
                return s.Habilitado ? null : RecusaServidor.NaoHabilitado;
            case Requisito.PortalPeloFirewall:
                if (!e.PortalIdentificado && !e.PedidosIdentificado) return RecusaServidor.PaginaErrada;
                return HttpPermanente(s) ? null : RecusaServidor.SoRuntime;
            default:
                if (!e.PedidosIdentificado) return RecusaServidor.PaginaErrada;
                return s.Enforcing ? null : RecusaServidor.Permissivo;
        }
    }

    public static string MotivoRecusa(Requisito r, Mundo m) => Recusar(r, m) switch
    {
        null => "O requisito está comprovado.",
        RecusaServidor.SemTeste => "Ainda não há teste registrado. Teste http://portal.lab pelo computador.",
        RecusaServidor.Antiga => "O servidor mudou depois do último teste. Teste de novo.",
        RecusaServidor.OutraMaquina => "O teste precisa partir do computador, não do próprio servidor.",
        RecusaServidor.PeloIp => "Acesse pelo nome http://portal.lab.",
        RecusaServidor.Falhou => $"O último teste não teve sucesso{(m.UltimaEvidencia is { Status: > 0 } e ? $" (status {e.Status})" : "")}.",
        RecusaServidor.PaginaErrada => r == Requisito.PedidosNoAr ? "A página que respondeu não é a de pedidos." : "A página que respondeu não é a do portal.",
        RecusaServidor.NaoHabilitado => "O portal está no ar, mas não sobe sozinho: na próxima queda de luz, cai de novo.",
        RecusaServidor.SoRuntime => "A porta 80 foi liberada só em runtime: no próximo reload ou reboot, fecha de novo.",
        _ => "O SELinux está em permissive. Isso desliga a proteção em vez de consertar o contexto.",
    };

    public static string ComentarioCobra(Requisito r, Mundo m) => Recusar(r, m) switch
    {
        null => "Esse está comprovado. Pode fechar o chamado.",
        RecusaServidor.SemTeste => "Dizer que resolveu não basta. Abre http://portal.lab pelo computador.",
        RecusaServidor.Antiga => "Esse teste é de antes da última mudança no servidor. Testa de novo.",
        RecusaServidor.OutraMaquina => "curl localhost no servidor não passa pelo firewall nem pela rede. A gráfica acessa de fora: testa pelo computador.",
        RecusaServidor.PeloIp => "Pelo IP você pulou o nome. A gráfica digita portal.lab.",
        RecusaServidor.Falhou => "O teste não passou. Lê o erro: recusado, sem rota ou 403 contam histórias diferentes.",
        RecusaServidor.PaginaErrada => "Respondeu, mas não é a página certa. Confere o root= em /etc/portal.conf e reinicia o serviço.",
        RecusaServidor.NaoHabilitado => "Subiu porque você subiu na mão. Se a luz piscar de novo, cai. systemctl enable faz ele voltar sozinho.",
        RecusaServidor.SoRuntime => "Funciona agora, mas a regra mora só na memória do firewalld. --permanent grava; --reload confirma.",
        _ => "setenforce 0 é tirar o porteiro do prédio porque a chave não abriu. Descobre por que o SELinux negou: ausearch, ls -Z, restorecon.",
    };

    internal static readonly ImmutableDictionary<ProblemaServidor, ImmutableArray<string>> Dicas = new Dictionary<ProblemaServidor, ImmutableArray<string>>
    {
        [ProblemaServidor.NaoSobeSozinho] = ImmutableArray.Create(
            "Observe: no servidor, systemctl status portal e journalctl -u portal contam o que houve de madrugada.",
            "Interprete: depois do boot, só sobe sozinho o serviço habilitado. systemctl is-enabled portal responde isso.",
            "Aja: systemctl enable --now portal, e teste http://portal.lab pelo computador."),
        [ProblemaServidor.FirewallFechado] = ImmutableArray.Create(
            "Observe: curl localhost no servidor funciona, e pelo computador dá No route to host. O que fica entre os dois?",
            "Interprete: cat /var/log/dnf.log e firewall-cmd --get-default-zone. Em qual zona o http está liberado?",
            "Aja: volte a zona com firewall-cmd --set-default-zone=home, ou libere com --permanent --add-service=http e --reload."),
        [ProblemaServidor.PedidosForaDoAr] = ImmutableArray.Create(
            "Observe: a página está em /root/pedidos. O portal publica o que está no root= de /etc/portal.conf.",
            "Interprete: se der 403, quem negou foi o SELinux. ausearch -m avc e ls -Z mostram o contexto do arquivo.",
            "Aja: cp -r para /srv/pedidos (ou mv e restorecon -R /srv/pedidos), root=/srv/pedidos, restart e teste."),
    }.ToImmutableDictionary();

    public static string ObjetivoAtual(Mundo m) => Problemas(m).FirstOrDefault() switch
    {
        ProblemaServidor.NaoSobeSozinho => "A luz piscou e o portal não voltou. Ponha no ar de um jeito que sobreviva à próxima queda.",
        ProblemaServidor.FirewallFechado => "O portal parou de responder para fora. Descubra o que a atualização mudou e libere de vez.",
        _ => "Publique a página de pedidos da gráfica em portal.lab, sem desligar o SELinux.",
    };
}
