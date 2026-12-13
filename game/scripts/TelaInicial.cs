using System;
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
    bool _haSave, _confirmando;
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
        coluna.AddChild(new Control { CustomMinimumSize = new Vector2(0, 12) });
        _continuar = Botao(coluna, "Continuar", "Continuar", () => { if (_salvo is { } e) Fechar(() => Continuou?.Invoke(e)); }, principal: true);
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
        _tutorial.Toggled += _ =>
        {
            if (!_confirmando) return;
            _confirmando = false;
            _novo.Text = "Novo jogo";
            Avisar(null);
        };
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

    public void OferecerSave(LeituraSave? leitura)
    {
        _haSave = leitura is not null;
        _salvo = leitura?.Estado;
        _continuar.Visible = _salvo is not null;
        _resumoSave.Visible = _salvo is not null;
        if (_salvo is { } e)
        {
            if (e.Rotina.FimDaDemo) _continuar.Text = "Rever balanço da demo";
            _resumoSave.Text = $"{IdentidadeVisual.Nome(e.Mundo.Local)} · {IdentidadeVisual.Data(e.Rotina)}";
        }
        Estilizar(_novo, principal: _salvo is null);
        (_salvo is null ? _novo : _continuar).CallDeferred(Control.MethodName.GrabFocus);
        Avisar(leitura is { Aceito: false } ? $"{leitura.Mensagem} Um jogo novo guarda este save à parte." : null);
    }

    void Novo(Action? evento)
    {
        if (_haSave && _salvo is not null && !_confirmando)
        {
            _confirmando = true;
            _novo.Text = "Confirmar novo jogo";
            Avisar("O jogo salvo será substituído. Clique de novo para confirmar.");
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
