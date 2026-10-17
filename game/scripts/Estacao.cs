using System;
using System.Linq;
using Godot;
using Manguinhos.Motor;

namespace Manguinhos.Jogo;

/// <summary>
/// A estação MouriscoOS na tela do computador: um desktop com janelas (Terminal, Arquivos, Rede e Objetivos) e barra de
/// tarefas, como o Server Manager e o explorador do IT Specialist Simulator. Todas as janelas mostram e alteram o
/// mesmo <see cref="Mundo"/> do motor: editar um arquivo no explorador é a mesma ação que o <c>echo</c> do terminal.
/// </summary>
public partial class Estacao : CanvasLayer
{
    static readonly Color Fundo = new(Paleta.FundoEstacao, 0.98f);

    // O quarto começa com o cabo do computador solto: é o primeiro problema do tutorial.
    Mundo _mundo = PrimeirosPassos.MundoInicial();
    string? _aviso;

    Label _objetivo = null!;
    Control _area = null!;
    Janela _janTerminal = null!, _janArquivos = null!, _janRede = null!, _janObjetivos = null!;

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

    public bool Aberta { get; private set; }
    public event Action<Mundo>? MundoMudou;
    /// <summary>Toda ação aplicada ao mundo, com o resultado, inclusive as que vêm do quarto (cabo).</summary>
    public event Action<Acao, Resultado>? AcaoAplicada;
    public event Action? Abriu;
    public Mundo Mundo => _mundo;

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

        var fundo = new PanelContainer { Theme = Paleta.Tema() };
        fundo.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        fundo.AddThemeStyleboxOverride("panel", new StyleBoxFlat { BgColor = Fundo, ContentMarginLeft = 16, ContentMarginRight = 16, ContentMarginTop = 12, ContentMarginBottom = 12 });
        AddChild(fundo);

        var coluna = new VBoxContainer();
        coluna.AddThemeConstantOverride("separation", 8);
        fundo.AddChild(coluna);

        coluna.AddChild(Paleta.Rotulo($"{Narrativa.Sistema} · {Narrativa.Local}", Paleta.Fosforo, 20));
        _objetivo = Paleta.Rotulo("", Paleta.RebocoGasto, 17);
        coluna.AddChild(_objetivo);

        _area = new Control { SizeFlagsVertical = Control.SizeFlags.ExpandFill, ClipContents = true };
        coluna.AddChild(_area);

        var barra = new HBoxContainer();
        barra.AddThemeConstantOverride("separation", 8);
        coluna.AddChild(barra);

        _janTerminal = NovaJanela("Terminal", new Vector2(0, 0), new Vector2(760, 470));
        _janArquivos = NovaJanela("Arquivos", new Vector2(120, 40), new Vector2(820, 470));
        _janRede = NovaJanela("Rede do laboratório", new Vector2(640, 10), new Vector2(520, 300));
        _janObjetivos = NovaJanela("Objetivos", new Vector2(700, 300), new Vector2(480, 260));
        MontarTerminal(_janTerminal.Conteudo);
        MontarArquivos(_janArquivos.Conteudo);
        MontarRede(_janRede.Conteudo);
        MontarObjetivos(_janObjetivos.Conteudo);
        _janArquivos.Visible = _janRede.Visible = _janObjetivos.Visible = false;

        Botao(barra, "▣ Terminal", () => { _janTerminal.Mostrar(); _entrada.GrabFocus(); });
        Botao(barra, "▤ Arquivos", () => { _janArquivos.Mostrar(); AtualizarArquivos(); });
        Botao(barra, "⇄ Rede", () => { _janRede.Mostrar(); AtualizarRede(); });
        Botao(barra, "✓ Objetivos", () => _janObjetivos.Mostrar());
        barra.AddChild(new Control { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill });
        Botao(barra, "Levantar (Esc)", Fechar);

        Escrever($"{Narrativa.Sistema} pronto. Digite help para ver os comandos.\n", Paleta.FosforoApagado);
        AtualizarObjetivo();
    }

    Janela NovaJanela(string titulo, Vector2 posicao, Vector2 tamanho)
    {
        var j = new Janela(titulo, posicao, tamanho);
        _area.AddChild(j);
        return j;
    }

    static Button Botao(Container pai, string texto, Action acao)
    {
        var b = new Button { Text = texto, FocusMode = Control.FocusModeEnum.None };
        b.Pressed += acao;
        pai.AddChild(b);
        return b;
    }

    static OptionButton SeletorDeMaquina(Action<MaquinaId> escolheu)
    {
        var o = new OptionButton { FocusMode = Control.FocusModeEnum.None };
        foreach (var m in Homelab.Maquinas) o.AddItem($"{m.Nome} ({m.Ip})", (int)m.Id);
        o.ItemSelected += i => escolheu((MaquinaId)o.GetItemId((int)i));
        return o;
    }

    // ---------- Terminal ----------

    void MontarTerminal(Container c)
    {
        c.AddChild(SeletorDeMaquina(m => { _maquina = m; _entrada.GrabFocus(); }));
        _saida = new RichTextLabel { ScrollFollowing = true, SelectionEnabled = true, BbcodeEnabled = false, SizeFlagsVertical = Control.SizeFlags.ExpandFill };
        _saida.AddThemeFontOverride("normal_font", Paleta.Mono);
        _saida.AddThemeFontSizeOverride("normal_font_size", 16);
        _saida.AddThemeColorOverride("default_color", Paleta.Fosforo);
        c.AddChild(_saida);
        _entrada = new LineEdit { PlaceholderText = "Digite um comando (help para ajuda) e tecle Enter" };
        _entrada.AddThemeFontOverride("font", Paleta.Mono);
        _entrada.AddThemeFontSizeOverride("font_size", 16);
        _entrada.AddThemeColorOverride("font_placeholder_color", Paleta.FosforoApagado);
        _entrada.TextSubmitted += Executar;
        c.AddChild(_entrada);
    }

    void Executar(string texto)
    {
        _entrada.Clear();
        if (texto.Trim() == "clear") { _saida.Clear(); return; }
        Escrever($"[{Homelab.DaMaquina(_maquina).Nome}]$ {texto}", Paleta.AzulEstacao);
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
        _lista.AddThemeFontOverride("font", Paleta.Mono);
        _lista.AddThemeFontSizeOverride("font_size", 15);
        _lista.ItemSelected += i => { _caminho = _lista.GetItemText((int)i); MostrarArquivo(); };
        esquerda.AddChild(_lista);

        var direita = new VBoxContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        linha.AddChild(direita);
        _estadoArquivo = Paleta.Rotulo("Escolha um arquivo.", Paleta.FosforoApagado, 15);
        direita.AddChild(_estadoArquivo);
        _editor = new TextEdit { SizeFlagsVertical = Control.SizeFlags.ExpandFill, Editable = false };
        _editor.AddThemeFontOverride("font", Paleta.Mono);
        _editor.AddThemeFontSizeOverride("font_size", 15);
        direita.AddChild(_editor);
        var botoes = new HBoxContainer();
        direita.AddChild(botoes);
        _salvar = Botao(botoes, "Salvar", Salvar);
        Botao(botoes, "Descartar alterações", MostrarArquivo);
    }

    void AtualizarArquivos()
    {
        if (_lista is null) return;
        _lista.Clear();
        if (!Homelab.Alcanca(_mundo, _maquinaArquivos))
        {
            _caminho = null;
            _editor.Text = "";
            _editor.Editable = false;
            _salvar.Disabled = true;
            _estadoArquivo.Text = $"Sem conexão com {Homelab.DaMaquina(_maquinaArquivos).Nome}: a estação chega a ele pela rede.";
            _estadoArquivo.AddThemeColorOverride("font_color", Paleta.AmbarAlerta);
            return;
        }
        foreach (var caminho in _mundo.ArquivosDe(_maquinaArquivos)) _lista.AddItem(caminho);
        MostrarArquivo();
    }

    void MostrarArquivo()
    {
        if (_caminho is null || _mundo.Ler(_maquinaArquivos, _caminho) is not { } conteudo)
        {
            _editor.Text = "";
            _editor.Editable = false;
            _salvar.Disabled = true;
            _estadoArquivo.Text = "Escolha um arquivo.";
            _estadoArquivo.AddThemeColorOverride("font_color", Paleta.FosforoApagado);
            return;
        }
        var somenteLeitura = Homelab.SomenteLeitura.Contains(Mundo.Chave(_maquinaArquivos, _caminho));
        _editor.Text = conteudo;
        _editor.Editable = !somenteLeitura;
        _salvar.Disabled = somenteLeitura;
        _estadoArquivo.Text = $"{Homelab.DaMaquina(_maquinaArquivos).Nome}:{_caminho}" + (somenteLeitura ? " · somente leitura" : "");
        _estadoArquivo.AddThemeColorOverride("font_color", somenteLeitura ? Paleta.FosforoApagado : Paleta.Fosforo);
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
        _rede.AddThemeFontOverride("normal_font", Paleta.Mono);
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
        foreach (var m in Homelab.Maquinas)
        {
            var alcanca = Homelab.Alcanca(_mundo, m.Id);
            Linha($"{m.Nome,-12} {m.Ip,-15}", Paleta.AzulEstacao);
            if (m.Id == MaquinaId.Pc)
                Linha(_mundo.CaboPcConectado ? "  eth0: com sinal" : "  eth0: SEM SINAL (cabo?)", _mundo.CaboPcConectado ? Paleta.Fosforo : Paleta.AmbarAlerta);
            else if (!alcanca)
                Linha("  inacessível a partir da estação", Paleta.AmbarAlerta);
            else if (m.Id == MaquinaId.Roteador)
                Linha($"  DNS do laboratório: {Homelab.Nome} → {Homelab.ResolverDns(_mundo, Homelab.Nome) ?? "(sem registro)"}", Paleta.Fosforo);
            else
                Linha(_mundo.ServicoAtivo ? "  serviço portal: ativo" : "  serviço portal: inativo", _mundo.ServicoAtivo ? Paleta.Fosforo : Paleta.FosforoApagado);
        }
    }

    // ---------- Objetivos ----------

    void MontarObjetivos(Container c)
    {
        _objetivoJanela = Paleta.Rotulo("", Paleta.Fosforo, 16);
        c.AddChild(_objetivoJanela);
        Botao(c, "Verificar resultado", () => Aplicar(new Acao.Verificar(), "verificar"));
        Botao(c, "Iniciar incidente", () => Aplicar(new Acao.IniciarIncidente(), "incidente"));
        Botao(c, "Pedir dica", () => Aplicar(new Acao.Dica(), "dica"));
        Botao(c, "Correio do laboratório", MostrarCorreio);
        c.AddChild(Paleta.Rotulo("As respostas aparecem no Terminal.", Paleta.FosforoApagado, 14));
    }

    void MostrarCorreio()
    {
        _janTerminal.Mostrar();
        Escrever("» correio\nGRÁFICA: " + Narrativa.MensagemGrafica);
        if (_mundo.Etapa == Etapa.Operacao)
            Escrever("LABORATÓRIO: Portal no ar. Quando quiser treinar uma falha, clique em Iniciar incidente.");
        else if (_mundo.Etapa == Etapa.Concluido)
            Escrever("LABORATÓRIO: Recuperação comprovada. Você tem algo para levar à gráfica: uma maneira melhor de observar e explicar.");
    }

    void AtualizarObjetivo()
    {
        var texto = _aviso ?? $"Etapa: {_mundo.Etapa} · {Homelab.ObjetivoAtual(_mundo)}";
        _objetivo.Text = texto;
        if (_objetivoJanela is not null) _objetivoJanela.Text = Homelab.ObjetivoAtual(_mundo);
    }

    // ---------- Abrir, fechar e aplicar ----------

    public void Abrir()
    {
        Visible = Aberta = true;
        Input.MouseMode = Input.MouseModeEnum.Visible;
        _janTerminal.Mostrar();
        _entrada.CallDeferred(Control.MethodName.GrabFocus);
        if (!_mundo.CaboPcConectado)
            Escrever($"{Narrativa.Sistema}: sem conexão de rede. A placa eth0 não detecta sinal.", Paleta.AmbarAlerta);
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

    /// <summary>Aplica uma ação ao mundo. Também usada pelo quarto, por exemplo ao mexer no cabo do roteador.</summary>
    public void Aplicar(Acao acao, string? rotulo = null)
    {
        var r = Homelab.Aplicar(_mundo, acao);
        if (rotulo is not null) Escrever($"» {rotulo}", Paleta.FosforoApagado);
        if (r.Saida.Length > 0) Escrever(r.Saida, r.Aceita ? null : Paleta.VermelhoTijolo);
        var mudou = !ReferenceEquals(r.Mundo, _mundo);
        _mundo = r.Mundo;
        AtualizarObjetivo();
        if (mudou)
        {
            AtualizarRede();
            if (_janArquivos.Visible && acao is not Acao.Editar) AtualizarArquivos();
            else if (acao is Acao.Editar) MostrarArquivo();
        }
        AcaoAplicada?.Invoke(acao, r);
        if (mudou) MundoMudou?.Invoke(_mundo);
    }
}
