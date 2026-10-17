using Godot;

namespace Manguinhos.Jogo;

/// <summary>
/// Aviso que entra pela borda direita da tela com o celular guardado. [C] abre o celular no app do aviso.
/// </summary>
public partial class NotificacaoBorda : PanelContainer
{
    const float Largura = 340;
    const float Margem = 24;
    const double Segundos = 6;

    Label _app = null!;
    Label _titulo = null!;
    Label _texto = null!;
    Tween? _tween;
    int _versao;

    public override void _Ready()
    {
        MouseFilter = MouseFilterEnum.Ignore;
        Theme = TemaCelular.Tema();
        AddThemeStyleboxOverride("panel", TemaCelular.Caixa(TemaCelular.Cartao, 16, 12, TemaCelular.Linha));
        SetAnchorsPreset(LayoutPreset.BottomRight);
        OffsetTop = -190;
        OffsetBottom = -90;
        Fora();
        Visible = false;

        var coluna = new VBoxContainer { MouseFilter = MouseFilterEnum.Ignore };
        coluna.AddThemeConstantOverride("separation", 2);
        AddChild(coluna);
        _app = TemaCelular.Rotulo("", 12, TemaCelular.TextoSuave);
        coluna.AddChild(_app);
        _titulo = TemaCelular.Rotulo("", 16);
        coluna.AddChild(_titulo);
        _texto = TemaCelular.Rotulo("", 14, TemaCelular.TextoSuave);
        _texto.MaxLinesVisible = 2;
        coluna.AddChild(_texto);
    }

    void Fora()
    {
        OffsetLeft = 10;
        OffsetRight = 10 + Largura;
    }

    public void Mostrar(string app, Color cor, string titulo, string texto)
    {
        _app.Text = $"{app} · [C] abrir";
        _app.AddThemeColorOverride("font_color", cor.Darkened(0.2f));
        _titulo.Text = titulo;
        _texto.Text = texto;
        Visible = true;
        _tween?.Kill();
        Fora();
        _tween = CreateTween().SetEase(Tween.EaseType.Out).SetTrans(Tween.TransitionType.Cubic).SetParallel();
        _tween.TweenProperty(this, "offset_left", -Largura - Margem, 0.25);
        _tween.TweenProperty(this, "offset_right", -Margem, 0.25);
        var versao = ++_versao;
        GetTree().CreateTimer(Segundos).Timeout += () => { if (versao == _versao) Esconder(); };
    }

    public void Esconder()
    {
        if (!Visible) return;
        _versao++;
        _tween?.Kill();
        _tween = CreateTween().SetEase(Tween.EaseType.In).SetTrans(Tween.TransitionType.Cubic).SetParallel();
        _tween.TweenProperty(this, "offset_left", 10, 0.2);
        _tween.TweenProperty(this, "offset_right", 10 + Largura, 0.2);
        _tween.Chain().TweenCallback(Callable.From(() => Visible = false));
    }
}
