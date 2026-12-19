using System;
using Godot;

namespace Manguinhos.Jogo;

public partial class AtalhoDesktop : Button
{
    const float LimiarArraste = 6;
    bool _pressionado, _arrastando, _abrirAoSoltar;
    Vector2 _inicioGlobal, _posicaoInicial;

    public string IdAplicativo { get; private set; } = "";
    public bool EmInteracao => _pressionado || _arrastando;
    public event Action<AtalhoDesktop>? SolicitouAbrir;
    public event Action<AtalhoDesktop, Vector2>? SolicitouContexto;
    public event Action<AtalhoDesktop>? SolicitouEncaixe;
    public event Action<AtalhoDesktop>? InteracaoIniciou;
    public event Action<AtalhoDesktop>? InteracaoTerminou;

    public AtalhoDesktop() { }

    public AtalhoDesktop(AplicativoDesktop app)
    {
        IdAplicativo = app.Id;
        Name = "Atalho-" + app.Id;
        Text = app.Id switch { "rede" => "Rede", "correio" => "Correio", _ => app.Nome };
        Icon = Paleta.Icone(app.Icone);
        ExpandIcon = true;
        IconAlignment = HorizontalAlignment.Center;
        VerticalIconAlignment = VerticalAlignment.Top;
        Alignment = HorizontalAlignment.Center;
        AutowrapMode = TextServer.AutowrapMode.WordSmart;
        ClipText = true;
        CustomMinimumSize = new Vector2(88, 88);
        Size = CustomMinimumSize;
        FocusMode = FocusModeEnum.All;
        MouseDefaultCursorShape = CursorShape.PointingHand;
        TooltipText = $"{app.Nome}\n{app.Descricao}\nDuplo clique ou Enter abre · arraste para organizar";
        AddThemeConstantOverride("icon_max_width", 36);
        FocusExited += CancelarInteracao;
        VisibilityChanged += () => { if (!IsVisibleInTree()) CancelarInteracao(); };
    }

    public void AplicarTema(TemaMourisco tema)
    {
        AddThemeFontOverride("font", TemaMourisco.Medio);
        AddThemeFontSizeOverride("font_size", 12);
        AddThemeConstantOverride("shadow_offset_x", 0);
        AddThemeConstantOverride("shadow_offset_y", 1);
        AddThemeConstantOverride("shadow_outline_size", 2);
        AddThemeColorOverride("font_shadow_color", new Color(0, 0, 0, .85f));
        var tinta = tema.Escuro ? Colors.White : Color.FromHtml("#271B15");
        AddThemeColorOverride("font_color", tinta);
        AddThemeColorOverride("icon_normal_color", tinta);
        AddThemeStyleboxOverride("normal", TemaMourisco.Caixa(Colors.Transparent, 10, 4, 8));
        foreach (var estado in new[] { "hover", "pressed", "hover_pressed", "focus" })
        {
            var caixa = TemaMourisco.Caixa(tema.Flutuante, 10, 4, 8);
            if (estado == "focus") { caixa.BorderColor = tema.Foco; caixa.SetBorderWidthAll(2); }
            AddThemeStyleboxOverride(estado, caixa);
        }
    }

    public override void _GuiInput(InputEvent evento)
    {
        if (evento is InputEventMouseButton { ButtonIndex: MouseButton.Right, Pressed: true } direito)
        {
            CancelarInteracao();
            GrabFocus();
            SolicitouContexto?.Invoke(this, direito.GlobalPosition);
            AcceptEvent();
            return;
        }
        if (evento is InputEventMouseButton { ButtonIndex: MouseButton.Left, Pressed: true } botao)
        {
            CancelarInteracao();
            _pressionado = true;
            _abrirAoSoltar = botao.DoubleClick;
            _inicioGlobal = botao.GlobalPosition;
            _posicaoInicial = Position;
            InteracaoIniciou?.Invoke(this);
            GrabFocus();
            AcceptEvent();
            return;
        }
        if (evento is InputEventKey { Pressed: true, Echo: false, Keycode: Key.Enter or Key.KpEnter or Key.Space })
        {
            GrabFocus();
            SolicitouAbrir?.Invoke(this);
            AcceptEvent();
        }
    }

    public override void _Input(InputEvent evento)
    {
        if (!EmInteracao || !IsVisibleInTree()) return;
        if (evento is InputEventKey { Pressed: true, Echo: false, Keycode: Key.Escape })
        {
            CancelarInteracao();
            GetViewport().SetInputAsHandled();
            return;
        }
        if (evento is InputEventMouseMotion movimento)
        {
            Mover(movimento.GlobalPosition);
            GetViewport().SetInputAsHandled();
            return;
        }
        if (evento is InputEventMouseButton { ButtonIndex: MouseButton.Left, Pressed: false } soltou)
        {
            Mover(soltou.GlobalPosition);
            var arrastou = _arrastando;
            var abrir = _abrirAoSoltar && !arrastou;
            _pressionado = _arrastando = false;
            Modulate = Colors.White;
            if (arrastou) SolicitouEncaixe?.Invoke(this);
            else if (abrir) SolicitouAbrir?.Invoke(this);
            InteracaoTerminou?.Invoke(this);
            GetViewport().SetInputAsHandled();
        }
    }

    void Mover(Vector2 global)
    {
        if (!_pressionado || GetParent() is not Control pai) return;
        var delta = pai.GetGlobalTransformWithCanvas().AffineInverse().BasisXform(global - _inicioGlobal);
        if (!_arrastando && delta.LengthSquared() < LimiarArraste * LimiarArraste) return;
        _arrastando = true;
        Modulate = new Color(1, 1, 1, .68f);
        Position = _posicaoInicial + delta;
    }

    public void CancelarInteracao()
    {
        if (!EmInteracao) return;
        _pressionado = _arrastando = _abrirAoSoltar = false;
        Position = _posicaoInicial;
        Modulate = Colors.White;
        InteracaoTerminou?.Invoke(this);
    }
}
