using Godot;

namespace Manguinhos.Jogo;

/// <summary>Fundo vetorial próprio do celular, com os arcos e as cores do MouriscoOS.</summary>
public partial class FundoTela : Control
{
    public override void _Ready()
    {
        MouseFilter = MouseFilterEnum.Ignore;
        var imagem = new TextureRect
        {
            Texture = GD.Load<Texture2D>("res://assets/mourisco/celular.svg"),
            ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
            StretchMode = TextureRect.StretchModeEnum.KeepAspectCovered,
            MouseFilter = MouseFilterEnum.Ignore,
        };
        AddChild(imagem);
        imagem.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
    }
}
