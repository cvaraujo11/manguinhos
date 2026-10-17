using System;
using System.Linq;
using Godot;
using Manguinhos.Motor;

namespace Manguinhos.Jogo;

/// <summary>
/// A estação MouriscoOS na tela do computador, no visual GNOME/Adwaita: painel superior com relógio e estado da rede,
/// janelas (Terminal, Arquivos, Rede e Objetivos), dash na base para abrir os apps e temas claro e escuro.
/// Todas as janelas mostram e alteram o mesmo <see cref="Mundo"/> do motor: editar um arquivo no explorador é a
/// mesma ação que o <c>echo</c> do terminal. O mundo é da <see cref="Partida"/> (autoload); a estação só mostra e aplica.
/// </summary>
public partial class Estacao : CanvasLayer
{
    /// <summary>Ação que a própria estação está aplicando, para saber se a mudança veio do explorador de arquivos.</summary>
    Acao? _aplicando;
    string? _aviso;
    TemaMourisco _cores = TemaMourisco.Claro;

    Control _raiz = null!;
    TextureRect _papelDeParede = null!;
    PanelContainer _faixaObjetivo = null!;
    Label _objetivo = null!;
    TextureRect _iconeFaixa = null!;
    Control _area = null!;
    HBoxContainer _dash = null!;
    PanelContainer _fundoDash = null!;
    Label _relogio = null!;
    TextureRect _iconeRede = null!;
    Button _botaoTema = null!;
    Janela _janTerminal = null!, _janArquivos = null!, _janRede = null!, _janObjetivos = null!, _janCobra = null!;
    readonly System.Collections.Generic.List<Janela> _janelas = new();

    // Terminal
    MaquinaId _maquina = MaquinaId.Pc;
    RichTextLabel _saida = null!;
    LineEdit _entrada = null!;

    // Arquivos
    MaquinaId _maquinaArquivos = MaquinaId.Pc;
    ItemList _lista = null!;
    TextEdit _editor = null!;
    Label _estadoArquivo = null!;
    Button _salvar = null!;
    string? _caminho;

    // Rede e objetivos
    RichTextLabel _rede = null!;
    Label _objetivoJanela = null!;

    // Cobra
    ScrollContainer _rolagemCobra = null!;
    VBoxContainer _conversa = null!;
    LineEdit _entradaCobra = null!;
    int _mensagensMostradas = -1;

    public bool Aberta { get; private set; }
    public event Action? Abriu;
    public Mundo Mundo => Partida.Atual.Mundo;

    /// <summary>
    /// Máquinas que esta estação enxerga, no seletor do Terminal e dos Arquivos e na janela Rede; o terminal começa na
    /// primeira. Definir antes de a estação entrar na árvore. Sem lista, é a estação de casa: as do homelab do quarto
    /// (o PC de casa primeiro) e, com o acesso remoto instalado, também as da gráfica.
    /// A gráfica aponta para o PC do balcão (lugares/Grafica.cs).
    /// </summary>
    public System.Collections.Generic.IReadOnlyList<MaquinaId>? Maquinas { get; set; }

    System.Collections.Generic.IEnumerable<Maquina> MaquinasVisiveis =>
        Maquinas is not null ? Maquinas.Select(Homelab.DaMaquina)
        : Mundo.Grafica.AcessoRemoto ? Homelab.Maquinas.Concat(GraficaBairro.Maquinas) : Homelab.Maquinas;

    /// <summary>O cabo e a eth0 do PC de casa só valem quando a estação é a do quarto.</summary>
    bool EhOPcDeCasa => Maquinas is null;

    /// <summary>A estação do PC do balcão da gráfica: objetivo da gráfica e o botão do acesso remoto.</summary>
    bool EhDaGrafica => Maquinas?.Contains(MaquinaId.PcGrafica) == true;

    /// <summary>A estação do laboratório do colégio: objetivo do laboratório, sem acesso remoto nem ferramentas de casa.</summary>
    bool EhDoLaboratorio => Maquinas?.Any(LaboratorioColegio.EhDoLaboratorio) == true;

    readonly System.Collections.Generic.List<OptionButton> _seletores = new();
    string _maquinasNoSeletor = "";
    Button _instalarRemoto = null!, _revogarRemoto = null!;
    readonly System.Collections.Generic.List<Control> _soDeCasa = new();

    /// <summary>Passo do tutorial em andamento, para a Cobra dar a dica do passo. Sem ele, a Cobra olha só o mundo.</summary>
    public Func<Passo?>? PassoTutorial { get; set; }

    /// <summary>Texto que substitui o objetivo do episódio enquanto o tutorial está em andamento.</summary>
    public string? Aviso
    {
        get => _aviso;
        set { _aviso = value; if (_objetivo is not null) AtualizarObjetivo(); }
    }

    public override void _Ready()
    {
        Layer = 10;
        Visible = false;
        _maquina = _maquinaArquivos = MaquinasVisiveis.First().Id;

        _raiz = new Control { Theme = _cores.Montar() };
        _raiz.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        AddChild(_raiz);

        _papelDeParede = new TextureRect { ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, StretchMode = TextureRect.StretchModeEnum.Scale };
        _papelDeParede.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        _raiz.AddChild(_papelDeParede);

        var coluna = new VBoxContainer();
        coluna.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        coluna.AddThemeConstantOverride("separation", 0);
        _raiz.AddChild(coluna);
        coluna.AddChild(MontarPainelSuperior());

        var desktop = new MarginContainer { SizeFlagsVertical = Control.SizeFlags.ExpandFill };
        foreach (var lado in new[] { "left", "right", "top", "bottom" }) desktop.AddThemeConstantOverride($"margin_{lado}", 12);
        coluna.AddChild(desktop);
        var camadas = new VBoxContainer();
        camadas.AddThemeConstantOverride("separation", 10);
        desktop.AddChild(camadas);

        // Objetivo (ou passo do tutorial) como uma notificação fixa do GNOME, no alto e ao centro.
        var centroFaixa = new CenterContainer();
        camadas.AddChild(centroFaixa);
        _faixaObjetivo = new PanelContainer { CustomMinimumSize = new Vector2(620, 0) };
        centroFaixa.AddChild(_faixaObjetivo);
        var linhaFaixa = new HBoxContainer();
        linhaFaixa.AddThemeConstantOverride("separation", 12);
        _faixaObjetivo.AddChild(linhaFaixa);
        _iconeFaixa = IconeFixo("circle-check", 20);
        linhaFaixa.AddChild(_iconeFaixa);
        _objetivo = new Label { AutowrapMode = TextServer.AutowrapMode.WordSmart, SizeFlagsHorizontal = Control.SizeFlags.ExpandFill, CustomMinimumSize = new Vector2(560, 0) };
        linhaFaixa.AddChild(_objetivo);

        _area = new Control { SizeFlagsVertical = Control.SizeFlags.ExpandFill, ClipContents = true };
        camadas.AddChild(_area);

        var centroDash = new CenterContainer();
        camadas.AddChild(centroDash);
        _fundoDash = new PanelContainer();
        _fundoDash.AddThemeStyleboxOverride("panel", TemaMourisco.Caixa(new Color(0.12f, 0.12f, 0.14f, 0.85f), 20, 10, 8));
        centroDash.AddChild(_fundoDash);
        _dash = new HBoxContainer();
        _dash.AddThemeConstantOverride("separation", 8);
        _fundoDash.AddChild(_dash);

        _janTerminal = NovaJanela("Terminal", new Vector2(0, 0), new Vector2(760, 440));
        _janArquivos = NovaJanela("Arquivos", new Vector2(120, 30), new Vector2(820, 440));
        _janRede = NovaJanela("Rede do laboratório", new Vector2(640, 10), new Vector2(520, 300));
        _janObjetivos = NovaJanela("Objetivos", new Vector2(700, 200), new Vector2(480, 290));
        _janCobra = NovaJanela("Cobra", new Vector2(780, 20), new Vector2(420, 460));
        MontarTerminal(_janTerminal.Conteudo);
        MontarArquivos(_janArquivos.Conteudo);
        MontarRede(_janRede.Conteudo);
        MontarObjetivos(_janObjetivos.Conteudo);
        MontarCobra(_janCobra.Conteudo);
        _janArquivos.Visible = _janRede.Visible = _janObjetivos.Visible = _janCobra.Visible = false;

        AppNoDash("terminal", _janTerminal, () => _entrada.GrabFocus());
        AppNoDash("folder", _janArquivos, AtualizarArquivos);
        AppNoDash("lan", _janRede, AtualizarRede);
        AppNoDash("circle-check", _janObjetivos, null);
        AppNoDash("chat-bubble", _janCobra, () => { AtualizarCobra(forcar: true); _entradaCobra.GrabFocus(); });

        AplicarTema(_cores);
        // De volta ao quarto, o terminal mostra o que já tinha sido feito (o motor guarda as últimas entradas).
        foreach (var e in Mundo.Historico.Where(e => MaquinasVisiveis.Any(m => m.Id == e.Maquina)))
        {
            Escrever($"[{Homelab.DaMaquina(e.Maquina).Nome}]$ {e.Entrada}", TemaMourisco.PromptTerminal);
            if (e.Saida.Length > 0) Escrever(e.Saida);
        }
        Escrever($"{Narrativa.Sistema} pronto. Digite help para ver os comandos.", TemaMourisco.ApagadoTerminal);
        AtualizarObjetivo();
        Partida.Atual.Ouvir(this, mundo: _ => AoMudarMundo());
    }

    /// <summary>Painel superior do GNOME Shell: Atividades à esquerda, relógio no centro e estado à direita.</summary>
    Control MontarPainelSuperior()
    {
        var painel = new PanelContainer { CustomMinimumSize = new Vector2(0, TemaMourisco.AlturaPainel) };
        painel.AddThemeStyleboxOverride("panel", TemaMourisco.Caixa(TemaMourisco.FundoPainel, 0, 8, 0));
        var linha = new HBoxContainer();
        linha.AddThemeConstantOverride("separation", 0);
        painel.AddChild(linha);

        var esquerda = new HBoxContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill, SizeFlagsStretchRatio = 1 };
        linha.AddChild(esquerda);
        var atividades = BotaoDoPainel("Atividades", null, () => _fundoDash.Visible = !_fundoDash.Visible);
        atividades.TooltipText = "Mostrar ou esconder o dash";
        esquerda.AddChild(atividades);

        _relogio = Paleta.Rotulo("", TemaMourisco.TextoPainel, 14, Paleta.AdwaitaSansNegrito);
        _relogio.AutowrapMode = TextServer.AutowrapMode.Off;
        _relogio.HorizontalAlignment = HorizontalAlignment.Center;
        _relogio.VerticalAlignment = VerticalAlignment.Center;
        linha.AddChild(_relogio);

        var direita = new HBoxContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill, SizeFlagsStretchRatio = 1, Alignment = BoxContainer.AlignmentMode.End };
        direita.AddThemeConstantOverride("separation", 10);
        linha.AddChild(direita);
        _iconeRede = IconeFixo("lan-x", 16);
        _iconeRede.Modulate = TemaMourisco.TextoPainel;
        direita.AddChild(_iconeRede);
        var som = IconeFixo("speaker-max", 16);
        som.Modulate = TemaMourisco.TextoPainel;
        direita.AddChild(som);
        _botaoTema = BotaoDoPainel("", "dark-mode", () => AplicarTema(_cores.Escuro ? TemaMourisco.Claro : TemaMourisco.EscuroPadrao));
        direita.AddChild(_botaoTema);
        direita.AddChild(BotaoDoPainel("Levantar (Esc)", "shutdown", Fechar));
        return painel;
    }

    static Button BotaoDoPainel(string texto, string? icone, Action acao)
    {
        var b = new Button { Text = texto, FocusMode = Control.FocusModeEnum.None, ExpandIcon = false };
        if (icone is not null) b.Icon = Paleta.Icone(icone);
        b.AddThemeFontOverride("font", Paleta.AdwaitaSansNegrito);
        b.AddThemeFontSizeOverride("font_size", 14);
        b.AddThemeConstantOverride("icon_max_width", 16);
        var vazio = TemaMourisco.Caixa(Colors.Transparent, 14, 10, 2);
        b.AddThemeStyleboxOverride("normal", vazio);
        b.AddThemeStyleboxOverride("hover", TemaMourisco.Caixa(new Color(1, 1, 1, 0.17f), 14, 10, 2));
        b.AddThemeStyleboxOverride("pressed", TemaMourisco.Caixa(new Color(1, 1, 1, 0.28f), 14, 10, 2));
        b.AddThemeStyleboxOverride("hover_pressed", TemaMourisco.Caixa(new Color(1, 1, 1, 0.28f), 14, 10, 2));
        b.AddThemeStyleboxOverride("focus", new StyleBoxEmpty());
        foreach (var cor in new[] { "font_color", "font_hover_color", "font_pressed_color", "font_hover_pressed_color", "icon_normal_color", "icon_hover_color", "icon_pressed_color", "icon_hover_pressed_color" })
            b.AddThemeColorOverride(cor, TemaMourisco.TextoPainel);
        b.Pressed += acao;
        return b;
    }

    static TextureRect IconeFixo(string nome, int tamanho) => new()
    {
        Texture = Paleta.Icone(nome),
        ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
        StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
        CustomMinimumSize = new Vector2(tamanho, tamanho),
        SizeFlagsVertical = Control.SizeFlags.ShrinkCenter,
        MouseFilter = Control.MouseFilterEnum.Ignore,
    };

    /// <summary>Ícone do app no dash, com o ponto embaixo enquanto a janela está aberta, como no GNOME.</summary>
    void AppNoDash(string icone, Janela janela, Action? aoAbrir)
    {
        var coluna = new VBoxContainer();
        coluna.AddThemeConstantOverride("separation", 2);
        _dash.AddChild(coluna);
        var b = new Button
        {
            Icon = Paleta.Icone(icone),
            ExpandIcon = true,
            FocusMode = Control.FocusModeEnum.None,
            CustomMinimumSize = new Vector2(48, 48),
            TooltipText = janela.Titulo,
            IconAlignment = HorizontalAlignment.Center,
        };
        b.AddThemeStyleboxOverride("normal", TemaMourisco.Caixa(new Color(1, 1, 1, 0.08f), 12, 12, 12));
        b.AddThemeStyleboxOverride("hover", TemaMourisco.Caixa(new Color(1, 1, 1, 0.18f), 12, 12, 12));
        b.AddThemeStyleboxOverride("pressed", TemaMourisco.Caixa(new Color(1, 1, 1, 0.28f), 12, 12, 12));
        b.AddThemeStyleboxOverride("focus", new StyleBoxEmpty());
        foreach (var cor in new[] { "icon_normal_color", "icon_hover_color", "icon_pressed_color", "icon_hover_pressed_color" })
            b.AddThemeColorOverride(cor, TemaMourisco.TextoPainel);
        b.Pressed += () => { janela.Mostrar(); aoAbrir?.Invoke(); };
        coluna.AddChild(b);

        var ponto = new Panel { CustomMinimumSize = new Vector2(5, 5), SizeFlagsHorizontal = Control.SizeFlags.ShrinkCenter, MouseFilter = Control.MouseFilterEnum.Ignore };
        ponto.AddThemeStyleboxOverride("panel", TemaMourisco.Caixa(TemaMourisco.TextoPainel, 3));
        coluna.AddChild(ponto);
        void Atualizar() => ponto.Modulate = janela.Visible ? Colors.White : Colors.Transparent;
        janela.VisibilityChanged += Atualizar;
        Atualizar();
    }

    /// <summary>Troca entre claro e escuro: janelas, controles, papel de parede e textos coloridos.</summary>
    void AplicarTema(TemaMourisco cores)
    {
        _cores = cores;
        var tema = cores.Montar();
        _raiz.Theme = tema;
        foreach (var j in _janelas) j.AplicarTema(cores, tema);
        _papelDeParede.Texture = new GradientTexture2D
        {
            Width = 256,
            Height = 256,
            FillFrom = new Vector2(0, 0),
            FillTo = new Vector2(0.6f, 1),
            Gradient = new Gradient { Colors = new[] { cores.FundoTelaTopo, cores.FundoTelaBase } },
        };
        var faixa = TemaMourisco.Caixa(cores.FundoVista, 12, 16, 12);
        faixa.ShadowColor = cores.Sombra;
        faixa.ShadowSize = 8;
        _faixaObjetivo.AddThemeStyleboxOverride("panel", faixa);
        _iconeFaixa.Modulate = cores.TextoDestaque;
        _botaoTema.Icon = Paleta.Icone(cores.Escuro ? "sun" : "dark-mode");
        _botaoTema.TooltipText = cores.Escuro ? "Tema claro" : "Tema escuro";
        AtualizarRede();
        if (_janArquivos.Visible) AtualizarArquivos();
        AtualizarCobra(forcar: true);
    }

    public override void _Process(double delta)
    {
        if (!Aberta) return;
        // O relógio é o da Rotina (Dia.cs, na partida); a estação só mostra, no formato do GNOME.
        var relogio = Partida.Atual.Dia.Rotina.Relogio.Replace(", dia", "").Replace(" · ", "  ");
        if (_relogio.Text != relogio) _relogio.Text = relogio;
    }

    Janela NovaJanela(string titulo, Vector2 posicao, Vector2 tamanho)
    {
        var j = new Janela(titulo, posicao, tamanho);
        _area.AddChild(j);
        _janelas.Add(j);
        return j;
    }

    static Button Botao(Container pai, string texto, Action acao, bool sugerido = false)
    {
        var b = new Button { Text = texto, FocusMode = Control.FocusModeEnum.None };
        if (sugerido) b.ThemeTypeVariation = "BotaoSugerido";
        b.Pressed += acao;
        pai.AddChild(b);
        return b;
    }

    OptionButton SeletorDeMaquina(Action<MaquinaId> escolheu)
    {
        var o = new OptionButton { FocusMode = Control.FocusModeEnum.None };
        foreach (var m in MaquinasVisiveis) o.AddItem($"{m.Nome} ({m.Ip})", (int)m.Id);
        o.ItemSelected += i => escolheu((MaquinaId)o.GetItemId((int)i));
        _seletores.Add(o);
        _maquinasNoSeletor = ChaveDasMaquinas();
        return o;
    }

    string ChaveDasMaquinas() => string.Join(",", MaquinasVisiveis.Select(m => m.Id));

    /// <summary>
    /// O acesso remoto foi instalado ou revogado: os seletores ganham ou perdem as máquinas da gráfica, mantendo a escolha
    /// quando ela continua na lista.
    /// </summary>
    void RecarregarSeletores()
    {
        var chave = ChaveDasMaquinas();
        if (chave == _maquinasNoSeletor) return;
        _maquinasNoSeletor = chave;
        var ids = MaquinasVisiveis.Select(m => m.Id).ToList();
        if (!ids.Contains(_maquina)) _maquina = ids[0];
        if (!ids.Contains(_maquinaArquivos)) { _maquinaArquivos = ids[0]; _caminho = null; }
        for (var s = 0; s < _seletores.Count; s++)
        {
            var o = _seletores[s];
            o.Clear();
            foreach (var m in MaquinasVisiveis) o.AddItem($"{m.Nome} ({m.Ip})", (int)m.Id);
            o.Select(o.GetItemIndex((int)(s == 0 ? _maquina : _maquinaArquivos)));
        }
    }

    // ---------- Terminal ----------

    void MontarTerminal(Container c)
    {
        c.AddChild(SeletorDeMaquina(m => { _maquina = m; _entrada.GrabFocus(); }));
        // O terminal fica escuro nos dois temas, como o Console do GNOME no perfil escuro.
        var tela = new PanelContainer { SizeFlagsVertical = Control.SizeFlags.ExpandFill };
        tela.AddThemeStyleboxOverride("panel", TemaMourisco.Caixa(TemaMourisco.FundoTerminal, TemaMourisco.RaioBotao, 10, 8));
        c.AddChild(tela);
        var colunaTela = new VBoxContainer();
        tela.AddChild(colunaTela);
        _saida = new RichTextLabel { ScrollFollowing = true, SelectionEnabled = true, BbcodeEnabled = false, SizeFlagsVertical = Control.SizeFlags.ExpandFill };
        _saida.AddThemeFontOverride("normal_font", Paleta.AdwaitaMono);
        _saida.AddThemeFontSizeOverride("normal_font_size", 15);
        _saida.AddThemeColorOverride("default_color", TemaMourisco.TextoTerminal);
        colunaTela.AddChild(_saida);
        _entrada = new LineEdit { PlaceholderText = "Digite um comando (help para ajuda) e tecle Enter" };
        _entrada.AddThemeFontOverride("font", Paleta.AdwaitaMono);
        _entrada.AddThemeFontSizeOverride("font_size", 15);
        _entrada.AddThemeColorOverride("font_color", TemaMourisco.TextoTerminal);
        _entrada.AddThemeColorOverride("caret_color", TemaMourisco.TextoTerminal);
        _entrada.AddThemeColorOverride("font_placeholder_color", TemaMourisco.ApagadoTerminal);
        var campo = TemaMourisco.Caixa(new Color(1, 1, 1, 0.06f), TemaMourisco.RaioBotao, 8, 6);
        _entrada.AddThemeStyleboxOverride("normal", campo);
        _entrada.AddThemeStyleboxOverride("focus", new StyleBoxEmpty());
        _entrada.TextSubmitted += Executar;
        colunaTela.AddChild(_entrada);
    }

    void Executar(string texto)
    {
        _entrada.Clear();
        if (texto.Trim() == "clear") { _saida.Clear(); return; }
        Escrever($"[{Homelab.DaMaquina(_maquina).Nome}]$ {texto}", TemaMourisco.PromptTerminal);
        Aplicar(new Acao.Comando(_maquina, texto), null);
    }

    void Escrever(string texto, Color? cor = null)
    {
        if (cor is { } c) _saida.PushColor(c);
        _saida.AddText(texto);
        if (cor is not null) _saida.Pop();
        _saida.Newline();
    }

    // ---------- Arquivos ----------

    void MontarArquivos(Container c)
    {
        var linha = new HBoxContainer { SizeFlagsVertical = Control.SizeFlags.ExpandFill };
        linha.AddThemeConstantOverride("separation", 10);
        c.AddChild(linha);

        var esquerda = new VBoxContainer { CustomMinimumSize = new Vector2(260, 0) };
        linha.AddChild(esquerda);
        esquerda.AddChild(SeletorDeMaquina(m => { _maquinaArquivos = m; _caminho = null; AtualizarArquivos(); }));
        _lista = new ItemList { SizeFlagsVertical = Control.SizeFlags.ExpandFill };
        _lista.AddThemeFontOverride("font", Paleta.AdwaitaMono);
        _lista.AddThemeFontSizeOverride("font_size", 15);
        _lista.ItemSelected += i => { _caminho = _lista.GetItemText((int)i); MostrarArquivo(); };
        esquerda.AddChild(_lista);

        var direita = new VBoxContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        linha.AddChild(direita);
        _estadoArquivo = new Label { Text = "Escolha um arquivo.", ThemeTypeVariation = "RotuloApagado", AutowrapMode = TextServer.AutowrapMode.WordSmart };
        direita.AddChild(_estadoArquivo);
        _editor = new TextEdit { SizeFlagsVertical = Control.SizeFlags.ExpandFill, Editable = false };
        _editor.AddThemeFontOverride("font", Paleta.AdwaitaMono);
        _editor.AddThemeFontSizeOverride("font_size", 15);
        direita.AddChild(_editor);
        var botoes = new HBoxContainer();
        direita.AddChild(botoes);
        _salvar = Botao(botoes, "Salvar", Salvar, sugerido: true);
        Botao(botoes, "Descartar alterações", MostrarArquivo);
    }

    void AtualizarArquivos()
    {
        if (_lista is null) return;
        _lista.Clear();
        if (!Homelab.Alcanca(Mundo, _maquinaArquivos))
        {
            _caminho = null;
            _editor.Text = "";
            _editor.Editable = false;
            _salvar.Disabled = true;
            _estadoArquivo.Text = $"Sem conexão com {Homelab.DaMaquina(_maquinaArquivos).Nome}: a estação chega a ele pela rede.";
            _estadoArquivo.AddThemeColorOverride("font_color", _cores.Alerta);
            return;
        }
        foreach (var caminho in Mundo.ArquivosDe(_maquinaArquivos)) _lista.AddItem(caminho);
        MostrarArquivo();
    }

    void MostrarArquivo()
    {
        if (_caminho is null || Mundo.Ler(_maquinaArquivos, _caminho) is not { } conteudo)
        {
            _editor.Text = "";
            _editor.Editable = false;
            _salvar.Disabled = true;
            _estadoArquivo.Text = "Escolha um arquivo.";
            _estadoArquivo.AddThemeColorOverride("font_color", _cores.TextoApagado);
            return;
        }
        var somenteLeitura = Homelab.SomenteLeitura.Contains(Mundo.Chave(_maquinaArquivos, _caminho));
        _editor.Text = conteudo;
        _editor.Editable = !somenteLeitura;
        _salvar.Disabled = somenteLeitura;
        _estadoArquivo.Text = $"{Homelab.DaMaquina(_maquinaArquivos).Nome}:{_caminho}" + (somenteLeitura ? " · somente leitura" : "");
        _estadoArquivo.AddThemeColorOverride("font_color", somenteLeitura ? _cores.TextoApagado : _cores.Texto);
    }

    void Salvar()
    {
        if (_caminho is null) return;
        var texto = _editor.Text.EndsWith('\n') ? _editor.Text : _editor.Text + "\n";
        Aplicar(new Acao.Editar(_maquinaArquivos, _caminho, texto), $"arquivos: salvar {Homelab.DaMaquina(_maquinaArquivos).Nome}:{_caminho}");
    }

    // ---------- Rede ----------

    void MontarRede(Container c)
    {
        _rede = new RichTextLabel { SizeFlagsVertical = Control.SizeFlags.ExpandFill, BbcodeEnabled = false, SelectionEnabled = true };
        _rede.AddThemeFontOverride("normal_font", Paleta.AdwaitaMono);
        _rede.AddThemeFontSizeOverride("normal_font_size", 15);
        c.AddChild(_rede);
        Botao(c, "Atualizar", AtualizarRede);
    }

    /// <summary>O que a estação consegue observar da rede. Não mostra como o computador resolve nomes: isso se descobre no terminal.</summary>
    void AtualizarRede()
    {
        if (_rede is null) return;
        _rede.Clear();
        void Linha(string texto, Color cor)
        {
            _rede.PushColor(cor);
            _rede.AddText(texto);
            _rede.Pop();
            _rede.Newline();
        }
        foreach (var m in MaquinasVisiveis)
        {
            var alcanca = Homelab.Alcanca(Mundo, m.Id);
            Linha($"{m.Nome,-12} {m.Ip,-15}", _cores.TextoDestaque);
            if (m.Id == MaquinaId.Pc)
                Linha(Mundo.CaboPcConectado ? "  eth0: com sinal" : "  eth0: SEM SINAL (cabo?)", Mundo.CaboPcConectado ? _cores.Sucesso : _cores.Alerta);
            else if (m.Id == MaquinaId.ImpressoraGrafica)
                Linha("  sem terminal: painel no balcão da gráfica", _cores.TextoApagado);
            else if (!alcanca)
                Linha("  inacessível a partir da estação", _cores.Alerta);
            else if (m.Id == MaquinaId.Roteador)
                Linha($"  DNS do laboratório: {Homelab.Nome} → {Homelab.ResolverDns(Mundo, Homelab.Nome) ?? "(sem registro)"}", _cores.Texto);
            else if (m.Id == MaquinaId.Servidor)
                Linha(Mundo.ServicoAtivo ? "  serviço portal: ativo" : "  serviço portal: inativo", Mundo.ServicoAtivo ? _cores.Sucesso : _cores.TextoApagado);
            else
                Linha("  acessível a partir da estação", _cores.Texto);
        }
    }

    // ---------- Objetivos ----------

    void MontarObjetivos(Container c)
    {
        _objetivoJanela = new Label { AutowrapMode = TextServer.AutowrapMode.WordSmart };
        c.AddChild(_objetivoJanela);
        _soDeCasa.Add(Botao(c, "Verificar resultado", () => Aplicar(new Acao.Verificar(), "verificar"), sugerido: true));
        _soDeCasa.Add(Botao(c, "Iniciar incidente", () => Aplicar(new Acao.IniciarIncidente(), "incidente")));
        // Acesso remoto ao PC do balcão: instala-se na gráfica, com a dona do lado; revoga-se de qualquer estação.
        _instalarRemoto = Botao(c, "Instalar acesso remoto", () => Aplicar(new Acao.InstalarAcessoRemoto(), "acesso remoto: instalar"));
        _revogarRemoto = Botao(c, "Revogar acesso remoto", () => Aplicar(new Acao.RevogarAcessoRemoto(), "acesso remoto: revogar"));
        Botao(c, "Pedir dica à Cobra", () =>
        {
            _janCobra.Mostrar();
            Aplicar(new Acao.PedirDicaCobra(CanalCobra.Pc, PassoTutorial?.Invoke()));
        });
        _soDeCasa.Add(Botao(c, "Correio do laboratório", MostrarCorreio));
        c.AddChild(new Label { Text = "As respostas aparecem no Terminal.", ThemeTypeVariation = "RotuloApagado" });
    }

    void MostrarCorreio()
    {
        _janTerminal.Mostrar();
        Escrever("» correio\nGRÁFICA: " + Narrativa.MensagemGrafica);
        if (Mundo.Etapa == Etapa.Operacao)
            Escrever("LABORATÓRIO: Portal no ar. Quando quiser treinar uma falha, clique em Iniciar incidente.");
        else if (Mundo.Etapa == Etapa.Concluido)
            Escrever("LABORATÓRIO: Recuperação comprovada. Você tem algo para levar à gráfica: uma maneira melhor de observar e explicar.");
    }

    // ---------- Cobra ----------

    /// <summary>App da Cobra no MouriscoOS. O histórico é o mesmo do Papo do celular (<see cref="EstadoCobra"/>).</summary>
    void MontarCobra(Container c)
    {
        _rolagemCobra = new ScrollContainer { SizeFlagsVertical = Control.SizeFlags.ExpandFill, HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled };
        c.AddChild(_rolagemCobra);
        _conversa = new VBoxContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        _conversa.AddThemeConstantOverride("separation", 8);
        _rolagemCobra.AddChild(_conversa);

        var linha = new HBoxContainer();
        linha.AddThemeConstantOverride("separation", 6);
        c.AddChild(linha);
        _entradaCobra = new LineEdit { PlaceholderText = "Mensagem para a Cobra", SizeFlagsHorizontal = Control.SizeFlags.ExpandFill, MaxLength = Cobra.LimiteTexto };
        _entradaCobra.TextSubmitted += FalarComCobra;
        linha.AddChild(_entradaCobra);
        Botao(linha, "Enviar", () => FalarComCobra(_entradaCobra.Text), sugerido: true);
        Botao(c, "Pedir dica", () => Aplicar(new Acao.PedirDicaCobra(CanalCobra.Pc, PassoTutorial?.Invoke())));
    }

    void FalarComCobra(string texto)
    {
        if (texto.Trim().Length == 0) return;
        _entradaCobra.Clear();
        Aplicar(new Acao.FalarComCobra(texto, CanalCobra.Pc, PassoTutorial?.Invoke()));
    }

    /// <summary>Redesenha a conversa quando chega mensagem nova (de qualquer canal) ou quando o tema muda.</summary>
    void AtualizarCobra(bool forcar = false)
    {
        if (_conversa is null) return;
        var historico = Mundo.Cobra.Historico;
        if (!forcar && historico.Count == _mensagensMostradas) return;
        _mensagensMostradas = historico.Count;
        foreach (var filho in _conversa.GetChildren()) filho.QueueFree();
        if (historico.Count == 0)
            _conversa.AddChild(new Label { Text = "A Cobra acompanha o seu trabalho. Pergunte ou peça uma dica quando travar.", ThemeTypeVariation = "RotuloApagado", AutowrapMode = TextServer.AutowrapMode.WordSmart });
        foreach (var m in historico) _conversa.AddChild(Balao(m));
        // Espera o layout para descer até a última mensagem.
        Callable.From(() => _rolagemCobra.ScrollVertical = (int)_rolagemCobra.GetVScrollBar().MaxValue).CallDeferred();
    }

    Control Balao(MensagemCobra m)
    {
        var meu = m.Autor == AutorCobra.Jogador;
        var linha = new HBoxContainer { Alignment = meu ? BoxContainer.AlignmentMode.End : BoxContainer.AlignmentMode.Begin };
        var caixa = new PanelContainer { CustomMinimumSize = new Vector2(0, 0), SizeFlagsHorizontal = Control.SizeFlags.ShrinkEnd };
        caixa.AddThemeStyleboxOverride("panel", TemaMourisco.Caixa(meu ? _cores.Destaque : _cores.Botao, 12, 12, 8));
        var coluna = new VBoxContainer();
        coluna.AddThemeConstantOverride("separation", 2);
        caixa.AddChild(coluna);
        var texto = new Label { Text = m.Texto, AutowrapMode = TextServer.AutowrapMode.WordSmart, CustomMinimumSize = new Vector2(Math.Min(300, 40 + m.Texto.Length * 8), 0) };
        if (meu) texto.AddThemeColorOverride("font_color", Colors.White);
        coluna.AddChild(texto);
        if (m.Canal == CanalCobra.Celular)
        {
            var origem = new Label { Text = "pelo celular", ThemeTypeVariation = "RotuloApagado" };
            origem.AddThemeFontSizeOverride("font_size", 12);
            if (meu) origem.AddThemeColorOverride("font_color", new Color(1, 1, 1, 0.75f));
            coluna.AddChild(origem);
        }
        linha.AddChild(caixa);
        return linha;
    }

    void AtualizarObjetivo()
    {
        var objetivo = EhDaGrafica ? GraficaBairro.ObjetivoAtual(Mundo)
            : EhDoLaboratorio ? LaboratorioColegio.ObjetivoAtual(Mundo) : Homelab.ObjetivoAtual(Mundo);
        _objetivo.Text = _aviso ?? (EhDaGrafica ? $"Gráfica · {objetivo}" : EhDoLaboratorio ? $"Laboratório · {objetivo}" : $"Etapa: {Mundo.Etapa} · {objetivo}");
        if (_objetivoJanela is not null) _objetivoJanela.Text = objetivo;
        if (_instalarRemoto is not null)
        {
            _instalarRemoto.Visible = EhDaGrafica && !Mundo.Grafica.AcessoRemoto;
            _instalarRemoto.Disabled = !GraficaBairro.PodeInstalarRemoto(Mundo);
            _instalarRemoto.TooltipText = _instalarRemoto.Disabled
                ? "A dona autoriza depois que a fila voltar a andar sem perder pedido."
                : "A dona autorizou pelo Papo.";
            _revogarRemoto.Visible = Mundo.Grafica.AcessoRemoto && !EhDoLaboratorio;
            foreach (var b in _soDeCasa) b.Visible = EhOPcDeCasa;
        }
        if (_iconeRede is not null)
        {
            var comCabo = !EhOPcDeCasa || Mundo.CaboPcConectado;
            _iconeRede.Texture = Paleta.Icone(comCabo ? "lan" : "lan-x");
            _iconeRede.TooltipText = comCabo ? "Rede cabeada conectada" : "Cabo de rede desconectado";
        }
    }

    // ---------- Abrir, fechar e aplicar ----------

    /// <summary>Abre já com o terminal na máquina pedida (no laboratório, a máquina em que a protagonista sentou).</summary>
    public void Abrir(MaquinaId maquina)
    {
        if (_seletores.Count > 0 && MaquinasVisiveis.Any(m => m.Id == maquina))
        {
            _maquina = maquina;
            _seletores[0].Select(_seletores[0].GetItemIndex((int)maquina));
        }
        Abrir();
    }

    public void Abrir()
    {
        Visible = Aberta = true;
        Input.MouseMode = Input.MouseModeEnum.Visible;
        _janTerminal.Mostrar();
        _entrada.CallDeferred(Control.MethodName.GrabFocus);
        if (EhOPcDeCasa && !Mundo.CaboPcConectado)
            Escrever($"{Narrativa.Sistema}: sem conexão de rede. A placa eth0 não detecta sinal.", TemaMourisco.AlertaTerminal);
        AtualizarRede();
        Abriu?.Invoke();
    }

    public void Fechar()
    {
        Visible = Aberta = false;
        _entrada.ReleaseFocus();
        _editor.ReleaseFocus();
        Input.MouseMode = Input.MouseModeEnum.Captured;
    }

    public override void _Input(InputEvent evento)
    {
        if (Aberta && evento is InputEventKey { Pressed: true, Echo: false, Keycode: Key.Escape })
        {
            GetViewport().SetInputAsHandled();
            Fechar();
        }
    }

    /// <summary>Aplica uma ação ao mundo pela partida e mostra a saída no terminal. Também usada pelo quarto (cabo do roteador).</summary>
    public void Aplicar(Acao acao, string? rotulo = null)
    {
        if (rotulo is not null) Escrever($"» {rotulo}", TemaMourisco.ApagadoTerminal);
        _aplicando = acao;
        var r = Partida.Atual.Aplicar(acao);
        _aplicando = null;
        // A resposta da Cobra aparece na janela dela, não no terminal.
        var daCobra = acao is Acao.FalarComCobra or Acao.PedirDicaCobra;
        if (r.Saida.Length > 0 && !daCobra) Escrever(r.Saida, r.Aceita ? null : TemaMourisco.ErroTerminal);
        AtualizarObjetivo();
        AtualizarCobra();
    }

    /// <summary>O mundo mudou, por esta estação, pelo celular ou por um save.</summary>
    void AoMudarMundo()
    {
        RecarregarSeletores();
        AtualizarObjetivo();
        AtualizarCobra();
        AtualizarRede();
        if (_aplicando is Acao.Editar) MostrarArquivo();
        else if (_janArquivos.Visible) AtualizarArquivos();
    }

    /// <summary>Redesenha tudo depois de o mundo ser trocado pelo de um save.</summary>
    public void Redesenhar()
    {
        RecarregarSeletores();
        AtualizarObjetivo();
        AtualizarCobra(forcar: true);
        AtualizarRede();
    }
}
