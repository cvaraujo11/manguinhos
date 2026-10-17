using System;
using Godot;
using Manguinhos.Motor;

namespace Manguinhos.Jogo;

/// <summary>
/// Cartão de abertura antes do quarto: título na versão "bairro" do guia visual (amarelo comércio sobre
/// tijolo cru), a situação do protagonista e a escolha entre continuar o save, começar um jogo novo com o tutorial
/// ou começar sem ele. A tela não lê o disco: quem a monta passa a leitura do save em <see cref="OferecerSave"/>.
/// </summary>
public partial class TelaInicial : CanvasLayer
{
    /// <summary>Novo jogo, com o tutorial.</summary>
    public event Action? Comecou;
    /// <summary>Novo jogo, sem o tutorial.</summary>
    public event Action? Pulou;
    /// <summary>Continuar o jogo salvo.</summary>
    public event Action<EstadoJogo>? Continuou;

    Button _continuar = null!;
    Label _avisoSave = null!;
    EstadoJogo? _salvo;
    bool _haSave;
    bool _confirmando;

    public bool Aberta => Visible;

    public override void _Ready()
    {
        Layer = 20;
        Input.MouseMode = Input.MouseModeEnum.Visible;

        var fundo = new ColorRect { Color = Paleta.TijoloCru };
        fundo.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        AddChild(fundo);

        var centro = new CenterContainer { Theme = Paleta.Tema(18) };
        centro.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        AddChild(centro);

        var coluna = new VBoxContainer { CustomMinimumSize = new Vector2(760, 0) };
        coluna.AddThemeConstantOverride("separation", 14);
        centro.AddChild(coluna);

        var titulo = Paleta.Rotulo("MANGUINHOS", Paleta.AmareloComercio, 96, Paleta.Letreiro);
        titulo.HorizontalAlignment = HorizontalAlignment.Center;
        titulo.AddThemeColorOverride("font_outline_color", Paleta.FioPreto);
        titulo.AddThemeConstantOverride("outline_size", 10);
        coluna.AddChild(titulo);

        var painel = new PanelContainer();
        painel.AddThemeStyleboxOverride("panel", Paleta.Caixa(Paleta.FundoEstacao, null, 24, 8));
        coluna.AddChild(painel);

        var texto = new VBoxContainer();
        texto.AddThemeConstantOverride("separation", 12);
        painel.AddChild(texto);
        texto.AddChild(Paleta.Rotulo("mouriscoos · rio de janeiro", Paleta.Fosforo, 16, Paleta.Mono));
        texto.AddChild(Paleta.Rotulo($"{Narrativa.Local} · {Narrativa.Momento}", Paleta.AzulEstacao, 17));
        texto.AddChild(Paleta.Rotulo(Narrativa.Abertura, Paleta.RebocoGasto, 18));
        texto.AddChild(Paleta.Rotulo(Narrativa.Motivacao, Paleta.RebocoGasto, 18));

        var botoes = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center };
        botoes.AddThemeConstantOverride("separation", 16);
        texto.AddChild(botoes);
        _continuar = Botao(botoes, "Continuar", () => { if (_salvo is { } e) Fechar(() => Continuou?.Invoke(e)); });
        _continuar.Visible = false;
        Botao(botoes, "Novo jogo", () => Novo(Comecou));
        Botao(botoes, "Novo jogo sem tutorial", () => Novo(Pulou));

        _avisoSave = Paleta.Rotulo("", Paleta.AmbarAlerta, 16);
        _avisoSave.HorizontalAlignment = HorizontalAlignment.Center;
        _avisoSave.Visible = false;
        texto.AddChild(_avisoSave);
    }

    /// <summary>
    /// Mostra o Continuar quando há save aceito. Save recusado: avisa o motivo, e o jogo novo o guarda à parte
    /// em vez de apagar. Sem chamar este método, a tela oferece só o jogo novo.
    /// </summary>
    public void OferecerSave(LeituraSave? leitura)
    {
        _haSave = leitura is not null;
        _salvo = leitura?.Estado;
        _continuar.Visible = _salvo is not null;
        if (_salvo is not null) _continuar.GrabFocus();
        Avisar(leitura is { Aceito: false } ? $"{leitura.Mensagem} Um jogo novo guarda este save à parte, sem apagar." : null);
    }

    // Com save existente, o jogo novo pede um segundo clique: o save atual será substituído.
    void Novo(Action? evento)
    {
        if (_haSave && _salvo is not null && !_confirmando)
        {
            _confirmando = true;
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

    static Button Botao(Container pai, string texto, Action acao)
    {
        var b = new Button { Text = texto, CustomMinimumSize = new Vector2(200, 44) };
        b.Pressed += acao;
        pai.AddChild(b);
        return b;
    }

    void Fechar(Action? evento)
    {
        Visible = false;
        Input.MouseMode = Input.MouseModeEnum.Captured;
        evento?.Invoke();
    }
}
