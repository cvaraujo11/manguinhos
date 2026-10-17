using System;
using Godot;
using Manguinhos.Motor;

namespace Manguinhos.Jogo;

/// <summary>
/// Cartão de abertura antes do quarto: título na versão "bairro" do guia visual (amarelo comércio sobre
/// tijolo cru), a situação do protagonista e a escolha entre fazer o tutorial ou pulá-lo.
/// </summary>
public partial class TelaInicial : CanvasLayer
{
    public event Action? Comecou;
    public event Action? Pulou;

    public bool Aberta => Visible;

    public override void _Ready()
    {
        Layer = 20;
        Input.MouseMode = Input.MouseModeEnum.Visible;

        var fundo = new ColorRect { Color = Paleta.TijoloCru };
        fundo.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        AddChild(fundo);

        var centro = new CenterContainer { Theme = Paleta.Tema(18) };
        centro.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        AddChild(centro);

        var coluna = new VBoxContainer { CustomMinimumSize = new Vector2(760, 0) };
        coluna.AddThemeConstantOverride("separation", 14);
        centro.AddChild(coluna);

        var titulo = Paleta.Rotulo("MANGUINHOS", Paleta.AmareloComercio, 96, Paleta.Letreiro);
        titulo.HorizontalAlignment = HorizontalAlignment.Center;
        titulo.AddThemeColorOverride("font_outline_color", Paleta.FioPreto);
        titulo.AddThemeConstantOverride("outline_size", 10);
        coluna.AddChild(titulo);

        var painel = new PanelContainer();
        painel.AddThemeStyleboxOverride("panel", Paleta.Caixa(Paleta.FundoEstacao, null, 24, 8));
        coluna.AddChild(painel);

        var texto = new VBoxContainer();
        texto.AddThemeConstantOverride("separation", 12);
        painel.AddChild(texto);
        texto.AddChild(Paleta.Rotulo("nodo · fedora linux · rio de janeiro", Paleta.Fosforo, 16, Paleta.Mono));
        texto.AddChild(Paleta.Rotulo($"{Narrativa.Local} · {Narrativa.Momento}", Paleta.AzulEstacao, 17));
        texto.AddChild(Paleta.Rotulo(Narrativa.Abertura, Paleta.RebocoGasto, 18));
        texto.AddChild(Paleta.Rotulo(Narrativa.Motivacao, Paleta.RebocoGasto, 18));

        var botoes = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center };
        botoes.AddThemeConstantOverride("separation", 16);
        texto.AddChild(botoes);
        Botao(botoes, "Começar", () => Fechar(Comecou));
        Botao(botoes, "Pular tutorial", () => Fechar(Pulou));
    }

    static void Botao(Container pai, string texto, Action acao)
    {
        var b = new Button { Text = texto, CustomMinimumSize = new Vector2(200, 44) };
        b.Pressed += acao;
        pai.AddChild(b);
    }

    void Fechar(Action? evento)
    {
        Visible = false;
        Input.MouseMode = Input.MouseModeEnum.Captured;
        evento?.Invoke();
    }
}
