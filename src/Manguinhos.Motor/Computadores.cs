using System.Collections.Immutable;

namespace Manguinhos.Motor;

public sealed record PerfilComputador(MaquinaId Id, Local Local, string Rede, string Instituicao);
public sealed record GeometriaJanela(float X, float Y, float Largura, float Altura, int Modo, bool Visivel = false);
public sealed record PosicaoAtalho(int Coluna, int Linha);
public sealed record EdicaoEstacao(string Texto, string Base);
public sealed record DocumentoAbertoEstacao(MaquinaId Maquina, string Caminho, int Linha = 0, int Coluna = 0, double Rolagem = 0);

/// <summary>Estado local de uma estação. Dados dos serviços e da pessoa continuam no mundo compartilhado.</summary>
public sealed record EstadoEstacao
{
    public bool ImportarPreferenciasLegadas { get; init; }
    public bool Escuro { get; init; }
    public string Fundo { get; init; } = "castelo";
    public string Acento { get; init; } = "terracota";
    public int Texto { get; init; } = 15;
    public int Escala { get; init; } = 100;
    public ImmutableList<string>? AtalhosDesktop { get; init; }
    public ImmutableSortedDictionary<string, PosicaoAtalho>? PosicoesAtalhos { get; init; }
    public ImmutableSortedSet<string>? AplicativosEmExecucao { get; init; }
    public ImmutableList<string>? HistoricoTerminal { get; init; }
    public string? DiretorioAtual { get; init; }
    public string? ModoArquivos { get; init; }
    public ImmutableList<string>? HistoricoArquivos { get; init; }
    public int IndiceHistoricoArquivos { get; init; } = -1;
    public ImmutableList<DocumentoAbertoEstacao>? DocumentosAbertos { get; init; }
    public string? DocumentoAtivo { get; init; }
    public string? Usuario { get; init; }
    public MaquinaId Terminal { get; init; }
    public MaquinaId Arquivos { get; init; }
    public string? Caminho { get; init; }
    public string JanelaAtiva { get; init; } = "Terminal";
    public string RascunhoPapo { get; init; } = "";
    public ImmutableSortedDictionary<string, GeometriaJanela> Janelas { get; init; } = ImmutableSortedDictionary<string, GeometriaJanela>.Empty;
    public ImmutableSortedDictionary<string, EdicaoEstacao> Edicoes { get; init; } = ImmutableSortedDictionary<string, EdicaoEstacao>.Empty;
    public ImmutableList<string> Navegacao { get; init; } = ImmutableList<string>.Empty;
    public int Pagina { get; init; } = -1;
}

/// <summary>Identidades estáveis: a cena monta uma vista, nunca recria o computador.</summary>
public static class Computadores
{
    public const string Protagonista = "protagonista";
    public static readonly ImmutableArray<PerfilComputador> Perfis = Enum.GetValues<MaquinaId>().Select(id =>
        GraficaBairro.EhDaGrafica(id) ? new PerfilComputador(id, Local.Grafica, "grafica", "Gráfica do bairro") :
        LaboratorioColegio.EhDoLaboratorio(id) ? new PerfilComputador(id, Local.Colegio, "colegio", "Colégio Imperial") :
        RedeTelecentro.Contem(id) ? new PerfilComputador(id, Local.Telecentro, RedeTelecentro.Posto(id).Rede, "Telecentro · Fundação Manguinhos") :
        new PerfilComputador(id, Local.Quarto, "casa", "Homelab de casa")).ToImmutableArray();

    public static PerfilComputador Perfil(MaquinaId id) => Perfis.First(p => p.Id == id);
    public static EstadoEstacao Inicial(MaquinaId id) => new()
    {
        Terminal = id, Arquivos = id,
        Usuario = id == MaquinaId.Pc ? Protagonista : null,
        Fundo = Perfil(id).Local == Local.Quarto ? "castelo" : "cabos",
        Acento = Perfil(id).Local == Local.Colegio ? "azul" : "terracota",
    };
    public static ImmutableSortedDictionary<MaquinaId, EstadoEstacao> Criar() =>
        Perfis.ToImmutableSortedDictionary(p => p.Id, p => Inicial(p.Id));
    public static EstadoEstacao Estado(Mundo m, MaquinaId id) => m.Estacoes.TryGetValue(id, out var e) ? e : Inicial(id);
    public static bool Presencial(Mundo m, MaquinaId id) => Enum.IsDefined(id) && Perfil(id).Local == m.Local;

    public static bool RedeDisponivel(Mundo m, MaquinaId origem) => Perfil(origem).Local switch
    {
        Local.Quarto => !Homelab.SemRede(m, origem),
        Local.Colegio => LaboratorioColegio.TemLink(m.Laboratorio, origem),
        Local.Telecentro => true,
        _ => !m.Grafica.RoteadorTravado,
    };

    public static bool Acessivel(Mundo m, MaquinaId origem, MaquinaId destino)
    {
        if (!Presencial(m, origem) || !Enum.IsDefined(destino)) return false;
        if (origem == destino) return true;
        // O esgotamento da tabela de conexões interrompe a saída, mas a LAN da gráfica continua ativa.
        if (GraficaBairro.EhDaGrafica(origem) && GraficaBairro.EhDaGrafica(destino)) return true;
        if (!RedeDisponivel(m, origem)) return false;
        if (Perfil(origem).Rede == Perfil(destino).Rede) return RedeDisponivel(m, destino);
        return Perfil(origem).Local == Local.Quarto && GraficaBairro.EhDaGrafica(destino) && GraficaBairro.RemotoDisponivel(m);
    }

    public static Resultado Guardar(Mundo m, MaquinaId id, EstadoEstacao e)
    {
        if (!Presencial(m, id)) return new(m, "Esta estação só pode ser usada no seu local.", false);
        if (Problema(e) is { } problema) return new(m, problema, false);
        if (Estado(m, id) == e) return new(m, "");
        // Aparência e sessão não invalidam evidências técnicas de redes ou serviços.
        return new(m with { Estacoes = m.Estacoes.SetItem(id, e) }, "");
    }

    public static string? Problema(EstadoEstacao e)
    {
        if (e.Fundo is not ("castelo" or "bairro" or "cabos") || e.Acento is not ("terracota" or "cobre" or "azul" or "violeta") || e.Texto is not (15 or 17 or 19))
            return "Preferências de estação inválidas.";
        if (e.Usuario is not (null or Protagonista) || !Enum.IsDefined(e.Terminal) || !Enum.IsDefined(e.Arquivos) || e.JanelaAtiva is null || e.RascunhoPapo is null || e.RascunhoPapo.Length > Cobra.LimiteTexto) return "Sessão de estação inválida.";
        if (e.Escala is not (80 or 100 or 125 or 150)) return "Escala da estação inválida.";
        if (e.AplicativosEmExecucao is { } aplicativos && (aplicativos.Any(a => string.IsNullOrWhiteSpace(a) || a.Length > 64) || aplicativos.Count > 32)) return "Aplicativos da estação inválidos.";
        if (e.HistoricoTerminal is { } hist && (hist.Count > TerminalProdutividade.LimiteHistorico || hist.Any(h => string.IsNullOrWhiteSpace(h) || h.Length > TerminalProdutividade.LimiteTamanhoComando))) return "Histórico de terminal inválido.";
        if (e.DiretorioAtual is not null && !SistemaArquivos.CaminhoValido(e.DiretorioAtual)) return "Diretório atual inválido.";
        if (e.ModoArquivos is not (null or "lista" or "icones")) return "Modo de visualização de arquivos inválido.";
        if (e.HistoricoArquivos is { } histArq && (histArq.Count > SistemaArquivos.LimiteHistorico || histArq.Any(p => !SistemaArquivos.CaminhoValido(p)) || e.IndiceHistoricoArquivos < -1 || e.IndiceHistoricoArquivos >= histArq.Count))
            return "Histórico de navegação de arquivos inválido.";
        if (e.HistoricoArquivos is null && e.IndiceHistoricoArquivos != -1) return "Índice de histórico de arquivos inválido.";
        if (e.DocumentosAbertos is { } docs && (docs.Count > SistemaArquivos.LimiteDocumentosAbertos || docs.Any(d => d is null || !Enum.IsDefined(d.Maquina) || !SistemaArquivos.CaminhoValido(d.Caminho) || d.Linha < 0 || d.Coluna < 0 || !double.IsFinite(d.Rolagem) || d.Rolagem < 0)))
            return "Documentos abertos da estação inválidos.";
        if (e.DocumentoAtivo is { } ativo && ativo.Length > SistemaArquivos.LimiteTamanhoCaminho + 64) return "Documento ativo inválido.";
        if (e.AtalhosDesktop is { } atalhos && (atalhos.Count > 32 || atalhos.Any(a => string.IsNullOrWhiteSpace(a) || a.Length > 64) || atalhos.Distinct(StringComparer.Ordinal).Count() != atalhos.Count)) return "Atalhos da estação inválidos.";
        if (e.PosicoesAtalhos is { } posicoes && (posicoes.Count > 32 || posicoes.Any(p => string.IsNullOrWhiteSpace(p.Key) || p.Key.Length > 64 || p.Value is null || p.Value.Coluna is < 0 or > 64 || p.Value.Linha is < 0 or > 64))) return "Disposição dos atalhos inválida.";
        if (e.Janelas is null || e.Edicoes is null || e.Navegacao is null || e.Navegacao.Count > 50 || e.Pagina < -1 || e.Pagina >= e.Navegacao.Count || e.Navegacao.Any(u => u is null || u.Length > 2048)) return "Estado de estação inválido.";
        if (e.Janelas.Values.Any(j => j is null || !float.IsFinite(j.X) || !float.IsFinite(j.Y) || !float.IsFinite(j.Largura) || !float.IsFinite(j.Altura) || j.Largura < 0 || j.Altura < 0 || j.Modo is < 0 or > 3)) return "Geometria de estação inválida.";
        if (e.Edicoes.Values.Any(d => d is null || d.Texto is null || d.Base is null)) return "Rascunho de estação inválido.";
        return null;
    }
}
