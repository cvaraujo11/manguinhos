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

    TextureRect _icone = null!;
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
        var cabecalho = new HBoxContainer { MouseFilter = MouseFilterEnum.Ignore };
        cabecalho.AddThemeConstantOverride("separation", 6);
        coluna.AddChild(cabecalho);
        _icone = new TextureRect
        {
            CustomMinimumSize = new Vector2(16, 16),
            ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
            StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
            MouseFilter = MouseFilterEnum.Ignore,
        };
        cabecalho.AddChild(_icone);
        _app = TemaCelular.Rotulo("", 12, TemaCelular.TextoSuave, quebrar: false);
        cabecalho.AddChild(_app);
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

    /// <param name="icone">Nome do ícone simbólico em game/icones/.</param>
    public void Mostrar(string app, string icone, Color cor, string titulo, string texto, bool vibrar = false)
    {
        _icone.Texture = Paleta.Icone(icone);
        _icone.Modulate = cor.Darkened(0.2f);
        _app.Text = Entradas.Instrucao($"{app} · [C] abrir");
        _app.AddThemeColorOverride("font_color", cor.Darkened(0.2f));
        _titulo.Text = titulo;
        _texto.Text = texto;
        var borda = vibrar ? cor.Darkened(0.1f) : TemaCelular.Linha;
        var caixa = TemaCelular.Caixa(TemaCelular.Cartao, 16, 12, borda);
        if (vibrar) caixa.SetBorderWidthAll(2);
        AddThemeStyleboxOverride("panel", caixa);
        Visible = true;
        _tween?.Kill();
        Fora();
        if (Opcoes.Atual.ReduzirMovimento)
        {
            OffsetLeft = -Largura - Margem;
            OffsetRight = -Margem;
        }
        else
        {
            _tween = CreateTween().SetEase(Tween.EaseType.Out).SetTrans(Tween.TransitionType.Cubic).SetParallel();
            _tween.TweenProperty(this, "offset_left", -Largura - Margem, 0.25);
            _tween.TweenProperty(this, "offset_right", -Margem, 0.25);
            if (vibrar)
            {
                var seq = _tween.Chain();
                seq.TweenProperty(this, "offset_left", -Largura - Margem - 6, 0.05);
                seq.Parallel().TweenProperty(this, "offset_right", -Margem - 6, 0.05);
                seq.TweenProperty(this, "offset_left", -Largura - Margem + 5, 0.05);
                seq.Parallel().TweenProperty(this, "offset_right", -Margem + 5, 0.05);
                seq.TweenProperty(this, "offset_left", -Largura - Margem, 0.05);
                seq.Parallel().TweenProperty(this, "offset_right", -Margem, 0.05);
            }
        }
        var versao = ++_versao;
        GetTree().CreateTimer(Segundos).Timeout += () => { if (versao == _versao && IsInstanceValid(this)) Esconder(); };
    }

    public void EsconderImediato()
    {
        _versao++;
        _tween?.Kill();
        _tween = null;
        Fora();
        Visible = false;
    }

    public void Esconder()
    {
        if (!Visible) return;
        _versao++;
        if (Opcoes.Atual.ReduzirMovimento) { _tween?.Kill(); Fora(); Visible = false; return; }
        _tween?.Kill();
        _tween = CreateTween().SetEase(Tween.EaseType.In).SetTrans(Tween.TransitionType.Cubic).SetParallel();
        _tween.TweenProperty(this, "offset_left", 10, 0.2);
        _tween.TweenProperty(this, "offset_right", 10 + Largura, 0.2);
        _tween.Chain().TweenCallback(Callable.From(() => Visible = false));
    }
}
