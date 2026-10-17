using Godot;

namespace Manguinhos.Jogo;

/// <summary>Cores e fontes do guia docs/IDENTIDADE_VISUAL.md (seções 3 e 6), num lugar só.</summary>
public static class Paleta
{
    // Verde-fósforo da estação antiga (seção 3.1). A tela do PC agora usa TemaMourisco (Adwaita);
    // estas cores continuam no HUD, no celular e no tutorial até essas telas mudarem.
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
    public static readonly Color VerdePortao = Color.FromHtml("#2F7D5B");
    public static readonly Color AmareloComercio = Color.FromHtml("#F2C230");
    public static readonly Color TerracotaCastelo = Color.FromHtml("#C2694A");
    public static readonly Color CremeCastelo = Color.FromHtml("#E8D9B8");
    public static readonly Color CobreOxidado = Color.FromHtml("#6FA58C");
    public static readonly Color CinzaConcreto = Color.FromHtml("#8C8C88");
    public static readonly Color FioPreto = Color.FromHtml("#1E1E22");
    public static readonly Color CeuMeioDia = Color.FromHtml("#9FD3F0");
    public static readonly Color Sodio = Color.FromHtml("#F29A3A");
    public static readonly Color SolDia = Color.FromHtml("#FFE9C7");

    // Objetos do quarto. Não estão no guia; ficam aqui até virarem decisão.
    public static readonly Color Argamassa = Color.FromHtml("#8E8A80");
    public static readonly Color Ceramica = Color.FromHtml("#B7A48C");
    public static readonly Color RejunteCeramica = Color.FromHtml("#8A7C6A");
    public static readonly Color Madeira = Color.FromHtml("#8B6440");
    public static readonly Color MadeiraClara = Color.FromHtml("#A7845C");
    public static readonly Color PlasticoBranco = Color.FromHtml("#E9E6DC");
    public static readonly Color BegePc = Color.FromHtml("#CFC6B0");
    public static readonly Color ChapaAco = Color.FromHtml("#9A9A96");
    public static readonly Color Grafite = Color.FromHtml("#2A2A2C");
    public static readonly Color PlacaMae = Color.FromHtml("#2F6B3A");
    public static readonly Color Lencol = Color.FromHtml("#5B7FA6");
    public static readonly Color Mochila = Color.FromHtml("#3B4A5C");
    public static readonly Color Papelao = Color.FromHtml("#B08A5A");

    static SystemFont? _interface, _mono, _letreiro;
    static Font? _adwaitaSans, _adwaitaSansNegrito, _adwaitaMono;

    /// <summary>Adwaita Sans embarcada (game/fontes/, OFL 1.1). Fonte variável: o peso sai de <see cref="FontVariation"/>.</summary>
    public static Font AdwaitaSans => _adwaitaSans ??= GD.Load<FontFile>("res://fontes/AdwaitaSans-Regular.ttf");

    public static Font AdwaitaSansNegrito => _adwaitaSansNegrito ??= new FontVariation
    {
        BaseFont = AdwaitaSans,
        VariationOpentype = new Godot.Collections.Dictionary { { TextServerManager.GetPrimaryInterface().NameToTag("wght"), 700 } },
    };

    /// <summary>Adwaita Mono embarcada (game/fontes/, OFL 1.1), para o terminal e os arquivos.</summary>
    public static Font AdwaitaMono => _adwaitaMono ??= GD.Load<FontFile>("res://fontes/AdwaitaMono-Regular.ttf");

    /// <summary>Ícone simbólico branco de game/icones/ (CC0); a cor vem de <c>Modulate</c> ou de icon_*_color.</summary>
    public static Texture2D Icone(string nome) => GD.Load<Texture2D>($"res://icones/{nome}.svg");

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
