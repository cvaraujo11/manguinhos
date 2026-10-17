using Godot;

namespace Manguinhos.Jogo;

/// <summary>Cores e fontes do guia docs/IDENTIDADE_VISUAL.md (seções 3 e 6), num lugar só.</summary>
public static class Paleta
{
    // Estação NODO (seção 3.1).
    public static readonly Color Fosforo = Color.FromHtml("#8CF2A6");
    public static readonly Color FundoEstacao = Color.FromHtml("#0A1410");
    public static readonly Color FosforoApagado = Color.FromHtml("#4F8A63");
    public static readonly Color AmbarAlerta = Color.FromHtml("#F2C14E");
    public static readonly Color VermelhoTijolo = Color.FromHtml("#E0674A");
    public static readonly Color AzulEstacao = Color.FromHtml("#5AB4E6");

    // Bairro e interiores (seção 3.2).
    public static readonly Color TijoloCru = Color.FromHtml("#B5653F");
    public static readonly Color RebocoGasto = Color.FromHtml("#D9CBB0");
    public static readonly Color AzulCaixaDagua = Color.FromHtml("#3E8FCB");
    public static readonly Color AmareloComercio = Color.FromHtml("#F2C230");
    public static readonly Color FioPreto = Color.FromHtml("#1E1E22");

    static SystemFont? _interface, _mono, _letreiro;

    /// <summary>Interface (botões, títulos, objetivos). Atkinson Hyperlegible quando instalada; ainda não embarcada.</summary>
    public static Font Interface => _interface ??= new SystemFont
    {
        FontNames = new[] { "Atkinson Hyperlegible", "Noto Sans", "DejaVu Sans", "Liberation Sans", "sans-serif" },
    };

    public static Font Mono => _mono ??= new SystemFont
    {
        FontNames = new[] { "JetBrains Mono", "IBM Plex Mono", "DejaVu Sans Mono", "Liberation Mono", "monospace" },
    };

    /// <summary>Letreiro do título. Bebas Neue no protótipo, com alternativas condensadas.</summary>
    public static Font Letreiro => _letreiro ??= new SystemFont
    {
        FontNames = new[] { "Bebas Neue", "DejaVu Sans Condensed", "Liberation Sans Narrow", "sans-serif" },
        FontWeight = 700,
    };

    public static Theme Tema(int tamanho = 17) => new() { DefaultFont = Interface, DefaultFontSize = tamanho };

    public static StyleBoxFlat Caixa(Color fundo, Color? borda = null, int margem = 16, int raio = 6)
    {
        var s = new StyleBoxFlat { BgColor = fundo };
        s.SetContentMarginAll(margem);
        s.SetCornerRadiusAll(raio);
        if (borda is { } b)
        {
            s.BorderColor = b;
            s.SetBorderWidthAll(2);
        }
        return s;
    }

    public static Label Rotulo(string texto, Color cor, int tamanho, Font? fonte = null)
    {
        var l = new Label { Text = texto, AutowrapMode = TextServer.AutowrapMode.WordSmart };
        l.AddThemeColorOverride("font_color", cor);
        l.AddThemeFontSizeOverride("font_size", tamanho);
        if (fonte is not null) l.AddThemeFontOverride("font", fonte);
        return l;
    }
}
