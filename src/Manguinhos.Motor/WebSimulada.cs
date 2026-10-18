using System.Collections.Immutable;
using System.Security.Cryptography;
using System.Text;

namespace Manguinhos.Motor;

public enum InstituicaoWeb { Colegio, Universidade, Telecentro }
public sealed record SiteInstitucional(InstituicaoWeb Id, string Nome, string Host, string Ip, string Rede);
public sealed record InscricaoWeb(string Usuario, string Processo, MaquinaId Computador)
{
    public string Protocolo { get; init; } = "";
}
public sealed record EstadoServicoWeb
{
    public bool Ativo { get; init; } = true;
    public long Revisao { get; init; } = 1;
    public ImmutableSortedDictionary<string, InscricaoWeb> Inscricoes { get; init; } = ImmutableSortedDictionary<string, InscricaoWeb>.Empty;
}
public sealed record EstadoWeb
{
    public ImmutableSortedDictionary<InstituicaoWeb, EstadoServicoWeb> Servicos { get; init; } =
        Enum.GetValues<InstituicaoWeb>().ToImmutableSortedDictionary(id => id, _ => new EstadoServicoWeb());
    /// <summary>Vínculos da protagonista; a campanha acrescenta o universitário quando houver ingresso.</summary>
    public ImmutableHashSet<InstituicaoWeb> Vinculos { get; init; } = ImmutableHashSet.Create(InstituicaoWeb.Colegio);
}
public sealed record SecaoWeb(string Titulo, string Texto, string? Etiqueta = null);
public sealed record AtalhoWeb(string Rotulo, string Url);
public sealed record RespostaWeb(int Status, string Titulo, string Corpo, string Url, string? Ip = null,
    InstituicaoWeb? Instituicao = null, string? Operacao = null, string? Subtitulo = null,
    ImmutableArray<SecaoWeb> Secoes = default, ImmutableArray<AtalhoWeb> Atalhos = default)
{
    public string Resumo => Secoes.IsDefaultOrEmpty ? Corpo : Corpo.Split("\n\n", 2)[0];
}

/// <summary>Web inteiramente simulada: navegador e curl consultam o mesmo mundo, sem rede ou processos reais.</summary>
public static class WebSimulada
{
    public const string Credito = "Desenvolvimento e sustentação: Empresa Pública de Infraestrutura e Sustentação Tecnológica";
    public static readonly ImmutableArray<SiteInstitucional> Sites = ImmutableArray.Create(
        new SiteInstitucional(InstituicaoWeb.Colegio, "Colégio Imperial", "colegio.sistemas", "198.51.100.10", "colegio"),
        new SiteInstitucional(InstituicaoWeb.Universidade, "Universidade Federal da Guanabara", "universidade.sistemas", "198.51.100.20", "universidade"),
        new SiteInstitucional(InstituicaoWeb.Telecentro, "Telecentro · Fundação Manguinhos", "telecentro.sistemas", "198.51.100.30", "telecentro"));

    // Identidade do registro, independente de estação, revisão ou relógio do serviço.
    // O mesmo cálculo permite migrar saves antigos de forma determinística.
    internal static string ProtocoloPara(InstituicaoWeb id, string usuario, string processo)
    {
        var prefixo = id == InstituicaoWeb.Colegio ? "CI-EXT-2026" : "UFGB-IC-2026";
        var identidade = $"{id}:{processo}:{usuario}";
        var codigo = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(identidade)))[..12];
        return $"{prefixo}-{codigo}";
    }

    internal static bool InscricaoValida(InstituicaoWeb id, string chave, InscricaoWeb? inscricao) =>
        inscricao is not null && inscricao.Usuario == Computadores.Protagonista && Enum.IsDefined(inscricao.Computador)
        && (id == InstituicaoWeb.Colegio && inscricao.Processo == "extensao" || id == InstituicaoWeb.Universidade && inscricao.Processo == "pesquisa")
        && chave == $"{inscricao.Usuario}:{inscricao.Processo}"
        && inscricao.Protocolo == ProtocoloPara(id, inscricao.Usuario, inscricao.Processo);

    internal static EstadoWeb MigrarProtocolos(EstadoWeb web)
    {
        if (web.Servicos is null) return web;
        var servicos = web.Servicos;
        foreach (var (id, servico) in web.Servicos)
        {
            if (!Enum.IsDefined(id) || servico?.Inscricoes is null) continue;
            var inscricoes = servico.Inscricoes;
            foreach (var (chave, inscricao) in servico.Inscricoes)
                if (inscricao is { Protocolo: "" })
                    inscricoes = inscricoes.SetItem(chave, inscricao with { Protocolo = ProtocoloPara(id, inscricao.Usuario, inscricao.Processo) });
            if (!ReferenceEquals(inscricoes, servico.Inscricoes))
                servicos = servicos.SetItem(id, servico with { Inscricoes = inscricoes });
        }
        return web with { Servicos = servicos };
    }

    static RespostaWeb Pagina(int status, string titulo, string resumo, string url, string? ip = null,
        InstituicaoWeb? instituicao = null, string? operacao = null, string? subtitulo = null,
        ImmutableArray<AtalhoWeb> atalhos = default, params SecaoWeb[] secoes)
    {
        var lista = secoes.ToImmutableArray();
        var corpo = lista.Length == 0
            ? resumo
            : resumo + "\n\n" + string.Join("\n\n", lista.Select(s =>
                (s.Etiqueta is null ? $"=== {s.Titulo} ===" : $"=== {s.Titulo} [{s.Etiqueta}] ===") + "\n" + s.Texto));
        return new(status, titulo, corpo, url, ip, instituicao, operacao, subtitulo, lista, atalhos);
    }

    static ImmutableArray<AtalhoWeb> MenuSite(InstituicaoWeb id, string host) => id switch
    {
        InstituicaoWeb.Colegio => ImmutableArray.Create(
            new AtalhoWeb("Início", $"http://{host}"),
            new AtalhoWeb("Edital de Extensão", $"http://{host}/extensao"),
            new AtalhoWeb("Laboratório", $"http://{host}/laboratorio"),
            new AtalhoWeb("Área Interna", $"http://{host}/gestao"),
            new AtalhoWeb("Telecentro ↗", "http://telecentro.sistemas")),
        InstituicaoWeb.Universidade => ImmutableArray.Create(
            new AtalhoWeb("Início", $"http://{host}"),
            new AtalhoWeb("Iniciação Científica", $"http://{host}/pesquisa"),
            new AtalhoWeb("Cursos e Grupos", $"http://{host}/cursos"),
            new AtalhoWeb("Área Interna", $"http://{host}/gestao"),
            new AtalhoWeb("Telecentro ↗", "http://telecentro.sistemas")),
        _ => ImmutableArray.Create(
            new AtalhoWeb("Início", $"http://{host}"),
            new AtalhoWeb("Oficinas e Horários", $"http://{host}/oficinas"),
            new AtalhoWeb("Rede e Postos", $"http://{host}/rede"),
            new AtalhoWeb("Área Interna", $"http://{host}/gestao"),
            new AtalhoWeb("Extensão · Colégio ↗", "http://colegio.sistemas/extensao"),
            new AtalhoWeb("Pesquisa · UFGB ↗", "http://universidade.sistemas/pesquisa")),
    };

    public static bool Endereco(string url, out Uri uri) => Uri.TryCreate(url, UriKind.Absolute, out uri!) &&
        uri.Scheme == "http" && uri.Port == 80 && uri.UserInfo.Length == 0 && url.Length <= 2048;

    public static string? Resolver(Mundo m, MaquinaId origem, string nome)
    {
        if (nome == "localhost") return "127.0.0.1";
        foreach (var linha in (m.Ler(origem, "/etc/hosts") ?? "").Split('\n'))
        {
            var p = linha.Split('#')[0].Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
            if (p.Length > 1 && p[1..].Contains(nome, StringComparer.OrdinalIgnoreCase)) return p[0];
        }
        if (!Computadores.RedeDisponivel(m, origem)) return null;
        if (Computadores.Perfil(origem).Rede == "casa" && nome == Homelab.Nome) return Homelab.ResolverDns(m, nome);
        return Sites.FirstOrDefault(s => s.Host == nome)?.Ip;
    }

    public static RespostaWeb Consultar(Mundo m, MaquinaId origem, string url)
    {
        if (!Enum.IsDefined(origem) || !Endereco(url, out var uri))
            return Pagina(0, "Endereço inválido", "Use um endereço http:// da rede simulada.", url,
                subtitulo: "Protocolo ou formato não suportado pelo navegador",
                secoes: new SecaoWeb("Endereços aceitos na simulação",
                    "Use endereços HTTP na porta 80, como http://colegio.sistemas, http://universidade.sistemas, http://telecentro.sistemas ou http://portal.lab.",
                    "HTTP · Porta 80"));
        var host = uri.Host;
        var ip = System.Net.IPAddress.TryParse(host, out _) ? host : Resolver(m, origem, host);
        if (ip is null)
            return Pagina(0, "Nome não resolvido", $"Não foi possível resolver {host}. Verifique a rede e o DNS deste computador.", url,
                subtitulo: $"Falha na resolução de nomes a partir de {Homelab.DaMaquina(origem).Nome}",
                secoes: new SecaoWeb("Diagnóstico no terminal",
                    "Confira a conectividade física (ip addr) e teste a resolução local e de rede com 'getent hosts', 'host' ou 'dig'.",
                    "DNS · /etc/hosts"));
        var proprio = ip.StartsWith("127.") || ip == Homelab.DaMaquina(origem).Ip;
        if (!proprio && !Computadores.RedeDisponivel(m, origem))
            return Pagina(0, "Sem conexão", "O computador está sem comunicação com a rede.", url, ip,
                subtitulo: $"Enlace indisponível em {Homelab.DaMaquina(origem).Nome}",
                secoes: new SecaoWeb("Verificação de enlace",
                    "Confira se o cabo de rede está conectado, se a porta do switch está ativa e se o roteador do local está ligado.",
                    "Camada física"));
        var site = Sites.FirstOrDefault(s => s.Ip == ip);
        if (site is null)
        {
            // O homelab continua respeitando /etc/hosts, serviço, firewall e SELinux existentes.
            if (Computadores.Perfil(origem).Rede == "casa")
            {
                var r = Homelab.Http(m, origem, "http://" + host);
                var status = r.Status == 200 && uri.AbsolutePath != "/" ? 404 : r.Status;
                var corpo = status == 404 ? "Página não encontrada." : r.Corpo;
                var ehPedidos = status == 200 && corpo.Contains(ServidorCasa.MarcadorPedidos);
                var ehPortal = status == 200 && corpo.Contains(Mundo.MarcadorPortal);
                var ehRoteador = status == 200 && r.Ip == Homelab.DaMaquina(MaquinaId.Roteador).Ip;
                var subtitulo = status == 200
                    ? ehRoteador ? $"Respondido pelo roteador ({r.Ip}) · Atenção ao caminho do nome"
                    : ehPedidos ? $"Serviço HTTP em {r.Ip} · Página de encomendas da gráfica"
                    : ehPortal ? $"Serviço HTTP em {r.Ip} · Portal do laboratório residencial"
                    : $"Serviço HTTP na rede de casa ({r.Ip})"
                    : $"Falha ao acessar {host} ({r.Ip ?? "sem IP"})";
                var secoes = status == 200
                    ? new[]
                    {
                        new SecaoWeb("Origem da Resposta HTTP",
                            ehRoteador
                                ? $"A resposta HTTP 200 veio de {r.Ip} (roteador), e não do servidor ({Homelab.DaMaquina(MaquinaId.Servidor).Ip}). Confira /etc/hosts e a resolução com 'getent hosts {Homelab.Nome}' e 'host {Homelab.Nome}'."
                                : $"Servidor respondendo em {r.Ip} na porta 80/TCP · Raiz ativa: {m.RaizAtiva ?? "(indefinida)"} · SELinux: {(m.Servidor.Enforcing ? "Enforcing" : "Permissive")}.",
                            ehRoteador ? "Alerta de rota/DNS" : "Servidor de casa"),
                    }
                    : new[]
                    {
                        new SecaoWeb("Diagnóstico do Homelab",
                            "Verifique no servidor se o serviço está ativo (systemctl status portal), se o firewall libera HTTP na zona ativa (firewall-cmd) e se o contexto SELinux dos arquivos está correto (ls -Z / ausearch -m avc).",
                            status == 0 ? "Sem resposta" : $"HTTP {status}"),
                    };
                return new(status, status == 200 ? "Portal do homelab" : "Serviço indisponível", corpo, url, r.Ip,
                    Subtitulo: subtitulo, Secoes: secoes.ToImmutableArray(),
                    Atalhos: ImmutableArray.Create(new AtalhoWeb("Portal (portal.lab)", Homelab.UrlPortal), new AtalhoWeb("Servidor (192.168.10.20)", "http://192.168.10.20"), new AtalhoWeb("Roteador (192.168.10.1)", "http://192.168.10.1")));
            }
            return Pagina(0, "Serviço não encontrado", "Não há serviço HTTP nesse endereço da rede de origem.", url, ip,
                subtitulo: $"Rede local '{Computadores.Perfil(origem).Rede}' sem servidor HTTP em {ip}",
                secoes: new SecaoWeb("Escopo de rede",
                    "Endereços privados pertencem apenas à rede local de cada lugar. Para acessar sistemas institucionais, use os domínios .sistemas.",
                    "Segmentação"));
        }
        var menu = MenuSite(site.Id, host);
        var estado = m.Web.Servicos[site.Id];
        if (!estado.Ativo)
            return Pagina(503, site.Nome, "O serviço está temporariamente indisponível.", url, ip, site.Id,
                subtitulo: $"{site.Host} ({ip}) · Manutenção ou parada operacional", atalhos: menu,
                secoes: new SecaoWeb("Estado do Serviço Institucional",
                    "O servidor respondeu com HTTP 503 (Service Unavailable). Consulte novamente após a normalização.",
                    "HTTP 503"));
        var caminho = uri.AbsolutePath.TrimEnd('/');
        var usuario = Computadores.Estado(m, origem).Usuario;
        return site.Id switch
        {
            InstituicaoWeb.Colegio => ConsultarColegio(m, origem, site, estado, caminho, usuario, url, ip, menu),
            InstituicaoWeb.Universidade => ConsultarUniversidade(m, origem, site, estado, caminho, usuario, url, ip, menu),
            _ => ConsultarTelecentro(m, origem, site, estado, caminho, usuario, url, ip, menu),
        };
    }

    static RespostaWeb ConsultarColegio(Mundo m, MaquinaId origem, SiteInstitucional site, EstadoServicoWeb estado,
        string caminho, string? usuario, string url, string ip, ImmutableArray<AtalhoWeb> menu)
    {
        if (caminho is "" or "/")
            return Pagina(200, site.Nome,
                "Sistema institucional.\nConsulte o processo de extensão no telecentro, o calendário acadêmico e a estrutura do laboratório de informática.",
                url, ip, site.Id, "/extensao",
                "Campus Centro · Ensino Médio Integrado ao Técnico em Redes de Computadores", menu,
                new SecaoWeb("Calendário e Avisos da Secretaria",
                    "• Simulado preparatório para o vestibular: segunda-feira, às 08:00, no prédio do Centro (fechamento dos portões às 08:15; obrigatório documento com foto).\n• Aulas práticas de Redes de Computadores e Administração de Sistemas no turno da tarde, no Laboratório de Informática.",
                    "Ensino Médio Técnico"),
                new SecaoWeb("Edital CI/EXT nº 04/2026 — Extensão no Telecentro",
                    "Processo seletivo aberto para estudantes do 3º ano técnico atuarem como bolsistas no Telecentro da Fundação Manguinhos, apoiando oficinas comunitárias de redes, manutenção de estações MouriscoOS e atendimento técnico.",
                    "Inscrições abertas · /extensao"),
                new SecaoWeb("Infraestrutura de Laboratório (LAB-INFO-CI)",
                    "Estações com MouriscoOS (imagem padrão lab-2026), rede didática 192.168.10.0/24, switch gerenciável e bancada de manutenção sob coordenação da Profª Regina e suporte técnico do Seu Valdir.",
                    "Campus Centro"));

        if (caminho == "/laboratorio")
            return Pagina(200, $"{site.Nome} · Laboratório",
                "Documentação técnica e organização das aulas práticas do Laboratório de Informática do Colégio Imperial.",
                url, ip, site.Id, "/extensao",
                "Laboratório de Informática · Rede Didática 192.168.10.0/24 · Imagem lab-2026", menu,
                new SecaoWeb("Topologia e Endereçamento da Sala",
                    $"Gateway: {LaboratorioColegio.IpGateway} · Switch gerenciável: {LaboratorioColegio.IpSwitch} · Access Point PoE ({LaboratorioColegio.SsidLab}, porta Gi0/{LaboratorioColegio.PortaAp}): {LaboratorioColegio.IpAp}.\nEstações: PC do professor ({LaboratorioColegio.IpProfessor}, projeção VGA), PC 05 ({LaboratorioColegio.IpPc05}) e PC 07 ({LaboratorioColegio.IpPc07}).",
                    "Rede 192.168.10.0/24"),
                new SecaoWeb("Padrão de Sistema e Bancada",
                    "As estações utilizam MouriscoOS com a imagem 'lab-2026'. O armário de aço guarda discos SATA sobressalentes, pendrive de instalação e ferramentas de diagnóstico de rede e armazenamento (smartctl).",
                    "MouriscoOS"),
                new SecaoWeb("Docência e Suporte Técnico",
                    "Aulas práticas de Redes e Sistemas Operacionais ministradas pela Profª Regina.\nManutenção preventiva, cabeamento estruturado e patrimônio acompanhados pelo técnico Seu Valdir.",
                    "Equipe do laboratório"));

        if (caminho is "/extensao" or "/extensao/revisao")
        {
            RespostaWeb Edital(string situacao, string etiqueta, bool apta) => Pagina(200, site.Nome,
                "Processo seletivo de extensão do Colégio Imperial.\nAtuação prevista no telecentro da Fundação Manguinhos.",
                url, ip, site.Id, apta ? "/extensao/revisao" : null,
                "Edital CI/EXT nº 04/2026 · Projeto Redes e Autonomia Tecnológica em Manguinhos", menu,
                new SecaoWeb("Objetivo e Cooperação Pública",
                    "Integrar estudantes concluintes do curso Técnico em Redes de Computadores às atividades do Telecentro da Fundação Manguinhos, fortalecendo a manutenção dos equipamentos públicos e as oficinas abertas ao bairro.",
                    "Colégio Imperial · Fundação Manguinhos"),
                new SecaoWeb("Requisitos e Atribuições da Bolsista",
                    "• Cursar o 3º ano do Técnico em Redes de Computadores no Colégio Imperial;\n• Apoiar o diagnóstico de conectividade (DNS, enlace, HTTP), a conservação dos postos MouriscoOS e as oficinas comunitárias;\n• Cumprir 12h semanais no Telecentro de Manguinhos sob orientação docente.",
                    "Bolsa de extensão técnica"),
                new SecaoWeb("Etapas do Processo",
                    "A inscrição registra a candidatura. A seleção e a concessão da bolsa dependem da análise da coordenação; enviar a candidatura não concede vínculo com a equipe do telecentro.",
                    "Inscrição · Seleção · Bolsa"),
                new SecaoWeb("Acesso à Inscrição", situacao, etiqueta));

            if (caminho == "/extensao" && usuario is null)
                return Edital("Entre com sua conta no painel do MouriscoOS para consultar ou enviar sua inscrição. Depois de entrar, atualize esta página.", "Sessão visitante", false);
            if (caminho == "/extensao" && !m.Web.Vinculos.Contains(site.Id))
                return Edital("A inscrição exige matrícula ativa no Colégio Imperial. A leitura do edital permanece disponível. Consulte a secretaria sobre o requisito de matrícula.", "Sem vínculo com o Colégio", false);
            if (usuario is null)
                return Pagina(401, site.Nome,
                    "Entre com sua conta no painel do MouriscoOS para consultar sua inscrição.",
                    url, ip, site.Id, null,
                    "Edital CI/EXT nº 04/2026 · Bolsa de Extensão Técnica no Telecentro da Fundação Manguinhos", menu,
                    new SecaoWeb("Resumo do Processo Seletivo",
                        "Projeto de extensão 'Redes e Autonomia Tecnológica em Manguinhos', em cooperação entre o Colégio Imperial e a Fundação Manguinhos. Dedicação de 12h semanais no telecentro comunitário.",
                        "Edital CI/EXT nº 04/2026"),
                    new SecaoWeb("Identificação Exigida (HTTP 401)",
                        "Para consultar sua situação ou enviar candidatura, conecte sua conta no botão 'Visitante · Entrar' no painel superior do MouriscoOS e atualize a página.",
                        "Sessão visitante"));
            if (!m.Web.Vinculos.Contains(site.Id))
                return Pagina(403, site.Nome,
                    "A inscrição exige vínculo com esta instituição.",
                    url, ip, site.Id, null,
                    "Edital CI/EXT nº 04/2026 · Restrição de Vínculo", menu,
                    new SecaoWeb("Requisito Institucional",
                        "Este processo seletivo é exclusivo para estudantes com matrícula ativa no Colégio Imperial.",
                        "HTTP 403"));
            const string chave = $"{Computadores.Protagonista}:extensao";
            if (estado.Inscricoes.TryGetValue(chave, out var insc))
                return Pagina(200, site.Nome,
                    "Inscrição registrada no processo seletivo.\nDestino de atuação: telecentro da Fundação Manguinhos.\nA inscrição não representa aprovação nem concessão de bolsa.",
                    url, ip, site.Id, null,
                    "Edital CI/EXT nº 04/2026 · Comprovante de Inscrição em Extensão Técnica", menu,
                    new SecaoWeb("Protocolo de Inscrição",
                        $"Candidata: {insc.Usuario} · Matrícula: Ensino Médio Técnico em Redes de Computadores (3º ano)\nProcesso: Edital CI/EXT nº 04/2026 ({insc.Processo}) · Estação de registro: {Homelab.DaMaquina(insc.Computador).Nome}\nProtocolo: {insc.Protocolo}",
                        "Confirmada"),
                    new SecaoWeb("Plano de Atividades no Telecentro",
                        "Apoio presencial às oficinas abertas de redes e manutenção, acompanhamento dos postos públicos P01 a P10 (10.42.10.0/24) e integração com a equipe técnica da Fundação Manguinhos (estações E01 e E02).",
                        "12h semanais · Manguinhos"),
                    new SecaoWeb("Etapas de Homologação",
                        "Sua participação está gravada no sistema institucional e pode ser consultada de qualquer estação autorizada. A aprovação final e a concessão da bolsa dependem da análise da coordenação de extensão.",
                        "Em avaliação"));
            if (caminho == "/extensao/revisao")
                return Pagina(200, $"{site.Nome} · Revisão da Inscrição",
                    "Confira o processo e a conta antes de enviar. Nenhuma inscrição foi enviada nesta revisão.",
                    url, ip, site.Id, "inscrever",
                    "Edital CI/EXT nº 04/2026 · Revisão antes do envio",
                    menu.Add(new AtalhoWeb("Voltar ao edital", $"http://{site.Host}/extensao")),
                    new SecaoWeb("Candidatura",
                        $"Conta: {usuario}\nVínculo verificado: Colégio Imperial\nProcesso: Edital CI/EXT nº 04/2026 — Redes e Autonomia Tecnológica em Manguinhos.",
                        "Ainda não enviada"),
                    new SecaoWeb("Atuação e Dedicação",
                        "12h semanais no Telecentro da Fundação Manguinhos, sob orientação docente: apoio às oficinas comunitárias, diagnóstico de conectividade e manutenção dos postos MouriscoOS.",
                        "Extensão técnica"),
                    new SecaoWeb("Antes de Confirmar",
                        "A inscrição não representa seleção nem concessão de bolsa. Conta, vínculo e conexão serão verificados novamente ao confirmar. Para sair sem enviar, use 'Voltar ao edital'.",
                        "Confirmação necessária"));
            return Edital($"Conta conectada: {usuario} · Vínculo verificado: Colégio Imperial.\nNenhuma inscrição enviada até o momento. Use 'Preparar inscrição' para conferir sua candidatura antes de confirmar.",
                "Apta para inscrição", true);
        }

        if (caminho == "/gestao")
            return ConsultarGestao(m, origem, site, estado, usuario, url, ip, menu);

        return Pagina(404, site.Nome, "Página não encontrada.", url, ip, site.Id,
            subtitulo: $"Rota {caminho} inexistente em {site.Host}", atalhos: menu,
            secoes: new SecaoWeb("Rotas disponíveis neste sistema",
                "Consulte a página inicial (/), o edital de extensão (/extensao), a documentação do laboratório (/laboratorio) ou a área interna (/gestao).",
                "HTTP 404"));
    }

    static RespostaWeb ConsultarUniversidade(Mundo m, MaquinaId origem, SiteInstitucional site, EstadoServicoWeb estado,
        string caminho, string? usuario, string url, string ip, ImmutableArray<AtalhoWeb> menu)
    {
        if (caminho is "" or "/")
            return Pagina(200, site.Nome,
                "Sistema institucional.\nConsulte o processo de iniciação científica no telecentro, os laboratórios da Escola de Informática e os programas de cooperação pública.",
                url, ip, site.Id, "/pesquisa",
                "Campus Urca · Centro de Ciências Exatas e Tecnologia · Escola de Informática", menu,
                new SecaoWeb("Ensino, Pesquisa e Compromisso Público",
                    "A Universidade Federal da Guanabara (UFGB) articula formação em Ciência da Computação, pesquisa científica e extensão tecnológica em cooperação com instituições públicas de saúde, educação e cultura do Rio de Janeiro.",
                    "Campus Urca"),
                new SecaoWeb("Edital PIBIC/UFGB nº 11/2026 — Iniciação Científica",
                    "Seleção de estudantes de graduação para pesquisa aplicada no Telecentro da Fundação Manguinhos, investigando redes comunitárias, segurança em sistemas livres (MouriscoOS) e sustentação de serviços públicos.",
                    "Pesquisa · /pesquisa"),
                new SecaoWeb("Laboratórios e Guanabara Jr.",
                    "O Núcleo de Sistemas e Redes e a empresa júnior Guanabara Jr. reúnem docentes e estudantes em projetos conveniados de infraestrutura tecnológica, observabilidade e software livre.",
                    "Ciência da Computação"));

        if (caminho == "/cursos")
            return Pagina(200, $"{site.Nome} · Ensino e Laboratórios",
                "Estrutura curricular de Ciência da Computação, grupos de pesquisa e iniciativas estudantis da UFGB.",
                url, ip, site.Id, "/pesquisa",
                "Escola de Informática · Campus Urca · Ensino e Pesquisa Aplicada", menu,
                new SecaoWeb("Bacharelado em Ciência da Computação",
                    "Formação sólida em algoritmos, arquitetura de computadores, sistemas operacionais, redes, bancos de dados e engenharia de sistemas públicos, com forte integração entre teoria e prática de laboratório.",
                    "Graduação"),
                new SecaoWeb("Guanabara Jr. e Projetos Conveniados",
                    "Espaço de prática profissional orientada dos estudantes da UFGB, atuando em convênios públicos de diagnóstico de rede, organização de serviços e apoio à infraestrutura da Fundação Manguinhos.",
                    "Empresa Júnior"),
                new SecaoWeb("Cooperação Científica em Manguinhos",
                    "As questões técnicas observadas no cotidiano do Telecentro da Fundação Manguinhos alimentam linhas de iniciação científica e trabalhos de conclusão de curso na universidade.",
                    "Ciência aberta"));

        if (caminho == "/pesquisa")
        {
            if (usuario is null)
                return Pagina(401, site.Nome,
                    "Entre com sua conta no painel do MouriscoOS para consultar sua inscrição.",
                    url, ip, site.Id, null,
                    "Edital PIBIC/UFGB nº 11/2026 · Iniciação Científica no Telecentro da Fundação Manguinhos", menu,
                    new SecaoWeb("Resumo do Edital PIBIC/UFGB nº 11/2026",
                        "Pesquisa aplicada em infraestrutura comunitária, diagnóstico de serviços e autonomia tecnológica no Telecentro da Fundação Manguinhos (20h semanais).",
                        "Iniciação científica"),
                    new SecaoWeb("Identificação Exigida (HTTP 401)",
                        "Conecte sua conta no painel superior do MouriscoOS para verificar seu vínculo acadêmico e consultar o processo seletivo.",
                        "Sessão visitante"));
            if (!m.Web.Vinculos.Contains(site.Id))
                return Pagina(403, site.Nome,
                    "A inscrição exige vínculo com esta instituição. O ingresso na universidade acontece durante a campanha.",
                    url, ip, site.Id, null,
                    "Edital PIBIC/UFGB nº 11/2026 · Requisito de Matrícula na Graduação (HTTP 403)", menu,
                    new SecaoWeb("Verificação de Vínculo Acadêmico",
                        $"Conta conectada: {usuario} · Vínculo atual: Colégio Imperial (Ensino Médio Técnico).\nA candidatura à bolsa de iniciação científica exige matrícula ativa na graduação da UFGB.",
                        "Acesso restrito · HTTP 403"),
                    new SecaoWeb("Linha de Pesquisa no Telecentro",
                        "O projeto investiga operação de redes locais, segurança em estações MouriscoOS e metodologias participativas de suporte técnico no Telecentro da Fundação Manguinhos.",
                        "PIBIC · Fundação Manguinhos"),
                    new SecaoWeb("Percurso entre Escola e Universidade",
                        "No ensino médio técnico, sua entrada no telecentro ocorre pelo projeto de extensão do Colégio Imperial (http://colegio.sistemas/extensao). Após o ingresso na UFGB, este edital de pesquisa ficará habilitado para sua conta.",
                        "Continuidade formativa"));
            const string chave = $"{Computadores.Protagonista}:pesquisa";
            if (estado.Inscricoes.TryGetValue(chave, out var insc))
                return Pagina(200, site.Nome,
                    "Inscrição registrada no processo seletivo.\nDestino de atuação: telecentro da Fundação Manguinhos.\nA inscrição não representa aprovação nem concessão de bolsa.",
                    url, ip, site.Id, null,
                    "Edital PIBIC/UFGB nº 11/2026 · Comprovante de Inscrição em Iniciação Científica", menu,
                    new SecaoWeb("Protocolo de Inscrição Acadêmica",
                        $"Candidata: {insc.Usuario} · Vínculo: UFGB (Bacharelado em Ciência da Computação)\nProcesso: Edital PIBIC/UFGB nº 11/2026 ({insc.Processo}) · Estação de registro: {Homelab.DaMaquina(insc.Computador).Nome}\nProtocolo: {insc.Protocolo}",
                        "Confirmada"),
                    new SecaoWeb("Campo de Pesquisa e Infraestrutura",
                        "Atuação científica no Telecentro da Fundação Manguinhos (estações de extensão e pesquisa E01 e E02 na rede 10.42.20.0/24), articulando coleta de evidências técnicas e documentação aberta.",
                        "20h semanais · Manguinhos"),
                    new SecaoWeb("Avaliação pelo Comitê Institucional",
                        "O registro confirma a submissão da sua candidatura no sistema da UFGB. A aprovação e a implementação da bolsa seguem o cronograma do comitê de pesquisa.",
                        "Em avaliação"));
            return Pagina(200, site.Nome,
                "Processo seletivo de iniciação científica da universidade.\nAtuação prevista no telecentro da Fundação Manguinhos.",
                url, ip, site.Id, "inscrever",
                "Edital PIBIC/UFGB nº 11/2026 · Infraestrutura Pública e Redes Comunitárias", menu,
                new SecaoWeb("Plano de Trabalho Científico",
                    "Desenvolver pesquisa aplicada no Telecentro da Fundação Manguinhos sobre operação de serviços em rede, diagnóstico sistematizado de incidentes e autonomia tecnológica no território.",
                    "UFGB · Fundação Manguinhos"),
                new SecaoWeb("Requisitos da Candidatura",
                    "• Matrícula ativa no Bacharelado em Ciência da Computação da UFGB;\n• Dedicação de 20h semanais entre o laboratório na Urca e o Telecentro em Manguinhos;\n• Produção de documentação técnica e científica aberta à comunidade.",
                    "Bolsa PIBIC"),
                new SecaoWeb("Situação da Candidata",
                    $"Conta conectada: {usuario} · Vínculo universitário verificado na UFGB.\nAcione 'Inscrever-se no processo seletivo' abaixo para registrar sua inscrição.",
                    "Apta para inscrição"));
        }

        if (caminho == "/gestao")
            return ConsultarGestao(m, origem, site, estado, usuario, url, ip, menu);

        return Pagina(404, site.Nome, "Página não encontrada.", url, ip, site.Id,
            subtitulo: $"Rota {caminho} inexistente em {site.Host}", atalhos: menu,
            secoes: new SecaoWeb("Rotas disponíveis neste sistema",
                "Consulte a página inicial (/), o edital de iniciação científica (/pesquisa), a estrutura de cursos (/cursos) ou a área interna (/gestao).",
                "HTTP 404"));
    }

    static RespostaWeb ConsultarTelecentro(Mundo m, MaquinaId origem, SiteInstitucional site, EstadoServicoWeb estado,
        string caminho, string? usuario, string url, string ip, ImmutableArray<AtalhoWeb> menu)
    {
        var extInscrita = m.Web.Servicos[InstituicaoWeb.Colegio].Inscricoes.ContainsKey($"{Computadores.Protagonista}:extensao");
        var pesqInscrita = m.Web.Servicos[InstituicaoWeb.Universidade].Inscricoes.ContainsKey($"{Computadores.Protagonista}:pesquisa");
        if (caminho is "" or "/")
            return Pagina(200, site.Nome,
                "Espaço de acesso à tecnologia, extensão e pesquisa da Fundação Manguinhos.\nO sistema integra as atividades do colégio e da universidade.",
                url, ip, site.Id, null,
                "Fundação Manguinhos · Acesso Comunitário, Oficinas Abertas, Extensão e Pesquisa", menu,
                new SecaoWeb("Acesso Público e Autonomia Tecnológica",
                    "O Telecentro da Fundação Manguinhos disponibiliza 10 postos públicos com MouriscoOS (P01 a P10, rede 10.42.10.0/24), bancada de manutenção e atendimento técnico gratuito de segunda a sábado, das 08:00 às 18:00.",
                    "Seg a Sáb · 08:00 às 18:00"),
                new SecaoWeb("Oficinas Permanentes no Território",
                    "Oficinas abertas de redes de computadores, diagnóstico de conectividade, manutenção preventiva e cuidado compartilhado com os equipamentos, construindo autonomia técnica junto aos moradores do bairro.",
                    "Educação popular"),
                new SecaoWeb("Articulação Institucional (Colégio Imperial e UFGB)",
                    $"O espaço funciona por termo de cooperação pública, recebendo estudantes do ensino técnico e da graduação:\n• Extensão técnica (Colégio Imperial): {(extInscrita ? "candidatura registrada no processo seletivo" : "inscrições em http://colegio.sistemas/extensao")}\n• Iniciação científica (UFGB): {(pesqInscrita ? "candidatura registrada no processo seletivo" : "edital em http://universidade.sistemas/pesquisa")}",
                    "Ecossistema público"));

        if (caminho == "/oficinas")
            return Pagina(200, $"{site.Nome} · Oficinas",
                "Programação semanal de oficinas abertas, uso livre dos postos e atividades de manutenção comunitária.",
                url, ip, site.Id, null,
                "Programação Comunitária · Formação Técnica e Uso Público", menu,
                new SecaoWeb("Redes de Computadores e Diagnóstico Prático",
                    "Encontros práticos sobre endereçamento IP, resolução de nomes (DNS e /etc/hosts), testes com ping e verificação de serviços HTTP com curl no MouriscoOS.",
                    "Terças e quintas · 14:00"),
                new SecaoWeb("Manutenção e Conservação de Equipamentos",
                    "Práticas de bancada para inspeção de cabos RJ45, leitura de saúde de discos (SMART), organização interna de gabinetes e reinstalação da imagem padrão do sistema.",
                    "Quartas e sábados · 10:00"),
                new SecaoWeb("Atendimento Comunitário e Postos Públicos",
                    "Os postos P01 a P10 ficam abertos ao público durante todo o expediente para estudos, serviços digitais e projetos comunitários, com recepção no posto A01.",
                    "P01 a P10 · Acesso livre"));

        if (caminho == "/rede")
            return Pagina(200, $"{site.Nome} · Infraestrutura de Rede",
                "Arquitetura lógica, segmentação de sub-redes e relação de estações do Telecentro da Fundação Manguinhos.",
                url, ip, site.Id, null,
                "Inventário Técnico · 13 Estações MouriscoOS e Segmentação de Rede", menu,
                new SecaoWeb("Rede de Acesso Público (10.42.10.0/24)",
                    "Postos P01 (10.42.10.10) a P10 (10.42.10.19) configurados no segmento 'telecentro-publico'. O isolamento de rede impede acesso direto às máquinas de equipe e preserva a privacidade de cada sessão.",
                    "telecentro-publico · 10 postos"),
                new SecaoWeb("Rede de Equipe, Extensão e Pesquisa (10.42.20.0/24)",
                    "Postos E01 (10.42.20.30) e E02 (10.42.20.31) destinados às atividades de extensão e iniciação científica; posto A01 (10.42.20.40) dedicado ao atendimento e recepção, no segmento interno 'telecentro'.",
                    "telecentro · E01, E02, A01"),
                new SecaoWeb("Sustentação e Barramento Institucional",
                    "Conectividade e sistemas mantidos pela Empresa Pública de Infraestrutura e Sustentação Tecnológica, integrando os domínios colegio.sistemas, universidade.sistemas e telecentro.sistemas.",
                    "198.51.100.0/24"));

        if (caminho == "/gestao")
            return ConsultarGestao(m, origem, site, estado, usuario, url, ip, menu);

        return Pagina(404, site.Nome, "Página não encontrada.", url, ip, site.Id,
            subtitulo: $"Rota {caminho} inexistente em {site.Host}", atalhos: menu,
            secoes: new SecaoWeb("Rotas disponíveis neste sistema",
                "Consulte a página inicial (/), a agenda de oficinas (/oficinas), a arquitetura de rede (/rede) ou a área interna (/gestao).",
                "HTTP 404"));
    }

    static RespostaWeb ConsultarGestao(Mundo m, MaquinaId origem, SiteInstitucional site, EstadoServicoWeb estado,
        string? usuario, string url, string ip, ImmutableArray<AtalhoWeb> menu)
    {
        var perfil = Computadores.Perfil(origem);
        if (usuario is null)
            return Pagina(401, site.Nome,
                "Entre com sua conta para acessar a área interna.",
                url, ip, site.Id, null,
                $"Área Interna · {site.Nome} · Autenticação Obrigatória (HTTP 401)", menu,
                new SecaoWeb("Credencial Institucional Exigida",
                    $"O acesso a /gestao exige sessão autenticada no MouriscoOS, vínculo ativo com {site.Nome} e conexão a partir da rede interna '{site.Rede}'.",
                    "HTTP 401 · Sessão visitante"));
        if (perfil.Rede != site.Rede || !m.Web.Vinculos.Contains(site.Id))
            return Pagina(403, site.Nome,
                "Esta área exige vínculo institucional e acesso pela rede da instituição.",
                url, ip, site.Id, null,
                $"Área Interna · {site.Nome} · Acesso Restrito por Rede ou Vínculo (HTTP 403)", menu,
                new SecaoWeb("Verificação de Origem e Vínculo",
                    $"Estação de origem: {Homelab.DaMaquina(origem).Nome} (rede '{perfil.Rede}') · Rede exigida: '{site.Rede}'.\nVínculo ativo com {site.Nome}: {(m.Web.Vinculos.Contains(site.Id) ? "sim" : "não")}.",
                    "HTTP 403 · Acesso negado"),
                new SecaoWeb("Política de Segurança Institucional",
                    site.Id == InstituicaoWeb.Telecentro
                        ? "No telecentro, os postos públicos (10.42.10.0/24) são isolados da rede interna (10.42.20.0/24) e a gestão requer credenciamento ativo na equipe do espaço."
                        : $"A administração interna de {site.Nome} só pode ser acessada a partir de estações conectadas diretamente à rede '{site.Rede}' por pessoas vinculadas à instituição.",
                    "Segmentação de rede"));

        if (site.Id == InstituicaoWeb.Colegio)
            return Pagina(200, site.Nome,
                "Área interna da instituição.\nServiços e projetos comunitários.",
                url, ip, site.Id, null,
                "Painel Interno · Coordenação de Laboratórios e Extensão do Colégio Imperial", menu,
                new SecaoWeb("Estado Operacional do Laboratório (LAB-INFO-CI)",
                    $"Geração da rede do laboratório: #{m.Laboratorio.Geracao} · Imagem base: {LaboratorioColegio.Imagem}\n• PC 07 ({LaboratorioColegio.IpPc07}): {(m.Laboratorio.PontaPc07Ruim ? "sem link na interface eth0 (verificar conector RJ45)" : "link ativo")}\n• Wi-Fi {LaboratorioColegio.SsidLab} (porta Gi0/{LaboratorioColegio.PortaAp}): {(m.Laboratorio.PortaApBloqueada ? "porta bloqueada (err-disabled)" : m.Laboratorio.PortaApDesligada ? "porta desligada" : "ativo")}\n• PC 05 ({LaboratorioColegio.IpPc05}): {(m.Laboratorio.DiscoPc05Falhando && !m.Laboratorio.DiscoPc05Novo ? "alerta SMART no disco" : !m.Laboratorio.ImagemPc05 ? "sem imagem do sistema" : "íntegro")}",
                    "Monitoramento local"),
                new SecaoWeb("Registros do Edital CI/EXT nº 04/2026",
                    estado.Inscricoes.Count == 0
                        ? "Nenhuma inscrição registrada até o momento no processo seletivo de extensão."
                        : $"Inscrições registradas ({estado.Inscricoes.Count} · revisão #{estado.Revisao}): " +
                          string.Join(", ", estado.Inscricoes.Values.Select(i => $"{i.Usuario} (via {Homelab.DaMaquina(i.Computador).Nome})")) + ".",
                    "Extensão no Telecentro"),
                new SecaoWeb("Sustentação e Cooperação",
                    "Termo de cooperação técnica ativo com a Fundação Manguinhos. Infraestrutura de sistemas mantida pela Empresa Pública.",
                    "Rede colegio"));

        if (site.Id == InstituicaoWeb.Universidade)
            return Pagina(200, site.Nome,
                "Área interna da instituição.\nServiços e projetos comunitários.",
                url, ip, site.Id, null,
                "Painel Interno · Coordenação de Pesquisa e Extensão Universitária (UFGB)", menu,
                new SecaoWeb("Registros do Edital PIBIC/UFGB nº 11/2026",
                    estado.Inscricoes.Count == 0
                        ? "Nenhuma inscrição registrada até o momento no processo seletivo de iniciação científica."
                        : $"Inscrições registradas ({estado.Inscricoes.Count} · revisão #{estado.Revisao}): " +
                          string.Join(", ", estado.Inscricoes.Values.Select(i => $"{i.Usuario} (via {Homelab.DaMaquina(i.Computador).Nome})")) + ".",
                    "Iniciação científica"),
                new SecaoWeb("Convênios e Laboratórios",
                    "Cooperação ativa entre a Escola de Informática da UFGB, a Guanabara Jr. e o Telecentro da Fundação Manguinhos.",
                    "Rede universidade"));

        return Pagina(200, site.Nome,
            "Área interna da instituição.\nServiços e projetos comunitários.",
            url, ip, site.Id, null,
            "Painel Interno · Coordenação Técnica do Telecentro (Fundação Manguinhos)", menu,
            new SecaoWeb("Inventário de Postos Ativos",
                $"Total de estações cadastradas: {RedeTelecentro.Postos.Length} (10 postos públicos em 10.42.10.0/24; 2 estações de extensão/pesquisa e 1 de atendimento em 10.42.20.0/24).",
                "Rede telecentro"),
            new SecaoWeb("Integração com Colégio Imperial e UFGB",
                $"Inscrições vinculadas ao telecentro — Extensão (Colégio Imperial): {m.Web.Servicos[InstituicaoWeb.Colegio].Inscricoes.Count} · Pesquisa (UFGB): {m.Web.Servicos[InstituicaoWeb.Universidade].Inscricoes.Count}.",
                "Cooperação institucional"));
    }

    public static Resultado Navegar(Mundo m, MaquinaId origem, string url)
    {
        if (!Computadores.Presencial(m, origem)) return new(m, "Você precisa estar no computador de origem.", false);
        if (!Endereco(url, out _)) return new(m, "Use um endereço http:// da rede simulada.", false);
        var e = Computadores.Estado(m, origem);
        var h = e.Navegacao.Take(e.Pagina + 1).ToImmutableList().Add(url);
        if (h.Count > 50) h = h.RemoveAt(0);
        var novo = m with { Estacoes = m.Estacoes.SetItem(origem, e with { Navegacao = h, Pagina = h.Count - 1 }) };
        // Mesma evidência técnica que curl para o episódio existente; consultar páginas não comprova sozinho a solução.
        if (Endereco(url, out var uri) && Computadores.Perfil(origem).Rede == "casa" && uri.AbsolutePath == "/" &&
            (uri.Host == Homelab.Nome || Homelab.Maquinas.Any(x => x.Ip == uri.Host)))
            novo = Homelab.Testar(novo, origem, url).Mundo;
        var pagina = Consultar(novo, origem, url);
        return new(novo, $"HTTP {pagina.Status}\n{pagina.Corpo}", pagina.Status == 200);
    }

    public static Resultado Historico(Mundo m, MaquinaId origem, int deslocamento)
    {
        if (!Computadores.Presencial(m, origem)) return new(m, "Computador fora do local.", false);
        var e = Computadores.Estado(m, origem);
        var indice = e.Pagina + deslocamento;
        if (deslocamento is not (-1 or 1) || indice < 0 || indice >= e.Navegacao.Count) return new(m, "Não há página nessa direção.", false);
        return new(m with { Estacoes = m.Estacoes.SetItem(origem, e with { Pagina = indice }) }, "");
    }

    public static Resultado Inscrever(Mundo m, MaquinaId origem, string url)
    {
        if (!Computadores.Presencial(m, origem)) return new(m, "Você precisa estar no computador de origem.", false);
        var resposta = Consultar(m, origem, url);
        if (resposta.Status != 200 || resposta.Instituicao is not { } id || id == InstituicaoWeb.Telecentro || !Endereco(url, out var uri) || (id == InstituicaoWeb.Colegio ? uri.AbsolutePath.TrimEnd('/') is not ("/extensao" or "/extensao/revisao") : uri.AbsolutePath.TrimEnd('/') != "/pesquisa"))
            return new(m, resposta.Corpo, false);
        var usuario = Computadores.Estado(m, origem).Usuario;
        if (usuario is null || !m.Web.Vinculos.Contains(id)) return new(m, "Entre com uma conta vinculada à instituição.", false);
        var processo = id == InstituicaoWeb.Colegio ? "extensao" : "pesquisa";
        var servico = m.Web.Servicos[id];
        var chave = $"{usuario}:{processo}";
        if (servico.Inscricoes.TryGetValue(chave, out var existente)) return new(m, $"Sua inscrição já está registrada. Protocolo: {existente.Protocolo}.");
        var inscricao = new InscricaoWeb(usuario, processo, origem) { Protocolo = ProtocoloPara(id, usuario, processo) };
        var novo = servico with { Revisao = servico.Revisao + 1, Inscricoes = servico.Inscricoes.Add(chave, inscricao) };
        return new(m with { Web = m.Web with { Servicos = m.Web.Servicos.SetItem(id, novo) } }, $"Inscrição registrada no processo seletivo. Protocolo: {inscricao.Protocolo}.");
    }
}
