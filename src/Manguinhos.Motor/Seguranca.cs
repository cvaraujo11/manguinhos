using System.Security.Cryptography;
using System.Text;

namespace Manguinhos.Motor;

public sealed record ResumoArquivo(string Sha256, string? Referencia)
{
    public string Estado => Referencia is null ? "Sem referência" :
        Sha256 == Referencia ? "Confere com a referência" : "Diverge da referência";
}

public sealed record Observacao(string Fonte, string Resultado, long Coleta, long Geracao)
{
    public bool Atual => Coleta == Geracao;
}

/// <summary>Consultas somente de leitura. A validade temporal não determina o aceite de um chamado.</summary>
public static class Seguranca
{
    public static string? Pendencia(Requisito r, Mundo m)
    {
        var s = m.Seguranca;
        return r switch
        {
            Requisito.PortalSeguro when s.HashPortal != m.Geracao =>
                "Confira a integridade no servidor com sha256sum /srv/portal/index.html.",
            Requisito.PortalSeguro when s.TlsPortal != m.Geracao =>
                "Teste pelo PC com curl https://portal.lab e valide o certificado local.",
            Requisito.ImpressaoPeloPc when !s.AcessoBalcao =>
                "Restrinja a fila ao balcão com lpadmin -p multifuncional -u allow:balcao e repita a impressão.",
            Requisito.FilaLiberada when s.Isolado is null && !s.FilaLegada =>
                "Localize o arquivo do pendrive com lpstat -o e isole só o trabalho travado com cancel NÚMERO.",
            Requisito.EspacoLivre when !s.DadosIdentificados =>
                "Confira as cópias antigas de dados pessoais com du -sh /home/balcao/*.",
            Requisito.EspacoLivre when m.Grafica.GbDownloads != 0 || m.Grafica.GbLixeira != 0 =>
                "Limpe Downloads e a Lixeira sem apagar pedidos. Confira a raiz com df -h /.",
            Requisito.InternetNoBalcao when !s.LogAntesDoReinicio =>
                "Leia o log de exaustão com logread no roteador antes de reiniciar.",
            Requisito.InternetNoBalcao when m.Grafica.UltimoPing is { ForaDaRede: true, Ip: not "8.8.8.8" } =>
                "Confirme o acesso externo pelo PC do balcão com ping 8.8.8.8.",
            Requisito.PortalSobeSozinho when !s.RecuperacaoAutomatica =>
                "Para recuperar o serviço e garantir o próximo boot, use systemctl enable --now portal e teste pelo PC.",
            Requisito.PortalSobeSozinho when s.CurlRecuperacao != m.Geracao =>
                "Após a recuperação, confirme o serviço pelo PC com curl http://portal.lab.",
            Requisito.RedeNoPc07 when !s.EnlaceInspecionado =>
                "Verifique a camada física com ip addr no PC 07 ou show interfaces no switch antes de crimpar.",
            Requisito.ProjetorComImagem when !s.NotebookRegistrado =>
                "No PC do professor, registre o ativo externo com incidente notebook. Confira a projeção.",
            Requisito.DiscoPc05 when m.Laboratorio.ImagemPc05 && m.Laboratorio.DiscoPc05Novo && s.DmesgPc05 != m.Laboratorio.Geracao =>
                "Depois de restaurar lab-2026, correlacione dmesg com smartctl -A /dev/sda no PC 05.",
            _ => null,
        };
    }

    public const string Portal = "/srv/portal/index.html";
    static string Hash(string texto) => Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(texto)));
    static readonly string ReferenciaPortal = Hash(Homelab.PaginaPortal);

    public static ResumoArquivo? Inspecionar(Mundo m, MaquinaId origem, MaquinaId alvo, string caminho)
    {
        if (!Computadores.Acessivel(m, origem, alvo) || m.Ler(alvo, caminho) is not { } texto) return null;
        return new(Hash(texto), alvo == MaquinaId.Servidor && caminho == Portal ? ReferenciaPortal : null);
    }

    public static IEnumerable<Observacao> Incidentes(Mundo m, MaquinaId origem, MaquinaId alvo)
    {
        if (!Computadores.Acessivel(m, origem, alvo)) yield break;
        var s = m.Seguranca;
        if (alvo == MaquinaId.Pc && s.TlsPortal is long tls)
            yield return new("HTTPS", "portal.lab · certificado local validado", tls, m.Geracao);
        if (alvo == MaquinaId.Servidor && s.HashPortal is long hash)
            yield return new("Integridade", $"{Portal} · SHA-256 conferido", hash, m.Geracao);
        if (alvo == MaquinaId.Pc05Lab && s.DmesgPc05 is long kernel)
            yield return new("Kernel", "Registro consultado após restaurar lab-2026", kernel, m.Laboratorio.Geracao);
        if (m.UltimaEvidencia is { } e && e.Origem == alvo)
            yield return new("Consulta HTTP", $"{e.Url} · {(e.Status == 0 ? "sem resposta" : $"HTTP {e.Status}")}\nPortal identificado: {(e.PortalIdentificado ? "sim" : "não")}", e.Geracao, m.Geracao);
        var g = m.Grafica;
        if (g.UltimaImpressao is { } i && i.Origem == alvo)
            yield return new("Impressão", i.Saiu ? "Página impressa" : "Falha na impressão", i.Geracao, g.Geracao);
        if (g.UltimoDisco is { } d && d.Origem == alvo)
            yield return new("Armazenamento", $"{d.Ponto} · {d.LivrePorCento}% livres", d.Geracao, g.Geracao);
        if (g.UltimoPing is { } p && p.Origem == alvo)
            yield return new("Conectividade", $"{p.Ip} · {(p.Respondeu ? "respondeu" : "sem resposta")}", p.Geracao, g.Geracao);
        var l = m.Laboratorio;
        if (l.UltimoPing is { } rede && rede.Origem == alvo)
            yield return new("Conectividade", $"{rede.Ip} · {(rede.Respondeu ? "respondeu" : "sem resposta")}", rede.Geracao, l.Geracao);
        if (l.UltimoSmart is { } disco && disco.Origem == alvo)
            yield return new("SMART", $"{disco.Serie} · {(disco.Saudavel ? "saudável" : "com falhas")}", disco.Geracao, l.Geracao);
        if (alvo == MaquinaId.PcProfessorLab && l.UltimaProjecao is { } tela)
            yield return new("Projeção", tela.Imagem ? "Com imagem" : "Sem imagem", tela.Geracao, l.Geracao);
    }
}

/// <summary>Coletas técnicas e decisões anteriores à correção. Cada ambiente tem sua própria geração.</summary>
public sealed record EstadoSeguranca
{
    public long? HashPortal { get; init; }
    public long? TlsPortal { get; init; }
    public bool AcessoBalcao { get; init; }
    public bool FilaLegada { get; init; }
    public Trabalho? Isolado { get; init; }
    public bool DadosIdentificados { get; init; }
    public bool LogAntesDoReinicio { get; init; }
    public long? CurlRecuperacao { get; init; }
    public bool RecuperacaoAutomatica { get; init; }
    public bool EnlaceInspecionado { get; init; }
    public bool NotebookRegistrado { get; init; }
    public long? DmesgPc05 { get; init; }
}
