using System;
using Godot;
using Manguinhos.Motor;

namespace Manguinhos.Jogo;

/// <summary>Escurece a cena antes da troca e revela a nova. O cartão aparece só se o carregamento demorar.</summary>
public partial class PassagemDeLugar : CanvasLayer
{
    public const double SegundosEscurecer = 0.2;
    public const double SegundosRevelar = 0.3;
    public bool Coberta { get; private set; }

    Control _raiz = null!;
    VBoxContainer _cartao = null!;
    Label _regiao = null!, _destino = null!, _rota = null!, _data = null!, _dica = null!;
    ProgressBar _progresso = null!;
    Tween? _animacao;

    public override void _Ready()
    {
        Layer = 30;
        Visible = false;
        _raiz = new Control { Name = "Cortina", Theme = IdentidadeVisual.Tema() };
        AddChild(_raiz);
        _raiz.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        var fundo = new ColorRect { Color = Paleta.FioPreto, MouseFilter = Control.MouseFilterEnum.Ignore };
        _raiz.AddChild(fundo);
        fundo.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        var centro = new CenterContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
        _raiz.AddChild(centro);
        centro.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        _cartao = new VBoxContainer { Name = "CartaoDestino", CustomMinimumSize = new Vector2(640, 0), Visible = false };
        _cartao.AddThemeConstantOverride("separation", 16);
        centro.AddChild(_cartao);
        var marca = IdentidadeVisual.Marca(170);
        marca.SizeFlagsHorizontal = Control.SizeFlags.ShrinkCenter;
        _cartao.AddChild(marca);
        _cartao.AddChild(new Control { CustomMinimumSize = new Vector2(0, 20) });
        _regiao = Rotulo(13, Paleta.CremeCastelo.Darkened(0.18f), Paleta.AdwaitaMono);
        _destino = Rotulo(44, Paleta.CremeCastelo, Paleta.AdwaitaSansNegrito);
        _data = Rotulo(16, Paleta.CremeCastelo.Darkened(0.12f), Paleta.AdwaitaSans);
        _rota = Rotulo(16, Paleta.CremeCastelo.Darkened(0.16f), Paleta.AdwaitaSans);
        _progresso = new ProgressBar { Name = "ProgressoReal", ShowPercentage = false, MaxValue = 100, CustomMinimumSize = new Vector2(0, 3), MouseFilter = Control.MouseFilterEnum.Ignore };
        _progresso.AddThemeStyleboxOverride("background", Paleta.Caixa(new Color(Paleta.CremeCastelo, 0.14f), null, 0, 1));
        _cartao.AddChild(new Control { CustomMinimumSize = new Vector2(0, 10) });
        _cartao.AddChild(_progresso);
        _dica = Rotulo(16, Paleta.CremeCastelo.Darkened(0.1f), Paleta.AdwaitaSans);
        _dica.CustomMinimumSize = new Vector2(640, 0);
        _dica.Visible = false;
    }

    Label Rotulo(int tamanho, Color cor, Font fonte)
    {
        var label = Paleta.Rotulo("", cor, tamanho, fonte);
        label.HorizontalAlignment = HorizontalAlignment.Center;
        _cartao.AddChild(label);
        return label;
    }

    public void Comecar(Local origem, Local destino, Rotina rotina, string dica)
    {
        _animacao?.Kill();
        Coberta = false;
        _regiao.Text = IdentidadeVisual.Regiao(destino);
        _destino.Text = IdentidadeVisual.Nome(destino);
        _data.Text = IdentidadeVisual.Data(rotina);
        _rota.Text = $"{IdentidadeVisual.Nome(origem)}  →  {IdentidadeVisual.Nome(destino)}";
        _dica.Text = dica;
        _dica.Visible = false;
        _cartao.Visible = false;
        _progresso.Value = 0;
        _progresso.AddThemeStyleboxOverride("fill", Paleta.Caixa(IdentidadeVisual.Cor(destino), null, 0, 1));
        _raiz.Modulate = new Color(1, 1, 1, 0);
        Visible = true;
        _animacao = CreateTween();
        _animacao.TweenProperty(_raiz, "modulate:a", 1f, SegundosEscurecer);
        _animacao.TweenCallback(Callable.From(() => Coberta = true));
    }

    /// <summary>O valor vem do ResourceLoader; o tempo só controla quando o cartão e a dica podem aparecer.</summary>
    public void Atualizar(double progresso, double segundos)
    {
        _progresso.Value = Math.Max(_progresso.Value, progresso);
        if (segundos >= 0.45) _cartao.Visible = true;
        if (segundos >= 2.5) _dica.Visible = true;
    }

    public void Revelar(Action terminou)
    {
        _animacao?.Kill();
        _animacao = CreateTween();
        _animacao.TweenProperty(_raiz, "modulate:a", 0f, SegundosRevelar);
        _animacao.TweenCallback(Callable.From(() =>
        {
            Visible = false;
            Coberta = false;
            terminou();
        }));
    }
}
