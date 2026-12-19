using System;
using Godot;

namespace Manguinhos.Jogo;

public enum ModoJanela { Livre, Maximizada, Esquerda, Direita }
public enum DirecaoRedimensionamento { Nenhuma, Esquerda, Direita, Topo, Fundo, EsquerdaTopo, DireitaTopo, EsquerdaFundo, DireitaFundo }

/// <summary>Janela do desktop: foco, minimizar, maximizar, arrastar, encaixar, redimensionar pelas bordas e menu da barra.</summary>
public partial class Janela : PanelContainer
{
    const int EspessuraBorda = 5;
    const int TamanhoCanto = 9;
    const int MargemControles = 6;

    const int LimiarArraste = 6;
    const int EspacoEntreJanelas = 8;
    readonly Control _alcas = new() { Name = "Alcas", MouseFilter = MouseFilterEnum.Ignore };
    Vector2 _inicioPressao, _pontoNaJanela;
    bool _pressionouBarra, _arrastando, _redimensionando;
    DirecaoRedimensionamento _direcao;
    Rect2 _retanguloInicial;
    Vector2 _deslocamentoMouse, _deslocamentoBarra;
    ModoJanela? _previaEncaixe;
    PopupMenu? _menu;
    readonly PanelContainer _barra;
    readonly Label _titulo;
    readonly Control _cabecalho;
    readonly MarginContainer _margem;
    public HBoxContainer Acoes { get; } = new() { Name = "Acoes", MouseFilter = MouseFilterEnum.Ignore };
    public bool Compacta(int faixa) => Size.Y - 2 < 5 * (TemaMourisco.AlturaBarraTitulo + faixa);
    public void DefinirMargemConteudo(int px)
    {
        foreach (var lado in new[] { "left", "right", "top", "bottom" })
            _margem.AddThemeConstantOverride($"margin_{lado}", px);
    }
    public void IntegrarAlvo(OptionButton alvo)
    {
        _titulo.Visible = false;
        alvo.Name = "Alvo";
        alvo.AddThemeFontSizeOverride("font_size", TemaMourisco.Corpo);
        _cabecalho.AddChild(alvo);
        alvo.SetAnchorsPreset(LayoutPreset.Center);
        alvo.OffsetTop = -14;
        alvo.OffsetBottom = 14;
        void Ajustar()
        {
            var folga = Mathf.Max(228, Acoes.GetCombinedMinimumSize().X * 2 + 24);
            var metade = Mathf.Clamp((_cabecalho.Size.X - folga) / 2, 44, 126);
            alvo.OffsetLeft = -metade;
            alvo.OffsetRight = metade;
        }
        _cabecalho.Resized += Ajustar;
        Acoes.MinimumSizeChanged += Ajustar;
        Ajustar();
    }
    readonly Button _maximizar;
    TemaMourisco _cores = TemaMourisco.Claro;
    Rect2 _livre;
    bool _ativa;
    bool _ajustePendente, _ajustandoArea;

    public VBoxContainer Conteudo { get; }
    public string IdAplicativo { get; internal set; } = "";
    public Func<InputEventKey, bool>? InterceptaAtalhoJanela { get; set; }
    public event Action<bool>? Focada;
    public event Action? SolicitouMinimizar;
    public event Action? SolicitouFechar;
    public event Action? GeometriaAlterada;
    public event Action<ModoJanela?>? PreviaEncaixe;
    public event Action<Janela>? OrganizarLadoALado;
    public ModoJanela Modo { get; private set; }
    public bool Ativa => _ativa;
    public bool Minimizada => !Visible;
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
        var sobreposicao = _cabecalho = new Control { MouseFilter = MouseFilterEnum.Ignore };
        _barra.AddChild(sobreposicao);
        _titulo = new Label
        {
            Text = titulo, ThemeTypeVariation = "RotuloTitulo",
            HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center,
            MouseFilter = MouseFilterEnum.Ignore, TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis,
        };
        _titulo.AddThemeFontSizeOverride("font_size", TemaMourisco.Corpo);
        sobreposicao.AddChild(Acoes);
        Acoes.SetAnchorsPreset(LayoutPreset.CenterLeft);
        Acoes.OffsetTop = -14;
        Acoes.OffsetBottom = 14;
        Acoes.AddThemeConstantOverride("separation", 4);
        _titulo.SetAnchorsPreset(LayoutPreset.FullRect);
        _titulo.OffsetLeft = 92;
        _titulo.OffsetRight = -92;
        sobreposicao.AddChild(_titulo);
        // Os três controles seguem a mesma ordem e o mesmo afastamento em todas as janelas.
        BotaoDaBarra(sobreposicao, "BotaoMinimizar", "−", "Minimizar (Alt+F9)", -MargemControles - 90, Minimizar);
        _maximizar = BotaoDaBarra(sobreposicao, "BotaoMaximizar", "□", "Maximizar (Alt+F10) · Alt+←/→ encaixa", -MargemControles - 58, AlternarMaximizada);
        BotaoDaBarra(sobreposicao, "BotaoFechar", "×", "Fechar (Ctrl+W)", -MargemControles - 26, Fechar);
        _barra.GuiInput += ArrastarPelaBarra;

        var margem = _margem = new MarginContainer { SizeFlagsVertical = SizeFlags.ExpandFill };
        foreach (var lado in new[] { "left", "right", "top", "bottom" }) margem.AddThemeConstantOverride($"margin_{lado}", 12);
        coluna.AddChild(margem);
        // O conteúdo pode crescer com a fonte sem empurrar os controles da janela para fora do monitor.
        var rolagem = new ScrollContainer
        {
            Name = "RolagemDaJanela",
            SizeFlagsHorizontal = SizeFlags.ExpandFill, SizeFlagsVertical = SizeFlags.ExpandFill,
        };
        margem.AddChild(rolagem);
        Conteudo = new VBoxContainer { SizeFlagsVertical = SizeFlags.ExpandFill, SizeFlagsHorizontal = SizeFlags.ExpandFill };
        Conteudo.AddThemeConstantOverride("separation", 8);
        rolagem.AddChild(Conteudo);

        AddChild(_alcas);
        MontarAlcasRedimensionamento(_alcas);
        VisibilityChanged += () => { if (!IsVisibleInTree()) CancelarGesto(); };
        AplicarTema(_cores, null);
    }

    void MontarAlcasRedimensionamento(Control overlay)
    {
        Alca(overlay, DirecaoRedimensionamento.Esquerda, CursorShape.Hsize, "AlcaEsquerda",
            new Vector4(0, 0, 0, 1), new Vector4(0, EspessuraBorda, TamanhoCanto, -TamanhoCanto));
        Alca(overlay, DirecaoRedimensionamento.Direita, CursorShape.Hsize, "AlcaDireita",
            new Vector4(1, 1, 0, 1), new Vector4(-EspessuraBorda, 0, TamanhoCanto, -TamanhoCanto));
        Alca(overlay, DirecaoRedimensionamento.Topo, CursorShape.Vsize, "AlcaTopo",
            new Vector4(0, 1, 0, 0), new Vector4(TamanhoCanto, -TamanhoCanto, 0, EspessuraBorda));
        Alca(overlay, DirecaoRedimensionamento.Fundo, CursorShape.Vsize, "AlcaFundo",
            new Vector4(0, 1, 1, 1), new Vector4(TamanhoCanto, -TamanhoCanto, -EspessuraBorda, 0));
        // Os cantos ficam por cima das bordas para receber o clique nas pontas.
        Alca(overlay, DirecaoRedimensionamento.EsquerdaTopo, CursorShape.Fdiagsize, "AlcaEsquerdaTopo",
            new Vector4(0, 0, 0, 0), new Vector4(0, TamanhoCanto, 0, TamanhoCanto));
        Alca(overlay, DirecaoRedimensionamento.DireitaTopo, CursorShape.Bdiagsize, "AlcaDireitaTopo",
            new Vector4(1, 1, 0, 0), new Vector4(-TamanhoCanto, 0, 0, TamanhoCanto));
        Alca(overlay, DirecaoRedimensionamento.EsquerdaFundo, CursorShape.Bdiagsize, "AlcaEsquerdaFundo",
            new Vector4(0, 0, 1, 1), new Vector4(0, TamanhoCanto, -TamanhoCanto, 0));
        Alca(overlay, DirecaoRedimensionamento.DireitaFundo, CursorShape.Fdiagsize, "AlcaDireitaFundo",
            new Vector4(1, 1, 1, 1), new Vector4(-TamanhoCanto, 0, -TamanhoCanto, 0));
    }

    void Alca(Control overlay, DirecaoRedimensionamento direcao, CursorShape cursor, string nome, Vector4 ancoras, Vector4 deslocamentos)
    {
        var alca = new Control
        {
            Name = nome,
            MouseDefaultCursorShape = cursor,
            TooltipText = "Arraste para redimensionar",
        };
        overlay.AddChild(alca);
        alca.AnchorLeft = ancoras.X;
        alca.AnchorRight = ancoras.Y;
        alca.AnchorTop = ancoras.Z;
        alca.AnchorBottom = ancoras.W;
        alca.OffsetLeft = deslocamentos.X;
        alca.OffsetRight = deslocamentos.Y;
        alca.OffsetTop = deslocamentos.Z;
        alca.OffsetBottom = deslocamentos.W;
        alca.GuiInput += e =>
        {
            if (e is InputEventMouseButton { ButtonIndex: MouseButton.Left, Pressed: true } && Modo == ModoJanela.Livre)
            {
                Focar();
                _redimensionando = true;
                _direcao = direcao;
                _retanguloInicial = new Rect2(Position, Size);
                _deslocamentoMouse = Vector2.Zero;
                AcceptEvent();
            }
        };
    }

    static Button BotaoDaBarra(Control pai, string nome, string texto, string dica, float esquerda, Action acao)
    {
        var b = new Button
        {
            Name = nome, Text = texto, ThemeTypeVariation = "BotaoFechar",
            TooltipText = dica, FocusMode = FocusModeEnum.None,
        };
        b.AddThemeFontSizeOverride("font_size", 15);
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
        if (!ativa)
        {
            caixa.ShadowSize = 6;
            caixa.ShadowColor = Color.FromHtml("#00000024");
        }
        AddThemeStyleboxOverride("panel", caixa);
        var barra = _cores.CaixaBarraTitulo();
        barra.BgColor = ativa ? _cores.FundoBarraTitulo : _cores.FundoLateral;
        _barra.AddThemeStyleboxOverride("panel", barra);
        _titulo.AddThemeColorOverride("font_color", ativa ? _cores.Texto : _cores.TextoApagado);
        if (_cabecalho.GetNodeOrNull<OptionButton>("Alvo") is { } alvo)
        {
            alvo.AddThemeStyleboxOverride("normal", TemaMourisco.Caixa(_cores.Botao, 14, 12, 2));
            alvo.AddThemeColorOverride("font_color", ativa ? _cores.Texto : _cores.TextoApagado);
        }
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
    public void Minimizar() { Visible = false; SolicitouMinimizar?.Invoke(); }
    public void Fechar() { Visible = false; SolicitouFechar?.Invoke(); }
    public void Focar(bool registrar = true) { MoveToFront(); MarcarAtiva(true); Focada?.Invoke(registrar); }
    public void AlternarMaximizada() => DefinirModo(Modo == ModoJanela.Maximizada ? ModoJanela.Livre : ModoJanela.Maximizada);
    public void Encaixar(bool direita) => DefinirModo(direita ? ModoJanela.Direita : ModoJanela.Esquerda);

    public void RestaurarModo(ModoJanela modo)
    {
        _livre = new Rect2(Position, Size);
        Modo = modo;
        Callable.From(AjustarNaArea).CallDeferred();
    }

    void DefinirModo(ModoJanela modo, bool guardarLivre = true)
    {
        if (guardarLivre && Modo == ModoJanela.Livre) _livre = new Rect2(Position, Size);
        if (modo == ModoJanela.Livre) { Position = _livre.Position; Size = _livre.Size; }
        Modo = modo;
        AjustarNaArea();
        GeometriaAlterada?.Invoke();
    }

    // A prévia e o encaixe usam a mesma divisão, inclusive após mudar a resolução.
    internal static Rect2? EspacoDeEncaixe(ModoJanela modo, Vector2 area, Vector2 minimo)
    {
        if (modo == ModoJanela.Maximizada) return new Rect2(Vector2.Zero, area);
        bool segunda = modo == ModoJanela.Direita;
        var largura = Mathf.Floor((area.X - EspacoEntreJanelas) / 2);
        var altura = Mathf.Floor((area.Y - EspacoEntreJanelas) / 2);
        if (largura >= minimo.X && area.Y >= minimo.Y)
            return new Rect2(segunda ? area.X - largura : 0, 0, largura, area.Y);
        if (altura >= minimo.Y && area.X >= minimo.X)
            return new Rect2(0, segunda ? area.Y - altura : 0, area.X, altura);
        return null;
    }

    public void AjustarNaArea()
    {
        if (!IsInsideTree()) return;
        var area = GetParentAreaSize();
        if (area.X <= 0 || area.Y <= 0) return;
        _ajustandoArea = true;
        _alcas.Visible = Modo == ModoJanela.Livre;
        bool maximizada = Modo == ModoJanela.Maximizada;
        _maximizar.Text = maximizada ? "▣" : "□";
        _maximizar.TooltipText = (maximizada ? "Restaurar" : "Maximizar") + " (Alt+F10) · Alt+←/→ encaixa";
        if (Modo != ModoJanela.Livre)
        {
            var destino = EspacoDeEncaixe(Modo, area, GetCombinedMinimumSize()) ?? new Rect2(Vector2.Zero, area);
            Size = destino.Size;
            Position = destino.Position;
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
        if (evento is InputEventMouseButton { ButtonIndex: MouseButton.Right, Pressed: true } direito)
        {
            Focar();
            AbrirMenuTitulo(direito.GlobalPosition);
            AcceptEvent();
            return;
        }
        if (evento is not InputEventMouseButton { ButtonIndex: MouseButton.Left, Pressed: true } b) return;
        Focar();
        CancelarGesto();
        if (b.DoubleClick) { AlternarMaximizada(); AcceptEvent(); return; }
        // GuiInput entrega Position local à barra. GlobalPosition e _Input usam o viewport.
        _inicioPressao = PontoNaArea(b.GlobalPosition);
        _pontoNaJanela = _inicioPressao - Position;
        _deslocamentoBarra = Vector2.Zero;
        _pressionouBarra = true;
        AcceptEvent();
    }

    Vector2 PontoNaArea(Vector2 global) => GetParent<Control>().GetGlobalTransformWithCanvas().AffineInverse() * global;
    Vector2 DeltaNaArea(Vector2 delta) => GetParent<Control>().GetGlobalTransformWithCanvas().AffineInverse().BasisXform(delta);

    void CancelarGesto()
    {
        _pressionouBarra = _arrastando = _redimensionando = false;
        AnunciarPrevia(null);
    }

    void MoverPelaBarra(Vector2 mouse, Vector2 delta)
    {
        _deslocamentoBarra += delta;
        if (!_arrastando)
        {
            if (_deslocamentoBarra.LengthSquared() < LimiarArraste * LimiarArraste) return;
            _retanguloInicial = RetanguloLivre;
            if (Modo != ModoJanela.Livre)
            {
                var fracao = Mathf.Clamp(_pontoNaJanela.X / Size.X, 0, 1);
                Modo = ModoJanela.Livre;
                Size = _retanguloInicial.Size;
                AjustarNaArea();
                _pontoNaJanela.X = fracao * Size.X;
            }
            _arrastando = true;
        }
        var mouseSemRolagem = _inicioPressao + _deslocamentoBarra;
        Position = (mouseSemRolagem - _pontoNaJanela).Clamp(Vector2.Zero, (GetParentAreaSize() - Size).Max(Vector2.Zero));
        AnunciarPrevia(AlvoEncaixe(mouse));
    }

    void AbrirMenuTitulo(Vector2 ponteiro)
    {
        if (_menu is null)
        {
            _menu = new PopupMenu { Name = "MenuJanela" };
            AddChild(_menu);
            _menu.IdPressed += id =>
            {
                switch (id)
                {
                    case 0: Minimizar(); break;
                    case 1: AlternarMaximizada(); break;
                    case 2: Encaixar(false); break;
                    case 3: Encaixar(true); break;
                    case 4: OrganizarLadoALado?.Invoke(this); break;
                    case 5: Fechar(); break;
                }
            };
        }
        _menu.Theme = Theme;
        _menu.Clear();
        _menu.AddItem("Minimizar", 0);
        _menu.AddItem(Modo == ModoJanela.Maximizada ? "Restaurar" : "Maximizar", 1);
        _menu.AddSeparator();
        _menu.AddItem("Encaixar à esquerda", 2);
        _menu.AddItem("Encaixar à direita", 3);
        _menu.AddItem("Organizar duas janelas lado a lado", 4);
        _menu.AddSeparator();
        _menu.AddItem("Fechar", 5);
        _menu.Position = _menu.IsEmbedded() ? (Vector2I)ponteiro : DisplayServer.MouseGetPosition();
        _menu.Popup();
    }

    ModoJanela? AlvoEncaixe(Vector2 mouseArea)
    {
        var area = GetParentAreaSize();
        if (mouseArea.Y <= 6) return ModoJanela.Maximizada;
        if (mouseArea.X <= 8) return ModoJanela.Esquerda;
        if (mouseArea.X >= area.X - 8) return ModoJanela.Direita;
        return null;
    }

    void AnunciarPrevia(ModoJanela? alvo)
    {
        if (_previaEncaixe == alvo) return;
        _previaEncaixe = alvo;
        PreviaEncaixe?.Invoke(alvo);
    }

    void AplicarRedimensionamento()
    {
        var area = GetParentAreaSize();
        var minimo = GetCombinedMinimumSize();
        var origem = _retanguloInicial.Position;
        var tamanho = _retanguloInicial.Size;
        var delta = _deslocamentoMouse;
        var oeste = _direcao is DirecaoRedimensionamento.Esquerda or DirecaoRedimensionamento.EsquerdaTopo or DirecaoRedimensionamento.EsquerdaFundo;
        var leste = _direcao is DirecaoRedimensionamento.Direita or DirecaoRedimensionamento.DireitaTopo or DirecaoRedimensionamento.DireitaFundo;
        var norte = _direcao is DirecaoRedimensionamento.Topo or DirecaoRedimensionamento.EsquerdaTopo or DirecaoRedimensionamento.DireitaTopo;
        var sul = _direcao is DirecaoRedimensionamento.Fundo or DirecaoRedimensionamento.EsquerdaFundo or DirecaoRedimensionamento.DireitaFundo;
        float x = origem.X, y = origem.Y, largura = tamanho.X, altura = tamanho.Y;
        if (oeste)
        {
            var direita = Mathf.Min(origem.X + tamanho.X, area.X);
            var novoX = Mathf.Clamp(origem.X + delta.X, 0, Mathf.Max(0, direita - minimo.X));
            x = novoX;
            largura = Mathf.Max(minimo.X, direita - novoX);
        }
        else if (leste)
        {
            var direita = Mathf.Clamp(origem.X + tamanho.X + delta.X, origem.X + minimo.X, Mathf.Max(origem.X + minimo.X, area.X));
            largura = direita - origem.X;
        }
        if (norte)
        {
            var baseY = Mathf.Min(origem.Y + tamanho.Y, area.Y);
            var novoY = Mathf.Clamp(origem.Y + delta.Y, 0, Mathf.Max(0, baseY - minimo.Y));
            y = novoY;
            altura = Mathf.Max(minimo.Y, baseY - novoY);
        }
        else if (sul)
        {
            var baseY = Mathf.Clamp(origem.Y + tamanho.Y + delta.Y, origem.Y + minimo.Y, Mathf.Max(origem.Y + minimo.Y, area.Y));
            altura = baseY - origem.Y;
        }
        Position = new Vector2(x, y);
        Size = new Vector2(largura, altura);
    }

    public override void _Input(InputEvent evento)
    {
        if (!IsVisibleInTree()) return;
        if (evento is InputEventMouseMotion m)
        {
            if (_redimensionando)
            {
                _deslocamentoMouse += DeltaNaArea(m.Relative);
                AplicarRedimensionamento();
                GetViewport().SetInputAsHandled();
            }
            else if (_pressionouBarra)
            {
                MoverPelaBarra(PontoNaArea(m.GlobalPosition), DeltaNaArea(m.Relative));
                GetViewport().SetInputAsHandled();
            }
        }
        if (evento is InputEventMouseButton { ButtonIndex: MouseButton.Left, Pressed: false } soltou && (_pressionouBarra || _redimensionando))
        {
            var arrastou = _arrastando;
            var redimensionou = _redimensionando;
            CancelarGesto();
            var mouse = PontoNaArea(soltou.GlobalPosition);
            if (arrastou && AlvoEncaixe(mouse) is { } alvo)
            {
                _livre = _retanguloInicial;
                DefinirModo(alvo, guardarLivre: false);
            }
            else if (arrastou || redimensionou) GeometriaAlterada?.Invoke();
        }
        if (!_ativa || evento is not InputEventKey { Pressed: true, Echo: false, AltPressed: true } tecla) return;
        if (InterceptaAtalhoJanela?.Invoke(tecla) == true) return;
        switch (tecla.Keycode)
        {
            case Key.F10: AlternarMaximizada(); break;
            case Key.F9: Minimizar(); break;
            case Key.Left: Encaixar(false); break;
            case Key.Right: Encaixar(true); break;
            default: return;
        }
        GetViewport().SetInputAsHandled();
    }
}
