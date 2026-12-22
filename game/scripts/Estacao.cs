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
    Button _relogio = null!;
    Button _botaoRede = null!;
    Button _botaoTema = null!;
    Button _buscaPainel = null!, _sessaoPainel = null!, _botaoAtividades = null!, _botaoLevantar = null!;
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

        _raiz.CustomMinimumSize = TamanhoBaseDesktop;
        _envolventeDesktop = new Control { Name = "EnvolventeMouriscoOS", MouseFilter = Control.MouseFilterEnum.Stop };
        var monitor = new VBoxContainer { Name = "Monitor" };
        monitor.AddThemeConstantOverride("separation", 0);
        AddChild(monitor);
        monitor.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        Opcoes.ComRolagem(monitor, _envolventeDesktop);
        var rolagem = (ScrollContainer)_envolventeDesktop.GetParent();
        // A rolagem externa só conhece a parte visível depois do layout das janelas.
        rolagem.FollowFocus = false;
        GetViewport().GuiFocusChanged += AgendarRolagemDoFoco;
        rolagem.SizeFlagsVertical = Control.SizeFlags.ExpandFill;
        rolagem.GetHScrollBar().ValueChanged += _ => AjustarSobreposicoes();
        rolagem.GetVScrollBar().ValueChanged += _ => AjustarSobreposicoes();
        rolagem.Resized += AjustarSobreposicoes;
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
        foreach (var lado in new[] { "left", "right", "top", "bottom" }) desktop.AddThemeConstantOverride($"margin_{lado}", lado == "bottom" ? 10 : 16);
        coluna.AddChild(desktop);
        var camadas = new VBoxContainer();
        camadas.AddThemeConstantOverride("separation", 16);
        desktop.AddChild(camadas);

        // O rodapé pertence ao jogo e fica fora da transformação do MouriscoOS.
        _faixaObjetivo = new PanelContainer { Name = "HudEstacao" };
        monitor.AddChild(_faixaObjetivo);
        _faixaObjetivo.AddThemeStyleboxOverride("panel", TemaMourisco.Caixa(TemaMourisco.FundoPainel, 0, 12, 4));
        var linhaFaixa = new HBoxContainer();
        linhaFaixa.AddThemeConstantOverride("separation", 12);
        _faixaObjetivo.AddChild(linhaFaixa);
        _iconeFaixa = IconeFixo("circle-check", 20);
        linhaFaixa.AddChild(_iconeFaixa);
        _objetivo = new Label { AutowrapMode = TextServer.AutowrapMode.WordSmart, SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        _objetivo.AddThemeColorOverride("font_color", Colors.White);
        _objetivo.AddThemeFontSizeOverride("font_size", 13);
        linhaFaixa.AddChild(_objetivo);
        _botaoLevantar = BotaoDoPainel("Levantar (Esc)", "shutdown", Fechar);
        linhaFaixa.AddChild(_botaoLevantar);

        _area = new Control { SizeFlagsVertical = Control.SizeFlags.ExpandFill, ClipContents = true, MouseFilter = Control.MouseFilterEnum.Stop };
        camadas.AddChild(_area);
        _previaEncaixe = new PanelContainer { Name = "PreviaEncaixe", Visible = false, MouseFilter = Control.MouseFilterEnum.Ignore };
        _area.AddChild(_previaEncaixe);
        MontarAtalhosDesktop();

        var centroDash = new CenterContainer();
        camadas.AddChild(centroDash);
        _fundoDash = new PanelContainer();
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
        MontarSeguranca();
        MontarEstadoDesktop();
        MontarMenuAplicativos();
        MontarMenuContextoDesktop();
        MontarIntegracaoDesktop();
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
        _botaoAtividades = BotaoDoPainel("Atividades", null, AlternarMenuAplicativos);
        _botaoAtividades.TooltipText = "Aplicativos e pesquisa (Ctrl+K)";
        esquerda.AddChild(_botaoAtividades);
        _buscaPainel = BotaoDoPainel("", "busca", AlternarMenuAplicativos);
        _buscaPainel.TooltipText = "Pesquisar (Ctrl+K)";
        esquerda.AddChild(_buscaPainel);
        _relogio = BotaoDoPainel("", null, () => Partida.Atual.CentralAvisos.Abrir());
        _relogio.TooltipText = "Central de notificações";
        linha.AddChild(_relogio);

        var direita = new HBoxContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill, SizeFlagsStretchRatio = 1, Alignment = BoxContainer.AlignmentMode.End };
        direita.AddThemeConstantOverride("separation", 4);
        linha.AddChild(direita);
        _botaoRede = BotaoDoPainel("", "lan-x", AlternarEstadoDesktop);
        direita.AddChild(_botaoRede);
        direita.AddChild(BotaoDoPainel("", "speaker-max", () => AbrirConfiguracoes("Som")));
        _botaoTema = BotaoDoPainel("", "dark-mode", () => _preferencias.Alterar(escuro: !_cores.Escuro));
        direita.AddChild(_botaoTema);
        _sessaoPainel = BotaoDoPainel("", "shutdown", AlternarEstadoDesktop);
        _sessaoPainel.TooltipText = "Sessão e rede";
        direita.AddChild(_sessaoPainel);
        return painel;
    }

    static Button BotaoDoPainel(string texto, string? icone, Action acao)
    {
        var b = new Button { Text = texto, ExpandIcon = false };
        if (icone is not null) b.Icon = Paleta.Icone(icone);
        b.AddThemeFontOverride("font", TemaMourisco.Seminegrito);
        b.AddThemeFontSizeOverride("font_size", 14);
        b.AddThemeConstantOverride("icon_max_width", 16);
        var vazio = TemaMourisco.Caixa(Colors.Transparent, 14, 10, 2);
        b.AddThemeStyleboxOverride("normal", vazio);
        b.AddThemeStyleboxOverride("hover", TemaMourisco.Caixa(new Color(1, 1, 1, 0.17f), 14, 10, 2));
        b.AddThemeStyleboxOverride("pressed", TemaMourisco.Caixa(new Color(1, 1, 1, 0.28f), 14, 10, 2));
        b.AddThemeStyleboxOverride("hover_pressed", TemaMourisco.Caixa(new Color(1, 1, 1, 0.28f), 14, 10, 2));
        var foco = new StyleBoxFlat { DrawCenter = false, BorderColor = TemaMourisco.EscuroPadrao.Foco };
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

    /// <summary>O formato do indicador e a dica identificam o estado mesmo sem cor.</summary>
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
        var foco = new StyleBoxFlat { DrawCenter = false, BorderColor = TemaMourisco.EscuroPadrao.Foco };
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

        var trilho = new CenterContainer { CustomMinimumSize = new Vector2(0, 4), MouseFilter = Control.MouseFilterEnum.Ignore };
        var indicador = new PanelContainer { Name = "Indicador-" + janela.IdAplicativo, MouseFilter = Control.MouseFilterEnum.Ignore };
        coluna.AddChild(trilho);
        trilho.AddChild(indicador);
        void Atualizar()
        {
            var estado = EstadoDe(janela);
            coluna.Visible = janela.IdAplicativo is "terminal" or "arquivos" or "navegador" or "papo" or "correio" or "configuracoes"
                || estado != EstadoAplicativo.Fechado;
            indicador.Visible = estado != EstadoAplicativo.Fechado;
            indicador.CustomMinimumSize = estado switch
            {
                EstadoAplicativo.Ativo => new Vector2(14, 3),
                EstadoAplicativo.Aberto => new Vector2(4, 4),
                EstadoAplicativo.Minimizado => new Vector2(8, 2),
                _ => Vector2.Zero,
            };
            var cor = estado == EstadoAplicativo.Ativo ? _cores.Destaque :
                estado == EstadoAplicativo.Minimizado ? _cores.TextoApagado : _cores.Texto;
            indicador.AddThemeStyleboxOverride("panel", TemaMourisco.Caixa(cor, 2));
            indicador.TooltipText = RotuloEstado(estado);
            b.TooltipText = janela.Titulo + " · " + RotuloEstado(estado);
            b.Modulate = estado == EstadoAplicativo.Minimizado ? new Color(1, 1, 1, .65f) : Colors.White;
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
        AjustarFonteTerminal();
    }

    void AplicarTema(TemaMourisco cores)
    {
        _cores = cores;
        // A preferência legada 15 identifica o nível "Padrão" nos saves.
        var tamanho = _preferencias.Texto == 15 ? TemaMourisco.Corpo : _preferencias.Texto;
        var tema = cores.Montar(tamanho);
        var dock = TemaMourisco.Caixa(cores.Flutuante, 16, 12, 8);
        dock.BorderColor = cores.Borda;
        dock.SetBorderWidthAll(1);
        _fundoDash.AddThemeStyleboxOverride("panel", dock);
        foreach (var atalho in _iconesAtalhos.Values) atalho.AplicarTema(cores);
        CompletarTemaDesktop(tema);
        _raiz.Theme = tema;
        foreach (var j in _janelas) j.AplicarTema(cores, tema);
        _papelDeParede.Texture = FundoDesktop(_preferencias.Fundo);
        _papelDeParede.Modulate = cores.Escuro ? new Color(.48f, .48f, .54f) : Colors.White;
        foreach (var controle in new Control[] { _entrada, _saida, _lista, _editor, _rede })
            controle.AddThemeFontSizeOverride(controle is RichTextLabel ? "normal_font_size" : "font_size", tamanho);
        AplicarTemaTerminal(cores);
        AjustarTerminal();

        _arvoreChaveDesktop = null;
        AplicarTemaArquivos(cores);
        var previa = TemaMourisco.Caixa(new Color(cores.Destaque, .18f), 10);
        previa.BorderColor = cores.TextoDestaque;
        previa.SetBorderWidthAll(2);
        _previaEncaixe.AddThemeStyleboxOverride("panel", previa);

        _botaoTema.Icon = Paleta.Icone(cores.Escuro ? "sun" : "dark-mode");
        _botaoTema.TooltipText = cores.Escuro ? "Tema claro" : "Tema escuro";
        AtualizarIndicadoresDash();
        if (_integridade is not null) _integridade.Ultimo = _incidentes.Ultimo = null;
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
        if (_revelarFoco)
        {
            _revelarFoco = false;
            RevelarFocoDesktop();
        }
        AtualizarTempoDesktop(delta);
        AtualizarTempoArquivos(delta);
        AtualizarSeguranca();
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
        o.Resized += () => AtualizarPilula(o, o == _seletorMaquinaTerminal ? _maquina : _maquinaArquivos);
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
        if (!ids.Contains(_maquinaArquivos)) { _maquinaArquivos = ids[0]; _caminho = null; _diretorioArquivos = "/"; _modoEditorArquivos = false; }
        for (var s = 0; s < _seletores.Count; s++)
        {
            var o = _seletores[s];
            o.Clear();
            foreach (var m in MaquinasVisiveis) o.AddItem(RotuloAlvo(m), (int)m.Id);
            o.Select(o.GetItemIndex((int)(o == _seletorMaquinaTerminal ? _maquina : _maquinaArquivos)));
        }
    }

    // ---------- Rede ----------

    void MontarRede(Container c)
    {
        _rede = new RichTextLabel { SizeFlagsVertical = Control.SizeFlags.ExpandFill, BbcodeEnabled = false, SelectionEnabled = true };
        _rede.AddThemeFontOverride("normal_font", TemaMourisco.Mono);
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
        else
        {
            var contexto = EhDaGrafica ? "Gráfica" : EhDoLaboratorio ? "Laboratório" : EhDoTelecentro ? "Telecentro" :
                Mundo.Etapa switch
                {
                    Etapa.Implantacao => "Implantação",
                    Etapa.Operacao => "Operação",
                    Etapa.Incidente => "Incidente",
                    _ => "Concluído",
                };
            _objetivo.Text = _aviso ?? $"{contexto} · {objetivo}";
        }
        _objetivo.Visible = _iconeFaixa.Visible = Opcoes.Atual.Orientacoes;
        _botaoLevantar.SizeFlagsHorizontal = _objetivo.Visible ? Control.SizeFlags.ShrinkEnd
            : Control.SizeFlags.Expand | Control.SizeFlags.ShrinkEnd;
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

    // Os postos já estão ligados. A vinheta acompanha a primeira sessão em cada PC da cena.
    readonly System.Collections.Generic.HashSet<MaquinaId> _iniciados = new();

    public void InicializarPc()
    {
        _iniciados.Add(Computador);
        Sons.Atual?.IniciarEstacao();
    }

    public void Abrir()
    {
        if (!_iniciados.Contains(Computador)) InicializarPc();
        _abrindoDesktop = true;
        try
        {
            Visible = Aberta = true;
            Partida.Atual.PainelJogo.DestinarAvisos(_avisosEstacao);
            AjustarSobreposicoes();
            Input.MouseMode = Input.MouseModeEnum.Visible;
            if (!_janelas.Any(j => j.Visible)) _janTerminal.Mostrar();
            RetomarFocoDesktop();
            _revelarFoco = true;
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
        Partida.Atual.PainelJogo.DestinarAvisos(null);
        _previaEncaixe.Visible = false;
        _atalhoEmInteracao?.CancelarInteracao();
        FecharMenuContextoDesktop();
        if (_camadaModalArquivo is not null) _camadaModalArquivo.Visible = false;
        if (_camadaModalIntegracao is not null) _camadaModalIntegracao.Visible = false;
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
            if (_menuAplicativos.Visible && !_menuAplicativos.GetGlobalRect().HasPoint(mouse) && !_botaoAtividades.GetGlobalRect().HasPoint(mouse) && !_buscaPainel.GetGlobalRect().HasPoint(mouse)) FecharMenuAplicativos(devolverFoco: false);
            if (_menuContextoDesktop.Visible && !_menuContextoDesktop.GetGlobalRect().HasPoint(mouse)) FecharMenuContextoDesktop();
            if (_painelEstado.Visible && !_painelEstado.GetGlobalRect().HasPoint(mouse) && !_botaoRede.GetGlobalRect().HasPoint(mouse) && !_sessaoPainel.GetGlobalRect().HasPoint(mouse)) _painelEstado.Visible = false;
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
        if (!ContaConectada && acao is Acao.FalarComCobra or Acao.PedirDicaCobra or Acao.PedirMentoriaCobra)
        {
            Escrever("Entre com sua conta no painel superior para conversar com a Cobra.");
            return;
        }
        if (rotulo is not null) Escrever($"» {rotulo}", TemaMourisco.ApagadoTerminal);
        acao = acao switch
        {
            Acao.Comando c => c with { OrigemEstacao = Computador },
            Acao.Editar e => e with { OrigemEstacao = Computador },
            Acao.CopiarArquivo c => c with { OrigemEstacao = Computador },
            Acao.MoverArquivo mv => mv with { OrigemEstacao = Computador },
            Acao.ExcluirArquivo ex => ex with { OrigemEstacao = Computador },
            _ => acao,
        };
        _aplicando = acao;
        var r = Partida.Atual.Aplicar(acao);
        _aplicando = null;
        // A resposta da Cobra aparece na janela dela, não no terminal.
        var daCobra = acao is Acao.FalarComCobra or Acao.PedirDicaCobra or Acao.PedirMentoriaCobra;
        if (r.Saida.Length > 0 && !daCobra)
        {
            var tipo = Motor.Aviso.Falha(acao);
            if (r.Aceita)
            {
                var classe = _executandoComandoTerminal
                    ? TerminalProdutividade.ClassificarSaida(r.Saida, true, _ultimoComandoTerminal)
                    : TipoLinhaTerminal.Saida;
                EscreverBloco(classe, r.Saida);
            }
            else
            {
                var classe = tipo == TipoAviso.Tecnico ? TipoLinhaTerminal.Erro : TipoLinhaTerminal.Aviso;
                EscreverBloco(classe, Motor.Aviso.Rotulo(tipo) + " · " + r.Saida);
            }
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
        if (Aberta && IsInstanceValid(Partida.Atual?.PainelJogo)) Partida.Atual!.PainelJogo.DestinarAvisos(null);
        GetViewport().GuiFocusChanged -= AgendarRolagemDoFoco;
        Opcoes.Mudou -= AjustarTerminal;
        if (_papoPc is not null) _papoPc.Leituras.Mudou -= AgendarPapo;
        if (_diaDesktop is not null)
        {
            _diaDesktop.Mudou -= AoMudarRotinaDesktop;
            _diaDesktop.Chegou -= AoChegarDesktop;
        }
    }
}
