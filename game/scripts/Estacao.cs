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
    PanelContainer _previaEncaixe = null!;
    HBoxContainer _dash = null!;
    PanelContainer _fundoDash = null!;
    Label _relogio = null!;
    Button _botaoRede = null!;
    Button _botaoTema = null!;
    Button _botaoAtividades = null!, _botaoEstacao = null!, _botaoNotificacoes = null!, _botaoLevantar = null!;
    Janela _janTerminal = null!, _janArquivos = null!, _janRede = null!, _janObjetivos = null!, _janPapo = null!;
    readonly System.Collections.Generic.List<Janela> _janelas = new();

    // Terminal
    MaquinaId _maquina = MaquinaId.Pc;
    RichTextLabel _saida = null!;
    LineEdit _entrada = null!;

    // Arquivos
    MaquinaId _maquinaArquivos = MaquinaId.Pc;
    Tree _lista = null!;
    TextEdit _editor = null!;
    Label _estadoArquivo = null!;
    Button _salvar = null!;
    string? _caminho;

    // Rede e objetivos
    RichTextLabel _rede = null!;
    Label _objetivoJanela = null!;

    public MaquinaId Computador { get; private set; } = MaquinaId.Pc;
    public MaquinaId ComputadorInicial { get; set; } = MaquinaId.Pc;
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
    bool EhOPcDeCasa => Computador == MaquinaId.Pc;

    /// <summary>A estação do PC do balcão da gráfica: objetivo da gráfica e o botão do acesso remoto.</summary>
    bool EhDaGrafica => Computadores.Perfil(Computador).Local == Local.Grafica;

    /// <summary>A estação do laboratório do colégio: objetivo do laboratório, sem acesso remoto nem ferramentas de casa.</summary>
    bool EhDoLaboratorio => Computadores.Perfil(Computador).Local == Local.Colegio;
    bool EhDoTelecentro => Computadores.Perfil(Computador).Local == Local.Telecentro;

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
        GetViewport().GuiEmbedSubwindows = true;
        Visible = false;
        Computador = ComputadorInicial;
        _preferencias.MigrarLegado();
        _cores = _preferencias.Tema;
        _maquina = _maquinaArquivos = Computador;
        _pcDesktop = Computador;

        _raiz = new Control { Name = "RaizMouriscoOS", Theme = _cores.Montar() };
        _raiz.Resized += AjustarPainelSuperior;
        _raiz.CustomMinimumSize = TamanhoBaseDesktop;
        _envolventeDesktop = new Control { Name = "EnvolventeMouriscoOS", MouseFilter = Control.MouseFilterEnum.Stop };
        Opcoes.ComRolagem(this, _envolventeDesktop);
        _envolventeDesktop.AddChild(_raiz);
        _envolventeDesktop.Resized += AjustarEscalaDesktop;

        _papelDeParede = new TextureRect { ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, StretchMode = TextureRect.StretchModeEnum.KeepAspectCovered, MouseFilter = Control.MouseFilterEnum.Ignore };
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
        MontarContextoEstacao(camadas);
        var centroFaixa = new VBoxContainer();
        camadas.AddChild(centroFaixa);
        _faixaObjetivo = new PanelContainer();
        centroFaixa.AddChild(_faixaObjetivo);
        var linhaFaixa = new HBoxContainer();
        linhaFaixa.AddThemeConstantOverride("separation", 12);
        _faixaObjetivo.AddChild(linhaFaixa);
        _iconeFaixa = IconeFixo("circle-check", 20);
        linhaFaixa.AddChild(_iconeFaixa);
        _objetivo = new Label { AutowrapMode = TextServer.AutowrapMode.WordSmart, SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        linhaFaixa.AddChild(_objetivo);

        _area = new Control { SizeFlagsVertical = Control.SizeFlags.ExpandFill, ClipContents = true, MouseFilter = Control.MouseFilterEnum.Stop };
        camadas.AddChild(_area);
        _previaEncaixe = new PanelContainer { Name = "PreviaEncaixe", Visible = false, MouseFilter = Control.MouseFilterEnum.Ignore };
        _area.AddChild(_previaEncaixe);
        MontarAtalhosDesktop();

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
        _janPapo = NovaJanela("Papo", new Vector2(350, 0), new Vector2(650, 480));
        MontarTerminal(_janTerminal.Conteudo);
        MontarArquivos(_janArquivos.Conteudo);
        MontarRede(_janRede.Conteudo);
        MontarObjetivos(_janObjetivos.Conteudo);
        MontarPapo(_janPapo.Conteudo);
        _janArquivos.Visible = _janRede.Visible = _janObjetivos.Visible = _janPapo.Visible = false;

        AppNoDash("terminal", _janTerminal, () => _entrada.GrabFocus());
        AppNoDash("folder", _janArquivos, AtualizarArquivos);
        AppNoDash("lan", _janRede, AtualizarRede);
        AppNoDash("circle-check", _janObjetivos, null);
        MontarSeloPapo(AppNoDash("chat-bubble", _janPapo, () => AtualizarPapo(forcar: true)));

        MontarCorreioDesktop();
        MontarNavegador();
        MontarConfiguracoes();
        MontarRegistrosDesktop();
        MontarEstadoDesktop();
        MontarMenuAplicativos();
        MontarMenuContextoDesktop();
        _diaDesktop = Partida.Atual.Dia;
        _diaDesktop.Mudou += AoMudarRotinaDesktop;
        _diaDesktop.Chegou += AoChegarDesktop;

        AplicarTema(_cores);
        Opcoes.Mudou += AjustarTerminal;
        RestaurarDesktop();
        AtualizarObjetivo();
        AtualizarConfiguracoes();
        AtualizarCorreioDesktop();
        _prontaDesktop = true;
        Partida.Atual.Ouvir(this, mundo: _ => AoMudarMundo(), passos: (_, _) => AgendarPapo(), restaurou: RestaurarDesktop);
    }

    /// <summary>Painel superior: visão de aplicativos à esquerda, relógio ao centro e estado da sessão à direita.</summary>
    Control MontarPainelSuperior()
    {
        var painel = _painelSuperiorDesktop = new PanelContainer { CustomMinimumSize = new Vector2(0, TemaMourisco.AlturaPainel) };
        painel.AddThemeStyleboxOverride("panel", TemaMourisco.Caixa(TemaMourisco.FundoPainel, 0, 8, 0));
        var linha = new HBoxContainer();
        linha.AddThemeConstantOverride("separation", 0);
        painel.AddChild(linha);

        var esquerda = new HBoxContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill, SizeFlagsStretchRatio = 1 };
        linha.AddChild(esquerda);
        _botaoAtividades = BotaoDoPainel("Atividades", "folder", AlternarMenuAplicativos);
        _botaoAtividades.TooltipText = "Aplicativos e pesquisa (Ctrl+K)";
        esquerda.AddChild(_botaoAtividades);
        _botaoEstacao = BotaoDoPainel("MouriscoOS", null, () => AbrirConfiguracoes("Sobre"));
        _botaoEstacao.Icon = SimboloDesktop;
        _botaoEstacao.ClipText = true;
        esquerda.AddChild(_botaoEstacao);

        _relogio = Paleta.Rotulo("", TemaMourisco.TextoPainel, 14, Paleta.AdwaitaSansNegrito);
        _relogio.AutowrapMode = TextServer.AutowrapMode.Off;
        _relogio.HorizontalAlignment = HorizontalAlignment.Center;
        _relogio.VerticalAlignment = VerticalAlignment.Center;
        linha.AddChild(_relogio);

        var direita = new HBoxContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill, SizeFlagsStretchRatio = 1, Alignment = BoxContainer.AlignmentMode.End };
        direita.AddThemeConstantOverride("separation", 4);
        linha.AddChild(direita);
        _botaoRede = BotaoDoPainel("", "lan-x", AlternarEstadoDesktop);
        direita.AddChild(_botaoRede);
        _botaoNotificacoes = BotaoDoPainel("", "mail-unread", () => Partida.Atual.CentralAvisos.Abrir());
        _botaoNotificacoes.TooltipText = "Central de notificações";
        direita.AddChild(_botaoNotificacoes);
        direita.AddChild(BotaoDoPainel("", "speaker-max", () => AbrirConfiguracoes("Som")));
        _botaoTema = BotaoDoPainel("", "dark-mode", () => _preferencias.Alterar(escuro: !_cores.Escuro));
        direita.AddChild(_botaoTema);
        _botaoConta = BotaoDoPainel("", null, AlternarConta);
        direita.AddChild(_botaoConta);
        _botaoLevantar = BotaoDoPainel("Levantar (Esc)", "shutdown", Fechar);
        direita.AddChild(_botaoLevantar);
        AjustarPainelSuperior();
        return painel;
    }

    void AjustarPainelSuperior()
    {
        if (_botaoEstacao is null || _raiz is null) return;
        var compacto = _raiz.Size.X < 1080;
        _botaoEstacao.Text = compacto ? "" : "MouriscoOS";
        _botaoLevantar.Text = _raiz.Size.X < 940 ? "" : "Levantar (Esc)";
        _botaoAtividades.Text = _raiz.Size.X < 720 ? "" : "Atividades";
    }

    static Button BotaoDoPainel(string texto, string? icone, Action acao)
    {
        var b = new Button { Text = texto, ExpandIcon = false };
        if (icone is not null) b.Icon = Paleta.Icone(icone);
        b.AddThemeFontOverride("font", Paleta.AdwaitaSansNegrito);
        b.AddThemeFontSizeOverride("font_size", 14);
        b.AddThemeConstantOverride("icon_max_width", 16);
        var vazio = TemaMourisco.Caixa(Colors.Transparent, 14, 10, 2);
        b.AddThemeStyleboxOverride("normal", vazio);
        b.AddThemeStyleboxOverride("hover", TemaMourisco.Caixa(new Color(1, 1, 1, 0.17f), 14, 10, 2));
        b.AddThemeStyleboxOverride("pressed", TemaMourisco.Caixa(new Color(1, 1, 1, 0.28f), 14, 10, 2));
        b.AddThemeStyleboxOverride("hover_pressed", TemaMourisco.Caixa(new Color(1, 1, 1, 0.28f), 14, 10, 2));
        var foco = new StyleBoxFlat { DrawCenter = false, BorderColor = TemaMourisco.TextoPainel };
        foco.SetBorderWidthAll(2);
        foco.SetCornerRadiusAll(14);
        b.AddThemeStyleboxOverride("focus", foco);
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

    /// <summary>Ícone do app no dash com estado textual e símbolo distinto para foco, fundo e minimização.</summary>
    Button AppNoDash(string icone, Janela janela, Action? aoAbrir)
    {
        var coluna = new VBoxContainer { Name = "ItemDash-" + janela.IdAplicativo };
        coluna.AddThemeConstantOverride("separation", 2);
        _dash.AddChild(coluna);
        var b = new Button
        {
            Name = "Dash-" + janela.IdAplicativo,
            Icon = Paleta.Icone(icone),
            ExpandIcon = true,
            CustomMinimumSize = new Vector2(48, 48),
            IconAlignment = HorizontalAlignment.Center,
        };
        var corApp = Color.FromHtml(icone switch { "folder" => "#936a30", "lan" => "#286b9b", "circle-check" => "#28775a", "chat-bubble" => "#6349a1", "mail-unread" => "#286b9b", "wrench" => "#a3452e", "calendar" => "#745c91", _ => "#34343d" });
        b.AddThemeStyleboxOverride("normal", TemaMourisco.Caixa(corApp, 12, 12, 12));
        b.AddThemeStyleboxOverride("hover", TemaMourisco.Caixa(corApp.Lightened(.15f), 12, 12, 12));
        b.AddThemeStyleboxOverride("pressed", TemaMourisco.Caixa(corApp.Darkened(.12f), 12, 12, 12));
        var foco = new StyleBoxFlat { DrawCenter = false, BorderColor = TemaMourisco.TextoPainel };
        foco.SetBorderWidthAll(2);
        foco.SetCornerRadiusAll(12);
        b.AddThemeStyleboxOverride("focus", foco);
        foreach (var cor in new[] { "icon_normal_color", "icon_hover_color", "icon_pressed_color", "icon_hover_pressed_color" })
            b.AddThemeColorOverride(cor, TemaMourisco.TextoPainel);
        b.Pressed += () => AlternarAplicativoNoDash(janela, aoAbrir);
        b.GuiInput += evento =>
        {
            if (evento is not InputEventMouseButton { ButtonIndex: MouseButton.Right, Pressed: true } botao) return;
            AbrirMenuContextoDash(janela, botao.GlobalPosition, b);
            b.GrabFocus();
            b.AcceptEvent();
        };
        coluna.AddChild(b);

        var indicador = new Label
        {
            Name = "Indicador-" + janela.IdAplicativo,
            HorizontalAlignment = HorizontalAlignment.Center,
            CustomMinimumSize = new Vector2(0, 10),
            MouseFilter = Control.MouseFilterEnum.Ignore,
        };
        indicador.AddThemeFontSizeOverride("font_size", 12);
        indicador.AddThemeColorOverride("font_color", TemaMourisco.TextoPainel);
        coluna.AddChild(indicador);
        void Atualizar()
        {
            var estado = EstadoDe(janela);
            indicador.Text = estado switch { EstadoAplicativo.Ativo => "●", EstadoAplicativo.Aberto => "•", EstadoAplicativo.Minimizado => "−", _ => "" };
            indicador.TooltipText = RotuloEstado(estado);
            b.TooltipText = janela.Titulo + " · " + RotuloEstado(estado);
            b.Modulate = estado == EstadoAplicativo.Fechado ? new Color(1, 1, 1, .68f) : Colors.White;
        }
        _atualizadoresDash.Add(Atualizar);
        janela.VisibilityChanged += Atualizar;
        janela.Focada += _ => Atualizar();
        Atualizar();
        return b;
    }

    /// <summary>Troca entre claro e escuro: janelas, controles, papel de parede e textos coloridos.</summary>
    void AjustarTerminal()
    {
        _saida.AddThemeFontSizeOverride("normal_font_size", Opcoes.Atual.FonteTerminal);
        _entrada.AddThemeFontSizeOverride("font_size", Opcoes.Atual.FonteTerminal);
    }

    void AplicarTema(TemaMourisco cores)
    {
        _cores = cores;
        var tema = cores.Montar(_preferencias.Texto);
        CompletarTemaDesktop(tema);
        _raiz.Theme = tema;
        foreach (var j in _janelas) j.AplicarTema(cores, tema);
        _papelDeParede.Texture = FundoDesktop(_preferencias.Fundo);
        _papelDeParede.Modulate = cores.Escuro ? new Color(.48f, .48f, .54f) : Colors.White;
        foreach (var controle in new Control[] { _entrada, _saida, _lista, _editor, _rede })
            controle.AddThemeFontSizeOverride(controle is RichTextLabel ? "normal_font_size" : "font_size", _preferencias.Texto);
        AjustarTerminal();
        _objetivo.AddThemeFontSizeOverride("font_size", _preferencias.Texto);
        _arvoreChaveDesktop = null;
        if (_caminho is not null) _editor.SyntaxHighlighter = RealceDesktop(_caminho);
        var faixa = TemaMourisco.Caixa(cores.FundoVista, 12, 16, 12);
        faixa.ShadowColor = cores.Sombra;
        faixa.ShadowSize = 8;
        _faixaObjetivo.AddThemeStyleboxOverride("panel", faixa);
        var previa = TemaMourisco.Caixa(new Color(cores.Destaque, .18f), 10);
        previa.BorderColor = cores.TextoDestaque;
        previa.SetBorderWidthAll(2);
        _previaEncaixe.AddThemeStyleboxOverride("panel", previa);
        _iconeFaixa.Modulate = cores.TextoDestaque;
        _botaoTema.Icon = Paleta.Icone(cores.Escuro ? "sun" : "dark-mode");
        _botaoTema.TooltipText = cores.Escuro ? "Tema claro" : "Tema escuro";
        AtualizarIndicadoresDash();
        AtualizarTemaMenuAplicativos();
        AtualizarTemaMenuContexto();
        AtualizarRede();
        if (_janArquivos.Visible) AtualizarArquivos();
        AtualizarPapo(forcar: true);
        AtualizarEstadoDesktop();
        AtualizarRegistrosDesktop();
        AtualizarCorreioDesktop(forcar: true);
        AtualizarNavegador();
    }

    public override void _Process(double delta)
    {
        if (!Aberta) return;
        AtualizarTempoDesktop(delta);
        // O relógio é o da Rotina (Dia.cs, na partida); a estação só mostra, no formato do GNOME.
        var relogio = Partida.Atual.Dia.Rotina.Relogio.Replace(", dia", "").Replace(" · ", "  ");
        if (_relogio.Text != relogio) _relogio.Text = relogio;
    }

    Janela NovaJanela(string titulo, Vector2 posicao, Vector2 tamanho)
    {
        var j = new Janela(titulo, posicao, tamanho) { IdAplicativo = CatalogoAplicativos.PorNomeDeJanela(titulo).Id };
        _area.AddChild(j);
        _janelas.Add(j);
        _geometriasIniciais[titulo] = (posicao, tamanho);
        j.Focada += registrar => AoFocarJanela(j, registrar);
        j.SolicitouMinimizar += () => { _emExecucao.Add(j.IdAplicativo); AtualizarIndicadoresDash(); GuardarDesktop(); };
        j.SolicitouFechar += () => { _emExecucao.Remove(j.IdAplicativo); AtualizarIndicadoresDash(); GuardarDesktop(); };
        j.GeometriaAlterada += GuardarDesktop;
        j.VisibilityChanged += () => AoMudarVisibilidadeJanela(j);
        j.PreviaEncaixe += alvo => MostrarPreviaEncaixe(j, alvo);
        j.OrganizarLadoALado += origem => OrganizarLadoALado(origem);
        return j;
    }

    static Button Botao(Container pai, string texto, Action acao, bool sugerido = false)
    {
        var b = new Button { Text = texto };
        if (sugerido) b.ThemeTypeVariation = "BotaoSugerido";
        b.Pressed += acao;
        pai.AddChild(b);
        return b;
    }

    OptionButton SeletorDeMaquina(Action<MaquinaId> escolheu)
    {
        var o = new OptionButton { FitToLongestItem = false, ClipText = true, SizeFlagsHorizontal = Control.SizeFlags.ExpandFill, TooltipText = "Escolha o alvo desta ferramenta. A estação física continua a mesma." };
        foreach (var m in MaquinasVisiveis) o.AddItem(RotuloAlvo(m), (int)m.Id);
        o.ItemSelected += i => escolheu((MaquinaId)o.GetItemId((int)i));
        _seletores.Add(o);
        _maquinasNoSeletor = ChaveDasMaquinas();
        return o;
    }

    string ChaveDasMaquinas() => $"{Computador}:" + string.Join(",", MaquinasVisiveis.Select(m => m.Id));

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
            foreach (var m in MaquinasVisiveis) o.AddItem(RotuloAlvo(m), (int)m.Id);
            o.Select(o.GetItemIndex((int)(s == 0 ? _maquina : _maquinaArquivos)));
        }
    }

    // ---------- Terminal ----------

    void MontarTerminal(Container c)
    {
        c.AddChild(SeletorDeMaquina(m => { _maquina = m; AtualizarContextoEstacao(); GuardarDesktop(); _entrada.GrabFocus(); }));
        _contextoTerminal = TextoDesktop("", true);
        c.AddChild(_contextoTerminal);
        // O terminal fica escuro nos dois temas, como o Console do GNOME no perfil escuro.
        var tela = new PanelContainer { SizeFlagsVertical = Control.SizeFlags.ExpandFill, CustomMinimumSize = new Vector2(0, 130) };
        tela.AddThemeStyleboxOverride("panel", TemaMourisco.Caixa(TemaMourisco.FundoTerminal, TemaMourisco.RaioBotao, 10, 8));
        c.AddChild(tela);
        var colunaTela = new VBoxContainer();
        tela.AddChild(colunaTela);
        _saida = new RichTextLabel { Name = "SaidaTerminal", ScrollFollowing = true, SelectionEnabled = true, BbcodeEnabled = false, SizeFlagsVertical = Control.SizeFlags.ExpandFill };
        _saida.AddThemeFontOverride("normal_font", Paleta.AdwaitaMono);
        _saida.AddThemeFontSizeOverride("normal_font_size", 15);
        _saida.AddThemeColorOverride("default_color", TemaMourisco.TextoTerminal);
        colunaTela.AddChild(_saida);
        _entrada = new LineEdit { Name = "EntradaTerminal", PlaceholderText = "Digite um comando (help para ajuda) e tecle Enter" };
        _entrada.AddThemeFontOverride("font", Paleta.AdwaitaMono);
        _entrada.AddThemeFontSizeOverride("font_size", 15);
        _entrada.AddThemeColorOverride("font_color", TemaMourisco.TextoTerminal);
        _entrada.AddThemeColorOverride("caret_color", TemaMourisco.TextoTerminal);
        _entrada.AddThemeColorOverride("font_placeholder_color", TemaMourisco.ApagadoTerminal);
        var campo = TemaMourisco.Caixa(new Color(1, 1, 1, 0.06f), TemaMourisco.RaioBotao, 8, 6);
        _entrada.AddThemeStyleboxOverride("normal", campo);
        var foco = new StyleBoxFlat { DrawCenter = false, BorderColor = TemaMourisco.PromptTerminal };
        foco.SetBorderWidthAll(2);
        _entrada.AddThemeStyleboxOverride("focus", foco);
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
        c.AddChild(SeletorDeMaquina(m => { _maquinaArquivos = m; _caminho = null; AtualizarArquivos(); AtualizarContextoEstacao(); GuardarDesktop(); }));
        _contextoArquivos = TextoDesktop("", true);
        c.AddChild(_contextoArquivos);
        var linha = new HSplitContainer { SizeFlagsVertical = Control.SizeFlags.ExpandFill, CustomMinimumSize = new Vector2(0, 160), SplitOffsets = new[] { 190 } };
        linha.AddThemeConstantOverride("separation", 10);
        c.AddChild(linha);

        var esquerda = new VBoxContainer { CustomMinimumSize = new Vector2(120, 0) };
        linha.AddChild(esquerda);
        _lista = new Tree { HideRoot = true, SizeFlagsVertical = Control.SizeFlags.ExpandFill };
        _lista.ItemSelected += () =>
        {
            if (_montandoArvoreDesktop || _lista.GetSelected() is not { } item) return;
            var caminho = item.GetMetadata(0).AsString();
            if (string.IsNullOrEmpty(caminho)) return;
            _caminho = caminho;
            MostrarArquivo();
            GuardarDesktop();
        };
        esquerda.AddChild(_lista);

        var direita = new VBoxContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        linha.AddChild(direita);
        _estadoArquivo = new Label { Text = "Escolha um arquivo.", ThemeTypeVariation = "RotuloApagado", AutowrapMode = TextServer.AutowrapMode.WordSmart };
        direita.AddChild(_estadoArquivo);
        _editor = new CodeEdit { SizeFlagsVertical = Control.SizeFlags.ExpandFill, Editable = false, GuttersDrawLineNumbers = true };
        _editor.AddThemeFontOverride("font", Paleta.AdwaitaMono);
        _editor.AddThemeFontSizeOverride("font_size", 15);
        direita.AddChild(_editor);
        _editor.TextChanged += AoEditarDesktop;
        var botoes = new HFlowContainer();
        direita.AddChild(botoes);
        _salvar = Botao(botoes, "Salvar", Salvar, sugerido: true);
        Botao(botoes, "Descartar alterações", () => { if (_caminho is not null) _edicoesDesktop.Remove(ChaveEdicaoDesktop); MostrarArquivo(); GuardarDesktop(); });
        _posicaoEditor = new Label { ThemeTypeVariation = "RotuloApagado" };
        direita.AddChild(_posicaoEditor);
        _editor.CaretChanged += AtualizarPosicaoEditor;
    }

    void AtualizarArquivos()
    {
        if (_lista is null) return;
        if (!Computadores.Acessivel(Mundo, Computador, _maquinaArquivos))
        {
            _lista.Clear();
            _arvoreChaveDesktop = null;
            _caminho = null;
            DefinirTextoEditor("");
            _editor.Editable = false;
            _salvar.Disabled = true;
            _estadoArquivo.Text = $"Sem conexão com {Homelab.DaMaquina(_maquinaArquivos).Nome}: a estação chega a ele pela rede.";
            _estadoArquivo.AddThemeColorOverride("font_color", _cores.Alerta);
            return;
        }
        AtualizarArvoreDesktop();
        MostrarArquivo();
    }

    void MostrarArquivo()
    {
        if (_caminho is null || Mundo.Ler(_maquinaArquivos, _caminho) is not { } conteudo)
        {
            DefinirTextoEditor("");
            _editor.Editable = false;
            _salvar.Disabled = true;
            _estadoArquivo.Text = "Escolha um arquivo.";
            _estadoArquivo.AddThemeColorOverride("font_color", _cores.TextoApagado);
            return;
        }
        var somenteLeitura = Homelab.SomenteLeitura.Contains(Mundo.Chave(_maquinaArquivos, _caminho));
        _arquivoBaseDesktop = conteudo;
        DefinirTextoEditor(_edicoesDesktop.TryGetValue(ChaveEdicaoDesktop, out var edicao) ? edicao.Texto : conteudo);
        _editor.SyntaxHighlighter = RealceDesktop(_caminho);
        _editor.Editable = !somenteLeitura;
        _salvar.Disabled = somenteLeitura;
        _estadoArquivo.Text = $"{Homelab.DaMaquina(_maquinaArquivos).Nome}:{_caminho}" + (somenteLeitura ? " · somente leitura" : _edicoesDesktop.ContainsKey(ChaveEdicaoDesktop) ? " · alterações pendentes" : " · salvo");
        _estadoArquivo.AddThemeColorOverride("font_color", somenteLeitura ? _cores.TextoApagado : _cores.Texto);
        AtualizarPosicaoEditor();
    }

    void Salvar()
    {
        if (_caminho is null) return;
        if (_edicoesDesktop.TryGetValue(ChaveEdicaoDesktop, out var pendente) && Mundo.Ler(_maquinaArquivos, _caminho) != pendente.Base)
        {
            _estadoArquivo.Text = "O arquivo mudou em outra ferramenta. Copie sua edição antes de descartar e carregar a versão atual.";
            _estadoArquivo.AddThemeColorOverride("font_color", _cores.Alerta);
            return;
        }
        var texto = _editor.Text.EndsWith('\n') ? _editor.Text : _editor.Text + "\n";
        _edicoesDesktop.Remove(ChaveEdicaoDesktop);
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
        Linha($"Origem: {Homelab.DaMaquina(Computador).Nome} · {Computadores.Perfil(Computador).Instituicao}", _cores.Texto);
        Linha("Selecionar um alvo nas ferramentas não muda esta origem.\n", _cores.TextoApagado);
        foreach (var m in MaquinasVisiveis)
        {
            var alcanca = Computadores.Acessivel(Mundo, Computador, m.Id);
            Linha($"{m.Nome} · {m.Ip} · {(m.Id == Computador ? "esta estação" : "alvo remoto")}", _cores.TextoDestaque);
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
            AbrirPapo(AppPapo.Cobra);
            Aplicar(new Acao.PedirDicaCobra(CanalCobra.Pc, PassoTutorial?.Invoke()));
        });
        _soDeCasa.Add(Botao(c, "Correio do laboratório", MostrarCorreio));
        c.AddChild(new Label { Text = "As respostas aparecem no Terminal.", ThemeTypeVariation = "RotuloApagado" });
    }

    void MostrarCorreio()
    {
        _abasCorreio.CurrentTab = 0;
        _janCorreio.Mostrar();
        AtualizarCorreioDesktop(forcar: true);
    }

    void AtualizarObjetivo()
    {
        AtualizarTextoObjetivo();
        AtualizarBotoesObjetivo();
        AtualizarEstadoDesktop();
    }

    void AtualizarTextoObjetivo()
    {
        var objetivo = EhDaGrafica ? GraficaBairro.ObjetivoAtual(Mundo)
            : EhDoLaboratorio ? LaboratorioColegio.ObjetivoAtual(Mundo) : EhDoTelecentro ? RedeTelecentro.Objetivo : Homelab.ObjetivoAtual(Mundo);
        var guia = Partida.Atual.Dia.Rotina.Acompanhamento(Mundo);
        if (Opcoes.Atual.Orientacoes && guia is { NoLocal: true } && Partida.Atual.Passos.Concluido)
        {
            objetivo = guia.Pronto ? "Teste válido. Comprove a solução em Correio e chamados." : guia.Instrucao;
            _objetivo.Text = _aviso ?? $"{guia.Chamado.Titulo} · {guia.Tempo} · {objetivo}";
        }
        else _objetivo.Text = _aviso ?? (EhDaGrafica ? $"Gráfica · {objetivo}" : EhDoLaboratorio ? $"Laboratório · {objetivo}" : EhDoTelecentro ? $"Telecentro · {objetivo}" : $"Etapa: {Mundo.Etapa} · {objetivo}");
        _faixaObjetivo.Visible = Opcoes.Atual.Orientacoes;
        if (_objetivoJanela is not null) _objetivoJanela.Text = objetivo;
    }

    void AtualizarBotoesObjetivo()
    {
        if (_instalarRemoto is not null)
        {
            _instalarRemoto.Visible = EhDaGrafica && !Mundo.Grafica.AcessoRemoto;
            _instalarRemoto.Disabled = !GraficaBairro.PodeInstalarRemoto(Mundo);
            _instalarRemoto.TooltipText = _instalarRemoto.Disabled
                ? "A dona autoriza depois que a fila voltar a andar sem perder pedido."
                : "A dona autorizou pelo Papo.";
            _revogarRemoto.Visible = Mundo.Grafica.AcessoRemoto && (EhOPcDeCasa || EhDaGrafica);
            foreach (var b in _soDeCasa) b.Visible = EhOPcDeCasa;
        }
    }

    // ---------- Abrir, fechar e aplicar ----------

    /// <summary>Abre já com o terminal na máquina pedida (no laboratório, a máquina em que a protagonista sentou).</summary>
    public void Abrir(MaquinaId maquina)
    {
        if (!MaquinasVisiveis.Any(m => m.Id == maquina) || !Computadores.Presencial(Mundo, maquina)) return;
        if (maquina != Computador)
        {
            GuardarDesktop();
            Computador = _pcDesktop = maquina;
            RestaurarDesktop();
        }
        Abrir();
    }

    public void Abrir()
    {
        _abrindoDesktop = true;
        try
        {
            Visible = Aberta = true;
            Input.MouseMode = Input.MouseModeEnum.Visible;
            if (!_janelas.Any(j => j.Visible)) _janTerminal.Mostrar();
            RetomarFocoDesktop();
            // Na interface ampliada, o campo de edição pode começar abaixo da área visível.
            Callable.From(() =>
            {
                if (Aberta && _envolventeDesktop.GetParent() is ScrollContainer tela &&
                    GetViewport().GuiGetFocusOwner() is Control foco && _raiz.IsAncestorOf(foco))
                {
                    tela.EnsureControlVisible(foco);
                    if (foco.Size.X > tela.Size.X) tela.ScrollHorizontal = (int)(foco.GlobalPosition.X - _raiz.GlobalPosition.X - 12);
                }
            }).CallDeferred();
            if (EhOPcDeCasa && !Mundo.CaboPcConectado)
                Escrever($"{Narrativa.Sistema}: sem conexão de rede. A placa eth0 não detecta sinal.", TemaMourisco.AlertaTerminal);
            AtualizarRede();
            AtualizarObjetivo();
            AtualizarCorreioDesktop();
            AtualizarPapo();
            Abriu?.Invoke();
        }
        finally { _abrindoDesktop = false; }
        GuardarDesktop();
    }

    public void Fechar()
    {
        GuardarDesktop();
        Visible = Aberta = false;
        _previaEncaixe.Visible = false;
        _atalhoEmInteracao?.CancelarInteracao();
        FecharMenuContextoDesktop();
        _painelEstado.Visible = _notificacaoDesktop.Visible = false;
        var foco = GetViewport().GuiGetFocusOwner();
        if (foco is not null && _raiz.IsAncestorOf(foco)) foco.ReleaseFocus();
        Input.MouseMode = Input.MouseModeEnum.Captured;
    }

    public override void _Input(InputEvent evento)
    {
        if (Aberta && TratarTecladoDesktop(evento)) return;
        if (Aberta && _janArquivos.Visible && _editor.HasFocus() && evento is InputEventKey { Pressed: true, Echo: false, CtrlPressed: true, Keycode: Key.S })
        {
            if (!_salvar.Disabled) Salvar();
            GetViewport().SetInputAsHandled();
            return;
        }
        if (Aberta && evento is InputEventMouseButton { Pressed: true })
        {
            var mouse = _raiz.GetGlobalMousePosition();
            if (_menuAplicativos.Visible && !_menuAplicativos.GetGlobalRect().HasPoint(mouse) && !_botaoAtividades.GetGlobalRect().HasPoint(mouse)) FecharMenuAplicativos(devolverFoco: false);
            if (_menuContextoDesktop.Visible && !_menuContextoDesktop.GetGlobalRect().HasPoint(mouse)) FecharMenuContextoDesktop();
            if (_painelEstado.Visible && !_painelEstado.GetGlobalRect().HasPoint(mouse) && !_botaoRede.GetGlobalRect().HasPoint(mouse)) _painelEstado.Visible = false;
            if (!_painelEstado.Visible || !_painelEstado.GetGlobalRect().HasPoint(mouse))
                _area.GetChildren().OfType<Janela>().Reverse().FirstOrDefault(j => j.Visible && j.GetGlobalRect().HasPoint(mouse))?.Focar();
        }
        if (Aberta && evento is InputEventKey { Pressed: true, Echo: false, Keycode: Key.Escape })
        {
            GetViewport().SetInputAsHandled();
            Fechar();
        }
    }

    /// <summary>Aplica uma ação ao mundo pela partida e mostra a saída no terminal. Também usada pelo quarto (cabo do roteador).</summary>
    public void Aplicar(Acao acao, string? rotulo = null)
    {
        if (!ContaConectada && acao is Acao.FalarComCobra or Acao.PedirDicaCobra)
        {
            Escrever("Entre com sua conta no painel superior para conversar com a Cobra.");
            return;
        }
        if (rotulo is not null) Escrever($"» {rotulo}", TemaMourisco.ApagadoTerminal);
        acao = acao switch
        {
            Acao.Comando c => c with { OrigemEstacao = Computador },
            Acao.Editar e => e with { OrigemEstacao = Computador },
            _ => acao,
        };
        _aplicando = acao;
        var r = Partida.Atual.Aplicar(acao);
        _aplicando = null;
        // A resposta da Cobra aparece na janela dela, não no terminal.
        var daCobra = acao is Acao.FalarComCobra or Acao.PedirDicaCobra;
        if (r.Saida.Length > 0 && !daCobra)
        {
            var tipo = Motor.Aviso.Falha(acao);
            if (r.Aceita) Escrever(r.Saida);
            else Escrever(Motor.Aviso.Rotulo(tipo) + " · " + r.Saida,
                tipo == TipoAviso.Tecnico ? TemaMourisco.ErroTerminal : TemaMourisco.AlertaTerminal);
        }
        AtualizarObjetivo();
        AtualizarPapo();
        AtualizarRegistrosDesktop();
        GuardarDesktop();
    }

    /// <summary>O mundo mudou, por esta estação, pelo celular ou por um save.</summary>
    void AoMudarMundo()
    {
        var estado = Computadores.Estado(Mundo, Computador);
        if (_estadoDesktopVisto != estado)
        {
            var anterior = _estadoDesktopVisto;
            _estadoDesktopVisto = estado;
            if (!_guardandoDesktop && !_restaurandoDesktop)
            {
                if (anterior is null || anterior.Escuro != estado.Escuro || anterior.Fundo != estado.Fundo || anterior.Acento != estado.Acento || anterior.Texto != estado.Texto) AoMudarPreferencias();
                if (anterior?.Usuario != estado.Usuario)
                {
                    _emailSelecionado = _chamadoSelecionado = _assinaturaCorreio = null;
                    _resultadoChamado = null;
                    _papoPc.Focar(null);
                    _papoPc.RestaurarRascunho(estado.RascunhoPapo);
                    AtualizarConta();
                }
            }
        }
        if (_guardandoDesktop || _restaurandoDesktop) return;
        RecarregarSeletores();
        AtualizarObjetivo();
        AtualizarPapo();
        AtualizarRede();
        AtualizarRegistrosDesktop();
        AtualizarNavegador();
        if (_janConfiguracoes.Visible && _categoriaConfiguracoes == "Rede") AtualizarConfiguracoes();
        if (_aplicando is Acao.Editar) MostrarArquivo();
        else if (_janArquivos.Visible) AtualizarArquivos();
    }

    /// <summary>Redesenha tudo depois de o mundo ser trocado pelo de um save.</summary>
    public void Redesenhar()
    {
        RestaurarDesktop();
        RecarregarSeletores();
        AtualizarObjetivo();
        AtualizarPapo(forcar: true);
        AtualizarRede();
        AtualizarCorreioDesktop();
        AtualizarRegistrosDesktop();
    }

    public override void _ExitTree()
    {
        Opcoes.Mudou -= AjustarTerminal;
        if (_papoPc is not null) _papoPc.Leituras.Mudou -= AgendarPapo;
        if (_diaDesktop is not null)
        {
            _diaDesktop.Mudou -= AoMudarRotinaDesktop;
            _diaDesktop.Chegou -= AoChegarDesktop;
        }
    }
}
