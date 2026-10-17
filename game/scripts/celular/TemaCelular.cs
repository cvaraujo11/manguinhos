using Godot;

namespace Manguinhos.Jogo;

/// <summary>
/// Tema do celular: Android genérico, claro, com o azul das caixas d'água e o tijolo do bairro
/// (docs/IDENTIDADE_VISUAL.md, seção 3.2). O verde-fósforo saiu do celular (roadmap.md, seção 4).
/// Só a fonte (Adwaita Sans embarcada) vem da <see cref="Paleta"/>; as cores ficam aqui para o celular não mudar junto com a tela do PC.
/// </summary>
public static class TemaCelular
{
    public static readonly Color Moldura = Color.FromHtml("#16171B");
    public static readonly Color Superficie = Color.FromHtml("#F6F3EC");
    public static readonly Color Cartao = Color.FromHtml("#FFFFFF");
    public static readonly Color Texto = Color.FromHtml("#1F2328");
    public static readonly Color TextoSuave = Color.FromHtml("#5E6670");
    public static readonly Color Linha = Color.FromHtml("#E2DDD2");
    public static readonly Color Destaque = Color.FromHtml("#3E8FCB");
    public static readonly Color DestaqueClaro = Color.FromHtml("#D8E9F6");
    public static readonly Color Tijolo = Color.FromHtml("#B5653F");
    public static readonly Color Ok = Color.FromHtml("#2F7D5B");
    public static readonly Color Aviso = Color.FromHtml("#C98A00");
    public static readonly Color Erro = Color.FromHtml("#C4472B");
    public static readonly Color Branco = Colors.White;

    public const int LarguraTela = 330;
    public const int AlturaTela = 630;
    public const int TamanhoTitulo = 20;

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
        t.SetStylebox("focus", "Button", new StyleBoxEmpty());
        t.SetStylebox("normal", "LineEdit", Caixa(Cartao, 20, 10, Linha));
        t.SetStylebox("focus", "LineEdit", Caixa(Cartao, 20, 10, Destaque));
        t.SetColor("font_color", "LineEdit", Texto);
        t.SetColor("font_placeholder_color", "LineEdit", TextoSuave);
        t.SetColor("caret_color", "LineEdit", Destaque);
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
            FocusMode = Control.FocusModeEnum.None,
            Alignment = HorizontalAlignment.Left,
            Disabled = !habilitado,
            AutowrapMode = quebrar ? TextServer.AutowrapMode.WordSmart : TextServer.AutowrapMode.Off,
        };
        b.Pressed += aoTocar;
        return b;
    }

    /// <summary>Botão de destaque (ação principal da tela).</summary>
    public static Button BotaoPrincipal(string texto, System.Action aoTocar)
    {
        var b = Botao(texto, aoTocar, quebrar: false);
        b.Alignment = HorizontalAlignment.Center;
        b.AddThemeStyleboxOverride("normal", Caixa(Destaque, 20, 10));
        b.AddThemeStyleboxOverride("hover", Caixa(Destaque.Lightened(0.1f), 20, 10));
        b.AddThemeStyleboxOverride("pressed", Caixa(Destaque.Darkened(0.15f), 20, 10));
        foreach (var estado in new[] { "font_color", "font_hover_color", "font_pressed_color" })
            b.AddThemeColorOverride(estado, Branco);
        return b;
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
