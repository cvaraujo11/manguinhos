using System;
using Godot;
using Manguinhos.Motor;

namespace Manguinhos.Jogo;

/// <summary>
/// A estação NODO na tela do computador. Interface provisória: terminal, troca de máquina e objetivos,
/// todos aplicando ações ao mesmo <see cref="Mundo"/> do motor.
/// </summary>
public partial class Estacao : CanvasLayer
{
    static readonly Color Fundo = new(Paleta.FundoEstacao, 0.97f);
    static readonly Color Verde = Paleta.Fosforo;

    // O quarto começa com o cabo do computador solto: é o primeiro problema do tutorial.
    Mundo _mundo = PrimeirosPassos.MundoInicial();
    MaquinaId _maquina = MaquinaId.Pc;
    string? _aviso;

    Label _objetivo = null!;
    RichTextLabel _saida = null!;
    LineEdit _entrada = null!;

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

        var fonte = Paleta.Mono;

        var painel = new PanelContainer { Theme = Paleta.Tema() };
        painel.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        painel.AddThemeStyleboxOverride("panel", new StyleBoxFlat { BgColor = Fundo, ContentMarginLeft = 24, ContentMarginRight = 24, ContentMarginTop = 18, ContentMarginBottom = 18 });
        AddChild(painel);

        var coluna = new VBoxContainer();
        coluna.AddThemeConstantOverride("separation", 10);
        painel.AddChild(coluna);

        var titulo = new Label { Text = $"NODO · {Narrativa.Sistema} · {Narrativa.Local}" };
        titulo.AddThemeColorOverride("font_color", Verde);
        titulo.AddThemeFontSizeOverride("font_size", 20);
        coluna.AddChild(titulo);

        _objetivo = new Label { AutowrapMode = TextServer.AutowrapMode.WordSmart };
        _objetivo.AddThemeFontSizeOverride("font_size", 18);
        _objetivo.AddThemeColorOverride("font_color", Paleta.RebocoGasto);
        coluna.AddChild(_objetivo);

        var barra = new HBoxContainer();
        barra.AddThemeConstantOverride("separation", 8);
        coluna.AddChild(barra);

        var maquinas = new OptionButton();
        foreach (var m in Homelab.Maquinas) maquinas.AddItem($"{m.Nome} ({m.Ip})", (int)m.Id);
        maquinas.ItemSelected += i => { _maquina = (MaquinaId)maquinas.GetItemId((int)i); _entrada.GrabFocus(); };
        barra.AddChild(maquinas);

        Botao(barra, "Correio", MostrarCorreio);
        Botao(barra, "Verificar resultado", () => Aplicar(new Acao.Verificar(), "verificar"));
        Botao(barra, "Iniciar incidente", () => Aplicar(new Acao.IniciarIncidente(), "incidente"));
        Botao(barra, "Dica", () => Aplicar(new Acao.Dica(), "dica"));
        Botao(barra, "Fechar (Esc)", Fechar);

        _saida = new RichTextLabel { ScrollFollowing = true, SelectionEnabled = true, BbcodeEnabled = false, SizeFlagsVertical = Control.SizeFlags.ExpandFill };
        _saida.AddThemeFontOverride("normal_font", fonte);
        _saida.AddThemeFontSizeOverride("normal_font_size", 17);
        _saida.AddThemeColorOverride("default_color", Verde);
        coluna.AddChild(_saida);

        _entrada = new LineEdit { PlaceholderText = "Digite um comando (help para ajuda) e tecle Enter" };
        _entrada.AddThemeFontOverride("font", fonte);
        _entrada.AddThemeFontSizeOverride("font_size", 17);
        _entrada.AddThemeColorOverride("font_placeholder_color", Paleta.FosforoApagado);
        _entrada.TextSubmitted += Executar;
        coluna.AddChild(_entrada);

        Escrever("NODO pronto. Digite help para ver os comandos.\n", Paleta.FosforoApagado);
        AtualizarObjetivo();
    }

    static void Botao(Container pai, string texto, Action acao)
    {
        var b = new Button { Text = texto, FocusMode = Control.FocusModeEnum.None };
        b.Pressed += acao;
        pai.AddChild(b);
    }

    public void Abrir()
    {
        Visible = Aberta = true;
        Input.MouseMode = Input.MouseModeEnum.Visible;
        _entrada.CallDeferred(Control.MethodName.GrabFocus);
        if (!_mundo.CaboPcConectado)
            Escrever("NODO: sem conexão de rede. A placa eth0 não detecta sinal.", Paleta.AmbarAlerta);
        Abriu?.Invoke();
    }

    public void Fechar()
    {
        Visible = Aberta = false;
        _entrada.ReleaseFocus();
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

    void Executar(string texto)
    {
        _entrada.Clear();
        if (texto.Trim() == "clear") { _saida.Clear(); return; }
        Escrever($"[{Homelab.DaMaquina(_maquina).Nome}]$ {texto}", Paleta.AzulEstacao);
        Aplicar(new Acao.Comando(_maquina, texto), null);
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
        AcaoAplicada?.Invoke(acao, r);
        if (mudou) MundoMudou?.Invoke(_mundo);
    }

    void MostrarCorreio()
    {
        Escrever("» correio\nGRÁFICA: " + Narrativa.MensagemGrafica);
        if (_mundo.Etapa == Etapa.Operacao)
            Escrever("LABORATÓRIO: Portal no ar. Quando quiser treinar uma falha, clique em Iniciar incidente.");
        else if (_mundo.Etapa == Etapa.Concluido)
            Escrever("LABORATÓRIO: Recuperação comprovada. Você tem algo para levar à gráfica: uma maneira melhor de observar e explicar.");
    }

    void AtualizarObjetivo() => _objetivo.Text = _aviso ?? $"Etapa: {_mundo.Etapa} · {Homelab.ObjetivoAtual(_mundo)}";

    void Escrever(string texto, Color? cor = null)
    {
        if (cor is { } c) _saida.PushColor(c);
        _saida.AddText(texto);
        if (cor is not null) _saida.Pop();
        _saida.Newline();
    }
}
