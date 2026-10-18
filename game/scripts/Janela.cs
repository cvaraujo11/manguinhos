using System;
using Godot;

namespace Manguinhos.Jogo;

public enum ModoJanela { Livre, Maximizada, Esquerda, Direita }

/// <summary>Janela do desktop: foco, minimizar, maximizar, arrastar, encaixar e redimensionar.</summary>
public partial class Janela : PanelContainer
{
    bool _arrastando, _redimensionando;
    readonly PanelContainer _barra;
    readonly Label _titulo;
    readonly Button _maximizar;
    TemaMourisco _cores = TemaMourisco.Claro;
    Rect2 _livre;
    bool _ativa;
    bool _ajustePendente, _ajustandoArea;

    public VBoxContainer Conteudo { get; }
    public event Action? Focada;
    public event Action? GeometriaAlterada;
    public ModoJanela Modo { get; private set; }
    public bool Ativa => _ativa;
    public Rect2 RetanguloLivre => Modo == ModoJanela.Livre ? new Rect2(Position, Size) : _livre;

    public Janela() : this("", Vector2.Zero, new Vector2(400, 300)) { }

    public Janela(string titulo, Vector2 posicao, Vector2 tamanho)
    {
        Position = posicao;
        Size = tamanho;
        CustomMinimumSize = new Vector2(340, 230);
        _livre = new Rect2(posicao, tamanho);
        MouseFilter = MouseFilterEnum.Stop;
        var coluna = new VBoxContainer();
        coluna.AddThemeConstantOverride("separation", 0);
        AddChild(coluna);
        _barra = new PanelContainer { MouseDefaultCursorShape = CursorShape.Move, CustomMinimumSize = new Vector2(0, TemaMourisco.AlturaBarraTitulo) };
        coluna.AddChild(_barra);
        var sobreposicao = new Control { MouseFilter = MouseFilterEnum.Ignore };
        _barra.AddChild(sobreposicao);
        _titulo = new Label
        {
            Text = titulo, ThemeTypeVariation = "RotuloTitulo",
            HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center,
            MouseFilter = MouseFilterEnum.Ignore, TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis,
        };
        _titulo.SetAnchorsPreset(LayoutPreset.FullRect);
        _titulo.OffsetLeft = 92;
        _titulo.OffsetRight = -92;
        sobreposicao.AddChild(_titulo);
        BotaoDaBarra(sobreposicao, "−", "Minimizar (Alt+F9)", -90, () => Visible = false);
        _maximizar = BotaoDaBarra(sobreposicao, "□", "Maximizar (Alt+F10) · Alt+←/→ encaixa", -60, AlternarMaximizada);
        BotaoDaBarra(sobreposicao, "×", "Fechar", -30, () => Visible = false);
        _barra.GuiInput += ArrastarPelaBarra;

        var margem = new MarginContainer { SizeFlagsVertical = SizeFlags.ExpandFill };
        foreach (var lado in new[] { "left", "right", "top", "bottom" }) margem.AddThemeConstantOverride($"margin_{lado}", 12);
        coluna.AddChild(margem);
        // O conteúdo pode crescer com a fonte sem empurrar os controles da janela para fora do monitor.
        var rolagem = new ScrollContainer
        {
            Name = "RolagemDaJanela", FollowFocus = true,
            SizeFlagsHorizontal = SizeFlags.ExpandFill, SizeFlagsVertical = SizeFlags.ExpandFill,
        };
        margem.AddChild(rolagem);
        Conteudo = new VBoxContainer { SizeFlagsVertical = SizeFlags.ExpandFill, SizeFlagsHorizontal = SizeFlags.ExpandFill };
        Conteudo.AddThemeConstantOverride("separation", 8);
        rolagem.AddChild(Conteudo);

        var overlay = new Control { MouseFilter = MouseFilterEnum.Ignore };
        AddChild(overlay);
        var alca = new Control { MouseDefaultCursorShape = CursorShape.Fdiagsize, TooltipText = "Arraste para redimensionar" };
        overlay.AddChild(alca);
        alca.SetAnchorsPreset(LayoutPreset.BottomRight);
        alca.OffsetLeft = -18;
        alca.OffsetTop = -18;
        alca.GuiInput += e =>
        {
            if (e is InputEventMouseButton { ButtonIndex: MouseButton.Left, Pressed: true } && Modo == ModoJanela.Livre)
            {
                Focar();
                _redimensionando = true;
                AcceptEvent();
            }
        };
        AplicarTema(_cores, null);
    }

    static Button BotaoDaBarra(Control pai, string texto, string dica, int esquerda, Action acao)
    {
        var b = new Button { Text = texto, ThemeTypeVariation = "BotaoFechar", TooltipText = dica, FocusMode = FocusModeEnum.None };
        pai.AddChild(b);
        b.SetAnchorsPreset(LayoutPreset.CenterRight);
        b.OffsetLeft = esquerda;
        b.OffsetRight = esquerda + 26;
        b.OffsetTop = -13;
        b.OffsetBottom = 13;
        b.Pressed += acao;
        return b;
    }

    public string Titulo => _titulo.Text;

    public void AplicarTema(TemaMourisco cores, Theme? tema)
    {
        _cores = cores;
        if (tema is not null) Theme = tema;
        MarcarAtiva(_ativa);
    }

    public void MarcarAtiva(bool ativa)
    {
        _ativa = ativa;
        var caixa = _cores.CaixaJanela();
        caixa.ShadowSize = ativa ? 14 : 5;
        caixa.BorderColor = ativa ? new Color(_cores.TextoDestaque, .55f) : _cores.Borda;
        AddThemeStyleboxOverride("panel", caixa);
        _barra.AddThemeStyleboxOverride("panel", _cores.CaixaBarraTitulo());
        _titulo.AddThemeColorOverride("font_color", ativa ? _cores.Texto : _cores.TextoApagado);
    }

    public override void _Ready()
    {
        if (GetParent() is Control area) area.Resized += AjustarNaArea;
        Resized += AgendarAjusteNaArea;
        MinimumSizeChanged += AgendarAjusteNaArea;
        Callable.From(AjustarNaArea).CallDeferred();
    }

    public override void _ExitTree()
    {
        if (GetParent() is Control area) area.Resized -= AjustarNaArea;
        Resized -= AgendarAjusteNaArea;
        MinimumSizeChanged -= AgendarAjusteNaArea;
    }

    public void Mostrar() { Visible = true; AjustarNaArea(); Focar(); }
    public void Focar() { MoveToFront(); MarcarAtiva(true); Focada?.Invoke(); }
    public void AlternarMaximizada() => DefinirModo(Modo == ModoJanela.Maximizada ? ModoJanela.Livre : ModoJanela.Maximizada);
    public void Encaixar(bool direita) => DefinirModo(direita ? ModoJanela.Direita : ModoJanela.Esquerda);

    public void RestaurarModo(ModoJanela modo)
    {
        _livre = new Rect2(Position, Size);
        Modo = modo;
        Callable.From(AjustarNaArea).CallDeferred();
    }

    void DefinirModo(ModoJanela modo)
    {
        if (Modo == ModoJanela.Livre) _livre = new Rect2(Position, Size);
        if (modo == ModoJanela.Livre) { Position = _livre.Position; Size = _livre.Size; }
        Modo = modo;
        AjustarNaArea();
        GeometriaAlterada?.Invoke();
    }

    public void AjustarNaArea()
    {
        if (!IsInsideTree()) return;
        var area = GetParentAreaSize();
        if (area.X <= 0 || area.Y <= 0) return;
        _ajustandoArea = true;
        _maximizar.Text = Modo == ModoJanela.Maximizada ? "▣" : "□";
        if (Modo != ModoJanela.Livre)
        {
            var metade = Modo is ModoJanela.Esquerda or ModoJanela.Direita;
            var largura = metade ? (area.X - 8) / 2 : area.X;
            if (largura < GetCombinedMinimumSize().X) largura = area.X;
            Size = new Vector2(largura, area.Y);
            Position = new Vector2(Modo == ModoJanela.Direita ? area.X - Size.X : 0, 0);
        }
        else
        {
            Size = Size.Min(area).Max(GetCombinedMinimumSize());
            Position = Position.Clamp(Vector2.Zero, (area - Size).Max(Vector2.Zero));
        }
        _ajustandoArea = false;
    }

    void AgendarAjusteNaArea()
    {
        if (_ajustePendente || _ajustandoArea) return;
        _ajustePendente = true;
        Callable.From(() => { _ajustePendente = false; AjustarNaArea(); }).CallDeferred();
    }

    public override void _GuiInput(InputEvent evento)
    {
        if (evento is InputEventMouseButton { Pressed: true }) Focar();
    }

    void ArrastarPelaBarra(InputEvent evento)
    {
        if (evento is not InputEventMouseButton { ButtonIndex: MouseButton.Left, Pressed: true } b) return;
        Focar();
        if (b.DoubleClick) { AlternarMaximizada(); return; }
        if (Modo != ModoJanela.Livre) DefinirModo(ModoJanela.Livre);
        _arrastando = true;
        AcceptEvent();
    }

    public override void _Input(InputEvent evento)
    {
        if (!IsVisibleInTree()) { _arrastando = _redimensionando = false; return; }
        if (evento is InputEventMouseMotion m)
        {
            if (_redimensionando)
            {
                Size = (Size + m.Relative).Clamp(GetCombinedMinimumSize(), (GetParentAreaSize() - Position).Max(GetCombinedMinimumSize()));
                GetViewport().SetInputAsHandled();
            }
            else if (_arrastando)
            {
                Position = (Position + m.Relative).Clamp(Vector2.Zero, (GetParentAreaSize() - Size).Max(Vector2.Zero));
                GetViewport().SetInputAsHandled();
            }
        }
        if (evento is InputEventMouseButton { ButtonIndex: MouseButton.Left, Pressed: false } && (_arrastando || _redimensionando))
        {
            var arrastou = _arrastando;
            _arrastando = _redimensionando = false;
            var mouse = GetParent<Control>().GetLocalMousePosition();
            var area = GetParentAreaSize();
            if (arrastou && mouse.Y <= 6) DefinirModo(ModoJanela.Maximizada);
            else if (arrastou && mouse.X <= 8) Encaixar(false);
            else if (arrastou && mouse.X >= area.X - 8) Encaixar(true);
            else GeometriaAlterada?.Invoke();
        }
        if (!_ativa || evento is not InputEventKey { Pressed: true, Echo: false, AltPressed: true } tecla) return;
        switch (tecla.Keycode)
        {
            case Key.F10: AlternarMaximizada(); break;
            case Key.F9: Visible = false; break;
            case Key.Left: Encaixar(false); break;
            case Key.Right: Encaixar(true); break;
            default: return;
        }
        GetViewport().SetInputAsHandled();
    }
}
