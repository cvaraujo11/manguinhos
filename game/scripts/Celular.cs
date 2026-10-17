using System;
using System.Linq;
using Godot;
using Manguinhos.Motor;

namespace Manguinhos.Jogo;

/// <summary>
/// Celular da protagonista, aberto com [C]: conversa com a gráfica, caixa de entrada, passos do tutorial e chamados.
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
    Dia? _dia;
    string? _mensagemAberta;
    ResultadoRotina? _ultimaResposta;
    object? _visto;

    public bool Aberto { get; private set; }

    public void Configurar(Func<PrimeirosPassos> estado, Func<Mundo> mundo, Action<string> responder, Func<bool> bloqueado, Dia? dia = null)
    {
        _dia = dia;
        // Redesenha quando chegam mensagens ou chamados, não a cada minuto do relógio.
        if (dia is not null)
            dia.Mudou += r =>
            {
                var visto = (r.Caixa, r.Chamados);
                if (Equals(visto, _visto)) return;
                _visto = visto;
                Atualizar();
            };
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
        MostrarConversaGrafica();
        MostrarCaixa();
    }

    void MostrarCaixa()
    {
        if (_dia is null) return;
        var r = _dia.Rotina;
        _corpo.AddChild(Paleta.Rotulo($"Caixa de entrada · {r.NaoLidas} não lida{(r.NaoLidas == 1 ? "" : "s")}", Paleta.AzulEstacao, 16));
        foreach (var m in r.Caixa.Reverse())
        {
            var b = new Button { Text = $"{(m.Lida ? "  " : "● ")}{m.De} · {m.Assunto}", Alignment = HorizontalAlignment.Left, FocusMode = Control.FocusModeEnum.None };
            var id = m.Id;
            b.Pressed += () =>
            {
                _mensagemAberta = _mensagemAberta == id ? null : id;
                _dia.Ler(id);
                Atualizar();
            };
            _corpo.AddChild(b);
            if (_mensagemAberta == m.Id) _corpo.AddChild(Balao(m.Corpo, false));
        }
    }

    void MostrarConversaGrafica()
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
        MostrarPassos();
        MostrarChamados();
    }

    void MostrarChamados()
    {
        if (_dia is null) return;
        var r = _dia.Rotina;
        _corpo.AddChild(Paleta.Rotulo("Chamados", Paleta.AzulEstacao, 16));
        if (r.Chamados.Count == 0) _corpo.AddChild(Paleta.Rotulo("Nenhum chamado por enquanto.", Paleta.FosforoApagado, 15));
        foreach (var c in r.Chamados.Reverse())
        {
            var cor = c.Estado switch
            {
                EstadoChamado.Resolvido => Paleta.FosforoApagado,
                EstadoChamado.Expirado => Paleta.VermelhoTijolo,
                EstadoChamado.EmAndamento => Paleta.Fosforo,
                _ => Paleta.AmbarAlerta,
            };
            var situacao = c.Estado switch
            {
                EstadoChamado.Aberto => "novo",
                EstadoChamado.EmAndamento => "com você",
                EstadoChamado.Resolvido => "resolvido",
                _ => "vencido",
            };
            _corpo.AddChild(Paleta.Rotulo($"{c.Cliente} · {c.Titulo}", cor, 17));
            _corpo.AddChild(Paleta.Rotulo($"{situacao} · prazo {Hora(c.Prazo)} · +{c.Experiencia} exp.", Paleta.FosforoApagado, 14));
            if (c.Pendente) _corpo.AddChild(Paleta.Rotulo(c.Descricao, Paleta.RebocoGasto, 15));
            var id = c.Id;
            if (c.Estado == EstadoChamado.Aberto) Botao("Assumir", () => _dia.Aceitar(id));
            if (c.Estado == EstadoChamado.EmAndamento) Botao("Concluir (comprovar)", () => _dia.Concluir(id));
        }
        if (_ultimaResposta is { } u)
            _corpo.AddChild(Paleta.Rotulo(u.Saida, u.Aceita ? Paleta.Fosforo : Paleta.AmbarAlerta, 15));
    }

    void Botao(string texto, Func<ResultadoRotina> acao)
    {
        var b = new Button { Text = texto, FocusMode = Control.FocusModeEnum.None };
        b.Pressed += () =>
        {
            _ultimaResposta = acao();
            Atualizar();
        };
        _corpo.AddChild(b);
    }

    static string Hora(int minuto) => $"{minuto % (24 * 60) / 60:00}:{minuto % 60:00}";

    void MostrarPassos()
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
