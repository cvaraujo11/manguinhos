using System.Collections.Immutable;
using System.Text.RegularExpressions;

namespace Manguinhos.Motor;

public enum TipoReferencia
{
    UrlWeb,
    CaminhoArquivo,
}

public sealed record AssociacaoArquivo(
    string AplicativoPadrao,
    ImmutableArray<string> Alternativas,
    string DescricaoTipo,
    bool SomenteLeitura,
    bool Diretorio);

public sealed record ReferenciaTexto(
    TipoReferencia Tipo,
    string Valor,
    string Rotulo);

public sealed record ContextoDiagnostico(
    string Origem,
    MaquinaId Maquina,
    string? Comando,
    string Texto,
    string? ChamadoId,
    string Validade,
    bool EvidenciaVerificada = false);

/// <summary>
/// Regras puras de integração entre aplicativos do MouriscoOS:
/// associação de arquivos, reconhecimento seguro de links/referências em texto
/// e formatação de diagnósticos para compartilhamento com a Cobra.
/// Não acessa disco, rede ou relógio real.
/// </summary>
public static partial class IntegracaoApps
{
    public const string AppArquivos = "arquivos";
    public const string AppEditor = "editor";
    public const string AppTerminal = "terminal";
    public const string AppNavegador = "navegador";
    public const string AppPapo = "papo";
    public const string AppCorreio = "correio";
    public const string AppRegistros = "registros";
    public const string AppRede = "rede";

    public const int LimiteDiagnostico = 360;

    /// <summary>
    /// Resolve o aplicativo padrão e as alternativas válidas para um caminho simulado.
    /// Scripts e arquivos binários nunca são executados implicitamente.
    /// </summary>
    public static AssociacaoArquivo AssociarArquivo(string caminho, bool diretorio, bool somenteLeitura = false)
    {
        var norm = SistemaArquivos.NormalizarCaminho(caminho);
        if (diretorio)
        {
            return new AssociacaoArquivo(
                AppArquivos,
                [AppTerminal],
                "Pasta",
                somenteLeitura,
                Diretorio: true);
        }

        var nome = SistemaArquivos.NomeDe(norm).ToLowerInvariant();
        if (nome.EndsWith(".html", StringComparison.Ordinal) || nome.EndsWith(".htm", StringComparison.Ordinal))
        {
            return new AssociacaoArquivo(
                AppEditor,
                [AppArquivos, AppTerminal],
                "Página HTML",
                somenteLeitura,
                Diretorio: false);
        }
        if (nome.EndsWith(".log", StringComparison.Ordinal))
        {
            return new AssociacaoArquivo(
                AppEditor,
                [AppTerminal, AppArquivos],
                "Registro de eventos",
                somenteLeitura,
                Diretorio: false);
        }
        if (nome.EndsWith(".sh", StringComparison.Ordinal))
        {
            // Scripts abrem no editor para inspeção; nunca executam automaticamente.
            return new AssociacaoArquivo(
                AppEditor,
                [AppArquivos],
                "Script (somente inspeção)",
                somenteLeitura,
                Diretorio: false);
        }
        if (nome.EndsWith(".conf", StringComparison.Ordinal) || nome.EndsWith(".cfg", StringComparison.Ordinal)
            || nome.EndsWith(".config", StringComparison.Ordinal) || nome.EndsWith(".leases", StringComparison.Ordinal)
            || nome is "hosts" or "os-release" or "running-config")
        {
            return new AssociacaoArquivo(
                AppEditor,
                [AppTerminal, AppArquivos],
                SistemaArquivos.TipoDe(norm, false),
                somenteLeitura,
                Diretorio: false);
        }
        if (nome.EndsWith(".pdf", StringComparison.Ordinal) || nome.EndsWith(".zip", StringComparison.Ordinal)
            || nome.EndsWith(".tar", StringComparison.Ordinal) || nome.EndsWith(".gz", StringComparison.Ordinal))
        {
            return new AssociacaoArquivo(
                AppEditor,
                [AppArquivos],
                SistemaArquivos.TipoDe(norm, false),
                somenteLeitura,
                Diretorio: false);
        }
        return new AssociacaoArquivo(
            AppEditor,
            [AppTerminal, AppArquivos],
            SistemaArquivos.TipoDe(norm, false),
            somenteLeitura,
            Diretorio: false);
    }

    public static string NomeAplicativo(string id) => id switch
    {
        AppEditor => "Editor de texto",
        AppArquivos => "Arquivos",
        AppTerminal => "Terminal",
        AppNavegador => "Navegador",
        AppPapo => "Papo",
        AppCorreio => "Correio e chamados",
        AppRegistros => "Registros",
        AppRede => "Rede do laboratório",
        _ => id,
    };

    /// <summary>
    /// Verifica se uma URL HTTP é válida e segura dentro do ambiente simulado.
    /// Rejeita esquemas externos ou executáveis (file://, javascript:, https externa, etc.).
    /// </summary>
    public static bool UrlSimuladaValida(string? url)
    {
        if (string.IsNullOrWhiteSpace(url)) return false;
        var limpa = url.Trim();
        if (!limpa.StartsWith("http://", StringComparison.OrdinalIgnoreCase)) return false;
        return WebSimulada.Endereco(limpa, out var uri) && uri.Scheme == "http";
    }

    [GeneratedRegex(@"http://[a-zA-Z0-9._:/?#\[\]@!$&'()*+,;=%-]+", RegexOptions.IgnoreCase)]
    private static partial Regex RegexUrl();

    [GeneratedRegex(@"(?<![a-zA-Z0-9:/_.-])/(?:etc|srv|var|home|root|www)(?:/[a-zA-Z0-9._-]+)+", RegexOptions.IgnoreCase)]
    private static partial Regex RegexCaminho();

    /// <summary>
    /// Extrai URLs simuladas e caminhos de arquivo reconhecíveis de uma mensagem ou documento.
    /// </summary>
    public static ImmutableList<ReferenciaTexto> ExtrairReferencias(string? texto)
    {
        if (string.IsNullOrWhiteSpace(texto)) return ImmutableList<ReferenciaTexto>.Empty;
        var vistos = new HashSet<string>(StringComparer.Ordinal);
        var builder = ImmutableList.CreateBuilder<ReferenciaTexto>();

        foreach (Match m in RegexUrl().Matches(texto))
        {
            var bruto = m.Value.TrimEnd('.', ',', ';', ')', ']', '>', '"', '\'');
            if (!UrlSimuladaValida(bruto)) continue;
            if (!vistos.Add("url:" + bruto)) continue;
            builder.Add(new ReferenciaTexto(TipoReferencia.UrlWeb, bruto, bruto));
        }

        foreach (Match m in RegexCaminho().Matches(texto))
        {
            var bruto = m.Value.TrimEnd('.', ',', ';', ')', ']', '>', '"', '\'');
            if (!SistemaArquivos.CaminhoValido(bruto)) continue;
            if (!vistos.Add("path:" + bruto)) continue;
            builder.Add(new ReferenciaTexto(TipoReferencia.CaminhoArquivo, bruto, bruto));
        }

        return builder.ToImmutable();
    }

    /// <summary>
    /// Formata um diagnóstico para envio explícito à Cobra.
    /// Nunca promove o texto compartilhado ao status de evidência verificada.
    /// </summary>
    public static string FormatarDiagnostico(ContextoDiagnostico ctx)
    {
        var maquina = Homelab.DaMaquina(ctx.Maquina).Nome;
        var cabecalho = $"[Diagnóstico · {ctx.Origem} · {maquina}";
        if (!string.IsNullOrWhiteSpace(ctx.ChamadoId)) cabecalho += $" · {ctx.ChamadoId}";
        cabecalho += "]";

        var partes = new List<string> { cabecalho };
        if (!string.IsNullOrWhiteSpace(ctx.Comando))
            partes.Add($"Cmd: {ctx.Comando.Trim()}");
        partes.Add($"Status: {ctx.Validade} (não verificado automaticamente)");

        var corpo = (ctx.Texto ?? "").ReplaceLineEndings(" ").Trim();
        var prefixo = string.Join(" | ", partes) + " — ";
        var espaco = Math.Max(40, Cobra.LimiteTexto - prefixo.Length);
        if (corpo.Length > espaco) corpo = corpo[..(espaco - 1)] + "…";
        var resultado = prefixo + corpo;
        return resultado.Length > Cobra.LimiteTexto ? resultado[..Cobra.LimiteTexto] : resultado;
    }

    /// <summary>
    /// Resolve o destino de uma notificação para o aplicativo correspondente.
    /// </summary>
    public static (string App, string? Detalhe)? DestinoAviso(Aviso aviso)
    {
        if (!string.IsNullOrEmpty(aviso.DestinoApp))
            return (aviso.DestinoApp, aviso.DestinoId);
        return aviso.Tipo switch
        {
            TipoAviso.Oferta or TipoAviso.Prazo or TipoAviso.Atraso or TipoAviso.Conclusao or TipoAviso.Incompleto
                => (AppCorreio, "chamados"),
            TipoAviso.Mensagem => (AppCorreio, "caixa"),
            TipoAviso.Tecnico => (AppRegistros, null),
            _ => null,
        };
    }

    /// <summary>
    /// Verifica se uma notificação revela um destino ainda indisponível (ex.: chamado inexistente).
    /// </summary>
    public static bool DestinoDisponivel(Aviso aviso, Rotina rotina)
    {
        var dest = DestinoAviso(aviso);
        if (dest is null) return false;
        if (dest.Value.App == AppCorreio && dest.Value.Detalhe is { } id && id is not ("chamados" or "caixa"))
            return rotina.Chamados.Any(c => c.Id == id) || rotina.Caixa.Any(m => m.Id == id);
        return true;
    }
}
