using System;
using System.Linq;
using Godot;
using Manguinhos.Motor;

namespace Manguinhos.Jogo;

/// <summary>
/// Celular do protagonista, aberto com [C]: mensagens da gráfica e lista de tarefas.
/// Faz o papel do tablet do IT Specialist Simulator. Interface provisória.
/// </summary>
public partial class Celular : CanvasLayer
{
    VBoxContainer _corpo = null!;
    bool _mostrandoTarefas;

    Func<PrimeirosPassos> _estado = null!;
    Func<Mundo> _mundo = null!;
    Action<string> _responder = null!;
    Func<bool> _bloqueado = () => false;

    public bool Aberto { get; private set; }

    public void Configurar(Func<PrimeirosPassos> estado, Func<Mundo> mundo, Action<string> responder, Func<bool> bloqueado)
    {
        _estado = estado;
        _mundo = mundo;
        _responder = responder;
        _bloqueado = bloqueado;
    }

    public override void _Ready()
    {
        Layer = 8;
        Visible = false;

        var aparelho = new PanelContainer { Theme = Paleta.Tema(18) };
        aparelho.AddThemeStyleboxOverride("panel", Paleta.Caixa(Paleta.FioPreto, Paleta.FosforoApagado, 14, 22));
        aparelho.SetAnchorsPreset(Control.LayoutPreset.CenterRight);
        aparelho.OffsetLeft = -440;
        aparelho.OffsetRight = -40;
        aparelho.OffsetTop = -330;
        aparelho.OffsetBottom = 330;
        AddChild(aparelho);

        var coluna = new VBoxContainer();
        coluna.AddThemeConstantOverride("separation", 10);
        aparelho.AddChild(coluna);

        coluna.AddChild(Paleta.Rotulo("Celular · [C] ou [Esc] para guardar", Paleta.FosforoApagado, 14));

        var abas = new HBoxContainer();
        abas.AddThemeConstantOverride("separation", 6);
        coluna.AddChild(abas);
        Aba(abas, "Mensagens", false);
        Aba(abas, "Tarefas", true);

        var rolagem = new ScrollContainer { SizeFlagsVertical = Control.SizeFlags.ExpandFill, HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled };
        coluna.AddChild(rolagem);
        _corpo = new VBoxContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        _corpo.AddThemeConstantOverride("separation", 10);
        rolagem.AddChild(_corpo);
    }

    void Aba(Container pai, string texto, bool tarefas)
    {
        var b = new Button { Text = texto, FocusMode = Control.FocusModeEnum.None, SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        b.Pressed += () => { _mostrandoTarefas = tarefas; Atualizar(); };
        pai.AddChild(b);
    }

    public override void _UnhandledInput(InputEvent evento)
    {
        var fechar = Aberto && evento is InputEventKey { Pressed: true, Echo: false, Keycode: Key.Escape };
        if (!fechar && (!evento.IsActionPressed("celular") || _bloqueado())) return;
        GetViewport().SetInputAsHandled();
        if (Aberto || fechar) Fechar(); else Abrir();
    }

    public void Abrir()
    {
        Visible = Aberto = true;
        Input.MouseMode = Input.MouseModeEnum.Visible;
        Atualizar();
    }

    public void Fechar()
    {
        Visible = Aberto = false;
        Input.MouseMode = Input.MouseModeEnum.Captured;
    }

    public void Atualizar()
    {
        if (_corpo is null || !Aberto) return;
        foreach (var filho in _corpo.GetChildren()) filho.QueueFree();
        if (_mostrandoTarefas) MostrarTarefas(); else MostrarMensagens();
    }

    void MostrarMensagens()
    {
        var estado = _estado();
        _corpo.AddChild(Paleta.Rotulo("Gráfica do bairro", Paleta.AzulEstacao, 16));
        _corpo.AddChild(Balao(Narrativa.MensagemGrafica, false));

        var escolha = Narrativa.RespostasGrafica.FirstOrDefault(e => e.Id == estado.Resposta);
        if (escolha is null)
        {
            _corpo.AddChild(Paleta.Rotulo("Responder:", Paleta.FosforoApagado, 15));
            foreach (var e in Narrativa.RespostasGrafica)
            {
                var b = new Button { Text = e.Titulo, FocusMode = Control.FocusModeEnum.None, TooltipText = e.Texto };
                var idEscolha = e.Id;
                b.Pressed += () => { _responder(idEscolha); Atualizar(); };
                _corpo.AddChild(b);
            }
            return;
        }
        _corpo.AddChild(Balao(escolha.Texto, true));
        _corpo.AddChild(Balao(escolha.Retorno, false));
        _corpo.AddChild(Paleta.Rotulo(escolha.Intencao, Paleta.FosforoApagado, 15));
    }

    void MostrarTarefas()
    {
        var estado = _estado();
        if (!estado.Concluido)
        {
            _corpo.AddChild(Paleta.Rotulo("Primeiros passos", Paleta.AzulEstacao, 16));
            foreach (var p in PrimeirosPassos.Ordem)
            {
                var feito = estado.Cumprido(p);
                var atual = p == estado.Atual;
                var cor = feito ? Paleta.FosforoApagado : atual ? Paleta.Fosforo : Paleta.RebocoGasto;
                _corpo.AddChild(Paleta.Rotulo($"{(feito ? "✓" : atual ? "›" : "·")} {PrimeirosPassos.TextoDe(p).Titulo}", cor, 17));
            }
            _corpo.AddChild(Paleta.Rotulo(PrimeirosPassos.TextoDe(estado.Atual).Instrucao, Paleta.RebocoGasto, 15));
            return;
        }
        var mundo = _mundo();
        _corpo.AddChild(Paleta.Rotulo("✓ Primeiros passos", Paleta.FosforoApagado, 17));
        _corpo.AddChild(Paleta.Rotulo("Homelab · Um serviço para chamar de seu", Paleta.AzulEstacao, 16));
        _corpo.AddChild(Paleta.Rotulo(Homelab.ObjetivoAtual(mundo), mundo.Etapa == Etapa.Incidente ? Paleta.AmbarAlerta : Paleta.Fosforo, 17));
    }

    static Control Balao(string texto, bool meu)
    {
        var caixa = new PanelContainer { SizeFlagsHorizontal = meu ? Control.SizeFlags.ShrinkEnd : Control.SizeFlags.ShrinkBegin, CustomMinimumSize = new Vector2(300, 0) };
        caixa.AddThemeStyleboxOverride("panel", Paleta.Caixa(meu ? Paleta.FundoEstacao : new Color(Paleta.RebocoGasto, 0.12f), null, 10, 10));
        caixa.AddChild(Paleta.Rotulo(texto, meu ? Paleta.Fosforo : Paleta.RebocoGasto, 16));
        return caixa;
    }
}
