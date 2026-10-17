using Godot;
using Manguinhos.Motor;

namespace Manguinhos.Jogo;

/// <summary>Identificação breve do lugar e do horário real de chegada, sem capturar entrada do jogador.</summary>
public partial class CartaoChegada : CanvasLayer
{
    PanelContainer _cartao = null!;
    ColorRect _faixa = null!;
    Label _regiao = null!, _nome = null!, _data = null!;
    Tween? _animacao;

    public override void _Ready()
    {
        Layer = 6;
        Visible = false;
        _cartao = new PanelContainer { Name = "Identificacao", Theme = IdentidadeVisual.Tema(), MouseFilter = Control.MouseFilterEnum.Ignore };
        AddChild(_cartao);
        _cartao.SetAnchorsPreset(Control.LayoutPreset.BottomLeft);
        _cartao.OffsetLeft = 28;
        _cartao.OffsetRight = 432;
        _cartao.OffsetTop = -146;
        _cartao.OffsetBottom = -28;
        _cartao.AddThemeStyleboxOverride("panel", Paleta.Caixa(new Color(Paleta.FioPreto, 0.94f), null, 0, 4));
        var linha = new HBoxContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
        linha.AddThemeConstantOverride("separation", 0);
        _cartao.AddChild(linha);
        _faixa = new ColorRect { CustomMinimumSize = new Vector2(4, 0), MouseFilter = Control.MouseFilterEnum.Ignore };
        linha.AddChild(_faixa);
        var margem = new MarginContainer { MouseFilter = Control.MouseFilterEnum.Ignore, SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        margem.AddThemeConstantOverride("margin_left", 18);
        margem.AddThemeConstantOverride("margin_right", 18);
        margem.AddThemeConstantOverride("margin_top", 14);
        margem.AddThemeConstantOverride("margin_bottom", 14);
        linha.AddChild(margem);
        var coluna = new VBoxContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
        coluna.AddThemeConstantOverride("separation", 5);
        margem.AddChild(coluna);
        _regiao = Paleta.Rotulo("", Paleta.CremeCastelo.Darkened(0.12f), 12, Paleta.AdwaitaMono);
        _nome = Paleta.Rotulo("", Paleta.CremeCastelo, 26, Paleta.AdwaitaSansNegrito);
        _data = Paleta.Rotulo("", Paleta.CremeCastelo, 15, Paleta.AdwaitaSans);
        foreach (var label in new[] { _regiao, _nome, _data })
        {
            label.MouseFilter = Control.MouseFilterEnum.Ignore;
            coluna.AddChild(label);
        }
    }

    public void Mostrar(Local local, Rotina rotina)
    {
        _animacao?.Kill();
        _faixa.Color = IdentidadeVisual.Cor(local);
        _regiao.Text = IdentidadeVisual.Regiao(local);
        _nome.Text = IdentidadeVisual.Nome(local);
        _data.Text = IdentidadeVisual.Data(rotina);
        _cartao.Modulate = new Color(1, 1, 1, 0);
        Visible = true;
        _animacao = CreateTween();
        _animacao.TweenProperty(_cartao, "modulate:a", 1f, 0.2);
        _animacao.TweenInterval(2.5);
        _animacao.TweenProperty(_cartao, "modulate:a", 0f, 0.3);
        _animacao.TweenCallback(Callable.From(() => Visible = false));
    }

    public void Esconder()
    {
        _animacao?.Kill();
        Visible = false;
    }

    public override void _Process(double delta)
    {
        if (Visible && (Partida.Atual.Celular.Aberto || Partida.Atual.CelularBloqueado)) Esconder();
    }
}
