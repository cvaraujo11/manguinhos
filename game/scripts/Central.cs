using System.Linq;
using Godot;
using Manguinhos.Motor;

namespace Manguinhos.Jogo;

/// <summary>Consulta o diário da partida sem deixar o relógio ou os atalhos da tela anterior ativos.</summary>
public partial class Central : CanvasLayer
{
    Control? _foco;
    VBoxContainer _lista = null!;
    ScrollContainer _rolagem = null!;
    Button[] _abas = [];
    Button _ler = null!;
    int _aba;

    public static Color Cor(TipoAviso tipo) => tipo switch
    {
        TipoAviso.Tecnico or TipoAviso.Atraso => new("ff907b"),
        TipoAviso.Indisponivel or TipoAviso.Incompleto or TipoAviso.Prazo => Paleta.AmbarAlerta,
        TipoAviso.Conclusao => Paleta.Fosforo,
        TipoAviso.Atividade => Paleta.RebocoGasto,
        _ => Paleta.AzulEstacao,
    };

    public override void _Ready()
    {
        ProcessMode = ProcessModeEnum.Always;
        var t = TemaMourisco.EscuroPadrao;
        var fundo = new ColorRect { Color = new Color(0, 0, 0, .72f), Theme = t.Montar(16) };
        AddChild(fundo);
        fundo.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        var centro = new CenterContainer();
        fundo.AddChild(centro);
        centro.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        var painel = new PanelContainer();
        painel.AddThemeStyleboxOverride("panel", t.CaixaJanela());
        centro.AddChild(painel);
        var margem = new MarginContainer();
        foreach (var lado in new[] { "left", "right", "top", "bottom" })
            margem.AddThemeConstantOverride("margin_" + lado, 14);
        painel.AddChild(margem);
        var coluna = new VBoxContainer();
        coluna.AddThemeConstantOverride("separation", 10);
        margem.AddChild(coluna);
        coluna.AddChild(Paleta.Rotulo("Central de notificações", t.Texto, 22, Paleta.AdwaitaSansNegrito));
        var abas = new HBoxContainer();
        coluna.AddChild(abas);
        _abas = new[] { "Novas", "Histórico", "Por dia" }.Select((texto, i) =>
        {
            var b = new Button { Text = texto, ToggleMode = true, SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
            b.Pressed += () => Mostrar(i);
            abas.AddChild(b);
            return b;
        }).ToArray();
        _rolagem = new ScrollContainer
        {
            SizeFlagsVertical = Control.SizeFlags.ExpandFill, FollowFocus = true,
            HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled,
        };
        coluna.AddChild(_rolagem);
        _lista = new VBoxContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        _lista.AddThemeConstantOverride("separation", 7);
        _rolagem.AddChild(_lista);
        var rodape = new HBoxContainer();
        coluna.AddChild(rodape);
        _ler = new Button { Text = "Marcar todas como lidas", SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        _ler.Pressed += () =>
        {
            Partida.Atual.Dia.MarcarLidas();
            Mostrar(1);
            _abas[1].GrabFocus();
        };
        rodape.AddChild(_ler);
        var fechar = new Button { Text = "Voltar (Esc)" };
        fechar.Pressed += Fechar;
        rodape.AddChild(fechar);
        void Ajustar() => painel.CustomMinimumSize = (fundo.Size - new Vector2(24, 24)).Min(new Vector2(600, 540));
        fundo.Resized += Ajustar;
        Ajustar();
    }

    public void Abrir(int aba = -1)
    {
        if (Visible) return;
        _foco = GetViewport().GuiGetFocusOwner();
        GetTree().Paused = true;
        Visible = true;
        Mostrar(aba < 0 ? Partida.Atual.Dia.Rotina.Diario.Novos > 0 ? 0 : 1 : aba);
        _abas[_aba].GrabFocus();
    }

    void Fechar()
    {
        Visible = false;
        GetTree().Paused = false;
        if (IsInstanceValid(_foco) && _foco!.IsVisibleInTree()) _foco.GrabFocus();
    }

    void AbrirDestino(Aviso aviso)
    {
        Visible = false;
        GetTree().Paused = false;
        var cena = GetTree().CurrentScene;
        static Estacao? AcharEstacao(Node n) => n as Estacao ?? n.GetChildren().Select(AcharEstacao).FirstOrDefault(e => e is not null);
        if (cena is not null && AcharEstacao(cena) is { Aberta: true } estacao)
        {
            estacao.AbrirDestinoAviso(aviso);
            return;
        }
        if (IntegracaoApps.DestinoAviso(aviso) is { } dest)
        {
            var rotina = Partida.Atual.Dia.Rotina;
            var appCelular = dest.App switch
            {
                IntegracaoApps.AppPapo => "papo",
                IntegracaoApps.AppCorreio when dest.Detalhe == "caixa" || (dest.Detalhe is not null && rotina.Caixa.Any(m => m.Id == dest.Detalhe)) => "email",
                IntegracaoApps.AppCorreio => "chamados",
                _ => null,
            };
            var detalheCelular = dest.Detalhe is "caixa" or "chamados" ? null : dest.Detalhe;
            if (appCelular is not null) Partida.Atual.Celular.AbrirAppExterna(appCelular, detalheCelular);
        }
    }

    public override void _Input(InputEvent evento)
    {
        if (!Visible || evento is not InputEventKey { Pressed: true } k) return;
        if (k.Keycode == Key.Escape) Fechar();
        else if (k.Keycode is Key.Pageup or Key.Pagedown)
            _rolagem.ScrollVertical += (int)(_rolagem.Size.Y * .8f) * (k.Keycode == Key.Pagedown ? 1 : -1);
        else return;
        GetViewport().SetInputAsHandled();
    }

    void Mostrar(int aba)
    {
        _aba = aba;
        var rotina = Partida.Atual.Dia.Rotina;
        var diario = rotina.Diario;
        _abas[0].Text = $"Novas ({diario.Novos})";
        for (var i = 0; i < _abas.Length; i++) _abas[i].SetPressedNoSignal(i == aba);
        _ler.Disabled = diario.Novos == 0;
        foreach (var no in _lista.GetChildren()) { _lista.RemoveChild(no); no.QueueFree(); }
        _rolagem.ScrollVertical = 0;
        void Linha(string titulo, string texto, Color cor, Aviso? origem = null)
        {
            if (_lista.GetChildCount() > 0) _lista.AddChild(new HSeparator());
            var cab = new HBoxContainer();
            var tRot = Paleta.Rotulo(titulo, cor, 16, Paleta.AdwaitaSansNegrito);
            tRot.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
            cab.AddChild(tRot);
            if (origem is not null && IntegracaoApps.DestinoAviso(origem) is not null && IntegracaoApps.DestinoDisponivel(origem, rotina))
            {
                var avisoLocal = origem;
                var abrir = new Button { Text = "Abrir", TooltipText = "Ir para o aplicativo relacionado" };
                abrir.Pressed += () => AbrirDestino(avisoLocal);
                cab.AddChild(abrir);
            }
            _lista.AddChild(cab);
            _lista.AddChild(Paleta.Rotulo(texto, TemaMourisco.EscuroPadrao.Texto, 16));
        }
        if (aba == 2)
        {
            if (!rotina.FimDaDemo)
                Linha("Hoje · até agora", diario.Balanco(rotina.Dia).Texto(), Paleta.Fosforo);
            foreach (var dia in diario.Dias.OrderByDescending(d => d.Dia).Where(d => d.Dia < rotina.Dia))
                Linha("Dia encerrado", dia.Texto(), Paleta.AzulEstacao);
        }
        else
        {
            foreach (var a in diario.Itens.Reverse().Take(aba == 0 ? diario.Novos : Diario.Limite))
                Linha($"Dia {a.Minuto / Calendario.MinutosNoDia + 1} · {a.Minuto / 60 % 24:00}:{a.Minuto % 60:00}    {a.Titulo()}", a.Detalhe(), Cor(a.Tipo), a);
        }
        if (_lista.GetChildCount() == 0)
            Linha(aba == 0 ? "Tudo em dia" : "Sem registros", "As próximas atividades aparecerão aqui.", Paleta.Fosforo);
    }
}
