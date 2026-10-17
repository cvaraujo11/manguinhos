using System;
using Godot;

namespace Manguinhos.Jogo;

/// <summary>
/// Janela do desktop do MouriscoOS no padrão Adwaita: barra de título com o nome centralizado e botão redondo de
/// fechar, cantos arredondados e sombra curta. Clicar em qualquer ponto traz a janela para a frente; a barra arrasta
/// e a janela fica presa dentro da área do desktop.
/// </summary>
public partial class Janela : PanelContainer
{
    bool _arrastando;
    readonly PanelContainer _barra;
    readonly Label _titulo;

    public VBoxContainer Conteudo { get; }
    public event Action? Focada;

    /// <summary>O Godot exige um construtor sem parâmetros para recriar o nó ao recarregar o assembly.</summary>
    public Janela() : this("", Vector2.Zero, new Vector2(400, 300)) { }

    public Janela(string titulo, Vector2 posicao, Vector2 tamanho)
    {
        Position = posicao;
        Size = tamanho;
        CustomMinimumSize = tamanho;

        var coluna = new VBoxContainer();
        coluna.AddThemeConstantOverride("separation", 0);
        AddChild(coluna);

        _barra = new PanelContainer { MouseDefaultCursorShape = CursorShape.Move, CustomMinimumSize = new Vector2(0, TemaMourisco.AlturaBarraTitulo) };
        coluna.AddChild(_barra);
        // O título fica centrado na janela inteira, não no espaço que sobra ao lado do botão.
        var sobreposicao = new Control { MouseFilter = MouseFilterEnum.Ignore };
        _barra.AddChild(sobreposicao);
        _titulo = new Label
        {
            Text = titulo,
            ThemeTypeVariation = "RotuloTitulo",
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
            MouseFilter = MouseFilterEnum.Ignore,
        };
        _titulo.SetAnchorsPreset(LayoutPreset.FullRect);
        sobreposicao.AddChild(_titulo);
        var fechar = new Button
        {
            Icon = Paleta.Icone("cross"),
            ExpandIcon = true,
            ThemeTypeVariation = "BotaoFechar",
            FocusMode = FocusModeEnum.None,
            CustomMinimumSize = new Vector2(24, 24),
            TooltipText = "Fechar",
        };
        fechar.SetAnchorsPreset(LayoutPreset.CenterRight);
        fechar.OffsetLeft = -30;
        fechar.OffsetRight = -6;
        fechar.OffsetTop = -12;
        fechar.OffsetBottom = 12;
        fechar.Pressed += () => Visible = false;
        sobreposicao.AddChild(fechar);
        _barra.GuiInput += ArrastarPelaBarra;

        var margem = new MarginContainer { SizeFlagsVertical = SizeFlags.ExpandFill };
        foreach (var lado in new[] { "left", "right", "top", "bottom" }) margem.AddThemeConstantOverride($"margin_{lado}", 12);
        coluna.AddChild(margem);
        Conteudo = new VBoxContainer { SizeFlagsVertical = SizeFlags.ExpandFill, SizeFlagsHorizontal = SizeFlags.ExpandFill };
        Conteudo.AddThemeConstantOverride("separation", 8);
        margem.AddChild(Conteudo);

        AplicarTema(TemaMourisco.Claro, null);
    }

    public string Titulo => _titulo.Text;

    /// <summary>Troca as cores da janela. O <paramref name="tema"/> do Godot é compartilhado entre as janelas.</summary>
    public void AplicarTema(TemaMourisco cores, Theme? tema)
    {
        if (tema is not null) Theme = tema;
        AddThemeStyleboxOverride("panel", cores.CaixaJanela());
        _barra.AddThemeStyleboxOverride("panel", cores.CaixaBarraTitulo());
    }

    public void Mostrar()
    {
        Visible = true;
        Frente();
    }

    public override void _GuiInput(InputEvent evento)
    {
        if (evento is InputEventMouseButton { Pressed: true }) Frente();
    }

    void Frente()
    {
        MoveToFront();
        Focada?.Invoke();
    }

    void ArrastarPelaBarra(InputEvent evento)
    {
        switch (evento)
        {
            case InputEventMouseButton { ButtonIndex: MouseButton.Left } b:
                _arrastando = b.Pressed;
                if (b.Pressed) Frente();
                break;
            case InputEventMouseMotion m when _arrastando:
                var limite = GetParentAreaSize() - Size;
                Position = (Position + m.Relative).Clamp(Vector2.Zero, new Vector2(Math.Max(0, limite.X), Math.Max(0, limite.Y)));
                break;
        }
    }
}
