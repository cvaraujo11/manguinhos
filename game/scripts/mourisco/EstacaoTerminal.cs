using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using Godot;
using Manguinhos.Motor;

namespace Manguinhos.Jogo;

public partial class Estacao
{
    const int LimiteAbasTerminal = 6;
    const int LimiteBufferBlocos = 400;

    sealed record BlocoTerminal(TipoLinhaTerminal Tipo, string Texto);

    sealed class SessaoTerminal
    {
        public int Id { get; init; }
        public MaquinaId Maquina { get; set; }
        public string Diretorio { get; set; } = "/root";
        public string Rascunho { get; set; } = "";
        public int Cursor { get; set; }
        public int IndiceHistorico { get; set; } = -1;
        public string RascunhoAntesHistorico { get; set; } = "";
        public List<BlocoTerminal> Blocos { get; } = new();
        public bool RolandoNoFinal { get; set; } = true;
        public double PosicaoRolagem { get; set; }
        public HBoxContainer ContainerAba { get; set; } = null!;
        public Button BotaoAba { get; set; } = null!;
        public Button BotaoFecharAba { get; set; } = null!;
    }

    readonly List<SessaoTerminal> _abasTerminal = new();
    int _indiceAbaTerminal;
    int _proximoIdAba = 1;

    PanelContainer _telaTerminal = null!;
    PanelContainer _barraAbasTerminal = null!;
    HBoxContainer _listaAbasTerminal = null!;
    Button _botaoNovaAba = null!;
    MenuButton _sessoes = null!;
    Label _rotuloPrompt = null!;
    PanelContainer _barraSugestoes = null!;
    Label _rotuloSugestoes = null!;
    PanelContainer _barraBuscaReversa = null!;
    Label _rotuloBuscaReversa = null!;
    Button _botaoVoltarFinal = null!;
    HBoxContainer _linhaEntradaTerminal = null!;
    OptionButton _seletorMaquinaTerminal = null!;

    // Estado da pesquisa reversa (Ctrl+R)
    bool _buscaReversaAtiva;
    string _termoBuscaReversa = "";
    int _indiceBuscaReversa = -1;
    string? _resultadoBuscaReversa;
    string _linhaAntesBuscaReversa = "";
    int _cursorAntesBuscaReversa;
    bool _atualizandoRolagemTerminal;
    bool _executandoComandoTerminal;
    string _ultimoComandoTerminal = "";
    int _blocosAntesComando;

    SessaoTerminal? AbaAtual =>
        _indiceAbaTerminal >= 0 && _indiceAbaTerminal < _abasTerminal.Count ? _abasTerminal[_indiceAbaTerminal] : null;

    ImmutableList<string> HistoricoComandosEstacao =>
        Computadores.Estado(Mundo, Computador).HistoricoTerminal ?? ImmutableList<string>.Empty;

    void MontarTerminal(Container c)
    {
        c.AddThemeConstantOverride("separation", 0);
        _seletorMaquinaTerminal = SeletorDeMaquina(m =>
        {
            var aba = AbaAtual;
            _maquina = m;
            if (aba is not null)
            {
                aba.Maquina = m;
                aba.Diretorio = TerminalProdutividade.DiretorioInicial(m);
            }
            AtualizarIdentificacaoTerminal();
            AtualizarContextoEstacao();
            GuardarDesktop();
            _entrada.GrabFocus();
        });
        _janTerminal.IntegrarAlvo(_seletorMaquinaTerminal);
        // Indicador discreto para retornar ao final da saída
        _botaoVoltarFinal = new Button
        {
            Name = "BotaoVoltarFinalTerminal",
            Text = "↓",
            Visible = false,
            SizeFlagsHorizontal = Control.SizeFlags.ShrinkEnd,
            TooltipText = "Retornar ao final da saída (Shift+End)",
        };
        _botaoVoltarFinal.Pressed += VoltarAoFinalTerminal;


        // Barra de abas do terminal
        _barraAbasTerminal = new PanelContainer { Name = "BarraAbasTerminal" };
        var linhaAbas = new HBoxContainer();
        linhaAbas.AddThemeConstantOverride("separation", 4);
        _barraAbasTerminal.AddChild(linhaAbas);

        var scrollAbas = new ScrollContainer
        {
            SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
            VerticalScrollMode = ScrollContainer.ScrollMode.Disabled, FollowFocus = true,
            HorizontalScrollMode = ScrollContainer.ScrollMode.ShowNever,
            CustomMinimumSize = new Vector2(0, 30),
        };
        _listaAbasTerminal = new HBoxContainer { Name = "ListaAbasTerminal" };
        _listaAbasTerminal.AddThemeConstantOverride("separation", 4);
        scrollAbas.AddChild(_listaAbasTerminal);
        linhaAbas.AddChild(scrollAbas);

        _botaoNovaAba = new Button
        {
            Name = "NovaAbaTerminal",
            Text = "+",
            TooltipText = "Nova aba (Ctrl+Shift+T)",
            CustomMinimumSize = new Vector2(30, 28),
        };
        _botaoNovaAba.Pressed += () => NovaAbaTerminal();
        _sessoes = new MenuButton { Name = "Sessoes", TooltipText = "Alternar ou fechar sessão" };
        _sessoes.AboutToPopup += () =>
        {
            var menu = _sessoes.GetPopup();
            menu.Clear();
            for (int i = 0; i < _abasTerminal.Count; i++) menu.AddItem(_abasTerminal[i].BotaoAba.Text, i);
            menu.AddSeparator();
            menu.AddItem("Fechar aba", LimiteAbasTerminal);
        };
        _sessoes.GetPopup().IdPressed += id =>
        {
            if (id == LimiteAbasTerminal) FecharAbaTerminal(_indiceAbaTerminal);
            else SelecionarAbaTerminal((int)id);
        };
        foreach (var botao in new Button[] { _botaoNovaAba, _sessoes, _botaoVoltarFinal })
        {
            botao.CustomMinimumSize = new Vector2(26, 26);
            botao.AddThemeFontSizeOverride("font_size", 13);
            botao.AddThemeStyleboxOverride("normal", TemaMourisco.Caixa(Colors.Transparent, 6, 4, 2));
            _janTerminal.Acoes.AddChild(botao);
        }
        _janTerminal.Resized += AjustarAbasTerminal;
        c.AddChild(_barraAbasTerminal);

        // Área principal da tela do terminal
        _telaTerminal = new PanelContainer { SizeFlagsVertical = Control.SizeFlags.ExpandFill, CustomMinimumSize = new Vector2(0, 96) };
        c.AddChild(_telaTerminal);
        var colunaTela = new VBoxContainer();
        colunaTela.AddThemeConstantOverride("separation", 4);
        _telaTerminal.AddChild(colunaTela);

        _saida = new RichTextLabel
        {
            Name = "SaidaTerminal",
            ScrollFollowing = true,
            SelectionEnabled = true,
            ClipContents = true,
            BbcodeEnabled = false,
            AutowrapMode = TextServer.AutowrapMode.WordSmart,
            SizeFlagsVertical = Control.SizeFlags.ExpandFill,
            FocusMode = Control.FocusModeEnum.Click,
            CustomMinimumSize = new Vector2(0, 44),
        };
        _saida.AddThemeFontOverride("normal_font", TemaMourisco.Mono);
        _saida.AddThemeFontOverride("bold_font", TemaMourisco.MonoForte);
        _saida.AddThemeFontSizeOverride("normal_font_size", 15);
        _saida.AddThemeFontSizeOverride("bold_font_size", 15);
        _saida.GuiInput += AoClicarSaidaTerminal;
        var vbar = _saida.GetVScrollBar();
        vbar.ValueChanged += _ => AoRolarSaidaTerminal();
        colunaTela.AddChild(_saida);


        // Faixa de sugestões do autocompletar (Tab)
        _barraSugestoes = new PanelContainer { Name = "BarraSugestoesTerminal", Visible = false };
        _rotuloSugestoes = new Label
        {
            AutowrapMode = TextServer.AutowrapMode.WordSmart,
        };
        _rotuloSugestoes.AddThemeFontOverride("font", TemaMourisco.Mono);
        _rotuloSugestoes.AddThemeFontSizeOverride("font_size", 13);
        _barraSugestoes.AddChild(_rotuloSugestoes);
        colunaTela.AddChild(_barraSugestoes);

        // Faixa de busca reversa (Ctrl+R)
        _barraBuscaReversa = new PanelContainer { Name = "BarraBuscaReversaTerminal", Visible = false };
        _rotuloBuscaReversa = new Label
        {
            AutowrapMode = TextServer.AutowrapMode.WordSmart,
        };
        _rotuloBuscaReversa.AddThemeFontOverride("font", TemaMourisco.Mono);
        _rotuloBuscaReversa.AddThemeFontSizeOverride("font_size", 13);
        _barraBuscaReversa.AddChild(_rotuloBuscaReversa);
        colunaTela.AddChild(_barraBuscaReversa);

        // Linha de entrada com prompt claro + campo
        _linhaEntradaTerminal = new HBoxContainer();
        _linhaEntradaTerminal.AddThemeConstantOverride("separation", 6);
        _rotuloPrompt = new Label
        {
            Name = "PromptTerminal",
            VerticalAlignment = VerticalAlignment.Center,
        };
        _rotuloPrompt.AddThemeFontOverride("font", TemaMourisco.Mono);
        _rotuloPrompt.AddThemeFontSizeOverride("font_size", 15);
        _linhaEntradaTerminal.AddChild(_rotuloPrompt);

        _entrada = new LineEdit
        {
            Name = "EntradaTerminal",
            TooltipText = "Tab completa · Ctrl+R pesquisa o histórico",
            SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
            ContextMenuEnabled = false,
        };
        _entrada.AddThemeFontOverride("font", TemaMourisco.MonoForte);
        _rotuloPrompt.ClipText = true;
        _rotuloPrompt.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;
        _linhaEntradaTerminal.Resized += AjustarPrompt;
        _entrada.AddThemeFontSizeOverride("font_size", 15);
        _entrada.TextSubmitted += Executar;
        _entrada.TextChanged += AoAlterarTextoTerminal;
        _entrada.GuiInput += AoClicarEntradaTerminal;
        _linhaEntradaTerminal.AddChild(_entrada);
        colunaTela.AddChild(_linhaEntradaTerminal);

        AplicarTemaTerminal(_cores);
        GarantirAbaInicialTerminal();
    }

    void AplicarTemaTerminal(TemaMourisco cores)
    {
        if (_telaTerminal is null) return;
        var pt = cores.CoresTerminal;
        _telaTerminal.AddThemeStyleboxOverride("panel", TemaMourisco.Caixa(pt.Fundo, 6, 12, 12));
        _barraAbasTerminal.AddThemeStyleboxOverride("panel", TemaMourisco.Caixa(cores.FundoLateral, 0));
        var boxInfo = TemaMourisco.Caixa(new Color(1, 1, 1, .08f), 4, 8, 4);
        _barraSugestoes.AddThemeStyleboxOverride("panel", boxInfo);
        _rotuloSugestoes.AddThemeColorOverride("font_color", pt.Texto);
        _barraBuscaReversa.AddThemeStyleboxOverride("panel", boxInfo);
        _rotuloBuscaReversa.AddThemeColorOverride("font_color", pt.Prompt);

        _saida.AddThemeColorOverride("default_color", pt.Texto);
        _saida.AddThemeColorOverride("selection_color", cores.Destaque with { A = 0.42f });

        _entrada.AddThemeColorOverride("font_color", pt.Comando);
        _entrada.AddThemeColorOverride("caret_color", pt.Prompt);
        _entrada.AddThemeColorOverride("font_placeholder_color", pt.Apagado);
        _entrada.AddThemeColorOverride("selection_color", cores.Destaque with { A = 0.42f });
        _entrada.AddThemeStyleboxOverride("normal", TemaMourisco.Caixa(Colors.Transparent, 0, 4, 4));
        var foco = new StyleBoxFlat { DrawCenter = false, BorderColor = cores.Foco, BorderWidthBottom = 2 };
        _entrada.AddThemeStyleboxOverride("focus", foco);

        AtualizarIdentificacaoTerminal();
        AtualizarEstiloAbasTerminal();
        RedesenharSaidaAbaAtual();
    }

    void AjustarPrompt()
    {
        var largura = _rotuloPrompt.GetThemeFont("font").GetStringSize(_rotuloPrompt.Text,
            fontSize: _rotuloPrompt.GetThemeFontSize("font_size")).X;
        _rotuloPrompt.CustomMinimumSize = new Vector2(Mathf.Min(largura + 2, _linhaEntradaTerminal.Size.X * .6f), 0);
    }

    void AjustarAbasTerminal()
    {
        var varias = _abasTerminal.Count > 1;
        var compacta = _janTerminal.Compacta(30) || _janTerminal.Size.X < 24 + _abasTerminal.Count * 172;
        _barraAbasTerminal.Visible = varias && !compacta;
        _sessoes.Visible = varias && compacta;
        _sessoes.Text = $"{_indiceAbaTerminal + 1}▾";
    }

    void AjustarFonteTerminal()
    {
        if (_saida is null || _entrada is null) return;
        var tam = Opcoes.Atual.FonteTerminal;
        _saida.AddThemeFontSizeOverride("normal_font_size", tam);
        _saida.AddThemeFontSizeOverride("bold_font_size", tam);
        _entrada.AddThemeFontSizeOverride("font_size", tam);
        _rotuloPrompt.AddThemeFontSizeOverride("font_size", tam);
        AjustarPrompt();
        _rotuloSugestoes?.AddThemeFontSizeOverride("font_size", Math.Max(11, tam - 2));
        _rotuloBuscaReversa?.AddThemeFontSizeOverride("font_size", Math.Max(11, tam - 2));
    }

    void GarantirAbaInicialTerminal()
    {
        if (_abasTerminal.Count > 0) return;
        CriarAbaTerminal(_maquina, selecionar: true);
    }

    void ReiniciarAbasTerminalParaEstacao()
    {
        LimparSugestoesEBusca();
        foreach (var aba in _abasTerminal)
        {
            if (IsInstanceValid(aba.ContainerAba)) aba.ContainerAba.QueueFree();
        }
        _abasTerminal.Clear();
        _indiceAbaTerminal = -1;
        var abaInicial = CriarAbaTerminal(_maquina, selecionar: true);
        foreach (var h in HistoricoDestaEstacao())
        {
            var prompt = TerminalProdutividade.Prompt(Mundo, Computador, h.Maquina, TerminalProdutividade.DiretorioInicial(h.Maquina));
            AdicionarBlocoAba(abaInicial, TipoLinhaTerminal.Prompt, prompt);
            AdicionarBlocoAba(abaInicial, TipoLinhaTerminal.Comando, h.Entrada);
            if (h.Saida.Length > 0)
                AdicionarBlocoAba(abaInicial, TerminalProdutividade.ClassificarSaida(h.Saida, true, h.Entrada), h.Saida);
        }
        AdicionarBlocoAba(abaInicial, TipoLinhaTerminal.Sistema,
            $"{Homelab.DaMaquina(Computador).Nome} · {Computadores.Perfil(Computador).Instituicao}\n{Narrativa.Sistema} pronto. Digite help para ver os comandos.");
        RedesenharSaidaAbaAtual();
        AtualizarIdentificacaoTerminal();
    }

    SessaoTerminal CriarAbaTerminal(MaquinaId maquina, bool selecionar)
    {
        var aba = new SessaoTerminal
        {
            Id = _proximoIdAba++,
            Maquina = maquina,
            Diretorio = TerminalProdutividade.DiretorioInicial(maquina),
        };
        var box = new HBoxContainer { Name = $"AbaTerminal-{aba.Id}" };
        box.AddThemeConstantOverride("separation", 2);
        var btn = new Button
        {
            Name = $"BotaoAba-{aba.Id}",
            CustomMinimumSize = new Vector2(136, 26),
            ClipText = true,
            TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis,
        };
        btn.Pressed += () =>
        {
            var idx = _abasTerminal.IndexOf(aba);
            if (idx >= 0) SelecionarAbaTerminal(idx);
        };
        var fechar = new Button
        {
            Name = $"FecharAba-{aba.Id}",
            Text = "×",
            TooltipText = "Fechar aba (Ctrl+Shift+W)",
            CustomMinimumSize = new Vector2(24, 26),
        };
        fechar.Pressed += () =>
        {
            var idx = _abasTerminal.IndexOf(aba);
            if (idx >= 0) FecharAbaTerminal(idx);
        };
        btn.AddThemeFontSizeOverride("font_size", 13);
        fechar.AddThemeFontSizeOverride("font_size", 13);
        box.AddChild(btn);
        box.AddChild(fechar);
        aba.ContainerAba = box;
        aba.BotaoAba = btn;
        aba.BotaoFecharAba = fechar;
        _listaAbasTerminal.AddChild(box);
        _abasTerminal.Add(aba);
        _botaoNovaAba.Disabled = _abasTerminal.Count >= LimiteAbasTerminal;
        if (selecionar) SelecionarAbaTerminal(_abasTerminal.Count - 1);
        else AtualizarEstiloAbasTerminal();
        return aba;
    }

    public void NovaAbaTerminal(MaquinaId? maquina = null)
    {
        if (_abasTerminal.Count >= LimiteAbasTerminal)
        {
            MostrarSugestoesTexto($"Limite de {LimiteAbasTerminal} abas atingido. Feche uma aba para abrir outra.");
            return;
        }
        SalvarRascunhoAbaAtual();
        var alvo = maquina ?? AbaAtual?.Maquina ?? _maquina;
        var nova = CriarAbaTerminal(alvo, selecionar: true);
        AdicionarBlocoAba(nova, TipoLinhaTerminal.Sistema,
            $"Nova sessão em {TerminalProdutividade.HostMaquina(alvo)} ({TerminalProdutividade.UsuarioSessao(Mundo, Computador, alvo)}).");
        RedesenharSaidaAbaAtual();
        _entrada.GrabFocus();
    }

    void SelecionarAbaTerminal(int indice)
    {
        if (indice < 0 || indice >= _abasTerminal.Count) return;
        if (_indiceAbaTerminal == indice && AbaAtual is not null)
        {
            AtualizarEstiloAbasTerminal();
            AtualizarIdentificacaoTerminal();
            return;
        }
        LimparSugestoesEBusca();
        SalvarRascunhoAbaAtual();
        _indiceAbaTerminal = indice;
        var aba = _abasTerminal[indice];
        _maquina = aba.Maquina;
        if (_seletorMaquinaTerminal is not null)
        {
            var itemIdx = _seletorMaquinaTerminal.GetItemIndex((int)_maquina);
            if (itemIdx >= 0) _seletorMaquinaTerminal.Select(itemIdx);
        }
        _entrada.Text = aba.Rascunho;
        _entrada.CaretColumn = Math.Clamp(aba.Cursor, 0, aba.Rascunho.Length);
        RedesenharSaidaAbaAtual();
        AtualizarIdentificacaoTerminal();
        AtualizarEstiloAbasTerminal();
        AtualizarContextoEstacao();
        // A restauração devolve o foco após definir a geometria e a janela ativa.
        if (!_restaurandoDesktop && Aberta && _entrada.IsVisibleInTree()) _entrada.GrabFocus();
    }

    void AlternarAbaTerminal(int delta)
    {
        if (_abasTerminal.Count <= 1) return;
        var novo = ((_indiceAbaTerminal + delta) % _abasTerminal.Count + _abasTerminal.Count) % _abasTerminal.Count;
        SelecionarAbaTerminal(novo);
    }

    void FecharAbaTerminal(int indice)
    {
        if (indice < 0 || indice >= _abasTerminal.Count) return;
        if (_abasTerminal.Count == 1)
        {
            // Fechar a última aba encerra a janela do terminal (ciclo de vida M5.2.2).
            LimparSugestoesEBusca();
            _janTerminal.Fechar();
            return;
        }
        var aba = _abasTerminal[indice];
        _abasTerminal.RemoveAt(indice);
        if (IsInstanceValid(aba.ContainerAba)) aba.ContainerAba.QueueFree();
        _botaoNovaAba.Disabled = _abasTerminal.Count >= LimiteAbasTerminal;
        var novoIndice = Math.Clamp(indice == _indiceAbaTerminal ? indice : (_indiceAbaTerminal > indice ? _indiceAbaTerminal - 1 : _indiceAbaTerminal), 0, _abasTerminal.Count - 1);
        _indiceAbaTerminal = -1;
        SelecionarAbaTerminal(novoIndice);
    }

    void SalvarRascunhoAbaAtual()
    {
        var aba = AbaAtual;
        if (aba is null || _entrada is null) return;
        aba.Rascunho = _entrada.Text;
        aba.Cursor = _entrada.CaretColumn;
        if (_saida is not null && !_saida.ScrollFollowing)
            aba.PosicaoRolagem = _saida.GetVScrollBar().Value;
    }

    void AtualizarEstiloAbasTerminal()
    {
        if (_listaAbasTerminal is null) return;
        AjustarAbasTerminal();
        for (var i = 0; i < _abasTerminal.Count; i++)
        {
            var aba = _abasTerminal[i];
            var ativa = i == _indiceAbaTerminal;
            var host = TerminalProdutividade.HostMaquina(aba.Maquina);
            var home = TerminalProdutividade.DiretorioInicial(aba.Maquina);
            var dir = TerminalProdutividade.FormatarDiretorio(aba.Diretorio, home);
            var user = TerminalProdutividade.UsuarioSessao(Mundo, Computador, aba.Maquina);
            var remoto = TerminalProdutividade.EhRemota(Computador, aba.Maquina);
            aba.BotaoAba.Text = (remoto ? "Remoto · " : "") + host;
            aba.BotaoAba.TooltipText = $"{user}@{host}:{dir}" + (remoto ? " (máquina remota)" : " (máquina local)");
            aba.BotaoAba.AddThemeStyleboxOverride("normal", _cores.Aba(ativa));
            aba.BotaoAba.AddThemeColorOverride("font_color", ativa ? _cores.Texto : _cores.TextoApagado);
        }
    }

    void AtualizarIdentificacaoTerminal()
    {
        if (_rotuloPrompt is null) return;
        var aba = AbaAtual;
        var alvo = aba?.Maquina ?? _maquina;
        var dir = aba?.Diretorio ?? TerminalProdutividade.DiretorioInicial(alvo);
        var remoto = TerminalProdutividade.EhRemota(Computador, alvo);
        var pt = _cores.CoresTerminal;
        _rotuloPrompt.Text = TerminalProdutividade.Prompt(Mundo, Computador, alvo, dir);
        _rotuloPrompt.AddThemeColorOverride("font_color", remoto ? pt.Alerta : pt.Prompt);
        _rotuloPrompt.TooltipText = _rotuloPrompt.Text;
        AjustarPrompt();
        AtualizarPilula(_seletorMaquinaTerminal, alvo);
        AtualizarEstiloAbasTerminal();
    }

    void AdicionarBlocoAba(SessaoTerminal aba, TipoLinhaTerminal tipo, string texto)
    {
        aba.Blocos.Add(new BlocoTerminal(tipo, texto));
        if (aba.Blocos.Count > LimiteBufferBlocos)
            aba.Blocos.RemoveRange(0, aba.Blocos.Count - LimiteBufferBlocos);
    }

    void EscreverBloco(TipoLinhaTerminal tipo, string texto, bool apenasRender = false)
    {
        var aba = AbaAtual;
        if (aba is not null && !apenasRender) AdicionarBlocoAba(aba, tipo, texto);
        if (_saida is null) return;
        var pt = _cores.CoresTerminal;
        switch (tipo)
        {
            case TipoLinhaTerminal.Prompt:
                _saida.PushColor(pt.Prompt);
                _saida.AddText(texto + " ");
                _saida.Pop();
                break;
            case TipoLinhaTerminal.Comando:
                _saida.PushBold();
                _saida.PushColor(pt.Comando);
                _saida.AddText(texto);
                _saida.Pop();
                _saida.Pop();
                _saida.Newline();
                break;
            case TipoLinhaTerminal.Sucesso:
                _saida.PushColor(pt.Sucesso);
                _saida.AddText("[OK] " + texto);
                _saida.Pop();
                _saida.Newline();
                break;
            case TipoLinhaTerminal.Aviso:
                _saida.PushColor(pt.Alerta);
                _saida.AddText("[AVISO] " + texto);
                _saida.Pop();
                _saida.Newline();
                break;
            case TipoLinhaTerminal.Erro:
                _saida.PushColor(pt.Erro);
                _saida.AddText("[ERRO] " + texto);
                _saida.Pop();
                _saida.Newline();
                break;
            case TipoLinhaTerminal.Sistema:
                _saida.PushColor(pt.Apagado);
                _saida.AddText(texto);
                _saida.Pop();
                _saida.Newline();
                break;
            default:
                _saida.PushColor(pt.Texto);
                _saida.AddText(texto);
                _saida.Pop();
                _saida.Newline();
                break;
        }
    }

    void Escrever(string texto, Color? cor = null)
    {
        var tipo = TipoLinhaTerminal.Saida;
        if (cor == TemaMourisco.PromptTerminal) tipo = TipoLinhaTerminal.Prompt;
        else if (cor == TemaMourisco.ErroTerminal) tipo = TipoLinhaTerminal.Erro;
        else if (cor == TemaMourisco.AlertaTerminal) tipo = TipoLinhaTerminal.Aviso;
        else if (cor == TemaMourisco.ApagadoTerminal) tipo = TipoLinhaTerminal.Sistema;
        EscreverBloco(tipo, texto);
    }

    void RedesenharSaidaAbaAtual()
    {
        if (_saida is null) return;
        _atualizandoRolagemTerminal = true;
        try
        {
            _saida.Clear();
            var aba = AbaAtual;
            if (aba is not null)
            {
                foreach (var b in aba.Blocos) EscreverBloco(b.Tipo, b.Texto, apenasRender: true);
                _saida.ScrollFollowing = false;
                _saida.ScrollFollowing = aba.RolandoNoFinal;
                if (!aba.RolandoNoFinal) _saida.GetVScrollBar().Value = aba.PosicaoRolagem;
                _botaoVoltarFinal.Visible = !aba.RolandoNoFinal;
            }
        }
        finally { _atualizandoRolagemTerminal = false; }
    }

    void Executar(string texto)
    {
        LimparSugestoesEBusca();
        var aba = AbaAtual;
        var limpo = texto.Trim();
        _entrada.Clear();
        if (aba is not null)
        {
            aba.Rascunho = "";
            aba.Cursor = 0;
            aba.IndiceHistorico = -1;
            aba.RascunhoAntesHistorico = "";
        }
        VoltarAoFinalTerminal();

        if (limpo == "clear")
        {
            LimparTelaTerminal();
            return;
        }

        // Registrar comando no histórico persistido por computador.
        if (limpo.Length > 0) RegistrarComandoHistorico(limpo);

        var alvo = aba?.Maquina ?? _maquina;
        var dir = aba?.Diretorio ?? TerminalProdutividade.DiretorioInicial(alvo);
        var prompt = TerminalProdutividade.Prompt(Mundo, Computador, alvo, dir);
        EscreverBloco(TipoLinhaTerminal.Prompt, prompt);
        EscreverBloco(TipoLinhaTerminal.Comando, texto);

        if (limpo.Length == 0) return;

        // Suporte a cd / pwd coerente com o diretório da aba atual.
        if (limpo == "cd" || limpo.StartsWith("cd ", StringComparison.Ordinal))
        {
            var dest = limpo.Length > 2 ? limpo[2..].Trim() : "";
            var novoDir = TerminalProdutividade.ResolverDiretorio(Mundo, Computador, alvo, dir, dest);
            if (novoDir is not null && aba is not null)
            {
                aba.Diretorio = novoDir;
                AtualizarIdentificacaoTerminal();
            }
            else
            {
                EscreverBloco(TipoLinhaTerminal.Erro, $"cd: {(dest.Length == 0 ? "~" : dest)}: diretório inexistente ou inacessível");
            }
            return;
        }
        if (limpo == "pwd" && aba is not null)
        {
            EscreverBloco(TipoLinhaTerminal.Saida, aba.Diretorio);
            return;
        }

        _executandoComandoTerminal = true;
        _ultimoComandoTerminal = limpo;
        _blocosAntesComando = aba?.Blocos.Count ?? 0;
        try { Aplicar(new Acao.Comando(alvo, texto), null); }
        finally { _executandoComandoTerminal = false; }
    }

    void RegistrarComandoHistorico(string comando)
    {
        if (!Computadores.Presencial(Mundo, Computador)) return;
        var e = Computadores.Estado(Mundo, Computador);
        var novoHist = TerminalProdutividade.RegistrarComando(e.HistoricoTerminal, comando);
        if (e.HistoricoTerminal is not null && novoHist.SequenceEqual(e.HistoricoTerminal)) return;
        var novoEstado = e with { HistoricoTerminal = novoHist };
        Partida.Atual.Aplicar(new Acao.GuardarEstacao(Computador, novoEstado));
    }

    void LimparTelaTerminal()
    {
        var aba = AbaAtual;
        aba?.Blocos.Clear();
        _saida.Clear();
        if (aba is not null)
        {
            aba.RolandoNoFinal = true;
            aba.PosicaoRolagem = 0;
        }
        _saida.ScrollFollowing = true;
        _botaoVoltarFinal.Visible = false;
    }

    void AoRolarSaidaTerminal()
    {
        if (_atualizandoRolagemTerminal || _saida is null) return;
        var vbar = _saida.GetVScrollBar();
        var max = Math.Max(0, vbar.MaxValue - vbar.Page);
        if (max <= 2) return;
        var noFinal = vbar.Value >= max - 8;
        var aba = AbaAtual;
        if (aba is not null)
        {
            aba.RolandoNoFinal = noFinal;
            aba.PosicaoRolagem = vbar.Value;
        }
        _saida.ScrollFollowing = noFinal;
        _botaoVoltarFinal.Visible = !noFinal;
    }

    void VoltarAoFinalTerminal()
    {
        var aba = AbaAtual;
        if (aba is not null) aba.RolandoNoFinal = true;
        _atualizandoRolagemTerminal = true;
        try
        {
            _saida.ScrollFollowing = true;
            var vbar = _saida.GetVScrollBar();
            vbar.Value = vbar.MaxValue;
            _botaoVoltarFinal.Visible = false;
        }
        finally { _atualizandoRolagemTerminal = false; }
    }

    void RolarTerminalPagina(double direcao, bool pequeno = false)
    {
        var vbar = _saida.GetVScrollBar();
        var max = Math.Max(0, vbar.MaxValue - vbar.Page);
        if (max <= 2) return;
        var passo = Math.Max(120, vbar.Page * (pequeno ? 0.5 : 0.9));
        var novo = Math.Clamp(vbar.Value + direcao * passo, 0, max);
        var noFinal = novo >= max - 8;
        _saida.ScrollFollowing = noFinal;
        var aba = AbaAtual;
        if (aba is not null)
        {
            aba.RolandoNoFinal = noFinal;
            aba.PosicaoRolagem = novo;
        }
        _atualizandoRolagemTerminal = true;
        try
        {
            _saida.ScrollFollowing = noFinal;
            vbar.Value = novo;
            _botaoVoltarFinal.Visible = !noFinal;
        }
        finally { _atualizandoRolagemTerminal = false; }

    }

    // ---------- Histórico (Up/Down) ----------

    void NavegarHistoricoTerminal(int direcao)
    {
        var aba = AbaAtual;
        if (aba is null) return;
        var hist = HistoricoComandosEstacao;
        if (hist.Count == 0) return;

        if (direcao < 0) // Seta Cima: mais antigo
        {
            if (aba.IndiceHistorico == -1)
            {
                aba.RascunhoAntesHistorico = _entrada.Text;
                aba.IndiceHistorico = hist.Count - 1;
            }
            else if (aba.IndiceHistorico > 0)
            {
                aba.IndiceHistorico--;
            }
            _entrada.Text = hist[aba.IndiceHistorico];
            _entrada.CaretColumn = _entrada.Text.Length;
        }
        else // Seta Baixo: mais recente / rascunho
        {
            if (aba.IndiceHistorico == -1) return;
            if (aba.IndiceHistorico < hist.Count - 1)
            {
                aba.IndiceHistorico++;
                _entrada.Text = hist[aba.IndiceHistorico];
            }
            else
            {
                aba.IndiceHistorico = -1;
                _entrada.Text = aba.RascunhoAntesHistorico;
            }
            _entrada.CaretColumn = _entrada.Text.Length;
        }
    }

    // ---------- Autocompletar (Tab) ----------

    void AutocompletarTerminal()
    {
        var aba = AbaAtual;
        var alvo = aba?.Maquina ?? _maquina;
        var dir = aba?.Diretorio ?? TerminalProdutividade.DiretorioInicial(alvo);
        var sug = TerminalProdutividade.Autocompletar(Mundo, Computador, alvo, dir, _entrada.Text, _entrada.CaretColumn);
        if (sug.Bloqueado)
        {
            MostrarSugestoesTexto("Sem acesso a esta máquina para listar caminhos.");
            return;
        }
        if (sug.Opcoes.Length == 0)
        {
            EsconderSugestoes();
            return;
        }
        _entrada.Text = sug.LinhaCompleta;
        _entrada.CaretColumn = sug.NovoCursor;
        if (sug.Unica)
        {
            EsconderSugestoes();
        }
        else
        {
            MostrarSugestoesTexto("Sugestões: " + string.Join("   ", sug.Opcoes));
        }
    }

    void MostrarSugestoesTexto(string texto)
    {
        _rotuloSugestoes.Text = texto;
        _barraSugestoes.Visible = true;
    }

    void EsconderSugestoes() => _barraSugestoes.Visible = false;

    // ---------- Pesquisa Reversa (Ctrl+R) ----------

    void IniciarOuAvancarBuscaReversa()
    {
        var hist = HistoricoComandosEstacao;
        if (!_buscaReversaAtiva)
        {
            _buscaReversaAtiva = true;
            _linhaAntesBuscaReversa = _entrada.Text;
            _cursorAntesBuscaReversa = _entrada.CaretColumn;
            _termoBuscaReversa = "";
            _indiceBuscaReversa = hist.Count - 1;
            EsconderSugestoes();
            AtualizarBuscaReversa(hist.Count - 1);
        }
        else
        {
            var proximoInicio = _indiceBuscaReversa > 0 ? _indiceBuscaReversa - 1 : -1;
            AtualizarBuscaReversa(proximoInicio);
        }
    }

    void AtualizarBuscaReversa(int partirDe)
    {
        var hist = HistoricoComandosEstacao;
        var (idx, cmd) = TerminalProdutividade.PesquisarReverso(hist, _termoBuscaReversa, partirDe);
        if (idx >= 0 && cmd is not null)
        {
            _indiceBuscaReversa = idx;
            _resultadoBuscaReversa = cmd;
            _rotuloBuscaReversa.Text = $"(busca reversa) `{_termoBuscaReversa}`: {cmd}   [Enter executar · Tab/→ editar · Esc/Ctrl+G cancelar]";
            _rotuloBuscaReversa.AddThemeColorOverride("font_color", _cores.CoresTerminal.Prompt);
        }
        else
        {
            _resultadoBuscaReversa = null;
            _rotuloBuscaReversa.Text = $"(busca reversa falhou) `{_termoBuscaReversa}`: nenhuma correspondência   [Esc/Ctrl+G cancelar]";
            _rotuloBuscaReversa.AddThemeColorOverride("font_color", _cores.CoresTerminal.Erro);
        }
        _barraBuscaReversa.Visible = true;
    }

    void AceitarBuscaReversa(bool executar)
    {
        var escolhido = _resultadoBuscaReversa;
        LimparSugestoesEBusca();
        if (escolhido is not null)
        {
            _entrada.Text = escolhido;
            _entrada.CaretColumn = escolhido.Length;
            if (executar) Executar(escolhido);
        }
        else if (!executar)
        {
            _entrada.Text = _linhaAntesBuscaReversa;
            _entrada.CaretColumn = _cursorAntesBuscaReversa;
        }
    }

    void CancelarBuscaReversa()
    {
        _entrada.Text = _linhaAntesBuscaReversa;
        _entrada.CaretColumn = _cursorAntesBuscaReversa;
        LimparSugestoesEBusca();
    }

    void LimparSugestoesEBusca()
    {
        _buscaReversaAtiva = false;
        _termoBuscaReversa = "";
        _resultadoBuscaReversa = null;
        _indiceBuscaReversa = -1;
        if (_barraBuscaReversa is not null) _barraBuscaReversa.Visible = false;
        if (_barraSugestoes is not null) _barraSugestoes.Visible = false;
    }

    // ---------- Copiar / Colar / Menu de contexto ----------

    public string CopiarSelecaoTerminal()
    {
        var texto = _saida.GetSelectedText();
        if (string.IsNullOrEmpty(texto) && _entrada.HasSelection())
            texto = _entrada.GetSelectedText();
        if (!string.IsNullOrEmpty(texto)) CopiarTextoCompartilhado(texto, "Terminal");
        return texto ?? "";
    }

    public void ColarNoTerminal()
    {
        var bruto = ObterTextoClipboardCompartilhado();
        if (string.IsNullOrEmpty(bruto)) return;
        var limpo = SanitizarColagem(bruto);
        _entrada.InsertTextAtCaret(limpo);
        _entrada.GrabFocus();
    }

    static string SanitizarColagem(string texto) =>
        texto.Replace("\r\n", " ").Replace('\n', ' ').Replace('\r', ' ').Replace('\t', ' ');

    void AoClicarSaidaTerminal(InputEvent evento)
    {
        if (evento is InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Right })
        {
            AbrirMenuContextoTerminal(_raiz.GetGlobalMousePosition());
            GetViewport().SetInputAsHandled();
        }
    }

    void AoClicarEntradaTerminal(InputEvent evento)
    {
        if (evento is InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Right })
        {
            AbrirMenuContextoTerminal(_raiz.GetGlobalMousePosition());
            GetViewport().SetInputAsHandled();
        }
    }

    void AbrirMenuContextoTerminal(Vector2 ponteiro)
    {
        var selecao = _saida.GetSelectedText();
        if (string.IsNullOrEmpty(selecao) && _entrada.HasSelection()) selecao = _entrada.GetSelectedText();
        var temSelecao = !string.IsNullOrEmpty(selecao);
        var temClipboard = !string.IsNullOrEmpty(ObterTextoClipboardCompartilhado());
        var aba = AbaAtual;
        var dirAtual = aba?.Diretorio ?? TerminalProdutividade.DiretorioInicial(_maquina);
        var ultimoEvento = HistoricoDestaEstacao().LastOrDefault(e => e.Maquina == _maquina);
        var textoDiag = temSelecao ? selecao : ultimoEvento?.Saida ?? "";
        var cmdDiag = temSelecao ? _ultimoComandoTerminal : ultimoEvento?.Entrada;
        var itens = new System.Collections.Generic.List<ItemMenuContexto>
        {
            new("Copiar", () => CopiarSelecaoTerminal(), temSelecao),
            new("Colar", ColarNoTerminal, temClipboard),
            new(""),
            new("Abrir pasta em Arquivos", () => AbrirArquivosDoTerminal()),
            new("Copiar caminho atual", () => CopiarCaminhoCompartilhado(_maquina, dirAtual, "Terminal")),
            new("Compartilhar com a Cobra", () => AbrirModalCompartilharCobra(new ContextoDiagnostico(
                "Terminal", _maquina, cmdDiag, textoDiag, Partida.Atual.Dia.Rotina.ChamadoFixado, ValidadeDiagnosticoAtual()), _janTerminal),
                !string.IsNullOrWhiteSpace(textoDiag)),
            new(""),
            new("Limpar tela (Ctrl+L)", LimparTelaTerminal),
            new("Nova aba (Ctrl+Shift+T)", () => NovaAbaTerminal(), _abasTerminal.Count < LimiteAbasTerminal),
        };
        AbrirMenuContextoDesktop(itens, ponteiro, _entrada);
    }

    void AoAlterarTextoTerminal(string _)
    {
        if (!_buscaReversaAtiva) EsconderSugestoes();
        var aba = AbaAtual;
        if (aba is not null)
        {
            aba.Rascunho = _entrada.Text;
            aba.Cursor = _entrada.CaretColumn;
        }
    }

    // ---------- Atalhos de teclado contextuais ----------

    bool TratarTecladoTerminal(InputEventKey t, Janela? ativa)
    {
        if (ativa != _janTerminal || !_janTerminal.Visible) return false;
        var focoEntrada = _entrada.HasFocus();
        var focoSaida = _saida.HasFocus();
        if (!focoEntrada && !focoSaida && !_janTerminal.IsAncestorOf(GetViewport().GuiGetFocusOwner()))
            return false;

        // 1) Busca reversa ativa captura teclas diretamente
        if (_buscaReversaAtiva)
        {
            if (t.Keycode == Key.Escape || (t.CtrlPressed && t.Keycode is Key.G or Key.C))
            {
                CancelarBuscaReversa();
                return true;
            }
            if (t.CtrlPressed && t.Keycode == Key.R)
            {
                IniciarOuAvancarBuscaReversa();
                return true;
            }
            if (t.Keycode is Key.Enter or Key.KpEnter)
            {
                AceitarBuscaReversa(executar: true);
                return true;
            }
            if (t.Keycode is Key.Tab or Key.Right)
            {
                AceitarBuscaReversa(executar: false);
                return true;
            }
            if (t.Keycode == Key.Backspace)
            {
                if (_termoBuscaReversa.Length > 0) _termoBuscaReversa = _termoBuscaReversa[..^1];
                AtualizarBuscaReversa(HistoricoComandosEstacao.Count - 1);
                return true;
            }
            if (!t.CtrlPressed && !t.AltPressed && !t.MetaPressed && t.Unicode >= 32)
            {
                _termoBuscaReversa += char.ConvertFromUtf32((int)t.Unicode);
                AtualizarBuscaReversa(HistoricoComandosEstacao.Count - 1);
                return true;
            }
            return true;
        }

        // 2) Gerenciamento de abas
        if (t.CtrlPressed && t.ShiftPressed && !t.AltPressed && t.Keycode == Key.T)
        {
            NovaAbaTerminal();
            return true;
        }
        if (t.CtrlPressed && t.ShiftPressed && !t.AltPressed && t.Keycode == Key.W)
        {
            FecharAbaTerminal(_indiceAbaTerminal);
            return true;
        }
        if (t.CtrlPressed && !t.AltPressed && t.Keycode == Key.Pagedown && _abasTerminal.Count > 1)
        {
            AlternarAbaTerminal(1);
            return true;
        }
        if (t.CtrlPressed && !t.AltPressed && t.Keycode == Key.Pageup && _abasTerminal.Count > 1)
        {
            AlternarAbaTerminal(-1);
            return true;
        }
        if (t.CtrlPressed && !t.AltPressed && t.Keycode == Key.Tab && _abasTerminal.Count > 1)
        {
            AlternarAbaTerminal(t.ShiftPressed ? -1 : 1);
            return true;
        }

        // 3) Copiar / Colar
        if (t.CtrlPressed && t.ShiftPressed && !t.AltPressed && t.Keycode == Key.C)
        {
            CopiarSelecaoTerminal();
            return true;
        }
        if (t.CtrlPressed && !t.AltPressed && t.Keycode == Key.V && (focoEntrada || t.ShiftPressed))
        {
            ColarNoTerminal();
            return true;
        }

        // 4) Rolagem da saída
        if (!t.AltPressed && t.Keycode is Key.Pageup or Key.Pagedown)
        {
            RolarTerminalPagina(t.Keycode == Key.Pageup ? -1 : 1, pequeno: t.ShiftPressed);
            return true;
        }
        if (t.ShiftPressed && !t.CtrlPressed && !t.AltPressed && t.Keycode == Key.End && focoSaida)
        {
            VoltarAoFinalTerminal();
            return true;
        }

        // 5) Atalhos exclusivos do campo de entrada
        if (!focoEntrada) return false;

        if (t.Keycode == Key.Tab && !t.CtrlPressed && !t.AltPressed && !t.ShiftPressed && !t.MetaPressed)
        {
            AutocompletarTerminal();
            return true;
        }
        if (t.Keycode == Key.Up && !t.CtrlPressed && !t.AltPressed)
        {
            NavegarHistoricoTerminal(-1);
            return true;
        }
        if (t.Keycode == Key.Down && !t.CtrlPressed && !t.AltPressed)
        {
            NavegarHistoricoTerminal(1);
            return true;
        }
        if (t.CtrlPressed && !t.ShiftPressed && !t.AltPressed && t.Keycode == Key.R)
        {
            IniciarOuAvancarBuscaReversa();
            return true;
        }
        if (t.CtrlPressed && !t.ShiftPressed && !t.AltPressed && t.Keycode == Key.L)
        {
            LimparTelaTerminal();
            return true;
        }
        if (t.CtrlPressed && !t.ShiftPressed && !t.AltPressed && t.Keycode == Key.C)
        {
            if (_entrada.Text.Length > 0)
            {
                var prompt = _rotuloPrompt.Text;
                EscreverBloco(TipoLinhaTerminal.Prompt, prompt);
                EscreverBloco(TipoLinhaTerminal.Sistema, _entrada.Text + "^C");
                _entrada.Clear();
            }
            else
            {
                EscreverBloco(TipoLinhaTerminal.Sistema, "^C");
            }
            LimparSugestoesEBusca();
            return true;
        }
        if (t.CtrlPressed && !t.ShiftPressed && !t.AltPressed && t.Keycode == Key.A)
        {
            _entrada.CaretColumn = 0;
            return true;
        }
        if (t.CtrlPressed && !t.ShiftPressed && !t.AltPressed && t.Keycode == Key.E)
        {
            _entrada.CaretColumn = _entrada.Text.Length;
            return true;
        }
        if (t.CtrlPressed && !t.ShiftPressed && !t.AltPressed && t.Keycode == Key.U)
        {
            var col = _entrada.CaretColumn;
            _entrada.Text = _entrada.Text[col..];
            _entrada.CaretColumn = 0;
            return true;
        }
        if (t.CtrlPressed && !t.ShiftPressed && !t.AltPressed && t.Keycode == Key.K)
        {
            var col = _entrada.CaretColumn;
            _entrada.Text = _entrada.Text[..col];
            _entrada.CaretColumn = col;
            return true;
        }
        if (t.CtrlPressed && !t.ShiftPressed && !t.AltPressed && t.Keycode == Key.W)
        {
            if (_entrada.Text.Length > 0 && _entrada.CaretColumn > 0)
            {
                var col = _entrada.CaretColumn;
                var i = col;
                while (i > 0 && char.IsWhiteSpace(_entrada.Text[i - 1])) i--;
                while (i > 0 && !char.IsWhiteSpace(_entrada.Text[i - 1])) i--;
                _entrada.Text = _entrada.Text[..i] + _entrada.Text[col..];
                _entrada.CaretColumn = i;
            }
            else if (_abasTerminal.Count > 1)
            {
                FecharAbaTerminal(_indiceAbaTerminal);
            }
            else
            {
                _janTerminal.Fechar();
            }
            return true;
        }

        return false;
    }
}
