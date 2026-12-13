using System;
using System.Collections.Generic;
using Godot;
using Manguinhos.Motor;

namespace Manguinhos.Jogo;

/// <summary>Abertura sobre o próprio quarto. Preserva os eventos de novo jogo, tutorial e restauração do save.</summary>
public partial class TelaInicial : CanvasLayer
{
    public event Action? Comecou;
    public event Action? Pulou;
    public event Action<EstadoJogo>? Continuou;

    Button _continuar = null!, _novo = null!;
    CheckBox _tutorial = null!;
    Label _avisoSave = null!, _resumoSave = null!;
    Camera3D? _cameraAnterior, _cameraAbertura;
    EstadoJogo? _salvo;
    bool _haSave, _confirmando, _restaurando;
    readonly Button[] _espacos = new Button[SaveJogo.Espacos];
    readonly OptionButton _versoes = new() { Name = "Versoes" };
    readonly List<EstadoJogo> _estados = new();
    string? _avisoLeitura;
    public bool Aberta => Visible;

    public override void _Ready()
    {
        Layer = 20;
        Input.MouseMode = Input.MouseModeEnum.Visible;
        CriarCamera();
        var raiz = new Control { Name = "ConteudoAbertura", Theme = IdentidadeVisual.Tema() };
        AddChild(raiz);
        raiz.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        var sombra = new TextureRect
        {
            MouseFilter = Control.MouseFilterEnum.Ignore,
            ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
            StretchMode = TextureRect.StretchModeEnum.Scale,
            Texture = new GradientTexture2D
            {
                Width = 256, Height = 2, FillFrom = Vector2.Zero, FillTo = Vector2.Right,
                Gradient = new Gradient
                {
                    Offsets = new[] { 0f, 0.35f, 0.65f, 1f },
                    Colors = new[] { new Color(Paleta.FioPreto, 0.99f), new Color(Paleta.FioPreto, 0.94f), Colors.Transparent, Colors.Transparent },
                },
            },
        };
        raiz.AddChild(sombra);
        sombra.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        var margem = new MarginContainer();
        raiz.AddChild(margem);
        margem.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        margem.AddThemeConstantOverride("margin_left", 64);
        margem.AddThemeConstantOverride("margin_right", 48);
        margem.AddThemeConstantOverride("margin_top", 46);
        margem.AddThemeConstantOverride("margin_bottom", 32);
        var linha = new HBoxContainer();
        margem.AddChild(linha);
        var coluna = new VBoxContainer { CustomMinimumSize = new Vector2(432, 0), SizeFlagsHorizontal = Control.SizeFlags.ShrinkBegin };
        coluna.AddThemeConstantOverride("separation", 10);
        linha.AddChild(coluna);
        linha.AddChild(new Control { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill, MouseFilter = Control.MouseFilterEnum.Ignore });
        coluna.AddChild(Paleta.Rotulo("DEMO · DE SÁBADO A SEGUNDA", Paleta.CremeCastelo, 13, Paleta.AdwaitaMono));
        coluna.AddChild(IdentidadeVisual.Marca());
        coluna.AddChild(Paleta.Rotulo("Seu primeiro chamado\ncomeça em casa.", Paleta.CremeCastelo, 26, Paleta.AdwaitaSans));
        var linhaEspacos = new HBoxContainer();
        coluna.AddChild(linhaEspacos);
        for (var i = 0; i < _espacos.Length; i++)
        {
            var numero = i + 1;
            var nome = SaveJogo.Ocupado(numero) ? $"Espaço {numero}" : $"{numero} · Livre";
            var botao = Botao(linhaEspacos, $"Espaco{numero}", nome, () => AbrirEspaco(numero), discreto: true);
            botao.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
            botao.Alignment = HorizontalAlignment.Center;
            _espacos[i] = botao;
        }
        _versoes.ItemSelected += indice => MostrarVersao((int)indice);
        _versoes.CustomMinimumSize = new Vector2(0, 34);
        coluna.AddChild(_versoes);
        _continuar = Botao(coluna, "Continuar", "Continuar", Continuar, principal: true);
        _continuar.Visible = false;
        _resumoSave = Paleta.Rotulo("", Paleta.CremeCastelo.Darkened(0.12f), 14, Paleta.AdwaitaSans);
        _resumoSave.Visible = false;
        _resumoSave.CustomMinimumSize = new Vector2(432, 0);
        coluna.AddChild(_resumoSave);
        _novo = Botao(coluna, "NovoJogo", "Novo jogo", () => Novo(_tutorial.ButtonPressed ? Comecou : Pulou));
        _tutorial = new CheckBox { Name = "IncluirTutorial", Text = "Incluir primeiros passos", ButtonPressed = true };
        _tutorial.AddThemeFontSizeOverride("font_size", 16);
        _tutorial.AddThemeColorOverride("font_color", Paleta.CremeCastelo);
        _tutorial.AddThemeColorOverride("font_hover_color", Paleta.CremeCastelo);
        _tutorial.Toggled += _ => ResetarConfirmacao();
        coluna.AddChild(_tutorial);
        var secundarios = new HBoxContainer();
        secundarios.AddThemeConstantOverride("separation", 10);
        coluna.AddChild(secundarios);
        Botao(secundarios, "Opcoes", "Opções", () => Partida.Atual.AbrirOpcoes(capturarAoFechar: false), discreto: true);
        Botao(secundarios, "Creditos", "Créditos", () => Partida.Atual.AbrirCreditos(capturarAoFechar: false), discreto: true);
        Botao(secundarios, "Sair", "Sair", () => GetTree().Quit(), discreto: true);
        _avisoSave = Paleta.Rotulo("", Paleta.AmbarAlerta, 15, Paleta.AdwaitaSans);
        _avisoSave.CustomMinimumSize = new Vector2(432, 0);
        _avisoSave.Visible = false;
        coluna.AddChild(_avisoSave);
        coluna.AddChild(new Control { SizeFlagsVertical = Control.SizeFlags.ExpandFill });
        coluna.AddChild(Paleta.Rotulo("MOURISCOOS · INFRAESTRUTURA NO COTIDIANO", Paleta.CremeCastelo.Darkened(0.2f), 12, Paleta.AdwaitaMono));
    }

    void CriarCamera()
    {
        if (GetParent() is not Node3D quarto) return;
        _cameraAnterior = GetViewport().GetCamera3D();
        _cameraAbertura = new Camera3D { Name = "CameraAbertura", Position = new Vector3(1.35f, 1.65f, 1.25f), Fov = 70, Near = 0.05f };
        quarto.AddChild(_cameraAbertura);
        _cameraAbertura.LookAt(new Vector3(-0.4f, 1.12f, -1.4f));
        _cameraAbertura.MakeCurrent();
    }

    public void OferecerSaves()
    {
        AbrirEspaco(SaveJogo.MaisRecente());
        (_salvo is null ? _novo : _continuar).CallDeferred(Control.MethodName.GrabFocus);
    }

    void AbrirEspaco(int numero)
    {
        Partida.Atual.Arquivo.Selecionar(numero);
        for (var i = 0; i < _espacos.Length; i++)
            Estilizar(_espacos[i], principal: i + 1 == numero, discreto: true);
        _estados.Clear();
        _versoes.Clear();
        _haSave = false;
        _avisoLeitura = null;
        foreach (var versao in Enum.GetValues<VersaoPartida>())
        {
            if (SaveJogo.Ler(numero, versao) is not { } leitura) continue;
            _haSave = true;
            if (leitura.Estado is not { } e)
            {
                if (versao == VersaoPartida.Atual) _avisoLeitura = "Progresso atual ilegível ou incompatível. O arquivo será preservado.";
                continue;
            }
            var nome = versao switch
            {
                VersaoPartida.Atual => "Progresso atual",
                VersaoPartida.Manual => "Cópia manual",
                VersaoPartida.AntesDeAvancar => "Antes de avançar",
                _ => "Cópia anterior",
            };
            _versoes.AddItem($"{nome} · {IdentidadeVisual.Data(e.Rotina)}", (int)versao);
            _estados.Add(e);
        }
        _versoes.Visible = _estados.Count > 0;
        _continuar.Visible = _versoes.Visible;
        Estilizar(_novo, principal: !_versoes.Visible);
        MostrarVersao(0);
    }

    void MostrarVersao(int indice)
    {
        _salvo = _estados.Count > 0 ? _estados[indice] : null;
        _resumoSave.Text = _salvo is { } e
            ? $"{IdentidadeVisual.Nome(e.Mundo.Local)} · Nível {e.Rotina.Nivel} · Reputação {e.Rotina.Reputacao}%" +
              "\n" + (e.Rotina.FimDaDemo ? "Demo concluída" : e.Rotina.Acompanhamento(e.Mundo)?.Chamado.Titulo ??
                  JornadaDemo.Atual(e.Rotina, e.Mundo, e.PrimeirosPassos)?.Titulo ?? "Explorar o bairro")
            : _haSave ? "Nenhuma cópia disponível." : "Espaço livre";
        _resumoSave.Visible = true;
        ResetarConfirmacao();
    }

    bool Recuperando => _salvo is not null && _versoes.GetSelectedId() != (int)VersaoPartida.Atual;

    void ResetarConfirmacao()
    {
        _confirmando = _restaurando = false;
        _novo.Text = "Novo jogo";
        _continuar.Text = Recuperando ? "Restaurar cópia" : _salvo?.Rotina.FimDaDemo == true ? "Rever balanço da demo" : "Continuar";
        Avisar(_avisoLeitura);
    }

    void Continuar()
    {
        if (_salvo is not { } e) return;
        if (Recuperando && !_restaurando)
        {
            ResetarConfirmacao();
            _restaurando = true;
            _continuar.Text = "Confirmar restauração";
            Avisar("Esta cópia passará a ser o progresso atual. Clique de novo para confirmar.");
            return;
        }
        if (Recuperando && !Partida.Atual.Arquivo.Gravar(e))
        {
            Avisar("Não foi possível restaurar. Confira o espaço livre e tente novamente.");
            return;
        }
        Fechar(() => Continuou?.Invoke(e));
    }

    void Novo(Action? evento)
    {
        if (_haSave && !_confirmando)
        {
            ResetarConfirmacao();
            _confirmando = true;
            _novo.Text = "Confirmar novo jogo";
            Avisar($"Substituir o progresso do espaço {Partida.Atual.Arquivo.Espaco}? Clique de novo para confirmar.");
            return;
        }
        Fechar(evento);
    }

    void Avisar(string? texto)
    {
        _avisoSave.Text = texto ?? "";
        _avisoSave.Visible = texto is not null;
    }

    static Button Botao(Container pai, string nome, string texto, Action acao, bool principal = false, bool discreto = false)
    {
        var b = new Button { Name = nome, Text = texto, CustomMinimumSize = new Vector2(discreto ? 92 : 0, discreto ? 36 : 50), Alignment = HorizontalAlignment.Left };
        Estilizar(b, principal, discreto);
        b.Pressed += acao;
        pai.AddChild(b);
        return b;
    }

    static void Estilizar(Button b, bool principal = false, bool discreto = false)
    {
        var fundo = principal ? Paleta.AmareloComercio : discreto ? new Color(Paleta.FioPreto, 0.35f) : new Color(Paleta.VerdePortao.Darkened(0.4f), 0.95f);
        var texto = principal ? Paleta.FioPreto : Paleta.CremeCastelo;
        b.AddThemeFontOverride("font", principal ? Paleta.AdwaitaSansNegrito : Paleta.AdwaitaSans);
        b.AddThemeFontSizeOverride("font_size", discreto ? 15 : 20);
        foreach (var estado in new[] { "font_color", "font_hover_color", "font_pressed_color", "font_focus_color" }) b.AddThemeColorOverride(estado, texto);
        b.AddThemeStyleboxOverride("normal", Paleta.Caixa(fundo, null, discreto ? 8 : 14, 4));
        b.AddThemeStyleboxOverride("hover", Paleta.Caixa(fundo.Lightened(0.12f), null, discreto ? 8 : 14, 4));
        b.AddThemeStyleboxOverride("pressed", Paleta.Caixa(fundo.Darkened(0.1f), null, discreto ? 8 : 14, 4));
        b.AddThemeStyleboxOverride("focus", Paleta.Caixa(Colors.Transparent, Paleta.CremeCastelo, 0, 4));
    }

    void Fechar(Action? evento)
    {
        Visible = false;
        if (IsInstanceValid(_cameraAnterior)) _cameraAnterior!.MakeCurrent();
        if (IsInstanceValid(_cameraAbertura)) _cameraAbertura!.QueueFree();
        Input.MouseMode = Input.MouseModeEnum.Captured;
        evento?.Invoke();
    }
}
