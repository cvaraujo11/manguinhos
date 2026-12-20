using System.Collections.Immutable;

namespace Manguinhos.Motor;

/// <summary>Ações que o jogador pode aplicar ao mundo. Ferramentas visuais e terminal geram as mesmas ações.</summary>
public abstract record Acao
{
    public sealed record GuardarEstacao(MaquinaId Computador, EstadoEstacao Estado) : Acao;
    public sealed record Navegar(MaquinaId Computador, string Url) : Acao;
    public sealed record HistoricoNavegador(MaquinaId Computador, int Deslocamento) : Acao;
    public sealed record Inscrever(MaquinaId Computador, string Url) : Acao;
    public sealed record Comando(MaquinaId Maquina, string Texto, MaquinaId? OrigemEstacao = null) : Acao;
    public sealed record Editar(MaquinaId Maquina, string Caminho, string Conteudo, MaquinaId? OrigemEstacao = null) : Acao;
    public sealed record CopiarArquivo(MaquinaId Maquina, string Origem, string Destino, bool Sobrescrever = false, MaquinaId? OrigemEstacao = null) : Acao;
    public sealed record MoverArquivo(MaquinaId Maquina, string Origem, string Destino, bool Sobrescrever = false, MaquinaId? OrigemEstacao = null) : Acao;
    public sealed record ExcluirArquivo(MaquinaId Maquina, string Caminho, MaquinaId? OrigemEstacao = null) : Acao;
    public sealed record Servico(string Operacao) : Acao;
    /// <summary>Ajusta a entrada de portal.lab no /etc/hosts do computador (ferramenta Rede).</summary>
    public sealed record Dns(string? Ip) : Acao;
    public sealed record Verificar : Acao;
    public sealed record IniciarIncidente : Acao;
    public sealed record Dica : Acao;
    /// <summary>Conecta ou desconecta, no quarto, o cabo de rede do computador no roteador.</summary>
    public sealed record Cabo(bool Conectado) : Acao;
    /// <summary>Liga ou desliga o roteador da prateleira.</summary>
    public sealed record Roteador(bool Ligado) : Acao;
    /// <summary>Mensagem do jogador para a Cobra. Informe o passo enquanto o tutorial estiver em andamento.</summary>
    public sealed record FalarComCobra(string Texto, CanalCobra Canal, Passo? Passo = null) : Acao;
    /// <summary>Pede à Cobra a próxima dica gradual. Informe o passo enquanto o tutorial estiver em andamento.</summary>
    public sealed record PedirDicaCobra(CanalCobra Canal, Passo? Passo = null) : Acao;
    /// <summary>Pede mentoria contextual da Cobra em um dos quatro níveis (ou no próximo nível do tópico).</summary>
    public sealed record PedirMentoriaCobra(CanalCobra Canal, NivelMentoria? Nivel = null, Passo? Passo = null, MaquinaId? Maquina = null, string? ChamadoId = null) : Acao;
    /// <summary>Escolhe a reflexão final do episódio (<see cref="Narrativa.Reflexoes"/>).</summary>
    public sealed record Refletir(string Id) : Acao;
    /// <summary>Vai a outro lugar pelo Mapa do celular. Não altera o ambiente técnico nem a geração.</summary>
    public sealed record IrPara(Local Destino) : Acao;
    /// <summary>Tira o papel atolado da multifuncional da gráfica. Só com a mão, lá.</summary>
    public sealed record DesatolarImpressora : Acao;
    /// <summary>Imprime a página de configuração pelo painel da multifuncional (mostra o IP dela). Só lá.</summary>
    public sealed record PaginaConfiguracao : Acao;
    /// <summary>Tira o roteador da gráfica da tomada e liga de novo. Só lá.</summary>
    public sealed record ReiniciarRoteadorGrafica : Acao;
    /// <summary>Instala, com autorização da dona, o acesso remoto ao PC do balcão. Só lá.</summary>
    public sealed record InstalarAcessoRemoto : Acao;
    public sealed record RevogarAcessoRemoto : Acao;
    /// <summary>A comprovação de um chamado foi recusada: a Cobra comenta o falso sucesso no histórico. Não muda a geração.</summary>
    public sealed record ComentarRecusa(Requisito Requisito) : Acao;
    /// <summary>Refaz a ponta do cabo de rede do PC 07 do laboratório com o kit de crimpagem. Só lá.</summary>
    public sealed record CrimparCaboPc07 : Acao;
    /// <summary>Botão SOURCE do controle do projetor do laboratório: passa para a próxima entrada. Só lá.</summary>
    public sealed record TrocarEntradaProjetor : Acao;
    /// <summary>Olha a tela de projeção do laboratório. Registra a evidência; não muda a geração.</summary>
    public sealed record OlharProjecao : Acao;
    /// <summary>Conecta o celular ao Wi-Fi do laboratório. Registra a evidência; não muda a geração.</summary>
    public sealed record TestarWifiLab : Acao;
    /// <summary>Troca o HD do PC 05 pelo de reserva do armário do laboratório. Só lá.</summary>
    public sealed record TrocarDiscoPc05 : Acao;
}

/// <summary>Por que a verificação recusou a evidência.</summary>
public enum Recusa { SemTeste, Antiga, OutraMaquina, PeloIp, Falhou, PaginaErrada }

public sealed record Resultado(Mundo Mundo, string Saida, bool Aceita = true);

/// <summary>Regras do episódio de homelab, portadas da especificação do Game NODO (item 12.5).</summary>
public static class Homelab
{
    public const string Nome = "portal.lab";
    public const string UrlPortal = "http://portal.lab";

    public static readonly ImmutableArray<Maquina> Maquinas = ImmutableArray.Create(
        new Maquina(MaquinaId.Pc, "Computador", "192.168.10.10"),
        new Maquina(MaquinaId.Roteador, "Roteador", "192.168.10.1"),
        new Maquina(MaquinaId.Servidor, "Servidor", "192.168.10.20"));

    /// <summary>Acha a máquina pelo id, de casa, da gráfica ou do laboratório.</summary>
    public static Maquina DaMaquina(MaquinaId id) => Maquinas.Concat(GraficaBairro.Maquinas).Concat(LaboratorioColegio.Maquinas).Concat(RedeTelecentro.Maquinas).First(m => m.Id == id);
    static string IpDe(MaquinaId id) => DaMaquina(id).Ip;

    /// <summary>Arquivos que o jogador pode ler mas não alterar.</summary>
    public static readonly ImmutableHashSet<string> SomenteLeitura = ImmutableHashSet.Create(
        Mundo.Chave(MaquinaId.Pc, "/etc/os-release"),
        Mundo.Chave(MaquinaId.Roteador, "/etc/dnsmasq.conf"),
        Mundo.Chave(MaquinaId.Roteador, "/www/manutencao.html")).Union(GraficaBairro.SomenteLeitura).Union(LaboratorioColegio.SomenteLeitura).Union(ServidorCasa.SomenteLeitura).Union(RedeTelecentro.SomenteLeitura);

    const string PaginaPadrao = "<h1>Página padrão do servidor</h1>";
    internal const string PaginaPortal = "<h1>Portal do homelab</h1>\n<!-- " + Mundo.MarcadorPortal + " -->";
    const string PaginaManutencao = "<h1>Roteador em manutenção</h1>";

    public static Mundo CriarMundo()
    {
        var a = ImmutableDictionary.CreateBuilder<string, string>();
        void F(MaquinaId m, string p, string c) => a[Mundo.Chave(m, p)] = c;
        F(MaquinaId.Pc, "/etc/hosts", "127.0.0.1 localhost\n");
        F(MaquinaId.Pc, "/etc/os-release", "NAME=\"MouriscoOS\"\nID=mouriscoos\nPRETTY_NAME=\"MouriscoOS\"\n");
        F(MaquinaId.Servidor, "/etc/portal.conf", "root=/var/www/html\n");
        F(MaquinaId.Servidor, "/var/www/html/index.html", PaginaPadrao);
        F(MaquinaId.Servidor, "/srv/portal/index.html", PaginaPortal);
        F(MaquinaId.Roteador, "/etc/dnsmasq.conf", $"address=/{Nome}/{IpDe(MaquinaId.Servidor)}\n");
        F(MaquinaId.Roteador, "/www/manutencao.html", PaginaManutencao);
        a.AddRange(GraficaBairro.ArquivosIniciais());
        a.AddRange(LaboratorioColegio.ArquivosIniciais());
        a.AddRange(ServidorCasa.ArquivosIniciais());
        a.AddRange(RedeTelecentro.ArquivosIniciais());
        return new Mundo { Arquivos = a.ToImmutable() };
    }

    public static Resultado Aplicar(Mundo mundo, Acao acao) => acao switch
    {
        Acao.GuardarEstacao e => Computadores.Guardar(mundo, e.Computador, e.Estado),
        Acao.Navegar n => WebSimulada.Navegar(mundo, n.Computador, n.Url),
        Acao.HistoricoNavegador n => WebSimulada.Historico(mundo, n.Computador, n.Deslocamento),
        Acao.Inscrever i => WebSimulada.Inscrever(mundo, i.Computador, i.Url),
        Acao.Comando c when c.OrigemEstacao is { } origem && !Computadores.Acessivel(mundo, origem, c.Maquina) => SemAcesso(mundo, c.Maquina),
        Acao.Comando c => Terminal.Executar(mundo, c.Maquina, c.Texto, c.OrigemEstacao),
        Acao.Editar e when e.OrigemEstacao is { } origem && !Computadores.Acessivel(mundo, origem, e.Maquina) => SemAcesso(mundo, e.Maquina),
        Acao.Editar e when !Alcanca(mundo, e.Maquina) => SemAcesso(mundo, e.Maquina),
        Acao.Editar e => Editar(mundo, e.Maquina, e.Caminho, e.Conteudo),
        Acao.CopiarArquivo or Acao.MoverArquivo or Acao.ExcluirArquivo => SistemaArquivos.AplicarAcao(mundo, acao),
        Acao.Servico s => Servico(mundo, s.Operacao),
        Acao.Dns d => AjustarDns(mundo, d.Ip),
        Acao.Verificar => Verificar(mundo),
        Acao.IniciarIncidente => IniciarIncidente(mundo),
        Acao.Dica => Dica(mundo),
        Acao.Cabo c => Cabo(mundo, c.Conectado),
        Acao.Roteador r => Roteador(mundo, r.Ligado),
        Acao.FalarComCobra f => Cobra.Falar(mundo, f.Texto, f.Canal, f.Passo),
        Acao.PedirDicaCobra d => Cobra.PedirDica(mundo, d.Canal, d.Passo),
        Acao.PedirMentoriaCobra mt => Cobra.PedirMentoria(mundo, mt.Canal, mt.Nivel, mt.Passo, mt.Maquina, mt.ChamadoId),
        Acao.Refletir r => Refletir(mundo, r.Id),
        Acao.IrPara i => IrPara(mundo, i.Destino),
        Acao.DesatolarImpressora => GraficaBairro.Desatolar(mundo),
        Acao.PaginaConfiguracao => GraficaBairro.PaginaConfiguracao(mundo),
        Acao.ReiniciarRoteadorGrafica => GraficaBairro.ReiniciarRoteador(mundo),
        Acao.InstalarAcessoRemoto => GraficaBairro.InstalarRemoto(mundo),
        Acao.RevogarAcessoRemoto => GraficaBairro.RevogarRemoto(mundo),
        Acao.ComentarRecusa c => Cobra.ComentarChamado(mundo, c.Requisito),
        Acao.CrimparCaboPc07 => LaboratorioColegio.Crimpar(mundo),
        Acao.TrocarEntradaProjetor => LaboratorioColegio.TrocarEntrada(mundo),
        Acao.OlharProjecao => LaboratorioColegio.OlharProjecao(mundo),
        Acao.TestarWifiLab => LaboratorioColegio.TestarWifi(mundo),
        Acao.TrocarDiscoPc05 => LaboratorioColegio.TrocarDisco(mundo),
        _ => new Resultado(mundo, "Ação desconhecida.", false),
    };

    // ---------- Alterações no ambiente ----------

    /// <summary>
    /// Avança a geração e, se o episódio já estava concluído, reabre a recuperação. Depois que o domingo começou, os
    /// incidentes são chamados próprios (<see cref="ServidorCasa"/>) e o episódio do sábado não reabre mais.
    /// </summary>
    internal static Mundo Alterado(Mundo m) => m with
    {
        Geracao = m.Geracao + 1,
        Etapa = m.Etapa == Etapa.Concluido && m.Servidor.Ocorridas.Count == 0 ? Etapa.Incidente : m.Etapa,
    };

    internal static Resultado Editar(Mundo m, MaquinaId maquina, string caminho, string conteudo)
    {
        var chave = Mundo.Chave(maquina, caminho);
        if (SomenteLeitura.Contains(chave)) return new Resultado(m, $"{caminho}: somente leitura.", false);
        if (!m.Arquivos.ContainsKey(chave)) return new Resultado(m, $"{caminho}: arquivo não permitido nesta máquina.", false);
        if (m.Arquivos[chave] == conteudo) return new Resultado(m, "Nada mudou.");
        var novo = m with { Arquivos = m.Arquivos.SetItem(chave, conteudo) };
        var alterado = GraficaBairro.EhDaGrafica(maquina) ? GraficaBairro.Alterado(novo)
            : LaboratorioColegio.EhDoLaboratorio(maquina) ? LaboratorioColegio.Alterado(novo) : RedeTelecentro.Contem(maquina) ? novo : Alterado(novo);
        return new Resultado(alterado, $"{caminho} gravado.");
    }

    internal static Resultado Servico(Mundo m, string operacao)
    {
        switch (operacao)
        {
            case "status":
                return new Resultado(m, m.ServicoAtivo
                    ? $"portal: ativo (root={m.RaizAtiva})"
                    : "portal: inativo");
            case "start" when m.ServicoAtivo:
                return new Resultado(m, "portal já está ativo.");
            case "start":
            case "restart":
                var raiz = LerRaiz(m);
                var log = m.Journal.Add($"portal iniciado com root={raiz ?? "(inválido)"}");
                return new Resultado(Alterado(m with { ServicoAtivo = true, RaizAtiva = raiz, Journal = Recortar(log) }),
                    operacao == "start" ? "portal iniciado." : "portal reiniciado.");
            case "stop":
                if (!m.ServicoAtivo) return new Resultado(m, "portal já está parado.");
                return new Resultado(Alterado(m with { ServicoAtivo = false, Journal = Recortar(m.Journal.Add("portal parado")) }),
                    "portal parado.");
            default:
                return new Resultado(m, $"Operação desconhecida: {operacao}", false);
        }
    }

    internal static Resultado Cabo(Mundo m, bool conectado)
    {
        if (m.CaboPcConectado == conectado) return new Resultado(m, "Nada mudou.");
        return new Resultado(Alterado(m with { CaboPcConectado = conectado }), conectado
            ? "Cabo de rede do computador conectado ao roteador."
            : "Cabo de rede do computador desconectado.");
    }

    internal static Resultado Roteador(Mundo m, bool ligado)
    {
        if (m.RoteadorLigado == ligado) return new Resultado(m, "Nada mudou.");
        return new Resultado(Alterado(m with { RoteadorLigado = ligado }), ligado ? "Roteador ligado." : "Roteador desligado.");
    }

    /// <summary>
    /// Sem roteador, nenhuma máquina alcança outra; o computador sem cabo também não. Cada uma ainda alcança a si mesma.
    /// </summary>
    public static bool SemRede(Mundo m, MaquinaId origem) => !m.RoteadorLigado || origem == MaquinaId.Pc && !m.CaboPcConectado;

    /// <summary>A estação está no computador e chega ao roteador e ao servidor pela rede: sem cabo, só o próprio computador.</summary>
    public static bool Alcanca(Mundo m, MaquinaId maquina) =>
        GraficaBairro.EhDaGrafica(maquina) ? GraficaBairro.Alcanca(m, maquina)
        : LaboratorioColegio.EhDoLaboratorio(maquina) ? LaboratorioColegio.Alcanca(m, maquina)
        : RedeTelecentro.Contem(maquina) ? m.Local == Local.Telecentro
        : maquina == MaquinaId.Pc || !SemRede(m, MaquinaId.Pc);

    internal static Resultado SemAcesso(Mundo m, MaquinaId maquina) => GraficaBairro.EhDaGrafica(maquina) ? GraficaBairro.SemAcesso(m, maquina) :
        LaboratorioColegio.EhDoLaboratorio(maquina) ? LaboratorioColegio.SemAcesso(m, maquina) :
        new(m, $"ssh: connect to host {DaMaquina(maquina).Ip} port 22: Network is unreachable", false);

    static ImmutableList<string> Recortar(ImmutableList<string> l) =>
        l.Count > Mundo.LimiteHistorico ? l.RemoveRange(0, l.Count - Mundo.LimiteHistorico) : l;

    internal static string? LerRaiz(Mundo m)
    {
        var conf = m.Ler(MaquinaId.Servidor, "/etc/portal.conf") ?? "";
        foreach (var linha in conf.Split('\n'))
        {
            var t = linha.Trim();
            if (t.StartsWith("root=")) return t["root=".Length..].Trim().TrimEnd('/');
        }
        return null;
    }

    internal static Resultado AjustarDns(Mundo m, string? ip)
    {
        var hosts = m.Ler(MaquinaId.Pc, "/etc/hosts") ?? "";
        var linhas = hosts.Split('\n').Where(l => l.Length > 0 && !NomesDaLinha(l).Contains(Nome)).ToList();
        if (ip is not null) linhas.Add($"{ip} {Nome}");
        return Editar(m, MaquinaId.Pc, "/etc/hosts", string.Join('\n', linhas) + "\n");
    }

    static string[] NomesDaLinha(string linha)
    {
        var p = linha.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
        return p.Length > 1 && !p[0].StartsWith('#') ? p[1..] : Array.Empty<string>();
    }

    // ---------- Resolução de nomes e HTTP ----------

    /// <summary>Resolução como o getent: /etc/hosts local primeiro, depois o DNS do roteador.</summary>
    public static string? ResolverLocal(Mundo m, MaquinaId origem, string nome)
    {
        foreach (var linha in (m.Ler(origem, "/etc/hosts") ?? "").Split('\n'))
            if (NomesDaLinha(linha).Contains(nome)) return linha.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries)[0];
        return SemRede(m, origem) ? null : ResolverDns(m, nome);
    }

    /// <summary>Consulta ao DNS anunciado pelo roteador (host/dig), ignorando /etc/hosts.</summary>
    public static string? ResolverDns(Mundo m, string nome)
    {
        foreach (var linha in (m.Ler(MaquinaId.Roteador, "/etc/dnsmasq.conf") ?? "").Split('\n'))
        {
            var p = linha.Trim().Split('/');
            if (p.Length == 3 && p[0] == "address=" && p[1] == nome) return p[2];
        }
        return null;
    }

    public sealed record RespostaHttp(int Status, string Corpo, string? Ip);

    public static RespostaHttp Http(Mundo m, MaquinaId origem, string url)
    {
        var tls = url.StartsWith("https://", StringComparison.Ordinal);
        var porta = tls ? 443 : 80;
        var host = (tls ? url[8..] : url.Replace("http://", "")).TrimEnd('/');
        var ip = host.All(c => char.IsDigit(c) || c == '.') ? host : ResolverLocal(m, origem, host);
        if (ip is null) return new RespostaHttp(0, $"curl: (6) Could not resolve host: {host}", null);
        // Pedido para a própria máquina (localhost ou o próprio IP) não sai pela rede nem passa pelo firewall.
        var proprio = ip.StartsWith("127.") || ip == IpDe(origem);
        var destino = proprio ? origem : Maquinas.FirstOrDefault(x => x.Ip == ip)?.Id;
        if (!proprio && SemRede(m, origem)) return new RespostaHttp(0, $"curl: (7) Failed to connect to {host} port {porta}: Network is unreachable", ip);
        if (tls && (destino != MaquinaId.Servidor || !m.Servidor.CertificadoConfiavel || host != m.Servidor.NomeCertificado))
            return new RespostaHttp(0, "TLS · O certificado local não é confiável ou não corresponde ao nome.", ip);
        if (destino == MaquinaId.Roteador)
            return new RespostaHttp(200, m.Ler(MaquinaId.Roteador, "/www/manutencao.html")!, ip);
        if (destino == MaquinaId.Servidor)
        {
            if (!tls && !proprio && !ServidorCasa.HttpLiberado(m.Servidor))
                return new RespostaHttp(0, $"curl: (7) Failed to connect to {host} port {porta}: No route to host", ip);
            if (!m.ServicoAtivo) return new RespostaHttp(0, $"curl: (7) Failed to connect to {host} port {porta}: Connection refused", ip);
            var caminho = m.RaizAtiva is null ? null : m.RaizAtiva + "/index.html";
            var pagina = caminho is null ? null : m.Ler(MaquinaId.Servidor, caminho);
            if (pagina is null) return new RespostaHttp(404, "404 Not Found", ip);
            return ServidorCasa.PodeServir(m, caminho!) ? new RespostaHttp(200, pagina, ip) : new RespostaHttp(403, "403 Forbidden", ip);
        }
        if (proprio) return new RespostaHttp(0, $"curl: (7) Failed to connect to {host} port {porta}: Connection refused", ip);
        return new RespostaHttp(0, $"curl: (7) Failed to connect to {host} port {porta}: No route to host", ip);
    }

    /// <summary>Executa um teste HTTP e registra a evidência correspondente.</summary>
    public static (Mundo Mundo, RespostaHttp Resposta) Testar(Mundo m, MaquinaId origem, string url)
    {
        var r = Http(m, origem, url);
        var normal = url.TrimEnd('/');
        var ev = new Evidencia(origem, normal, r.Status, r.Status == 200 && r.Corpo.Contains(Mundo.MarcadorPortal), m.Geracao,
            r.Status == 200 && r.Corpo.Contains(ServidorCasa.MarcadorPedidos));
        var novo = m with { UltimaEvidencia = ev };
        // 403 do portal: o SELinux negou a leitura e deixou o registro no audit.log.
        if (r.Status == 403 && m.RaizAtiva is { } raiz) novo = ServidorCasa.RegistrarNegacao(novo, raiz + "/index.html");
        return (novo, r);
    }

    // ---------- Objetivos ----------

    /// <summary>A evidência comprova o portal correto, pelo nome, a partir do computador, na geração atual.</summary>
    public static bool EvidenciaAtual(Mundo m) => m.UltimaEvidencia is { } e
        && e.Origem == MaquinaId.Pc && e.Url == UrlPortal && e.Status == 200
        && e.PortalIdentificado && e.Geracao == m.Geracao;

    /// <summary>Motivo da recusa, na ordem em que o jogador precisa corrigir. Só faz sentido sem <see cref="EvidenciaAtual"/>.</summary>
    public static Recusa Recusar(Mundo m)
    {
        if (m.UltimaEvidencia is not { } e) return Recusa.SemTeste;
        if (e.Geracao != m.Geracao) return Recusa.Antiga;
        if (e.Origem != MaquinaId.Pc) return Recusa.OutraMaquina;
        if (e.Url != UrlPortal) return Recusa.PeloIp;
        if (e.Status != 200) return Recusa.Falhou;
        return Recusa.PaginaErrada;
    }

    internal static string MotivoRecusa(Mundo m) => Recusar(m) switch
    {
        Recusa.SemTeste => "Ainda não há teste registrado. Teste http://portal.lab pelo computador.",
        Recusa.Antiga => "O ambiente mudou depois do último teste. Teste de novo.",
        Recusa.OutraMaquina => "O teste precisa partir do computador, não de outra máquina.",
        Recusa.PeloIp => "Acesse pelo nome http://portal.lab; o IP direto não comprova a resolução.",
        Recusa.Falhou => $"O último teste não teve sucesso (status {m.UltimaEvidencia!.Status}).",
        _ => "A resposta veio com HTTP 200, mas não é o portal do homelab.",
    };

    internal static Resultado Verificar(Mundo m)
    {
        if (m.Etapa is Etapa.Operacao) return new Resultado(m, "Implantação já comprovada. Leia o Correio e inicie o incidente quando quiser.");
        if (m.Etapa is Etapa.Concluido) return new Resultado(m, "Recuperação comprovada. Episódio concluído.");
        // Falso sucesso: além do motivo, a Cobra comenta no histórico (sem avançar a geração).
        if (!EvidenciaAtual(m)) return new Resultado(Cobra.ComentarRecusa(m), MotivoRecusa(m), false);
        return m.Etapa == Etapa.Implantacao
            ? new Resultado(Avancar(m, Etapa.Operacao), "Implantação comprovada: o portal responde pelo nome a partir do computador.")
            : new Resultado(Avancar(m, Etapa.Concluido), "Recuperação comprovada: portal.lab voltou a levar ao serviço correto.");
    }

    static Mundo Avancar(Mundo m, Etapa etapa) => m with
    {
        Etapa = etapa,
        EtapaAlcancada = etapa > m.EtapaAlcancada ? etapa : m.EtapaAlcancada,
    };

    /// <summary>A reflexão final só aparece com a recuperação comprovada por evidência atual, e uma vez só.</summary>
    public static bool PodeRefletir(Mundo m) => m.Reflexao is null && m.Etapa == Etapa.Concluido && EvidenciaAtual(m);

    /// <summary>Registra a reflexão final. É pessoal: não muda o ambiente nem a geração, e fica guardada se a recuperação reabrir.</summary>
    internal static Resultado Refletir(Mundo m, string id)
    {
        if (Narrativa.Reflexoes.FirstOrDefault(e => e.Id == id) is not { } escolha) return new Resultado(m, "Reflexão desconhecida.", false);
        if (m.Reflexao is not null) return new Resultado(m, "A reflexão deste episódio já foi registrada.", false);
        if (!PodeRefletir(m)) return new Resultado(m, "A reflexão vem depois da recuperação comprovada com evidência atual.", false);
        return new Resultado(m with { Reflexao = escolha.Id }, $"Reflexão registrada: {escolha.Titulo}.");
    }

    /// <summary>
    /// Troca de lugar. É deslocamento, não alteração do homelab: a geração fica, então uma evidência atual continua atual
    /// e uma antiga continua antiga.
    /// </summary>
    internal static Resultado IrPara(Mundo m, Local destino)
    {
        if (!Enum.IsDefined(destino)) return new Resultado(m, "Lugar desconhecido.", false);
        if (m.Local == destino) return new Resultado(m, $"Você já está em {NomeDe(destino)}.", false);
        return new Resultado(m with { Local = destino }, $"Você foi para {NomeDe(destino)}.");
    }

    /// <summary>Nome do lugar para textos: "casa", "o Colégio Imperial", "a gráfica do bairro".</summary>
    public static string NomeDe(Local l) => l switch
    {
        Local.Quarto => "casa",
        Local.Colegio => "o Colégio Imperial",
        Local.Grafica => "a gráfica do bairro",
        Local.Telecentro => "o telecentro da Fundação Manguinhos",
        _ => l.ToString(),
    };

    internal static Resultado IniciarIncidente(Mundo m)
    {
        if (m.Etapa != Etapa.Operacao) return new Resultado(m, "O incidente só começa depois da implantação comprovada.", false);
        var hosts = (m.Ler(MaquinaId.Pc, "/etc/hosts") ?? "") + $"{IpDe(MaquinaId.Roteador)} {Nome}\n";
        var novo = Alterado(Avancar(m, Etapa.Incidente) with { DicasUsadas = 0, Arquivos = m.Arquivos.SetItem(Mundo.Chave(MaquinaId.Pc, "/etc/hosts"), hosts) });
        return new Resultado(novo, "Incidente iniciado. Teste o portal de novo.");
    }

    internal static readonly ImmutableArray<string> DicasIncidente = ImmutableArray.Create(
        "Observe: compare o que o computador acha que é portal.lab com o IP do servidor no Workspace.",
        "Interprete: getent hosts consulta /etc/hosts primeiro; host e dig perguntam ao DNS do roteador.",
        "Aja: corrija ou remova a entrada de portal.lab no /etc/hosts do computador e teste de novo.");
    internal static readonly ImmutableArray<string> DicasImplantacao = ImmutableArray.Create(
        "Observe: o serviço lê o diretório publicado em /etc/portal.conf no servidor.",
        "Interprete: o conteúdo do portal fica em /srv/portal; editar o arquivo não muda o serviço já em execução.",
        "Aja: grave root=/srv/portal, reinicie o serviço e teste http://portal.lab pelo computador.");

    internal static Resultado Dica(Mundo m)
    {
        var lista = m.Etapa == Etapa.Implantacao ? DicasImplantacao : DicasIncidente;
        var i = Math.Min(m.DicasUsadas, lista.Length - 1);
        return new Resultado(m with { DicasUsadas = m.DicasUsadas + 1 }, lista[i]);
    }

    public static string ObjetivoAtual(Mundo m) => m.Etapa switch
    {
        Etapa.Implantacao => "Publique o portal no servidor e comprove o acesso por http://portal.lab a partir do computador.",
        Etapa.Operacao => "Portal no ar. Quando quiser, inicie o incidente.",
        Etapa.Incidente => "portal.lab parou de levar ao portal. Investigue, corrija e comprove a recuperação.",
        Etapa.Concluido => "Episódio concluído.",
        _ => "",
    };
}
