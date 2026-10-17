using System;
using Godot;

namespace Manguinhos.Jogo;

/// <summary>
/// Janela do desktop do MouriscoOS: barra de título que arrasta, botão de fechar e área de conteúdo.
/// Clicar em qualquer ponto traz a janela para a frente. Fica presa dentro da área do desktop.
/// </summary>
public partial class Janela : PanelContainer
{
    bool _arrastando;

    public VBoxContainer Conteudo { get; }
    public event Action? Focada;

    /// <summary>O Godot exige um construtor sem parâmetros para recriar o nó ao recarregar o assembly.</summary>
    public Janela() : this("", Vector2.Zero, new Vector2(400, 300)) { }

    public Janela(string titulo, Vector2 posicao, Vector2 tamanho)
    {
        Position = posicao;
        Size = tamanho;
        CustomMinimumSize = tamanho;
        AddThemeStyleboxOverride("panel", Paleta.Caixa(Paleta.FundoEstacao, Paleta.FosforoApagado, 0, 6));

        var coluna = new VBoxContainer();
        coluna.AddThemeConstantOverride("separation", 0);
        AddChild(coluna);

        var barra = new PanelContainer { MouseDefaultCursorShape = CursorShape.Move };
        barra.AddThemeStyleboxOverride("panel", Paleta.Caixa(new Color(Paleta.FosforoApagado, 0.35f), null, 6, 0));
        coluna.AddChild(barra);
        var linha = new HBoxContainer();
        barra.AddChild(linha);
        var rotulo = Paleta.Rotulo(titulo, Paleta.Fosforo, 15);
        rotulo.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        rotulo.MouseFilter = MouseFilterEnum.Ignore;
        linha.AddChild(rotulo);
        var fechar = new Button { Text = "×", Flat = true, FocusMode = FocusModeEnum.None };
        fechar.Pressed += () => Visible = false;
        linha.AddChild(fechar);
        barra.GuiInput += ArrastarPelaBarra;

        var margem = new MarginContainer { SizeFlagsVertical = SizeFlags.ExpandFill };
        foreach (var lado in new[] { "left", "right", "top", "bottom" }) margem.AddThemeConstantOverride($"margin_{lado}", 10);
        coluna.AddChild(margem);
        Conteudo = new VBoxContainer { SizeFlagsVertical = SizeFlags.ExpandFill, SizeFlagsHorizontal = SizeFlags.ExpandFill };
        Conteudo.AddThemeConstantOverride("separation", 8);
        margem.AddChild(Conteudo);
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
