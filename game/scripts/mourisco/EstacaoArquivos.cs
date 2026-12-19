using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using Godot;
using Manguinhos.Motor;

namespace Manguinhos.Jogo;

public partial class Estacao
{
    enum ColunaOrdenacao { Nome, Tipo, Tamanho, Permissoes }

    readonly Dictionary<MaquinaId, List<string>> _historicosArquivos = new();
    readonly Dictionary<MaquinaId, int> _indicesHistoricoArquivos = new();
    readonly List<ItemArquivo> _itensVisiveisArquivos = new();

    string _diretorioArquivos = "/";
    string _modoVistaArquivos = "lista";
    string? _selecaoArquivos;
    string _termoBuscaArquivos = "";
    bool _modoEditorArquivos;
    bool _editandoCaminhoArquivos;
    bool _pesquisaArquivosAtiva;
    bool _sidebarManualOculta;
    ColunaOrdenacao _colunaOrdenacaoArquivos = ColunaOrdenacao.Nome;
    bool _ordemDecrescenteArquivos;

    // Controles do gerenciador
    HSplitContainer _splitArquivos = null!;
    PanelContainer _sidebarArquivos = null!;
    VBoxContainer _listaLocaisArquivos = null!;
    VBoxContainer _listaAbertosSidebar = null!;
    PanelContainer _painelDireitaArquivos = null!;
    HBoxContainer _faixaDocumentoArquivos = null!;
    HBoxContainer _grupoNavegacaoFaixa = null!;
    ScrollContainer _scrollBreadcrumbs = null!;
    HBoxContainer _breadcrumbsArquivos = null!;
    LineEdit _campoCaminhoArquivos = null!;
    LineEdit _campoBuscaArquivos = null!;
    Button _btnBuscarArquivos = null!;
    Button _btnModoVistaArquivos = null!;
    Control _areaConteudoDiretorio = null!;
    Control _areaConteudoEditor = null!;
    ScrollContainer _scrollIconesArquivos = null!;
    HFlowContainer _gradeIconesArquivos = null!;
    CenterContainer _estadoVazioArquivos = null!;
    Label _textoVazioArquivos = null!;
    Button _botaoAcaoVazioArquivos = null!;
    PanelContainer _faixaFeedbackArquivo = null!;
    Label _textoFeedbackArquivo = null!;
    double _tempoFeedbackArquivo;

    // Botões da Header Bar
    Button _btnVoltarArq = null!;
    Button _btnAvancarArq = null!;
    Button _btnSubirArq = null!;
    MenuButton _menuOpcoesArq = null!;
    OptionButton _seletorMaquinaArquivos = null!;

    // Controles internos de seleção na grade de ícones
    readonly List<(ItemArquivo Item, Button Botao)> _botoesIconesArquivos = new();
    bool _atualizandoListaArquivos;

    List<string> HistoricoDaMaquina(MaquinaId m)
    {
        if (!_historicosArquivos.TryGetValue(m, out var lista))
        {
            lista = new List<string> { DiretorioInicialPadrao(m) };
            _historicosArquivos[m] = lista;
            _indicesHistoricoArquivos[m] = 0;
        }
        return lista;
    }

    int IndiceHistoricoDaMaquina(MaquinaId m)
    {
        var lista = HistoricoDaMaquina(m);
        if (!_indicesHistoricoArquivos.TryGetValue(m, out var idx) || idx < 0 || idx >= lista.Count)
        {
            idx = lista.Count - 1;
            _indicesHistoricoArquivos[m] = idx;
        }
        return idx;
    }

    string DiretorioInicialPadrao(MaquinaId m)
    {
        var home = SistemaArquivos.DiretorioInicial(m);
        return SistemaArquivos.DiretorioExiste(Mundo, m, home) ? home : "/";
    }

    static string IconeParaItem(ItemArquivo item)
    {
        if (item.Diretorio) return "folder";
        if (item.SomenteLeitura) return "lock";
        var n = item.Nome.ToLowerInvariant();
        if (n.EndsWith(".html") || n.EndsWith(".htm") || n.EndsWith(".conf") || n.EndsWith(".cfg")
            || n.EndsWith(".json") || n.EndsWith(".sh") || n.EndsWith(".leases")
            || n == "hosts" || n == "running-config")
            return "file-code";
        return "file";
    }

    void MontarArquivos(Container c)
    {
        _janArquivos.DefinirMargemConteudo(0);
        _janArquivos.InterceptaAtalhoJanela = t =>
            !_modoEditorArquivos && !ModalArquivoVisivel && t.Keycode is Key.Left or Key.Right;
        c.AddThemeConstantOverride("separation", 0);

        _seletorMaquinaArquivos = SeletorDeMaquina(m =>
        {
            _maquinaArquivos = m;
            _diretorioArquivos = HistoricoDaMaquina(m)[IndiceHistoricoDaMaquina(m)];
            if (!SistemaArquivos.DiretorioExiste(Mundo, m, _diretorioArquivos))
                _diretorioArquivos = DiretorioInicialPadrao(m);
            _selecaoArquivos = null;
            _modoEditorArquivos = false;
            _editandoCaminhoArquivos = false;
            _pesquisaArquivosAtiva = false;
            _termoBuscaArquivos = "";
            if (_campoBuscaArquivos is not null) _campoBuscaArquivos.Text = "";
            AtualizarArquivos();
            AtualizarContextoEstacao();
            GuardarDesktop();
        });
        _janArquivos.IntegrarAlvo(_seletorMaquinaArquivos);

        // Controles da Header Bar (40px)
        _btnVoltarArq = BotaoIconeCabecalho("arrow-left", "Voltar (Alt+←)", () =>
        {
            if (_modoEditorArquivos)
            {
                _modoEditorArquivos = false;
                AtualizarModoArquivos();
                AtualizarVistaDiretorio();
                FocarAreaArquivos();
            }
            else VoltarHistoricoArquivos();
        });
        _btnAvancarArq = BotaoIconeCabecalho("arrow-right", "Avançar (Alt+→)", AvancarHistoricoArquivos);
        _btnSubirArq = BotaoIconeCabecalho("arrow-up", "Pasta superior (Alt+↑)", SubirDiretorioArquivos);

        _salvar = Botao(_janArquivos.Acoes, "Salvar", Salvar, sugerido: true);
        _salvar.Name = "BotaoSalvarArquivo";
        _salvar.CustomMinimumSize = new Vector2(0, 26);
        _salvar.AddThemeFontSizeOverride("font_size", 12);
        _salvar.TooltipText = "Salvar arquivo editável (Ctrl+S)";

        _menuOpcoesArq = new MenuButton
        {
            Name = "MenuOpcoesArquivos",
            Text = "⋯",
            TooltipText = "Opções e abas",
            CustomMinimumSize = new Vector2(26, 26),
        };
        _menuOpcoesArq.AddThemeFontSizeOverride("font_size", 13);
        _menuOpcoesArq.AddThemeStyleboxOverride("normal", TemaMourisco.Caixa(Colors.Transparent, 6, 4, 2));
        _janArquivos.Acoes.AddChild(_menuOpcoesArq);
        _menuOpcoesArq.AboutToPopup += MontarMenuOpcoesArquivos;
        _menuOpcoesArq.GetPopup().IdPressed += AoEscolherOpcaoArquivos;

        // Envoltório livre para permitir overlay modal centralizado sem interferência de Container
        var raizArquivos = new Control
        {
            Name = "RaizArquivos",
            SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
            SizeFlagsVertical = Control.SizeFlags.ExpandFill,
        };
        c.AddChild(raizArquivos);

        // Divisão principal: sidebar + conteúdo
        _splitArquivos = new HSplitContainer
        {
            Name = "DivisaoArquivos",
            SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
            SizeFlagsVertical = Control.SizeFlags.ExpandFill,
            CustomMinimumSize = new Vector2(0, 140),
            SplitOffsets = new[] { 208 },
        };
        _splitArquivos.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        _splitArquivos.AddThemeConstantOverride("separation", 1);
        raizArquivos.AddChild(_splitArquivos);

        // Barra lateral (200–240px, surface.sidebar)
        _sidebarArquivos = new PanelContainer
        {
            Name = "BarraLateralArquivos",
            CustomMinimumSize = new Vector2(204, 0),
        };
        var scrollLat = new ScrollContainer
        {
            HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled,
            SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
            SizeFlagsVertical = Control.SizeFlags.ExpandFill,
        };
        _sidebarArquivos.AddChild(scrollLat);
        var colLat = new VBoxContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        colLat.AddThemeConstantOverride("separation", 4);
        scrollLat.AddChild(colLat);

        MarginContainer TituloLateral(string texto)
        {
            var m = new MarginContainer();
            m.AddThemeConstantOverride("margin_left", 6);
            m.AddThemeConstantOverride("margin_top", 2);
            var l = new Label { Text = texto, ThemeTypeVariation = "RotuloApagado" };
            l.AddThemeFontSizeOverride("font_size", TemaMourisco.Legenda);
            l.AddThemeFontOverride("font", TemaMourisco.Seminegrito);
            m.AddChild(l);
            return m;
        }
        colLat.AddChild(TituloLateral("Locais"));
        _listaLocaisArquivos = new VBoxContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        _listaLocaisArquivos.AddThemeConstantOverride("separation", 2);
        colLat.AddChild(_listaLocaisArquivos);

        var sepAbertos = new HSeparator { Name = "SepAbertosSidebar" };
        colLat.AddChild(sepAbertos);
        colLat.AddChild(TituloLateral("Abertos no editor"));
        _listaAbertosSidebar = new VBoxContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        _listaAbertosSidebar.AddThemeConstantOverride("separation", 2);
        colLat.AddChild(_listaAbertosSidebar);
        _splitArquivos.AddChild(_sidebarArquivos);

        // Coluna principal à direita (surface.window)
        _painelDireitaArquivos = new PanelContainer
        {
            Name = "PainelPrincipalArquivos",
            SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
            SizeFlagsVertical = Control.SizeFlags.ExpandFill,
        };
        _splitArquivos.AddChild(_painelDireitaArquivos);
        var direita = new VBoxContainer
        {
            SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
            SizeFlagsVertical = Control.SizeFlags.ExpandFill,
        };
        direita.AddThemeConstantOverride("separation", 0);
        _painelDireitaArquivos.AddChild(direita);

        // Faixa fixa de 32px (Name="Documento" — preservado para Design System / testes)
        _faixaDocumentoArquivos = new HBoxContainer
        {
            Name = "Documento",
            CustomMinimumSize = new Vector2(0, 32),
            SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
        };
        _faixaDocumentoArquivos.AddThemeConstantOverride("separation", 4);
        var envoltorioFaixa = new MarginContainer { Name = "MargemFaixaDocumento" };
        envoltorioFaixa.AddThemeConstantOverride("margin_left", 8);
        envoltorioFaixa.AddThemeConstantOverride("margin_right", 8);
        envoltorioFaixa.AddThemeConstantOverride("margin_top", 0);
        envoltorioFaixa.AddThemeConstantOverride("margin_bottom", 0);
        envoltorioFaixa.AddChild(_faixaDocumentoArquivos);
        direita.AddChild(envoltorioFaixa);

        // Grupo do modo Diretório dentro da faixa de 32px
        _grupoNavegacaoFaixa = new HBoxContainer
        {
            Name = "FaixaNavegacaoArquivos",
            SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
        };
        _grupoNavegacaoFaixa.AddThemeConstantOverride("separation", 4);
        _faixaDocumentoArquivos.AddChild(_grupoNavegacaoFaixa);

        _scrollBreadcrumbs = new ScrollContainer
        {
            SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
            VerticalScrollMode = ScrollContainer.ScrollMode.Disabled,
            HorizontalScrollMode = ScrollContainer.ScrollMode.ShowNever,
            CustomMinimumSize = new Vector2(0, 26),
        };
        _breadcrumbsArquivos = new HBoxContainer { Name = "BreadcrumbsArquivos" };
        _breadcrumbsArquivos.AddThemeConstantOverride("separation", 2);
        _scrollBreadcrumbs.AddChild(_breadcrumbsArquivos);
        _grupoNavegacaoFaixa.AddChild(_scrollBreadcrumbs);

        _campoCaminhoArquivos = new LineEdit
        {
            Name = "BarraCaminhoArquivos",
            Visible = false,
            SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
            PlaceholderText = "/etc",
            CustomMinimumSize = new Vector2(0, 26),
            TooltipText = "Digite o caminho e tecle Enter · Esc cancela",
        };
        _campoCaminhoArquivos.AddThemeFontOverride("font", TemaMourisco.Mono);
        _campoCaminhoArquivos.AddThemeFontSizeOverride("font_size", 12);
        _campoCaminhoArquivos.TextSubmitted += AoSubmeterCaminhoArquivos;
        _grupoNavegacaoFaixa.AddChild(_campoCaminhoArquivos);

        _campoBuscaArquivos = new LineEdit
        {
            Name = "BuscaArquivos",
            Visible = false,
            SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
            PlaceholderText = "Pesquisar arquivos...",
            ClearButtonEnabled = true,
            CustomMinimumSize = new Vector2(0, 26),
            TooltipText = "Pesquisa por nome ou caminho · Esc fecha",
        };
        _campoBuscaArquivos.AddThemeFontSizeOverride("font_size", 12);
        _campoBuscaArquivos.TextChanged += texto =>
        {
            _termoBuscaArquivos = texto;
            AtualizarVistaDiretorio();
        };
        _grupoNavegacaoFaixa.AddChild(_campoBuscaArquivos);

        _btnBuscarArquivos = BotaoIconeFaixa("busca", "Pesquisar arquivos (Ctrl+F)", () =>
        {
            if (_pesquisaArquivosAtiva) FecharBuscaArquivos();
            else AbrirBuscaArquivos();
        });
        _grupoNavegacaoFaixa.AddChild(_btnBuscarArquivos);

        _btnModoVistaArquivos = BotaoIconeFaixa("view-grid", "Alternar lista e ícones", AlternarModoVistaArquivos);
        _grupoNavegacaoFaixa.AddChild(_btnModoVistaArquivos);

        // Grupo do modo Editor dentro da faixa de 32px
        _scrollAbasEditor = new ScrollContainer
        {
            Name = "ScrollAbasEditor",
            Visible = false,
            SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
            VerticalScrollMode = ScrollContainer.ScrollMode.Disabled,
            HorizontalScrollMode = ScrollContainer.ScrollMode.ShowNever,
            CustomMinimumSize = new Vector2(0, 28),
        };
        _barraAbasEditor = new HBoxContainer { Name = "BarraAbasEditor" };
        _barraAbasEditor.AddThemeConstantOverride("separation", 4);
        _scrollAbasEditor.AddChild(_barraAbasEditor);
        _faixaDocumentoArquivos.AddChild(_scrollAbasEditor);

        _estadoArquivo = new Label
        {
            Name = "EstadoArquivo",
            Text = "Escolha um arquivo.",
            ThemeTypeVariation = "RotuloApagado",
            Visible = false,
            SizeFlagsHorizontal = Control.SizeFlags.ShrinkEnd,
            TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis,
            CustomMinimumSize = new Vector2(0, 24),
            MouseFilter = Control.MouseFilterEnum.Pass,
        };
        _estadoArquivo.AddThemeFontSizeOverride("font_size", TemaMourisco.Legenda);
        _estadoArquivo.MouseEntered += () => _estadoArquivo.TooltipText = _estadoArquivo.Text;
        _faixaDocumentoArquivos.AddChild(_estadoArquivo);

        _posicaoEditor = new Label
        {
            Name = "PosicaoEditor",
            ThemeTypeVariation = "RotuloApagado",
            Visible = false,
            SizeFlagsHorizontal = Control.SizeFlags.ShrinkEnd,
        };
        _posicaoEditor.AddThemeFontSizeOverride("font_size", TemaMourisco.Legenda);
        _faixaDocumentoArquivos.AddChild(_posicaoEditor);

        direita.AddChild(new HSeparator());

        // Área de feedback transitório discreto (abaixo da faixa, só quando há mensagem)
        _faixaFeedbackArquivo = new PanelContainer { Name = "FeedbackArquivo", Visible = false };
        var colFb = new HBoxContainer();
        _textoFeedbackArquivo = new Label { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill, AutowrapMode = TextServer.AutowrapMode.WordSmart };
        _textoFeedbackArquivo.AddThemeFontSizeOverride("font_size", TemaMourisco.Legenda);
        colFb.AddChild(_textoFeedbackArquivo);
        var btnFecharFb = new Button { Text = "×", CustomMinimumSize = new Vector2(20, 20) };
        btnFecharFb.AddThemeStyleboxOverride("normal", TemaMourisco.Caixa(Colors.Transparent, 4));
        btnFecharFb.Pressed += () => _faixaFeedbackArquivo.Visible = false;
        colFb.AddChild(btnFecharFb);
        _faixaFeedbackArquivo.AddChild(colFb);
        direita.AddChild(_faixaFeedbackArquivo);

        // Área de conteúdo do Diretório (Lista + Ícones + Estado vazio)
        _areaConteudoDiretorio = new Control
        {
            Name = "AreaDiretorio",
            SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
            SizeFlagsVertical = Control.SizeFlags.ExpandFill,
        };
        direita.AddChild(_areaConteudoDiretorio);

        _lista = new Tree
        {
            Name = "ListaArquivos",
            HideRoot = true,
            Columns = 4,
            ColumnTitlesVisible = true,
            SelectMode = Tree.SelectModeEnum.Row,
            SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
            SizeFlagsVertical = Control.SizeFlags.ExpandFill,
        };
        _lista.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        _lista.SetColumnTitle(0, "Nome");
        _lista.SetColumnTitle(1, "Tipo");
        _lista.SetColumnTitle(2, "Tamanho");
        _lista.SetColumnTitle(3, "Permissões");
        _lista.SetColumnExpand(0, true);
        _lista.SetColumnExpand(1, false);
        _lista.SetColumnExpand(2, false);
        _lista.SetColumnExpand(3, false);
        _lista.SetColumnCustomMinimumWidth(0, 140);
        _lista.SetColumnCustomMinimumWidth(1, 120);
        _lista.SetColumnCustomMinimumWidth(2, 76);
        _lista.SetColumnCustomMinimumWidth(3, 96);
        _lista.ColumnTitleClicked += AoClicarColunaOrdenacao;
        _lista.ItemSelected += () =>
        {
            if (_atualizandoListaArquivos || _lista.GetSelected() is not { } item) return;
            _selecaoArquivos = item.GetMetadata(0).AsString();
        };
        _lista.ItemActivated += AbrirItemSelecionadoArquivos;
        _lista.GuiInput += AoClicarListaArquivos;
        _areaConteudoDiretorio.AddChild(_lista);

        _scrollIconesArquivos = new ScrollContainer
        {
            Name = "ScrollIconesArquivos",
            Visible = false,
            HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled,
            SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
            SizeFlagsVertical = Control.SizeFlags.ExpandFill,
        };
        _scrollIconesArquivos.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        var margemIcones = new MarginContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        foreach (var l in new[] { "left", "right", "top", "bottom" }) margemIcones.AddThemeConstantOverride($"margin_{l}", 12);
        _gradeIconesArquivos = new HFlowContainer { Name = "GradeIconesArquivos", SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        _gradeIconesArquivos.AddThemeConstantOverride("h_separation", 8);
        _gradeIconesArquivos.AddThemeConstantOverride("v_separation", 8);
        margemIcones.AddChild(_gradeIconesArquivos);
        _scrollIconesArquivos.AddChild(margemIcones);
        _scrollIconesArquivos.GuiInput += e =>
        {
            if (e is InputEventMouseButton { ButtonIndex: MouseButton.Right, Pressed: true } b)
            {
                AbrirMenuContextoAreaVaziaArquivos(b.GlobalPosition, _scrollIconesArquivos);
                _scrollIconesArquivos.AcceptEvent();
            }
        };
        _areaConteudoDiretorio.AddChild(_scrollIconesArquivos);

        _estadoVazioArquivos = new CenterContainer
        {
            Name = "EstadoVazioArquivos",
            Visible = false,
            SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
            SizeFlagsVertical = Control.SizeFlags.ExpandFill,
        };
        _estadoVazioArquivos.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        var colVazio = new VBoxContainer { Alignment = BoxContainer.AlignmentMode.Center };
        colVazio.AddThemeConstantOverride("separation", 8);
        _textoVazioArquivos = new Label
        {
            HorizontalAlignment = HorizontalAlignment.Center,
            AutowrapMode = TextServer.AutowrapMode.WordSmart,
            CustomMinimumSize = new Vector2(260, 0),
        };
        _textoVazioArquivos.AddThemeFontSizeOverride("font_size", TemaMourisco.Corpo);
        colVazio.AddChild(_textoVazioArquivos);
        _botaoAcaoVazioArquivos = new Button { Visible = false, SizeFlagsHorizontal = Control.SizeFlags.ShrinkCenter };
        colVazio.AddChild(_botaoAcaoVazioArquivos);
        _estadoVazioArquivos.AddChild(colVazio);
        _areaConteudoDiretorio.AddChild(_estadoVazioArquivos);

        // Área de conteúdo do Editor
        _areaConteudoEditor = new VBoxContainer
        {
            Name = "AreaEditor",
            Visible = false,
            SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
            SizeFlagsVertical = Control.SizeFlags.ExpandFill,
        };
        _areaConteudoEditor.AddThemeConstantOverride("separation", 0);
        direita.AddChild(_areaConteudoEditor);

        // Faixa de conflito (só aparece em caso real de conflito externo)
        _faixaConflitoEditor = new PanelContainer { Name = "FaixaConflitoEditor", Visible = false };
        var linhaConflito = new HBoxContainer();
        linhaConflito.AddThemeConstantOverride("separation", 6);
        _textoConflitoEditor = new Label
        {
            SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
            TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis,
            VerticalAlignment = VerticalAlignment.Center,
        };
        _textoConflitoEditor.AddThemeFontSizeOverride("font_size", 11);
        linhaConflito.AddChild(_textoConflitoEditor);
        var btnCopiarConflito = Botao(linhaConflito, "Copiar edição", () =>
        {
            DisplayServer.ClipboardSet(_editor.Text);
            MostrarFeedbackArquivo("Sua edição foi copiada para a área de transferência.");
        });
        btnCopiarConflito.AddThemeFontSizeOverride("font_size", 11);
        btnCopiarConflito.CustomMinimumSize = new Vector2(0, 22);
        var btnRecarregarConflito = Botao(linhaConflito, "Recarregar", () =>
        {
            if (DocumentoAtivo is not { } doc) return;
            _edicoesDesktop.Remove(doc.Chave);
            doc.EmConflito = false;
            var atual = Mundo.Ler(doc.Maquina, doc.Caminho);
            if (atual is null) { FecharAbaEditor(_indiceAbaEditor, forcar: true); return; }
            doc.ConteudoBase = atual;
            DefinirTextoEditor(atual, doc.Editor);
            doc.Editor.ClearUndoHistory();
            AtualizarEstadoArquivoVisual();
            AtualizarFaixaConflitoEditor();
            AtualizarAbasEditor();
            GuardarDesktop();
        });
        btnRecarregarConflito.AddThemeFontSizeOverride("font_size", 11);
        btnRecarregarConflito.CustomMinimumSize = new Vector2(0, 22);
        _faixaConflitoEditor.AddChild(linhaConflito);
        _areaConteudoEditor.AddChild(_faixaConflitoEditor);

        _pilhaEditores = new Control
        {
            Name = "PilhaEditores",
            SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
            SizeFlagsVertical = Control.SizeFlags.ExpandFill,
            CustomMinimumSize = new Vector2(0, 100),
        };
        _areaConteudoEditor.AddChild(_pilhaEditores);

        _editorReserva = CriarControleEditor();
        _editorReserva.Name = "EditorReserva";
        _pilhaEditores.AddChild(_editorReserva);
        _editor = _editorReserva;

        // Modal interno reutilizável para renomear, excluir, conflito, fechar aba e propriedades
        MontarModalArquivo(raizArquivos);

        _janArquivos.Resized += AjustarLayoutArquivos;
        AplicarTemaArquivos(_cores);
        AjustarLayoutArquivos();
        AtualizarModoArquivos();
    }

    Button BotaoIconeCabecalho(string icone, string dica, Action acao)
    {
        var b = new Button
        {
            Icon = Paleta.Icone(icone),
            TooltipText = dica,
            CustomMinimumSize = new Vector2(26, 26),
            ExpandIcon = false,
        };
        b.AddThemeConstantOverride("icon_max_width", 14);
        b.AddThemeStyleboxOverride("normal", TemaMourisco.Caixa(Colors.Transparent, 6, 4, 2));
        b.Pressed += acao;
        _janArquivos.Acoes.AddChild(b);
        return b;
    }

    Button BotaoIconeFaixa(string icone, string dica, Action acao)
    {
        var b = new Button
        {
            Icon = Paleta.Icone(icone),
            TooltipText = dica,
            CustomMinimumSize = new Vector2(26, 24),
            ExpandIcon = false,
        };
        b.AddThemeConstantOverride("icon_max_width", 14);
        b.AddThemeStyleboxOverride("normal", TemaMourisco.Caixa(Colors.Transparent, 6, 4, 2));
        b.Pressed += acao;
        return b;
    }

    void AjustarLayoutArquivos()
    {
        if (_janArquivos is null || _faixaDocumentoArquivos is null) return;
        var compacto = _janArquivos.Compacta(32);
        _faixaDocumentoArquivos.Visible = !compacto;
        _faixaDocumentoArquivos.GetParent<Control>().Visible = !compacto;
        _sidebarArquivos.Visible = !_sidebarManualOculta && _janArquivos.Size.X >= 600;
        var mostrarColunasExtras = _janArquivos.Size.X >= 720;
        if (_lista is not null)
        {
            _lista.Columns = mostrarColunasExtras ? 4 : 2;
            if (!mostrarColunasExtras)
            {
                _lista.SetColumnTitle(1, "Tamanho");
                _lista.SetColumnCustomMinimumWidth(1, 76);
            }
            else
            {
                _lista.SetColumnTitle(1, "Tipo");
                _lista.SetColumnCustomMinimumWidth(1, 118);
                _lista.SetColumnTitle(2, "Tamanho");
                _lista.SetColumnCustomMinimumWidth(2, 72);
                _lista.SetColumnTitle(3, "Permissões");
                _lista.SetColumnCustomMinimumWidth(3, 94);
            }
        }
        AtualizarVisibilidadeAcoesCabecalho();
        if (_posicaoEditor is not null)
            _posicaoEditor.Visible = _modoEditorArquivos && _janArquivos.Size.X >= 740;
        if (_estadoArquivo is not null)
            _estadoArquivo.Visible = _modoEditorArquivos && _janArquivos.Size.X >= 620 && _abertasEditor.Count <= 2;
        if (ModalArquivoVisivel) PosicionarModalArquivo();
    }

    void AtualizarVisibilidadeAcoesCabecalho()
    {
        if (_btnVoltarArq is null || _salvar is null) return;
        var editor = _modoEditorArquivos;
        _btnVoltarArq.Visible = true;
        _btnVoltarArq.TooltipText = editor ? "Voltar para a pasta" : "Voltar (Alt+←)";
        _btnAvancarArq.Visible = !editor && _janArquivos.Size.X >= 480;
        _btnSubirArq.Visible = !editor && _janArquivos.Size.X >= 480;
        _salvar.Visible = editor;
        _salvar.Text = _janArquivos.Size.X >= 520 ? "Salvar" : "";
        _salvar.Icon = _janArquivos.Size.X >= 520 ? null : Paleta.Icone("save");
        _salvar.AddThemeConstantOverride("icon_max_width", 14);
        var hist = HistoricoDaMaquina(_maquinaArquivos);
        var idx = IndiceHistoricoDaMaquina(_maquinaArquivos);
        _btnVoltarArq.Disabled = !editor && idx <= 0;
        _btnAvancarArq.Disabled = idx >= hist.Count - 1;
        _btnSubirArq.Disabled = _diretorioArquivos == "/";
    }

    void AtualizarModoArquivos()
    {
        if (_areaConteudoDiretorio is null || _areaConteudoEditor is null) return;
        _grupoNavegacaoFaixa.Visible = !_modoEditorArquivos;
        _scrollAbasEditor.Visible = _modoEditorArquivos;
        _areaConteudoDiretorio.Visible = !_modoEditorArquivos;
        _areaConteudoEditor.Visible = _modoEditorArquivos;
        if (!_modoEditorArquivos)
            _faixaConflitoEditor.Visible = false;
        AtualizarSidebarArquivos();
        AjustarLayoutArquivos();
    }

    void AplicarTemaArquivos(TemaMourisco cores)
    {
        if (_sidebarArquivos is null) return;
        _sidebarArquivos.AddThemeStyleboxOverride("panel", cores.Lateral());
        _painelDireitaArquivos.AddThemeStyleboxOverride("panel", cores.CaixaSemBorda(cores.FundoJanela));
        _faixaFeedbackArquivo.AddThemeStyleboxOverride("panel", cores.CaixaSemBorda(cores.FundoLateral, 10, 4));
        AplicarTemaEditor(cores);
        AtualizarSidebarArquivos();
        AtualizarBreadcrumbsArquivos();
        if (_modoVistaArquivos == "icones") RenderizarIconesArquivos();
    }

    void AtualizarArquivos()
    {
        if (_lista is null) return;
        SincronizarSeletorArquivos();
        if (!Computadores.Acessivel(Mundo, Computador, _maquinaArquivos))
        {
            _itensVisiveisArquivos.Clear();
            _lista.Clear();
            LimparDesktop(_gradeIconesArquivos);
            _botoesIconesArquivos.Clear();
            _lista.Visible = false;
            _scrollIconesArquivos.Visible = false;
            _estadoVazioArquivos.Visible = true;
            _textoVazioArquivos.Text = $"Sem conexão com {Homelab.DaMaquina(_maquinaArquivos).Nome}.\nVerifique o cabo ou a rede local.";
            _textoVazioArquivos.AddThemeColorOverride("font_color", _cores.Alerta);
            _botaoAcaoVazioArquivos.Visible = false;
            _editor.Editable = false;
            _salvar.Disabled = true;
            _estadoArquivo.Text = $"Sem conexão com {Homelab.DaMaquina(_maquinaArquivos).Nome}: a estação chega a ele pela rede.";
            _estadoArquivo.AddThemeColorOverride("font_color", _cores.Alerta);
            AtualizarSidebarArquivos();
            AtualizarBreadcrumbsArquivos();
            AtualizarVisibilidadeAcoesCabecalho();
            return;
        }
        if (!SistemaArquivos.DiretorioExiste(Mundo, _maquinaArquivos, _diretorioArquivos))
            _diretorioArquivos = DiretorioInicialPadrao(_maquinaArquivos);
        SincronizarDocumentosAbertosComMundo();
        AtualizarSidebarArquivos();
        AtualizarVistaDiretorio();
        AtualizarModoArquivos();
    }

    void MostrarArquivo()
    {
        if (_caminho is null || Mundo.Ler(_maquinaArquivos, _caminho) is not { } conteudo)
        {
            DefinirTextoEditor("");
            _editor.Editable = false;
            if (_salvar is not null) _salvar.Disabled = true;
            AtualizarEstadoArquivoVisual();
            return;
        }
        var existente = _abertasEditor.FindIndex(d => d.Maquina == _maquinaArquivos && d.Caminho == _caminho);
        if (existente >= 0)
        {
            var doc = _abertasEditor[existente];
            var baseAnterior = doc.ConteudoBase;
            doc.ConteudoBase = conteudo;
            doc.SomenteLeitura = SistemaArquivos.EhSomenteLeitura(_maquinaArquivos, _caminho);
            if (_edicoesDesktop.TryGetValue(doc.Chave, out var rasc))
            {
                doc.EmConflito = !doc.SomenteLeitura && rasc.Base != conteudo;
                DefinirTextoEditor(rasc.Texto, doc.Editor);
            }
            else if (!doc.SomenteLeitura && doc.Editor.Text != baseAnterior && baseAnterior != conteudo)
            {
                _edicoesDesktop[doc.Chave] = (doc.Editor.Text, baseAnterior);
                doc.EmConflito = true;
            }
            else
            {
                doc.EmConflito = false;
                DefinirTextoEditor(conteudo, doc.Editor);
            }
            _modoEditorArquivos = true;
            SelecionarAbaEditor(existente, focar: false);
            AtualizarModoArquivos();
            return;
        }
        AbrirDocumentoNoEditor(_maquinaArquivos, _caminho, focar: false);
    }

    void Salvar()
    {
        var doc = DocumentoAtivo;
        var maq = doc?.Maquina ?? _maquinaArquivos;
        var cam = doc?.Caminho ?? _caminho;
        if (cam is null) return;
        if (SistemaArquivos.EhSomenteLeitura(maq, cam))
        {
            MostrarFeedbackArquivo("Arquivo somente leitura. Não pode ser alterado.", alerta: true);
            return;
        }
        var chave = $"{maq}:{cam}";
        if (_edicoesDesktop.TryGetValue(chave, out var pendente) && Mundo.Ler(maq, cam) != pendente.Base)
        {
            if (doc is not null) doc.EmConflito = true;
            _estadoArquivo.Text = "O arquivo mudou em outra ferramenta. Copie sua edição antes de descartar e carregar a versão atual.";
            _estadoArquivo.AddThemeColorOverride("font_color", _cores.Alerta);
            AtualizarFaixaConflitoEditor();
            return;
        }
        var texto = _editor.Text.EndsWith('\n') ? _editor.Text : _editor.Text + "\n";
        _edicoesDesktop.Remove(chave);
        if (doc is not null) { doc.EmConflito = false; doc.ConteudoBase = texto; }
        Aplicar(new Acao.Editar(maq, cam, texto), $"arquivos: salvar {Homelab.DaMaquina(maq).Nome}:{cam}");
        AtualizarFaixaConflitoEditor();
        AtualizarEstadoArquivoVisual();
        AtualizarAbasEditor();
    }

    void NavegarDiretorio(string destino, bool registrarHistorico = true)
    {
        if (!Computadores.Acessivel(Mundo, Computador, _maquinaArquivos)) return;
        var home = SistemaArquivos.DiretorioInicial(_maquinaArquivos);
        var norm = SistemaArquivos.NormalizarCaminho(destino, _diretorioArquivos, home);
        if (!SistemaArquivos.DiretorioExiste(Mundo, _maquinaArquivos, norm))
        {
            if (SistemaArquivos.ArquivoExiste(Mundo, _maquinaArquivos, norm))
            {
                AbrirDocumentoNoEditor(_maquinaArquivos, norm);
                return;
            }
            MostrarFeedbackArquivo($"Caminho não encontrado: {norm}", alerta: true);
            return;
        }
        _diretorioArquivos = norm;
        _modoEditorArquivos = false;
        _editandoCaminhoArquivos = false;
        _pesquisaArquivosAtiva = false;
        _termoBuscaArquivos = "";
        if (_campoBuscaArquivos is not null) _campoBuscaArquivos.Text = "";
        if (registrarHistorico)
        {
            var hist = HistoricoDaMaquina(_maquinaArquivos);
            var idx = IndiceHistoricoDaMaquina(_maquinaArquivos);
            if (hist[idx] != norm)
            {
                if (idx < hist.Count - 1) hist.RemoveRange(idx + 1, hist.Count - idx - 1);
                hist.Add(norm);
                if (hist.Count > SistemaArquivos.LimiteHistorico) hist.RemoveAt(0);
                _indicesHistoricoArquivos[_maquinaArquivos] = hist.Count - 1;
            }
        }
        _selecaoArquivos = null;
        SincronizarSeletorArquivos();
        AtualizarSidebarArquivos();
        AtualizarVistaDiretorio();
        AtualizarModoArquivos();
        GuardarDesktop();
    }

    void VoltarHistoricoArquivos()
    {
        var hist = HistoricoDaMaquina(_maquinaArquivos);
        var idx = IndiceHistoricoDaMaquina(_maquinaArquivos);
        if (idx <= 0) return;
        _indicesHistoricoArquivos[_maquinaArquivos] = idx - 1;
        NavegarDiretorio(hist[idx - 1], registrarHistorico: false);
    }

    void AvancarHistoricoArquivos()
    {
        var hist = HistoricoDaMaquina(_maquinaArquivos);
        var idx = IndiceHistoricoDaMaquina(_maquinaArquivos);
        if (idx >= hist.Count - 1) return;
        _indicesHistoricoArquivos[_maquinaArquivos] = idx + 1;
        NavegarDiretorio(hist[idx + 1], registrarHistorico: false);
    }

    void SubirDiretorioArquivos()
    {
        if (_diretorioArquivos == "/") return;
        NavegarDiretorio(SistemaArquivos.DiretorioPai(_diretorioArquivos));
    }

    void AlternarModoVistaArquivos()
    {
        _modoVistaArquivos = _modoVistaArquivos == "lista" ? "icones" : "lista";
        AtualizarVistaDiretorio();
        GuardarDesktop();
    }

    void AbrirEdicaoCaminhoArquivos()
    {
        _modoEditorArquivos = false;
        _pesquisaArquivosAtiva = false;
        _editandoCaminhoArquivos = true;
        AtualizarModoArquivos();
        _scrollBreadcrumbs.Visible = false;
        _campoBuscaArquivos.Visible = false;
        _campoCaminhoArquivos.Visible = true;
        _campoCaminhoArquivos.Text = _diretorioArquivos;
        _campoCaminhoArquivos.GrabFocus();
        _campoCaminhoArquivos.SelectAll();
    }

    void FecharEdicaoCaminhoArquivos(bool focarLista = true)
    {
        _editandoCaminhoArquivos = false;
        _campoCaminhoArquivos.Visible = false;
        _scrollBreadcrumbs.Visible = !_pesquisaArquivosAtiva;
        if (focarLista) FocarAreaArquivos();
    }

    void AoSubmeterCaminhoArquivos(string texto)
    {
        var home = SistemaArquivos.DiretorioInicial(_maquinaArquivos);
        var norm = SistemaArquivos.NormalizarCaminho(texto, _diretorioArquivos, home);
        if (SistemaArquivos.ArquivoExiste(Mundo, _maquinaArquivos, norm))
        {
            _editandoCaminhoArquivos = false;
            _campoCaminhoArquivos.Visible = false;
            _scrollBreadcrumbs.Visible = true;
            AbrirDocumentoNoEditor(_maquinaArquivos, norm);
            return;
        }
        if (SistemaArquivos.DiretorioExiste(Mundo, _maquinaArquivos, norm))
        {
            FecharEdicaoCaminhoArquivos(focarLista: false);
            NavegarDiretorio(norm);
            FocarAreaArquivos();
            return;
        }
        MostrarFeedbackArquivo($"Caminho não encontrado: {norm}", alerta: true);
    }

    void AbrirBuscaArquivos()
    {
        _modoEditorArquivos = false;
        _editandoCaminhoArquivos = false;
        _pesquisaArquivosAtiva = true;
        AtualizarModoArquivos();
        _scrollBreadcrumbs.Visible = false;
        _campoCaminhoArquivos.Visible = false;
        _campoBuscaArquivos.Visible = true;
        _campoBuscaArquivos.Text = _termoBuscaArquivos;
        _campoBuscaArquivos.GrabFocus();
        _campoBuscaArquivos.SelectAll();
    }

    void FecharBuscaArquivos(bool focarLista = true)
    {
        _pesquisaArquivosAtiva = false;
        _termoBuscaArquivos = "";
        _campoBuscaArquivos.Text = "";
        _campoBuscaArquivos.Visible = false;
        _scrollBreadcrumbs.Visible = !_editandoCaminhoArquivos;
        AtualizarVistaDiretorio();
        if (focarLista) FocarAreaArquivos();
    }

    void AtualizarBreadcrumbsArquivos()
    {
        if (_breadcrumbsArquivos is null) return;
        _scrollBreadcrumbs.Visible = !_editandoCaminhoArquivos && !_pesquisaArquivosAtiva;
        LimparDesktop(_breadcrumbsArquivos);
        var segs = SistemaArquivos.Breadcrumbs(_diretorioArquivos);
        for (var i = 0; i < segs.Count; i++)
        {
            var seg = segs[i];
            var ultimo = i == segs.Count - 1;
            var b = new Button
            {
                Text = seg.Rotulo,
                TooltipText = $"{seg.Caminho} · clique para abrir ou Ctrl+L para editar",
                CustomMinimumSize = new Vector2(0, 24),
            };
            b.AddThemeFontSizeOverride("font_size", 12);
            b.AddThemeFontOverride("font", ultimo ? TemaMourisco.Seminegrito : TemaMourisco.Sans);
            b.AddThemeStyleboxOverride("normal", _cores.BotaoPlano(ultimo));
            b.AddThemeColorOverride("font_color", ultimo ? _cores.Texto : _cores.TextoApagado);
            b.Pressed += () => NavegarDiretorio(seg.Caminho);
            _breadcrumbsArquivos.AddChild(b);
            if (!ultimo && i > 0)
            {
                var sep = new Label { Text = "/" };
                sep.AddThemeFontSizeOverride("font_size", 12);
                sep.AddThemeColorOverride("font_color", _cores.TextoApagado);
                _breadcrumbsArquivos.AddChild(sep);
            }
        }
    }

    void AtualizarSidebarArquivos()
    {
        if (_listaLocaisArquivos is null) return;
        LimparDesktop(_listaLocaisArquivos);
        if (Computadores.Acessivel(Mundo, Computador, _maquinaArquivos))
        {
            foreach (var local in SistemaArquivos.LocaisDe(Mundo, _maquinaArquivos))
            {
                var ativo = !_modoEditorArquivos && _diretorioArquivos == local.Caminho;
                var b = new Button
                {
                    Name = "Local-" + local.Caminho.Trim('/').Replace('/', '-'),
                    Text = local.Nome,
                    Icon = Paleta.Icone(local.Icone),
                    Alignment = HorizontalAlignment.Left,
                    SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
                    ClipText = true,
                    TooltipText = local.Caminho,
                };
                b.AddThemeFontSizeOverride("font_size", 12);
                b.AddThemeConstantOverride("icon_max_width", 14);
                b.AddThemeStyleboxOverride("normal", _cores.BotaoPlano(ativo));
                b.AddThemeColorOverride("font_color", ativo ? _cores.Texto : _cores.TextoApagado);
                b.Pressed += () => NavegarDiretorio(local.Caminho);
                _listaLocaisArquivos.AddChild(b);
            }
        }

        LimparDesktop(_listaAbertosSidebar);
        if (_abertasEditor.Count == 0)
        {
            var mVazio = new MarginContainer();
            mVazio.AddThemeConstantOverride("margin_left", 6);
            var nenhum = new Label { Text = "Nenhum arquivo aberto", ThemeTypeVariation = "RotuloApagado" };
            nenhum.AddThemeFontSizeOverride("font_size", TemaMourisco.Legenda);
            mVazio.AddChild(nenhum);
            _listaAbertosSidebar.AddChild(mVazio);
        }
        else
        {
            for (var i = 0; i < _abertasEditor.Count; i++)
            {
                var idx = i;
                var doc = _abertasEditor[i];
                var ativo = _modoEditorArquivos && i == _indiceAbaEditor;
                var b = new Button
                {
                    Text = RotuloAbaEditor(doc),
                    Icon = doc.SomenteLeitura ? Paleta.Icone("lock") : Paleta.Icone("file-code"),
                    Alignment = HorizontalAlignment.Left,
                    SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
                    ClipText = true,
                    TooltipText = $"{Homelab.DaMaquina(doc.Maquina).Nome}:{doc.Caminho}",
                };
                b.AddThemeFontSizeOverride("font_size", 12);
                b.AddThemeConstantOverride("icon_max_width", 13);
                b.AddThemeStyleboxOverride("normal", _cores.BotaoPlano(ativo));
                b.AddThemeColorOverride("font_color", ativo ? _cores.Texto : _cores.TextoApagado);
                b.Pressed += () =>
                {
                    _modoEditorArquivos = true;
                    SelecionarAbaEditor(idx, focar: true);
                    AtualizarModoArquivos();
                    GuardarDesktop();
                };
                _listaAbertosSidebar.AddChild(b);
            }
        }
    }

    void AtualizarVistaDiretorio()
    {
        if (_lista is null || !Computadores.Acessivel(Mundo, Computador, _maquinaArquivos)) return;
        AtualizarBreadcrumbsArquivos();
        AtualizarVisibilidadeAcoesCabecalho();
        _btnModoVistaArquivos.Icon = Paleta.Icone(_modoVistaArquivos == "icones" ? "view-list" : "view-grid");
        _btnModoVistaArquivos.TooltipText = _modoVistaArquivos == "icones" ? "Exibir como lista" : "Exibir como ícones";

        var buscando = !string.IsNullOrWhiteSpace(_termoBuscaArquivos);
        var brutos = buscando
            ? SistemaArquivos.Pesquisar(Mundo, Computador, _maquinaArquivos, _termoBuscaArquivos, sobDiretorio: "/")
            : SistemaArquivos.ListarDiretorio(Mundo, _maquinaArquivos, _diretorioArquivos);

        IEnumerable<ItemArquivo> ordenados = _colunaOrdenacaoArquivos switch
        {
            ColunaOrdenacao.Tipo => _ordemDecrescenteArquivos
                ? brutos.OrderByDescending(i => i.Diretorio).ThenByDescending(i => i.Tipo, StringComparer.OrdinalIgnoreCase).ThenBy(i => i.Nome, StringComparer.OrdinalIgnoreCase)
                : brutos.OrderByDescending(i => i.Diretorio).ThenBy(i => i.Tipo, StringComparer.OrdinalIgnoreCase).ThenBy(i => i.Nome, StringComparer.OrdinalIgnoreCase),
            ColunaOrdenacao.Tamanho => _ordemDecrescenteArquivos
                ? brutos.OrderByDescending(i => i.Diretorio).ThenByDescending(i => i.TamanhoBytes).ThenBy(i => i.Nome, StringComparer.OrdinalIgnoreCase)
                : brutos.OrderByDescending(i => i.Diretorio).ThenBy(i => i.TamanhoBytes).ThenBy(i => i.Nome, StringComparer.OrdinalIgnoreCase),
            ColunaOrdenacao.Permissoes => _ordemDecrescenteArquivos
                ? brutos.OrderByDescending(i => i.Diretorio).ThenByDescending(i => i.PermissoesOctal, StringComparer.Ordinal).ThenBy(i => i.Nome, StringComparer.OrdinalIgnoreCase)
                : brutos.OrderByDescending(i => i.Diretorio).ThenBy(i => i.PermissoesOctal, StringComparer.Ordinal).ThenBy(i => i.Nome, StringComparer.OrdinalIgnoreCase),
            _ => _ordemDecrescenteArquivos
                ? brutos.OrderByDescending(i => i.Diretorio).ThenByDescending(i => i.Nome, StringComparer.OrdinalIgnoreCase)
                : brutos.OrderByDescending(i => i.Diretorio).ThenBy(i => i.Nome, StringComparer.OrdinalIgnoreCase),
        };
        _itensVisiveisArquivos.Clear();
        _itensVisiveisArquivos.AddRange(ordenados);

        if (_itensVisiveisArquivos.Count == 0)
        {
            _lista.Visible = false;
            _scrollIconesArquivos.Visible = false;
            _estadoVazioArquivos.Visible = true;
            _textoVazioArquivos.AddThemeColorOverride("font_color", _cores.TextoApagado);
            if (buscando)
            {
                _textoVazioArquivos.Text = $"Nenhum resultado para “{_termoBuscaArquivos}”.";
                _botaoAcaoVazioArquivos.Text = "Limpar pesquisa";
                _botaoAcaoVazioArquivos.Visible = true;
                LimparConexoesBotao(_botaoAcaoVazioArquivos);
                _botaoAcaoVazioArquivos.Pressed += () => FecharBuscaArquivos();
            }
            else
            {
                _textoVazioArquivos.Text = "Esta pasta está vazia.";
                _botaoAcaoVazioArquivos.Visible = _diretorioArquivos != "/";
                _botaoAcaoVazioArquivos.Text = "Voltar à raiz (/)";
                LimparConexoesBotao(_botaoAcaoVazioArquivos);
                _botaoAcaoVazioArquivos.Pressed += () => NavegarDiretorio("/");
            }
            return;
        }

        _estadoVazioArquivos.Visible = false;
        if (_modoVistaArquivos == "icones")
        {
            _lista.Visible = false;
            _scrollIconesArquivos.Visible = true;
            RenderizarIconesArquivos();
        }
        else
        {
            _scrollIconesArquivos.Visible = false;
            _lista.Visible = true;
            RenderizarListaArquivos(buscando);
        }
    }

    static void LimparConexoesBotao(Button b)
    {
        foreach (var c in b.GetSignalConnectionList(Button.SignalName.Pressed))
            b.Disconnect(Button.SignalName.Pressed, (Callable)c["callable"]);
    }

    void RenderizarListaArquivos(bool mostrandoBusca)
    {
        _atualizandoListaArquivos = true;
        _lista.Clear();
        var raiz = _lista.CreateItem();
        TreeItem? paraSelecionar = null;
        var compactoCol = _lista.Columns < 4;

        foreach (var item in _itensVisiveisArquivos)
        {
            var linha = _lista.CreateItem(raiz);
            var rotulo = mostrandoBusca ? $"{item.Nome}  ·  {SistemaArquivos.DiretorioPai(item.Caminho)}" : item.Nome;
            linha.SetText(0, rotulo);
            linha.SetTooltipText(0, $"{item.Caminho}\n{item.Tipo} · {item.PermissoesOctal} ({item.PermissoesTexto})");
            linha.SetIcon(0, Paleta.Icone(IconeParaItem(item)));
            linha.SetIconMaxWidth(0, 16);
            linha.SetIconModulate(0, item.Diretorio ? _cores.TextoDestaque : item.SomenteLeitura ? _cores.TextoApagado : _cores.Texto);
            linha.SetMetadata(0, item.Caminho);
            var tamTxt = item.Diretorio ? $"{item.QuantidadeItens} item(ns)" : SistemaArquivos.FormatarTamanho(item.TamanhoBytes);
            if (compactoCol)
            {
                linha.SetText(1, tamTxt);
            }
            else
            {
                linha.SetText(1, item.Tipo);
                linha.SetText(2, tamTxt);
                linha.SetText(3, item.SomenteLeitura ? $"{item.PermissoesOctal} · só leitura" : item.PermissoesOctal);
            }
            if (item.Caminho == _selecaoArquivos) paraSelecionar = linha;
        }
        if (paraSelecionar is not null) paraSelecionar.Select(0);
        else if (raiz.GetFirstChild() is { } primeiro)
        {
            primeiro.Select(0);
            _selecaoArquivos = primeiro.GetMetadata(0).AsString();
        }
        _atualizandoListaArquivos = false;
    }

    void RenderizarIconesArquivos()
    {
        LimparDesktop(_gradeIconesArquivos);
        _botoesIconesArquivos.Clear();
        foreach (var item in _itensVisiveisArquivos)
        {
            var selecionado = item.Caminho == _selecaoArquivos;
            var card = new Button
            {
                Name = "Icone-" + item.Nome.Replace('/', '_'),
                CustomMinimumSize = new Vector2(106, 86),
                TooltipText = $"{item.Caminho}\n{item.Tipo} · {item.PermissoesOctal}",
                FocusMode = Control.FocusModeEnum.All,
            };
            card.AddThemeStyleboxOverride("normal", TemaMourisco.Caixa(selecionado ? _cores.Selecao : Colors.Transparent, TemaMourisco.RaioBotao, 6, 6));
            card.AddThemeStyleboxOverride("hover", TemaMourisco.Caixa(_cores.Botao, TemaMourisco.RaioBotao, 6, 6));
            card.AddThemeStyleboxOverride("pressed", TemaMourisco.Caixa(_cores.Selecao, TemaMourisco.RaioBotao, 6, 6));

            var col = new VBoxContainer { MouseFilter = Control.MouseFilterEnum.Ignore, Alignment = BoxContainer.AlignmentMode.Center };
            col.SetAnchorsPreset(Control.LayoutPreset.FullRect);
            col.AddThemeConstantOverride("separation", 4);
            var icone = IconeFixo(IconeParaItem(item), 28);
            icone.Modulate = item.Diretorio ? _cores.TextoDestaque : item.SomenteLeitura ? _cores.TextoApagado : _cores.Texto;
            var cIcone = new CenterContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
            cIcone.AddChild(icone);
            col.AddChild(cIcone);

            var lbl = new Label
            {
                Text = item.Nome,
                HorizontalAlignment = HorizontalAlignment.Center,
                AutowrapMode = TextServer.AutowrapMode.WordSmart,
                MaxLinesVisible = 2,
                TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis,
                MouseFilter = Control.MouseFilterEnum.Ignore,
            };
            lbl.AddThemeFontSizeOverride("font_size", 11);
            lbl.AddThemeColorOverride("font_color", _cores.Texto);
            col.AddChild(lbl);
            card.AddChild(col);

            card.GuiInput += e =>
            {
                if (e is not InputEventMouseButton { Pressed: true } mb) return;
                _selecaoArquivos = item.Caminho;
                AtualizarDestaqueIcones();
                card.GrabFocus();
                if (mb.ButtonIndex == MouseButton.Right)
                {
                    AbrirMenuContextoItemArquivo(item, mb.GlobalPosition, card);
                    card.AcceptEvent();
                }
                else if (mb.ButtonIndex == MouseButton.Left && mb.DoubleClick)
                {
                    AbrirItemArquivo(item);
                    card.AcceptEvent();
                }
            };
            _gradeIconesArquivos.AddChild(card);
            _botoesIconesArquivos.Add((item, card));
        }
    }

    void AtualizarDestaqueIcones()
    {
        foreach (var (item, botao) in _botoesIconesArquivos)
        {
            var sel = item.Caminho == _selecaoArquivos;
            botao.AddThemeStyleboxOverride("normal", TemaMourisco.Caixa(sel ? _cores.Selecao : Colors.Transparent, TemaMourisco.RaioBotao, 6, 6));
        }
    }

    void AoClicarColunaOrdenacao(long coluna, long botaoMouse)
    {
        if (botaoMouse != (long)MouseButton.Left) return;
        var nova = _lista.Columns < 4
            ? (coluna == 1 ? ColunaOrdenacao.Tamanho : ColunaOrdenacao.Nome)
            : coluna switch { 1 => ColunaOrdenacao.Tipo, 2 => ColunaOrdenacao.Tamanho, 3 => ColunaOrdenacao.Permissoes, _ => ColunaOrdenacao.Nome };
        if (_colunaOrdenacaoArquivos == nova) _ordemDecrescenteArquivos = !_ordemDecrescenteArquivos;
        else { _colunaOrdenacaoArquivos = nova; _ordemDecrescenteArquivos = false; }
        AtualizarVistaDiretorio();
    }

    void AoClicarListaArquivos(InputEvent evento)
    {
        if (evento is not InputEventMouseButton { ButtonIndex: MouseButton.Right, Pressed: true } mb) return;
        var local = _lista.GetLocalMousePosition();
        var item = _lista.GetItemAtPosition(local);
        if (item is not null)
        {
            item.Select(0);
            _selecaoArquivos = item.GetMetadata(0).AsString();
            if (ItemSelecionadoArquivos() is { } arq)
                AbrirMenuContextoItemArquivo(arq, mb.GlobalPosition, _lista);
        }
        else
        {
            AbrirMenuContextoAreaVaziaArquivos(mb.GlobalPosition, _lista);
        }
        _lista.AcceptEvent();
    }

    ItemArquivo? ItemSelecionadoArquivos()
    {
        if (_selecaoArquivos is null) return null;
        return _itensVisiveisArquivos.FirstOrDefault(i => i.Caminho == _selecaoArquivos)
            ?? SistemaArquivos.Propriedades(Mundo, _maquinaArquivos, _selecaoArquivos);
    }

    void AbrirItemSelecionadoArquivos()
    {
        if (ItemSelecionadoArquivos() is { } item) AbrirItemArquivo(item);
    }

    void AbrirItemArquivo(ItemArquivo item)
    {
        if (item.Diretorio) NavegarDiretorio(item.Caminho);
        else AbrirDocumentoNoEditor(item.Maquina, item.Caminho);
    }

    void FocarAreaArquivos()
    {
        if (_modoEditorArquivos && _editor is not null && PodeFocar(_editor)) { _editor.GrabFocus(); return; }
        if (_modoVistaArquivos == "icones")
            (_botoesIconesArquivos.FirstOrDefault(x => x.Item.Caminho == _selecaoArquivos).Botao ?? _botoesIconesArquivos.FirstOrDefault().Botao)?.GrabFocus();
        else if (_lista is not null && PodeFocar(_lista)) _lista.GrabFocus();
    }

    void SincronizarSeletorArquivos()
    {
        if (_seletorMaquinaArquivos is null) return;
        var idx = _seletorMaquinaArquivos.GetItemIndex((int)_maquinaArquivos);
        if (idx >= 0) _seletorMaquinaArquivos.Select(idx);
        AtualizarPilula(_seletorMaquinaArquivos, _maquinaArquivos);
    }

    void MostrarFeedbackArquivo(string texto, bool alerta = false)
    {
        if (_faixaFeedbackArquivo is null) return;
        _textoFeedbackArquivo.Text = texto;
        _textoFeedbackArquivo.AddThemeColorOverride("font_color", alerta ? _cores.Alerta : _cores.Texto);
        _faixaFeedbackArquivo.Visible = true;
        _tempoFeedbackArquivo = 5.0;
    }

    void AtualizarTempoArquivos(double delta)
    {
        if (_faixaFeedbackArquivo is null || !_faixaFeedbackArquivo.Visible) return;
        _tempoFeedbackArquivo -= delta;
        if (_tempoFeedbackArquivo <= 0) _faixaFeedbackArquivo.Visible = false;
    }

    void MontarMenuOpcoesArquivos()
    {
        var menu = _menuOpcoesArq.GetPopup();
        menu.Clear();
        if (_modoEditorArquivos)
        {
            menu.AddItem("Voltar para a pasta", 1);
            if (_abertasEditor.Count > 0)
            {
                menu.AddSeparator();
                for (var i = 0; i < _abertasEditor.Count; i++)
                    menu.AddItem(RotuloAbaEditor(_abertasEditor[i]), 100 + i);
                menu.AddSeparator();
                menu.AddItem("Fechar aba atual (Ctrl+W)", 2);
                var doc = DocumentoAtivo;
                menu.AddItem("Descartar alterações", 3);
                menu.SetItemDisabled(menu.GetItemIndex(3), doc is null || !_edicoesDesktop.ContainsKey(doc.Chave));
                menu.AddItem("Propriedades (Alt+Enter)", 4);
                menu.SetItemDisabled(menu.GetItemIndex(4), doc is null);
            }
        }
        else
        {
            menu.AddItem("Editar caminho (Ctrl+L)", 10);
            menu.AddItem("Pesquisar arquivos (Ctrl+F)", 11);
            menu.AddItem(_modoVistaArquivos == "icones" ? "Exibir como lista" : "Exibir como ícones", 12);
            menu.AddItem("Atualizar (F5)", 13);
            if (_abertasEditor.Count > 0)
            {
                menu.AddSeparator();
                for (var i = 0; i < _abertasEditor.Count; i++)
                    menu.AddItem("Aba: " + RotuloAbaEditor(_abertasEditor[i]), 100 + i);
            }
            menu.AddSeparator();
            menu.AddItem("Propriedades da pasta (Alt+Enter)", 14);
        }
        menu.AddSeparator();
        menu.AddItem("Abrir terminal aqui", 30);
        menu.AddItem("Copiar caminho", 31);
        menu.AddItem(_sidebarManualOculta ? "Mostrar barra lateral" : "Ocultar barra lateral", 20);
    }

    void AoEscolherOpcaoArquivos(long id)
    {
        if (id >= 100 && id < 100 + _abertasEditor.Count)
        {
            _modoEditorArquivos = true;
            SelecionarAbaEditor((int)id - 100, focar: true);
            AtualizarModoArquivos();
            GuardarDesktop();
            return;
        }
        switch (id)
        {
            case 1: _modoEditorArquivos = false; AtualizarModoArquivos(); AtualizarVistaDiretorio(); FocarAreaArquivos(); break;
            case 2: SolicitarFecharAbaEditor(_indiceAbaEditor); break;
            case 3:
                if (DocumentoAtivo is { } doc)
                {
                    _edicoesDesktop.Remove(doc.Chave);
                    doc.EmConflito = false;
                    if (Mundo.Ler(doc.Maquina, doc.Caminho) is { } orig) { doc.ConteudoBase = orig; DefinirTextoEditor(orig, doc.Editor); }
                    AtualizarEstadoArquivoVisual();
                    AtualizarFaixaConflitoEditor();
                    AtualizarAbasEditor();
                    GuardarDesktop();
                }
                break;
            case 4:
                if (DocumentoAtivo is { } d) AbrirPropriedadesArquivo(d.Maquina, d.Caminho);
                break;
            case 10: AbrirEdicaoCaminhoArquivos(); break;
            case 11: AbrirBuscaArquivos(); break;
            case 12: AlternarModoVistaArquivos(); break;
            case 13: AtualizarVistaDiretorio(); break;
            case 14: AbrirPropriedadesArquivo(_maquinaArquivos, _diretorioArquivos); break;
            case 20: _sidebarManualOculta = !_sidebarManualOculta; AjustarLayoutArquivos(); break;
            case 30:
                var dirTerm = _modoEditorArquivos && DocumentoAtivo is { } da ? SistemaArquivos.DiretorioPai(da.Caminho) : _diretorioArquivos;
                AbrirTerminalNoDiretorio(_maquinaArquivos, dirTerm, _janArquivos);
                break;
            case 31:
                var camCopiar = _modoEditorArquivos && DocumentoAtivo is { } dc ? dc.Caminho : _diretorioArquivos;
                CopiarCaminhoCompartilhado(_maquinaArquivos, camCopiar, "Arquivos");
                MostrarFeedbackArquivo($"Caminho copiado: {camCopiar}");
                break;
        }
    }

    bool TratarTecladoArquivos(InputEventKey t, Janela? ativa)
    {
        if (ativa != _janArquivos || !_janArquivos.Visible) return false;

        if (t.Keycode == Key.Escape)
        {
            if (ModalArquivoVisivel) { FecharModalArquivo(); return true; }
            if (_editandoCaminhoArquivos) { FecharEdicaoCaminhoArquivos(); return true; }
            if (_pesquisaArquivosAtiva) { FecharBuscaArquivos(); return true; }
            return false;
        }
        if (ModalArquivoVisivel) return false;

        if (_modoEditorArquivos)
        {
            if (t.CtrlPressed && !t.AltPressed && t.Keycode == Key.S)
            {
                if (!_salvar.Disabled) Salvar();
                return true;
            }
            if (t.CtrlPressed && !t.AltPressed && !t.ShiftPressed && t.Keycode == Key.Y)
            {
                if (_editor.Editable) _editor.Redo();
                return true;
            }
            if (t.CtrlPressed && !t.AltPressed && !t.ShiftPressed && t.Keycode == Key.W && _abertasEditor.Count > 0)
            {
                SolicitarFecharAbaEditor(_indiceAbaEditor);
                return true;
            }
            if (t.CtrlPressed && !t.AltPressed && t.Keycode == Key.Pageup && _abertasEditor.Count > 1)
            {
                AlternarAbaEditor(-1);
                return true;
            }
            if (t.CtrlPressed && !t.AltPressed && t.Keycode == Key.Pagedown && _abertasEditor.Count > 1)
            {
                AlternarAbaEditor(1);
                return true;
            }
            if (t.CtrlPressed && !t.AltPressed && t.Keycode == Key.Tab && _abertasEditor.Count > 1)
            {
                AlternarAbaEditor(t.ShiftPressed ? -1 : 1);
                return true;
            }
            if (t.AltPressed && !t.CtrlPressed && t.Keycode is Key.Enter or Key.KpEnter && DocumentoAtivo is { } doc)
            {
                AbrirPropriedadesArquivo(doc.Maquina, doc.Caminho);
                return true;
            }
            return false;
        }

        // Modo Diretório
        if (t.CtrlPressed && !t.AltPressed && !t.ShiftPressed && t.Keycode == Key.L)
        {
            AbrirEdicaoCaminhoArquivos();
            return true;
        }
        if (t.CtrlPressed && !t.AltPressed && !t.ShiftPressed && t.Keycode == Key.F)
        {
            AbrirBuscaArquivos();
            return true;
        }
        if (t.AltPressed && !t.CtrlPressed && t.Keycode == Key.Left)
        {
            VoltarHistoricoArquivos();
            return true;
        }
        if (t.AltPressed && !t.CtrlPressed && t.Keycode == Key.Right)
        {
            AvancarHistoricoArquivos();
            return true;
        }
        if (t.AltPressed && !t.CtrlPressed && t.Keycode == Key.Up)
        {
            SubirDiretorioArquivos();
            return true;
        }
        if (t.Keycode == Key.F5 && !t.CtrlPressed && !t.AltPressed)
        {
            AtualizarVistaDiretorio();
            return true;
        }
        if (_campoCaminhoArquivos.HasFocus() || _campoBuscaArquivos.HasFocus())
            return false;

        if (t.Keycode == Key.F2 && !t.CtrlPressed && !t.AltPressed)
        {
            AbrirModalRenomearArquivo();
            return true;
        }
        if (t.Keycode == Key.Delete && !t.CtrlPressed && !t.AltPressed)
        {
            AbrirModalExcluirArquivo();
            return true;
        }
        if (t.AltPressed && !t.CtrlPressed && t.Keycode is Key.Enter or Key.KpEnter)
        {
            if (ItemSelecionadoArquivos() is { } item) AbrirPropriedadesArquivo(item.Maquina, item.Caminho);
            else AbrirPropriedadesArquivo(_maquinaArquivos, _diretorioArquivos);
            return true;
        }
        if (t.Keycode is Key.Enter or Key.KpEnter && !t.CtrlPressed && !t.AltPressed)
        {
            AbrirItemSelecionadoArquivos();
            return true;
        }
        if (t.CtrlPressed && !t.AltPressed && !t.ShiftPressed && t.Keycode == Key.C)
        {
            CopiarSelecaoArquivo();
            return true;
        }
        if (t.CtrlPressed && !t.AltPressed && !t.ShiftPressed && t.Keycode == Key.X)
        {
            RecortarSelecaoArquivo();
            return true;
        }
        if (t.CtrlPressed && !t.AltPressed && !t.ShiftPressed && t.Keycode == Key.V)
        {
            ColarArquivo();
            return true;
        }
        return false;
    }

    void RestaurarEstadoNavegacaoArquivos(EstadoEstacao e)
    {
        _historicosArquivos.Clear();
        _indicesHistoricoArquivos.Clear();
        _modoVistaArquivos = e.ModoArquivos is "icones" ? "icones" : "lista";
        if (e.HistoricoArquivos is { Count: > 0 } hist)
        {
            _historicosArquivos[_maquinaArquivos] = hist.ToList();
            _indicesHistoricoArquivos[_maquinaArquivos] = Math.Clamp(e.IndiceHistoricoArquivos, 0, hist.Count - 1);
        }
        _diretorioArquivos = e.DiretorioAtual is not null && SistemaArquivos.DiretorioExiste(Mundo, _maquinaArquivos, e.DiretorioAtual)
            ? e.DiretorioAtual
            : DiretorioInicialPadrao(_maquinaArquivos);
        _selecaoArquivos = null;
        _termoBuscaArquivos = "";
        _editandoCaminhoArquivos = false;
        _pesquisaArquivosAtiva = false;
        RestaurarDocumentosAbertos(e);
    }
}
