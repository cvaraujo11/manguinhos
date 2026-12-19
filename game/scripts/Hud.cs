using System.Linq;
using Godot;
using Manguinhos.Motor;

namespace Manguinhos.Jogo;

/// <summary>
/// Painel do canto superior esquerdo (relógio, nível, experiência, reputação) e avisos no canto superior direito,
/// como no IT Specialist Simulator. Só mostra o estado da <see cref="Rotina"/>; não decide nada.
/// </summary>
public partial class Hud : CanvasLayer
{
    const double SegundosAviso = 6;

    VBoxContainer _objetivo = null!;
    Label _titulo = null!, _passo = null!, _prazo = null!;
    readonly MarcadorObjetivo _marcador = new();
    Label _relogio = null!, _salvo = null!;
    double _tempoSave;
    Label _nivel = null!;
    ProgressBar _experiencia = null!;
    Label _reputacao = null!;
    VBoxContainer _avisos = null!, _compromissos = null!;

    public override void _Ready()
    {
        Layer = 4;
        AddChild(_marcador);
        var t = TemaMourisco.EscuroPadrao;
        var painel = new PanelContainer { Theme = t.Montar(15), MouseFilter = Control.MouseFilterEnum.Ignore, Position = new Vector2(16, 16) };
        painel.AddThemeStyleboxOverride("panel", CaixaHud(t.FundoJanela, t.Borda));
        AddChild(painel);
        painel.Name = "PainelJogo";
        painel.MinimumSizeChanged += painel.ResetSize;
        var coluna = new VBoxContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
        coluna.AddThemeConstantOverride("separation", 4);
        painel.AddChild(coluna);

        _relogio = Paleta.Rotulo("", t.Texto, 19, Paleta.AdwaitaMono);
        coluna.AddChild(_relogio);
        _nivel = Paleta.Rotulo("", new Color(1, 1, 1, 0.78f), 14, Paleta.AdwaitaSans);
        coluna.AddChild(_nivel);
        _experiencia = new ProgressBar { MaxValue = Rotina.ExperienciaPorNivel, ShowPercentage = false, CustomMinimumSize = new Vector2(276, 6), MouseFilter = Control.MouseFilterEnum.Ignore };
        _experiencia.AddThemeStyleboxOverride("background", TemaMourisco.Caixa(t.Botao, 3));
        _experiencia.AddThemeStyleboxOverride("fill", TemaMourisco.Caixa(t.Destaque, 3));
        coluna.AddChild(_experiencia);
        _reputacao = Paleta.Rotulo("", new Color(1, 1, 1, 0.78f), 14, Paleta.AdwaitaSans);
        coluna.AddChild(_reputacao);
        _salvo = Paleta.Rotulo("", Paleta.Fosforo, 13, Paleta.AdwaitaSans);
        _salvo.Visible = false;
        coluna.AddChild(_salvo);
        _objetivo = new VBoxContainer { Visible = false, CustomMinimumSize = new Vector2(276, 0), MouseFilter = Control.MouseFilterEnum.Ignore };
        _objetivo.AddThemeConstantOverride("separation", 5);
        coluna.AddChild(_objetivo);
        _objetivo.AddChild(new HSeparator());
        _titulo = Paleta.Rotulo("", Paleta.AmbarAlerta, 16, Paleta.AdwaitaSansNegrito);
        _passo = Paleta.Rotulo("", t.Texto, 15, Paleta.AdwaitaSans);
        _prazo = Paleta.Rotulo("", t.Texto, 13, Paleta.AdwaitaMono);
        _objetivo.AddChild(_titulo);
        _objetivo.AddChild(_passo);
        _objetivo.AddChild(_prazo);

        _avisos = new VBoxContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
        _avisos.AddThemeConstantOverride("separation", 8);
        _avisos.SetAnchorsPreset(Control.LayoutPreset.TopRight);
        _avisos.OffsetRight = -16;
        _avisos.OffsetTop = 16;
        AddChild(_avisos);

        // Lembretes também precisam aparecer sobre o celular e o MouriscoOS.
        var camada = new CanvasLayer { Layer = 12 };
        AddChild(camada);
        _compromissos = new VBoxContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
        _compromissos.SetAnchorsPreset(Control.LayoutPreset.CenterTop);
        _compromissos.OffsetLeft = -190;
        _compromissos.OffsetRight = 190;
        _compromissos.OffsetTop = 44;
        camada.AddChild(_compromissos);

        void AjustarPainel()
        {
            var largura = GetViewport().GetVisibleRect().Size.X;
            var estreito = largura < 920;
            var minimo = Mathf.Min(276, largura * .5f - 72);
            _experiencia.CustomMinimumSize = new Vector2(minimo, 6);
            _objetivo.CustomMinimumSize = new Vector2(minimo, 0);
            _nivel.Visible = _experiencia.Visible = !estreito;
            painel.Position = estreito ? new Vector2(6, 6) : new Vector2(16, 16);
            painel.ResetSize();
            _avisos.OffsetLeft = estreito ? -302 : -380;
        }
        AjustarPainel();
        GetViewport().SizeChanged += AjustarPainel;
        TreeExiting += () => GetViewport().SizeChanged -= AjustarPainel;
    }

    public void Acompanhar(Orientacao? guia, JornadaDemo? historia, AlvoGuia? alvo)
    {
        _marcador.Apontar(alvo);
        _objetivo.Visible = guia is not null || historia is not null;
        if (guia is null && historia is null) return;
        _titulo.Text = guia?.Chamado.Titulo ?? historia!.Titulo;
        _passo.Text = guia is null ? historia!.Instrucao : $"{guia.Passo}/3 · {guia.Instrucao}";
        _prazo.Text = guia is null ? Partida.Atual.Passos.Concluido ? "[C] Celular · [J] Chamados" : "Tutorial · relógio pausado" : $"{guia.Tempo} · [J] Detalhes";
        _prazo.Text = Entradas.Instrucao(_prazo.Text);
        _passo.Text = Entradas.Instrucao(_passo.Text);
        if (guia is { MinutosRestantes: <= 30 }) _prazo.Text = "Urgente · " + _prazo.Text;
        _prazo.AddThemeColorOverride("font_color", guia is { MinutosRestantes: <= 30 } ? Paleta.AmbarAlerta : Paleta.RebocoGasto);
    }

    static StyleBoxFlat CaixaHud(Color fundo, Color borda, int espessuraBorda = 1)
    {
        var s = TemaMourisco.Caixa(new Color(fundo, 0.9f), TemaMourisco.RaioJanela, 14, 10);
        s.BorderColor = borda;
        s.SetBorderWidthAll(espessuraBorda);
        s.ShadowColor = new Color(0, 0, 0, 0.35f);
        s.ShadowSize = 8;
        s.ShadowOffset = new Vector2(0, 2);
        return s;
    }

    public void IndicarSave(int espaco)
    {
        _salvo.Text = $"Progresso salvo · espaço {espaco}";
        _salvo.Visible = true;
        _tempoSave = 2;
    }

    public override void _Process(double delta)
    {
        if (_tempoSave > 0 && (_tempoSave -= delta) <= 0) _salvo.Visible = false;
    }

    public void Mostrar(Rotina r)
    {
        _relogio.Text = r.Relogio;
        _nivel.Text = $"Nível {r.Nivel} · {r.Experiencia % Rotina.ExperienciaPorNivel}/{Rotina.ExperienciaPorNivel} exp.";
        _experiencia.Value = r.Experiencia % Rotina.ExperienciaPorNivel;
        var pendentes = r.Chamados.Count(c => c.Pendente);
        _reputacao.Text = $"Reputação {r.Reputacao}%"
            + (pendentes > 0 ? $" · {pendentes} chamado{(pendentes > 1 ? "s" : "")}" : "")
            + (r.NaoLidas > 0 ? $"\n{r.NaoLidas} não lida{(r.NaoLidas > 1 ? "s" : "")}" : "");
    }

    /// <summary>Aviso que some sozinho, como a notificação "Nova oferta de emprego" do IT.</summary>
    ulong _quadro;
    Aviso? _destaque;
    int _quantidade;
    PanelContainer? _cartao;

    VBoxContainer? _avisosEstacao;

    internal void DestinarAvisos(VBoxContainer? destino)
    {
        _avisosEstacao = destino;
        _compromissos.Visible = destino is null;
    }

    // Uma ação pode concluir um objetivo e liberar novos pedidos no mesmo quadro.
    public void Notificar(Aviso aviso, int quantidade)
    {
        var quadro = Engine.GetProcessFrames();
        if (_quadro != quadro || _destaque is null)
        {
            _quadro = quadro;
            _quantidade = 0;
            _destaque = aviso;
        }
        else
        {
            if (aviso.Prioridade() > _destaque.Prioridade()) _destaque = aviso;
            if (IsInstanceValid(_cartao)) _cartao!.QueueFree();
        }
        _quantidade += quantidade;
        var mais = _quantidade > 1 ? $" · +{_quantidade - 1} na central" : "";
        _cartao = Avisar(_destaque.Titulo() + mais, _destaque.Detalhe(), Central.Cor(_destaque.Tipo), compromisso: true, tipo: _destaque.Tipo);
    }

    public PanelContainer Avisar(string titulo, string texto, Color cor, bool compromisso = false, TipoAviso? tipo = null)
    {
        var desktop = compromisso && IsInstanceValid(_avisosEstacao);
        var pilha = desktop ? _avisosEstacao! : compromisso ? _compromissos : _avisos;
        var t = TemaMourisco.EscuroPadrao;
        var caixa = new PanelContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
        if (desktop)
        {
            // Herda o tema da estação inclusive durante a exibição de um aviso.
            caixa.ThemeTypeVariation = tipo switch
            {
                TipoAviso.Tecnico or TipoAviso.Atraso => "AvisoErro",
                TipoAviso.Conclusao or TipoAviso.Atividade => "AvisoSucesso",
                _ => "AvisoAlerta",
            };
        }
        else
        {
            caixa.Theme = t.Montar(15);
            caixa.AddThemeStyleboxOverride("panel", CaixaHud(t.FundoJanela, cor, 2));
        }
        var coluna = new VBoxContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
        coluna.AddThemeConstantOverride("separation", 4);
        var cabecalho = Paleta.Rotulo(titulo, cor, 15, desktop ? TemaMourisco.Seminegrito : Paleta.AdwaitaSansNegrito);
        var detalhe = Paleta.Rotulo(Entradas.Instrucao(texto), t.Texto, 14, desktop ? TemaMourisco.Sans : Paleta.AdwaitaSans);
        if (desktop)
        {
            cabecalho.RemoveThemeColorOverride("font_color");
            detalhe.RemoveThemeColorOverride("font_color");
            cabecalho.MaxLinesVisible = 1;
            detalhe.MaxLinesVisible = 4;
            detalhe.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;
        }
        coluna.AddChild(cabecalho);
        coluna.AddChild(detalhe);
        caixa.AddChild(coluna);
        foreach (var antigo in pilha.GetChildren().Where(n => !n.IsQueuedForDeletion()).SkipLast(desktop ? 0 : 1))
            antigo.QueueFree();
        pilha.AddChild(caixa);
        GetTree().CreateTimer(SegundosAviso).Timeout += () => { if (IsInstanceValid(caixa)) caixa.QueueFree(); };
        return caixa;
    }
}
