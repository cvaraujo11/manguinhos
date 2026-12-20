using Godot;

namespace Manguinhos.Jogo;

/// <summary>
/// Superfícies claras, tipografia Adwaita e acento terracota compartilhando a linguagem do MouriscoOS.
/// O celular mantém seu próprio tema para não alterar os aplicativos quando o tema do computador muda.
/// </summary>
public static class TemaCelular
{
    public static readonly Color Moldura = Color.FromHtml("#202024");
    public static readonly Color Superficie = Color.FromHtml("#FAF9F6");
    public static readonly Color Cartao = Color.FromHtml("#FFFFFF");
    public static readonly Color Texto = Color.FromHtml("#303037");
    public static readonly Color TextoSuave = Color.FromHtml("#65616A");
    public static readonly Color Linha = Color.FromHtml("#E2DDD6");
    public static readonly Color Destaque = Color.FromHtml("#A3452E");
    public static readonly Color DestaqueClaro = Color.FromHtml("#F6E3DA");
    public static readonly Color Tijolo = Color.FromHtml("#A3452E");
    public static readonly Color Ok = Color.FromHtml("#24664F");
    public static readonly Color OkClaro = Color.FromHtml("#E3F0EA");
    public static readonly Color Aviso = Color.FromHtml("#946600");
    public static readonly Color AvisoClaro = Color.FromHtml("#FBF0D9");
    public static readonly Color Erro = Color.FromHtml("#B52E27");
    public static readonly Color FocoClaro = Color.FromHtml("#F2C14E");
    public static readonly Color Branco = Colors.White;

    public const int LarguraTela = 330;
    public const int AlturaTela = 630;
    public const int TamanhoTitulo = 20;

    public static StyleBoxFlat EstiloFoco(Color? cor = null, int raio = 12, int margem = 10)
    {
        var s = new StyleBoxFlat
        {
            BgColor = Colors.Transparent,
            AntiAliasing = true,
            DrawCenter = false,
            BorderColor = cor ?? Destaque,
        };
        s.SetCornerRadiusAll(raio);
        s.SetBorderWidthAll(2);
        s.SetContentMarginAll(margem);
        return s;
    }

    public static Theme Tema()
    {
        var t = new Theme { DefaultFont = Paleta.AdwaitaSans, DefaultFontSize = 16 };
        t.SetColor("font_color", "Label", Texto);
        foreach (var estado in new[] { "font_color", "font_hover_color", "font_pressed_color", "font_focus_color" })
            t.SetColor(estado, "Button", Texto);
        t.SetColor("font_disabled_color", "Button", new Color(TextoSuave, 0.6f));
        t.SetStylebox("normal", "Button", Caixa(Cartao, 12, 10, Linha));
        t.SetStylebox("hover", "Button", Caixa(DestaqueClaro, 12, 10, Linha));
        t.SetStylebox("pressed", "Button", Caixa(DestaqueClaro, 12, 10, Destaque));
        t.SetStylebox("disabled", "Button", Caixa(new Color(Cartao, 0.6f), 12, 10, Linha));
        t.SetStylebox("focus", "Button", EstiloFoco(Destaque, 12, 10));
        t.SetStylebox("normal", "LineEdit", Caixa(Cartao, 10, 10, Linha));
        t.SetStylebox("focus", "LineEdit", EstiloFoco(Destaque, 10, 10));
        t.SetStylebox("focus", "CheckButton", EstiloFoco(Destaque, 10, 6));
        t.SetColor("font_color", "CheckButton", Texto);
        t.SetColor("font_hover_color", "CheckButton", Texto);
        t.SetColor("font_pressed_color", "CheckButton", Texto);
        t.SetColor("font_focus_color", "CheckButton", Texto);
        t.SetColor("font_color", "LineEdit", Texto);
        t.SetColor("font_placeholder_color", "LineEdit", TextoSuave);
        t.SetColor("caret_color", "LineEdit", Destaque);
        t.SetColor("selection_color", "LineEdit", new Color(Destaque, .22f));
        foreach (var tipo in new[] { "VScrollBar", "HScrollBar" })
        {
            t.SetStylebox("scroll", tipo, new StyleBoxEmpty());
            t.SetStylebox("grabber", tipo, Caixa(new Color(TextoSuave, .35f), 4, 3));
            t.SetStylebox("grabber_highlight", tipo, Caixa(TextoSuave, 4, 3));
            t.SetStylebox("grabber_pressed", tipo, Caixa(Destaque, 4, 3));
        }
        t.SetStylebox("slider", "HSlider", Caixa(Linha, 4, 3));
        t.SetStylebox("grabber_area", "HSlider", Caixa(Destaque, 4, 3));
        t.SetStylebox("grabber_area_highlight", "HSlider", Caixa(Destaque, 4, 3));
        return t;
    }

    public static StyleBoxFlat Caixa(Color fundo, int raio = 12, int margem = 10, Color? borda = null)
    {
        var s = new StyleBoxFlat { BgColor = fundo, AntiAliasing = true };
        s.SetCornerRadiusAll(raio);
        s.SetContentMarginAll(margem);
        if (borda is { } b)
        {
            s.BorderColor = b;
            s.SetBorderWidthAll(1);
        }
        return s;
    }

    /// <param name="quebrar">Quebra o texto em linhas; dentro de uma linha (HBox), use falso ou dê ExpandFill ao rótulo.</param>
    public static Label Rotulo(string texto, int tamanho = 16, Color? cor = null, bool quebrar = true)
    {
        var l = new Label { Text = texto, AutowrapMode = quebrar ? TextServer.AutowrapMode.WordSmart : TextServer.AutowrapMode.Off };
        l.AddThemeColorOverride("font_color", cor ?? Texto);
        l.AddThemeFontSizeOverride("font_size", tamanho);
        // Títulos em negrito, como nos apps GNOME.
        if (tamanho >= TamanhoTitulo) l.AddThemeFontOverride("font", Paleta.AdwaitaSansNegrito);
        return l;
    }

    /// <param name="quebrar">Quebra o texto em linhas; só serve em coluna (VBox), onde o botão recebe a largura toda.</param>
    public static Button Botao(string texto, System.Action aoTocar, bool habilitado = true, bool quebrar = true)
    {
        var b = new Button
        {
            Text = texto,
            FocusMode = habilitado ? Control.FocusModeEnum.All : Control.FocusModeEnum.None,
            Alignment = HorizontalAlignment.Left,
            Disabled = !habilitado,
            AutowrapMode = quebrar ? TextServer.AutowrapMode.WordSmart : TextServer.AutowrapMode.Off,
        };
        b.Pressed += aoTocar;
        return b;
    }

    /// <summary>Botão de destaque (ação principal da tela).</summary>
    public static Button BotaoPrincipal(string texto, System.Action aoTocar, bool habilitado = true)
    {
        var b = Botao(texto, aoTocar, habilitado: habilitado, quebrar: false);
        b.Alignment = HorizontalAlignment.Center;
        b.AddThemeStyleboxOverride("normal", Caixa(Destaque, 10, 10));
        b.AddThemeStyleboxOverride("hover", Caixa(Destaque.Lightened(0.1f), 10, 10));
        b.AddThemeStyleboxOverride("pressed", Caixa(Destaque.Darkened(0.15f), 10, 10));
        b.AddThemeStyleboxOverride("focus", EstiloFoco(FocoClaro, 10, 10));
        foreach (var estado in new[] { "font_color", "font_hover_color", "font_pressed_color", "font_focus_color" })
            b.AddThemeColorOverride(estado, Branco);
        return b;
    }

    /// <summary>Selo textual compacto para distinguir status sem depender apenas de cor.</summary>
    public static PanelContainer Pilula(string texto, Color fundo, Color corTexto, int tamanho = 12)
    {
        var p = new PanelContainer
        {
            MouseFilter = Control.MouseFilterEnum.Ignore,
            SizeFlagsHorizontal = Control.SizeFlags.ShrinkBegin,
            SizeFlagsVertical = Control.SizeFlags.ShrinkCenter,
        };
        var estilo = Caixa(fundo, 999, 4);
        estilo.ContentMarginLeft = 8;
        estilo.ContentMarginRight = 8;
        estilo.ContentMarginTop = 2;
        estilo.ContentMarginBottom = 2;
        p.AddThemeStyleboxOverride("panel", estilo);
        p.AddChild(Rotulo(texto, tamanho, corTexto, quebrar: false));
        return p;
    }

    public static Control EmCartao(Control conteudo, Color? fundo = null)
    {
        var p = new PanelContainer();
        p.AddThemeStyleboxOverride("panel", Caixa(fundo ?? Cartao, 14, 12, Linha));
        p.AddChild(conteudo);
        return p;
    }

    public static string Hora(int minuto) => $"{minuto % (24 * 60) / 60:00}:{minuto % 60:00}";
}
