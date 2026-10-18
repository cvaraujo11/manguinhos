using System;
using Godot;

namespace Manguinhos.Jogo;

/// <summary>A mesma conversa usa as superfícies do celular ou o tema atual do desktop.</summary>
public sealed class VisualPapo(Func<TemaMourisco>? tema = null, Func<int>? tamanhoTexto = null)
{
    TemaMourisco? Cores => tema?.Invoke();
    public Color Texto => Cores?.Texto ?? TemaCelular.Texto;
    public Color TextoSuave => Cores?.TextoApagado ?? TemaCelular.TextoSuave;
    public Color Destaque => Cores?.Destaque ?? TemaCelular.Destaque;
    public Color DestaqueClaro => Cores is { } c ? new Color(c.Destaque, .18f) : TemaCelular.DestaqueClaro;
    public Color Cartao => Cores?.FundoVista ?? TemaCelular.Cartao;
    public Color Linha => Cores?.Borda ?? TemaCelular.Linha;
    public Color Ok => Cores?.Sucesso ?? TemaCelular.Ok;
    public Color CorContato(Color cor) => Cores?.Escuro == true ? cor.Lightened(.6f) : cor.Darkened(.2f);
    public float LarguraBalao { get; set; } = 220;

    public Label Rotulo(string texto, int tamanho = 16, Color? cor = null)
    {
        if (tema is null) return TemaCelular.Rotulo(texto, tamanho, cor);
        var l = new Label { Text = texto, AutowrapMode = TextServer.AutowrapMode.WordSmart };
        l.AddThemeColorOverride("font_color", cor ?? Texto);
        l.AddThemeFontSizeOverride("font_size", Math.Max(tamanho, (tamanhoTexto?.Invoke() ?? 15) - 1));
        if (tamanho >= 20) l.AddThemeFontOverride("font", Paleta.AdwaitaSansNegrito);
        return l;
    }

    public Button Botao(string texto, Action acao, bool quebrar = true)
    {
        if (tema is null) return TemaCelular.Botao(texto, acao, quebrar: quebrar);
        var b = new Button { Text = texto, Alignment = HorizontalAlignment.Left, AutowrapMode = quebrar ? TextServer.AutowrapMode.WordSmart : TextServer.AutowrapMode.Off };
        b.Pressed += acao;
        return b;
    }

    public Button BotaoPrincipal(string texto, Action acao)
    {
        if (tema is null) return TemaCelular.BotaoPrincipal(texto, acao);
        var b = Botao(texto, acao, quebrar: false);
        b.Alignment = HorizontalAlignment.Center;
        b.ThemeTypeVariation = "BotaoSugerido";
        return b;
    }

    public StyleBoxFlat Caixa(Color cor, int raio, int margem, Color? borda = null) => TemaCelular.Caixa(cor, raio, margem, borda);
    public string Hora(int minuto) => TemaCelular.Hora(minuto);
}
