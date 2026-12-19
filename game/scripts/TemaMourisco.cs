using Godot;

namespace Manguinhos.Jogo;

/// <summary>Tokens e componentes do desktop. Ver docs/mourisco-design-system.md.</summary>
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
    public const int Xs = 4, Sm = 8, Md = 12, Lg = 16, Xl = 24, RaioPainel = 10;
    public const int Corpo = 13, Legenda = 11, Secao = 15, Pagina = 22;
    public Color Foco => Color.FromHtml(Escuro ? "#E07A5F" : "#B6482A");
    public Color Desabilitado => Color.FromHtml(Escuro ? "#7A736C" : "#9A928A");
    public Color Flutuante => Color.FromHtml(Escuro ? "#121110CC" : "#F4EDE4CC");
    public Color Selecao => new(Destaque, Escuro ? .15f : .12f);
    public Color Secundario => Color.FromHtml(Escuro ? "#4E9A84" : "#2F6F5E");
    public static readonly Font Sans = GD.Load<FontFile>("res://fontes/Cantarell-VF.otf");
    public static readonly Font Medio = Peso(500), Seminegrito = Peso(600);
    public static readonly Font Mono = GD.Load<FontFile>("res://fontes/FiraCode-Regular.ttf");
    public static readonly Font MonoForte = GD.Load<FontFile>("res://fontes/FiraCode-SemiBold.ttf");
    static Font Peso(int peso) => new FontVariation
    {
        BaseFont = Sans,
        VariationOpentype = new Godot.Collections.Dictionary { { TextServerManager.GetPrimaryInterface().NameToTag("wght"), peso } },
    };

    public static readonly Color FundoPainel = Color.FromHtml("#121110");
    public static readonly Color TextoPainel = Color.FromHtml("#ffffff");
    public sealed record PaletaTerminal(Color Fundo, Color Texto, Color Comando, Color Prompt,
        Color Apagado, Color Sucesso, Color Alerta, Color Erro);

    static PaletaTerminal Terminal(string fundo) => new(Color.FromHtml(fundo), Color.FromHtml("#B6AEA6"),
        Color.FromHtml("#F3EFEA"), Color.FromHtml("#81C6B4"), Color.FromHtml("#B6AEA6"),
        Color.FromHtml("#57B887"), Color.FromHtml("#E5A93C"), Color.FromHtml("#F1847C"));
    public static readonly PaletaTerminal TerminalClaro = Terminal("#18191B"), TerminalEscuro = Terminal("#151516");
    public PaletaTerminal CoresTerminal => Escuro ? TerminalEscuro : TerminalClaro;
    public static Color FundoTerminal => TerminalEscuro.Fundo;
    public static Color TextoTerminal => TerminalEscuro.Texto;
    public static Color PromptTerminal => TerminalEscuro.Prompt;
    public static Color ApagadoTerminal => TerminalEscuro.Apagado;
    public static Color AlertaTerminal => TerminalEscuro.Alerta;
    public static Color ErroTerminal => TerminalEscuro.Erro;

    public const int RaioJanela = 12;
    public const int RaioBotao = 6;
    public const int AlturaBarraTitulo = 40;
    public const int AlturaPainel = 32;

    public static readonly TemaMourisco Claro = new(
        Escuro: false,
        FundoJanela: Color.FromHtml("#FAF8F5"),
        FundoVista: Color.FromHtml("#FFFFFF"),
        FundoBarraTitulo: Color.FromHtml("#FFFFFF"),
        FundoLateral: Color.FromHtml("#F0ECE6"),
        Texto: Color.FromHtml("#1F1C1A"),
        TextoApagado: Color.FromHtml("#57504A"),
        Borda: Color.FromHtml("#1C191718"),
        Botao: new Color(0, 0, 0.024f, 0.08f),
        BotaoSobre: new Color(0, 0, 0.024f, 0.12f),
        BotaoApertado: new Color(0, 0, 0.024f, 0.24f),
        Destaque: Color.FromHtml("#B6482A"),
        TextoDestaque: Color.FromHtml("#B6482A"),
        Sucesso: Color.FromHtml("#247A4F"),
        Alerta: Color.FromHtml("#A66A00"),
        Erro: Color.FromHtml("#B8322A"),
        Sombra: Color.FromHtml("#00000048"),
        // Papel de parede do MouriscoOS: creme e terracota do Castelo (seção 3.2).
        FundoTelaTopo: Color.FromHtml("#E8D9B8"),
        FundoTelaBase: Color.FromHtml("#C2694A"));

    public static readonly TemaMourisco EscuroPadrao = new(
        Escuro: true,
        FundoJanela: Color.FromHtml("#1E1D1C"),
        FundoVista: Color.FromHtml("#2C2A28"),
        FundoBarraTitulo: Color.FromHtml("#2C2A28"),
        FundoLateral: Color.FromHtml("#252322"),
        Texto: Color.FromHtml("#F3EFEA"),
        TextoApagado: Color.FromHtml("#B6AEA6"),
        Borda: Color.FromHtml("#FFFFFF14"),
        Botao: new Color(1, 1, 1, 0.1f),
        BotaoSobre: new Color(1, 1, 1, 0.15f),
        BotaoApertado: new Color(1, 1, 1, 0.3f),
        Destaque: Color.FromHtml("#D96B4B"),
        TextoDestaque: Color.FromHtml("#D96B4B"),
        Sucesso: Color.FromHtml("#57B887"),
        Alerta: Color.FromHtml("#E5A93C"),
        Erro: Color.FromHtml("#E0635A"),
        Sombra: Color.FromHtml("#00000048"),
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
        s.ShadowSize = 18;
        s.ShadowOffset = new Vector2(0, 6);
        return s;
    }

    public StyleBoxFlat Sobreposicao()
    {
        var caixa = Caixa(FundoVista, RaioPainel, Md, Md);
        caixa.ShadowColor = Sombra;
        caixa.ShadowSize = Md;
        caixa.BorderColor = Borda;
        caixa.SetBorderWidthAll(1);
        return caixa;
    }

    public StyleBoxFlat CartaoAviso(Color tom)
    {
        var caixa = Sobreposicao();
        caixa.BorderColor = tom;
        caixa.SetBorderWidthAll(0);
        caixa.BorderWidthLeft = 3;
        return caixa;
    }

    public StyleBoxFlat Aba(bool ativa)
    {
        var estilo = Caixa(ativa ? Selecao : Colors.Transparent, RaioBotao, Sm, 2);
        estilo.BorderColor = Destaque;
        estilo.BorderWidthBottom = ativa ? 2 : 0;
        return estilo;
    }

    public StyleBoxFlat Lateral() => Caixa(FundoLateral, 0, Sm, Sm);

    public StyleBoxFlat BotaoPlano(bool ativo = false) =>
        Caixa(ativo ? Selecao : Colors.Transparent, RaioBotao, Sm, Xs);

    public StyleBoxFlat CaixaSemBorda(Color fundo, int margemH = 0, int margemV = 0) =>
        Caixa(fundo, 0, margemH, margemV);

    public StyleBoxFlat CaixaBarraTitulo()
    {
        var s = Caixa(FundoBarraTitulo, 0, 8, 0);
        s.CornerRadiusTopLeft = s.CornerRadiusTopRight = RaioJanela;
        s.BorderColor = Borda;
        s.BorderWidthBottom = 1;
        return s;
    }

    /// <summary>Tema do Godot para os controles dentro das janelas: botões planos, campos com anel de foco, listas.</summary>
    public Theme Montar(int tamanho = Corpo)
    {
        var t = new Theme { DefaultFont = Sans, DefaultFontSize = tamanho };

        foreach (var tipo in new[] { "Button", "OptionButton", "MenuButton" })
        {
            t.SetStylebox("normal", tipo, Caixa(Botao, RaioBotao, Sm, Xs));
            t.SetStylebox("hover", tipo, Caixa(BotaoSobre, RaioBotao, Sm, Xs));
            t.SetStylebox("pressed", tipo, Caixa(BotaoApertado, RaioBotao, Sm, Xs));
            t.SetStylebox("hover_pressed", tipo, Caixa(BotaoApertado, RaioBotao, Sm, Xs));
            t.SetStylebox("disabled", tipo, Caixa(new Color(Botao, Botao.A * 0.5f), RaioBotao, Sm, Xs));
            foreach (var cor in new[] { "font_color", "font_hover_color", "font_pressed_color", "font_hover_pressed_color", "font_focus_color" })
                t.SetColor(cor, tipo, Texto);
            t.SetColor("font_disabled_color", tipo, Desabilitado);
            t.SetColor("icon_normal_color", tipo, Texto);
            t.SetColor("icon_hover_color", tipo, Texto);
            t.SetColor("icon_pressed_color", tipo, Texto);
        }

        // Botão de ação principal (suggested-action), como "Salvar" e "Verificar resultado".
        t.SetTypeVariation("BotaoSugerido", "Button");
        var tintaAcao = Destaque.Luminance > .45f ? Color.FromHtml("#121110") : Colors.White;
        t.SetStylebox("normal", "BotaoSugerido", Caixa(Destaque, RaioBotao, 12, 4));
        t.SetStylebox("hover", "BotaoSugerido", Caixa(Destaque.Lightened(0.08f), RaioBotao, 12, 4));
        t.SetStylebox("pressed", "BotaoSugerido", Caixa(Destaque.Darkened(0.12f), RaioBotao, 12, 4));
        t.SetStylebox("disabled", "BotaoSugerido", Caixa(new Color(Destaque, 0.5f), RaioBotao, 12, 4));
        foreach (var cor in new[] { "font_color", "font_hover_color", "font_pressed_color", "font_hover_pressed_color", "font_focus_color" })
            t.SetColor(cor, "BotaoSugerido", tintaAcao);

        // Botão redondo da barra de título (fechar).
        t.SetTypeVariation("BotaoFechar", "Button");
        t.SetStylebox("normal", "BotaoFechar", Caixa(Botao, 13, 0, 0));
        t.SetStylebox("hover", "BotaoFechar", Caixa(BotaoSobre, 13, 0, 0));
        t.SetStylebox("pressed", "BotaoFechar", Caixa(BotaoApertado, 13, 0, 0));
        t.SetColor("icon_normal_color", "BotaoFechar", Texto);
        t.SetColor("icon_hover_color", "BotaoFechar", Texto);
        t.SetColor("icon_pressed_color", "BotaoFechar", Texto);

        var campo = Caixa(FundoVista, RaioBotao, Sm, Xs);
        campo.BorderColor = Borda;
        campo.SetBorderWidthAll(1);
        var foco = new StyleBoxFlat { DrawCenter = false, BorderColor = Foco, AntiAliasing = true };
        foco.SetBorderWidthAll(2);
        foco.SetCornerRadiusAll(RaioBotao);
        foreach (var tipo in new[] { "LineEdit", "TextEdit" })
        {
            t.SetStylebox("normal", tipo, campo);
            t.SetStylebox("read_only", tipo, Caixa(FundoJanela, RaioBotao, Sm, Xs));
            t.SetStylebox("focus", tipo, foco);
            t.SetColor("font_color", tipo, Texto);
            t.SetColor("font_readonly_color", tipo, Texto);
            t.SetColor("font_placeholder_color", tipo, TextoApagado);
            t.SetColor("caret_color", tipo, Texto);
            t.SetColor("selection_color", tipo, new Color(Destaque, 0.3f));
            t.SetColor("background_color", tipo, Colors.Transparent);
            t.SetColor("current_line_color", tipo, Colors.Transparent);
        }

        // CodeEdit: superfície limpa sem borda de formulário externa, números de linha discretos.
        t.SetStylebox("normal", "CodeEdit", Caixa(FundoJanela, 0, Sm, Xs));
        t.SetStylebox("read_only", "CodeEdit", Caixa(FundoJanela, 0, Sm, Xs));
        t.SetStylebox("focus", "CodeEdit", Caixa(FundoJanela, 0, Sm, Xs));
        t.SetColor("font_color", "CodeEdit", Texto);
        t.SetColor("font_readonly_color", "CodeEdit", TextoApagado);
        t.SetColor("caret_color", "CodeEdit", Destaque);
        t.SetColor("selection_color", "CodeEdit", new Color(Destaque, Escuro ? 0.35f : 0.25f));
        t.SetColor("current_line_color", "CodeEdit", new Color(Texto, Escuro ? 0.05f : 0.04f));
        t.SetColor("line_number_color", "CodeEdit", TextoApagado);
        t.SetColor("line_number_background_color", "CodeEdit", Colors.Transparent);
        t.SetColor("background_color", "CodeEdit", Colors.Transparent);
        t.SetConstant("line_spacing", "CodeEdit", 4);

        // Tree: sem contorno colorido em volta do painel inteiro.
        t.SetStylebox("panel", "Tree", Caixa(Colors.Transparent, 0, 4, 4));
        t.SetStylebox("focus", "Tree", new StyleBoxEmpty());
        var selArvore = Caixa(Selecao, RaioBotao, 6, 3);
        t.SetStylebox("selected", "Tree", selArvore);
        t.SetStylebox("selected_focus", "Tree", selArvore);
        var selFocoArvore = Caixa(Selecao, RaioBotao, 6, 3);
        selFocoArvore.BorderColor = Foco;
        selFocoArvore.SetBorderWidthAll(2);
        t.SetStylebox("cursor", "Tree", selFocoArvore);
        t.SetStylebox("cursor_unfocused", "Tree", new StyleBoxEmpty());
        t.SetColor("font_color", "Tree", Texto);
        t.SetColor("font_selected_color", "Tree", Texto);
        t.SetColor("font_hovered_color", "Tree", Texto);
        t.SetColor("font_disabled_color", "Tree", Desabilitado);
        t.SetColor("title_button_color", "Tree", TextoApagado);
        t.SetColor("guide_color", "Tree", Colors.Transparent);
        t.SetColor("relationship_line_color", "Tree", Borda);
        t.SetStylebox("title_button_normal", "Tree", Caixa(Colors.Transparent, 0, 6, 4));
        t.SetStylebox("title_button_hover", "Tree", Caixa(Botao, 0, 6, 4));
        t.SetStylebox("title_button_pressed", "Tree", Caixa(BotaoApertado, 0, 6, 4));
        t.SetConstant("v_separation", "Tree", 6);
        t.SetConstant("h_separation", "Tree", 6);
        t.SetConstant("item_margin", "Tree", 16);

        // Divisórias sutis de 1px.
        var linhaH = new StyleBoxLine { Color = Borda, Thickness = 1 };
        var linhaV = new StyleBoxLine { Color = Borda, Thickness = 1, Vertical = true };
        t.SetStylebox("separator", "HSeparator", linhaH);
        t.SetStylebox("separator", "VSeparator", linhaV);
        t.SetStylebox("split_bar_background", "HSplitContainer", Caixa(Borda, 0));
        t.SetConstant("separation", "HSplitContainer", 1);

        foreach (var tipo in new[] { "Button", "OptionButton", "MenuButton", "LineEdit", "TextEdit", "CheckButton", "CheckBox" }) t.SetStylebox("focus", tipo, foco);

        var lista = Caixa(FundoVista, RaioBotao, 4, 4);
        lista.BorderColor = Borda;
        lista.SetBorderWidthAll(1);
        t.SetStylebox("panel", "ItemList", lista);
        t.SetStylebox("focus", "ItemList", foco);
        var selecao = Caixa(Selecao, RaioBotao, 6, 4);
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

        foreach (var (nome, tom) in new[] { ("AvisoErro", Erro), ("AvisoSucesso", Sucesso), ("AvisoAlerta", Alerta) })
        {
            t.SetTypeVariation(nome, "PanelContainer");
            t.SetStylebox("panel", nome, CartaoAviso(tom));
        }

        t.SetStylebox("panel", "PopupMenu", Sobreposicao());
        t.SetColor("font_color", "PopupMenu", Texto);
        t.SetColor("font_hover_color", "PopupMenu", Texto);
        t.SetColor("font_disabled_color", "PopupMenu", TextoApagado);
        t.SetColor("font_separator_color", "PopupMenu", Borda);
        t.SetStylebox("hover", "PopupMenu", Caixa(Botao, RaioBotao, 6, 4));

        t.SetColor("font_color", "Label", Texto);
        t.SetTypeVariation("RotuloApagado", "Label");
        t.SetColor("font_color", "RotuloApagado", TextoApagado);
        t.SetTypeVariation("RotuloTitulo", "Label");
        t.SetFont("font", "RotuloTitulo", Seminegrito);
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
