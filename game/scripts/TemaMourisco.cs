using Godot;

namespace Manguinhos.Jogo;

/// <summary>
/// Cores do MouriscoOS no padrão GNOME/Adwaita (libadwaita), em claro e escuro, e o <see cref="Theme"/> do Godot
/// montado a partir delas. As cores seguem as variáveis públicas da libadwaita (window_bg_color, view_bg_color,
/// headerbar_bg_color, accent_color...); nome e logo são do MouriscoOS (docs/IDENTIDADE_VISUAL.md, seção 3.1).
/// </summary>
public sealed record TemaMourisco(
    bool Escuro,
    Color FundoJanela,
    Color FundoVista,
    Color FundoBarraTitulo,
    Color FundoLateral,
    Color Texto,
    Color TextoApagado,
    Color Borda,
    Color Botao,
    Color BotaoSobre,
    Color BotaoApertado,
    Color Destaque,
    Color TextoDestaque,
    Color Sucesso,
    Color Alerta,
    Color Erro,
    Color Sombra,
    Color FundoTelaTopo,
    Color FundoTelaBase)
{
    /// <summary>Painel superior e dash do GNOME Shell: escuros nos dois temas.</summary>
    public static readonly Color FundoPainel = Color.FromHtml("#000000");
    public static readonly Color TextoPainel = Color.FromHtml("#ffffff");
    public static readonly Color FundoDash = new(1, 1, 1, 0.12f);

    /// <summary>Paleta do terminal com alto contraste nos temas claro e escuro.</summary>
    public sealed record PaletaTerminal(
        Color Fundo,
        Color FundoCampo,
        Color FundoBarra,
        Color FundoRemoto,
        Color TextoRemoto,
        Color Texto,
        Color Comando,
        Color Prompt,
        Color Apagado,
        Color Sucesso,
        Color Alerta,
        Color Erro,
        Color Borda);

    public static readonly PaletaTerminal TerminalClaro = new(
        Fundo: Color.FromHtml("#f6f5f4"),
        FundoCampo: Color.FromHtml("#ffffff"),
        FundoBarra: Color.FromHtml("#e7e5e4"),
        FundoRemoto: Color.FromHtml("#fff3cd"),
        TextoRemoto: Color.FromHtml("#6c4500"),
        Texto: Color.FromHtml("#1e1e1e"),
        Comando: Color.FromHtml("#111111"),
        Prompt: Color.FromHtml("#1a5fb4"),
        Apagado: Color.FromHtml("#5e5c64"),
        Sucesso: Color.FromHtml("#1a6b35"),
        Alerta: Color.FromHtml("#8c5e00"),
        Erro: Color.FromHtml("#a51d2d"),
        Borda: Color.FromHtml("#c0bfbc"));

    public static readonly PaletaTerminal TerminalEscuro = new(
        Fundo: Color.FromHtml("#1d1d20"),
        FundoCampo: new Color(1, 1, 1, 0.06f),
        FundoBarra: Color.FromHtml("#28282c"),
        FundoRemoto: Color.FromHtml("#4a3800"),
        TextoRemoto: Color.FromHtml("#f8e45c"),
        Texto: Color.FromHtml("#deddda"),
        Comando: Color.FromHtml("#ffffff"),
        Prompt: Color.FromHtml("#78aeed"),
        Apagado: Color.FromHtml("#9a9996"),
        Sucesso: Color.FromHtml("#8ff0a4"),
        Alerta: Color.FromHtml("#f8e45c"),
        Erro: Color.FromHtml("#ff7b63"),
        Borda: Color.FromHtml("#3d3d42"));

    public PaletaTerminal CoresTerminal => Escuro ? TerminalEscuro : TerminalClaro;

    /// <summary>Terminal: fundo escuro nos dois temas, como o Console do GNOME no perfil escuro.</summary>
    public static readonly Color FundoTerminal = Color.FromHtml("#1d1d20");
    public static readonly Color TextoTerminal = Color.FromHtml("#deddda");
    public static readonly Color PromptTerminal = Color.FromHtml("#78aeed");
    public static readonly Color ApagadoTerminal = Color.FromHtml("#9a9996");
    public static readonly Color AlertaTerminal = Color.FromHtml("#f8e45c");
    public static readonly Color ErroTerminal = Color.FromHtml("#ff7b63");

    public const int RaioJanela = 12;
    public const int RaioBotao = 6;
    public const int AlturaBarraTitulo = 46;
    public const int AlturaPainel = 32;

    public static readonly TemaMourisco Claro = new(
        Escuro: false,
        FundoJanela: Color.FromHtml("#fafafb"),
        FundoVista: Color.FromHtml("#ffffff"),
        FundoBarraTitulo: Color.FromHtml("#ffffff"),
        FundoLateral: Color.FromHtml("#ebebed"),
        Texto: new Color(0, 0, 0.024f, 0.8f),
        TextoApagado: new Color(0, 0, 0.024f, 0.68f),
        Borda: new Color(0, 0, 0.024f, 0.24f),
        Botao: new Color(0, 0, 0.024f, 0.08f),
        BotaoSobre: new Color(0, 0, 0.024f, 0.12f),
        BotaoApertado: new Color(0, 0, 0.024f, 0.24f),
        Destaque: Color.FromHtml("#3584e4"),
        TextoDestaque: Color.FromHtml("#1c71d8"),
        Sucesso: Color.FromHtml("#1b8553"),
        Alerta: Color.FromHtml("#9c6e03"),
        Erro: Color.FromHtml("#c30000"),
        Sombra: new Color(0, 0, 0, 0.25f),
        // Papel de parede do MouriscoOS: creme e terracota do Castelo (seção 3.2).
        FundoTelaTopo: Color.FromHtml("#E8D9B8"),
        FundoTelaBase: Color.FromHtml("#C2694A"));

    public static readonly TemaMourisco EscuroPadrao = new(
        Escuro: true,
        FundoJanela: Color.FromHtml("#222226"),
        FundoVista: Color.FromHtml("#1d1d20"),
        FundoBarraTitulo: Color.FromHtml("#2e2e32"),
        FundoLateral: Color.FromHtml("#2e2e32"),
        Texto: Color.FromHtml("#ffffff"),
        TextoApagado: new Color(1, 1, 1, 0.68f),
        Borda: new Color(1, 1, 1, 0.24f),
        Botao: new Color(1, 1, 1, 0.1f),
        BotaoSobre: new Color(1, 1, 1, 0.15f),
        BotaoApertado: new Color(1, 1, 1, 0.3f),
        Destaque: Color.FromHtml("#3584e4"),
        TextoDestaque: Color.FromHtml("#78aeed"),
        Sucesso: Color.FromHtml("#78e9ab"),
        Alerta: Color.FromHtml("#ffc252"),
        Erro: Color.FromHtml("#ff938c"),
        Sombra: new Color(0, 0, 0, 0.5f),
        FundoTelaTopo: Color.FromHtml("#3B2A33"),
        FundoTelaBase: Color.FromHtml("#7A3A2A"));

    public static StyleBoxFlat Caixa(Color fundo, int raio, int margemH = 0, int margemV = 0)
    {
        var s = new StyleBoxFlat { BgColor = fundo, AntiAliasing = true };
        s.SetCornerRadiusAll(raio);
        s.ContentMarginLeft = s.ContentMarginRight = margemH;
        s.ContentMarginTop = s.ContentMarginBottom = margemV;
        return s;
    }

    /// <summary>Fundo da janela: cantos arredondados, borda fina e sombra curta (sombra barata, sem blur extra).</summary>
    public StyleBoxFlat CaixaJanela()
    {
        var s = Caixa(FundoJanela, RaioJanela);
        s.BorderColor = Borda;
        s.SetBorderWidthAll(1);
        s.ShadowColor = Sombra;
        s.ShadowSize = 10;
        s.ShadowOffset = new Vector2(0, 2);
        return s;
    }

    public StyleBoxFlat CaixaBarraTitulo()
    {
        var s = Caixa(FundoBarraTitulo, 0, 8, 0);
        s.CornerRadiusTopLeft = s.CornerRadiusTopRight = RaioJanela;
        s.BorderColor = Borda;
        s.BorderWidthBottom = 1;
        return s;
    }

    /// <summary>Tema do Godot para os controles dentro das janelas: botões planos, campos com anel azul de foco, listas.</summary>
    public Theme Montar(int tamanho = 15)
    {
        var t = new Theme { DefaultFont = Paleta.AdwaitaSans, DefaultFontSize = tamanho };

        foreach (var tipo in new[] { "Button", "OptionButton", "MenuButton" })
        {
            t.SetStylebox("normal", tipo, Caixa(Botao, RaioBotao, 10, 5));
            t.SetStylebox("hover", tipo, Caixa(BotaoSobre, RaioBotao, 10, 5));
            t.SetStylebox("pressed", tipo, Caixa(BotaoApertado, RaioBotao, 10, 5));
            t.SetStylebox("hover_pressed", tipo, Caixa(BotaoApertado, RaioBotao, 10, 5));
            t.SetStylebox("disabled", tipo, Caixa(new Color(Botao, Botao.A * 0.5f), RaioBotao, 10, 5));
            t.SetStylebox("focus", tipo, new StyleBoxEmpty());
            foreach (var cor in new[] { "font_color", "font_hover_color", "font_pressed_color", "font_hover_pressed_color", "font_focus_color" })
                t.SetColor(cor, tipo, Texto);
            t.SetColor("font_disabled_color", tipo, TextoApagado);
            t.SetColor("icon_normal_color", tipo, Texto);
            t.SetColor("icon_hover_color", tipo, Texto);
            t.SetColor("icon_pressed_color", tipo, Texto);
        }

        // Botão de ação principal (suggested-action), como "Salvar" e "Verificar resultado".
        t.SetTypeVariation("BotaoSugerido", "Button");
        t.SetStylebox("normal", "BotaoSugerido", Caixa(Destaque, RaioBotao, 12, 5));
        t.SetStylebox("hover", "BotaoSugerido", Caixa(Destaque.Lightened(0.08f), RaioBotao, 12, 5));
        t.SetStylebox("pressed", "BotaoSugerido", Caixa(Destaque.Darkened(0.12f), RaioBotao, 12, 5));
        t.SetStylebox("disabled", "BotaoSugerido", Caixa(new Color(Destaque, 0.5f), RaioBotao, 12, 5));
        foreach (var cor in new[] { "font_color", "font_hover_color", "font_pressed_color", "font_hover_pressed_color", "font_focus_color" })
            t.SetColor(cor, "BotaoSugerido", Colors.White);

        // Botão redondo da barra de título (fechar).
        t.SetTypeVariation("BotaoFechar", "Button");
        t.SetStylebox("normal", "BotaoFechar", Caixa(Botao, 12, 4, 4));
        t.SetStylebox("hover", "BotaoFechar", Caixa(BotaoSobre, 12, 4, 4));
        t.SetStylebox("pressed", "BotaoFechar", Caixa(BotaoApertado, 12, 4, 4));
        t.SetColor("icon_normal_color", "BotaoFechar", Texto);
        t.SetColor("icon_hover_color", "BotaoFechar", Texto);
        t.SetColor("icon_pressed_color", "BotaoFechar", Texto);

        var campo = Caixa(FundoVista, RaioBotao, 9, 6);
        campo.BorderColor = Borda;
        campo.SetBorderWidthAll(1);
        var foco = new StyleBoxFlat { DrawCenter = false, BorderColor = new Color(Destaque, 0.5f), AntiAliasing = true };
        foco.SetBorderWidthAll(2);
        foco.SetCornerRadiusAll(RaioBotao);
        foreach (var tipo in new[] { "LineEdit", "TextEdit" })
        {
            t.SetStylebox("normal", tipo, campo);
            t.SetStylebox("read_only", tipo, Caixa(FundoJanela, RaioBotao, 9, 6));
            t.SetStylebox("focus", tipo, foco);
            t.SetColor("font_color", tipo, Texto);
            t.SetColor("font_readonly_color", tipo, Texto);
            t.SetColor("font_placeholder_color", tipo, TextoApagado);
            t.SetColor("caret_color", tipo, Texto);
            t.SetColor("selection_color", tipo, new Color(Destaque, 0.3f));
            t.SetColor("background_color", tipo, Colors.Transparent);
            t.SetColor("current_line_color", tipo, Colors.Transparent);
        }

        foreach (var tipo in new[] { "Button", "OptionButton", "MenuButton", "LineEdit", "TextEdit", "CheckButton", "CheckBox" }) t.SetStylebox("focus", tipo, foco);

        var lista = Caixa(FundoVista, RaioBotao, 4, 4);
        lista.BorderColor = Borda;
        lista.SetBorderWidthAll(1);
        t.SetStylebox("panel", "ItemList", lista);
        t.SetStylebox("focus", "ItemList", new StyleBoxEmpty());
        var selecao = Caixa(new Color(Destaque, 0.25f), RaioBotao, 6, 4);
        selecao.BorderColor = TextoDestaque;
        selecao.BorderWidthLeft = 3;
        t.SetStylebox("selected", "ItemList", selecao);
        t.SetStylebox("selected_focus", "ItemList", selecao);
        t.SetStylebox("hovered", "ItemList", Caixa(Botao, RaioBotao, 6, 4));
        t.SetStylebox("cursor", "ItemList", new StyleBoxEmpty());
        t.SetStylebox("cursor_unfocused", "ItemList", new StyleBoxEmpty());
        t.SetColor("font_color", "ItemList", Texto);
        t.SetColor("font_selected_color", "ItemList", Texto);
        t.SetColor("font_hovered_color", "ItemList", Texto);
        t.SetConstant("v_separation", "ItemList", 6);

        t.SetStylebox("panel", "PopupMenu", CaixaJanela());
        t.SetColor("font_color", "PopupMenu", Texto);
        t.SetColor("font_hover_color", "PopupMenu", Texto);
        t.SetColor("font_disabled_color", "PopupMenu", TextoApagado);
        t.SetColor("font_separator_color", "PopupMenu", Borda);
        t.SetStylebox("hover", "PopupMenu", Caixa(Botao, RaioBotao, 6, 4));

        t.SetColor("font_color", "Label", Texto);
        t.SetTypeVariation("RotuloApagado", "Label");
        t.SetColor("font_color", "RotuloApagado", TextoApagado);
        t.SetTypeVariation("RotuloTitulo", "Label");
        t.SetFont("font", "RotuloTitulo", Paleta.AdwaitaSansNegrito);
        t.SetColor("font_color", "RotuloTitulo", Texto);

        t.SetColor("default_color", "RichTextLabel", Texto);
        t.SetStylebox("normal", "RichTextLabel", new StyleBoxEmpty());

        foreach (var barra in new[] { "VScrollBar", "HScrollBar" })
        {
            t.SetStylebox("scroll", barra, new StyleBoxEmpty());
            t.SetStylebox("grabber", barra, Caixa(BotaoApertado, 4, 3, 3));
            t.SetStylebox("grabber_highlight", barra, Caixa(TextoApagado, 4, 3, 3));
            t.SetStylebox("grabber_pressed", barra, Caixa(Texto, 4, 3, 3));
        }

        t.SetStylebox("slider", "HSlider", Caixa(BotaoApertado, 4, 0, 3));
        t.SetStylebox("grabber_area", "HSlider", Caixa(Destaque, 4, 0, 3));
        t.SetStylebox("grabber_area_highlight", "HSlider", Caixa(Destaque.Lightened(0.08f), 4, 0, 3));

        foreach (var chave in new[] { "CheckButton", "CheckBox" })
        {
            t.SetStylebox("normal", chave, new StyleBoxEmpty());
            t.SetStylebox("hover", chave, new StyleBoxEmpty());
            t.SetStylebox("pressed", chave, new StyleBoxEmpty());
            t.SetStylebox("hover_pressed", chave, new StyleBoxEmpty());
            t.SetStylebox("focus", chave, foco);
            foreach (var cor in new[] { "font_color", "font_hover_color", "font_pressed_color", "font_hover_pressed_color", "font_focus_color" })
                t.SetColor(cor, chave, Texto);
        }
        return t;
    }
}
