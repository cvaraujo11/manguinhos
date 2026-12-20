using Godot;
using Manguinhos.Motor;

namespace Manguinhos.Jogo;

public partial class Estacao
{
    AppPapo _papoPc = null!;
    ContextoCelular _contextoPapoPc = null!;
    VBoxContainer _corpoPapo = null!;
    ScrollContainer _rolagemPapo = null!;
    Button _voltarPapo = null!;
    Label _seloPapo = null!;
    bool _papoAgendado;

    void MontarPapo(Container corpo)
    {
        var partida = Partida.Atual;
        _papoPc = new AppPapo(CanalCobra.Pc, partida.Celular.Papo.Leituras, () => _cores, () => _preferencias.Texto,
            texto =>
            {
                if (!ContaConectada) return;
                var e = Computadores.Estado(Mundo, Computador);
                if (e.RascunhoPapo == texto) return;
                _guardandoDesktop = true;
                try { partida.Aplicar(new Acao.GuardarEstacao(Computador, e with { RascunhoPapo = texto })); }
                finally { _guardandoDesktop = false; }
            });
        _contextoPapoPc = new ContextoCelular
        {
            Mundo = () => Mundo, Estado = () => partida.Passos,
            ResponderGrafica = id => partida.MudarPassos(partida.Passos.Responder(id)),
            Aplicar = acao => Aplicar(acao), IrPara = partida.IrPara,
            Redesenhar = AgendarPapo,
            AbrirApp = (app, detalhe) => { if (app == "papo") AbrirPapo(detalhe); },
            AbrirReferencia = r => AbrirReferencia(r, _janPapo),
            CelularVisivel = () => Aberta && _janPapo.Visible && ContaConectada,
            MaquinaAtual = () => Computador,
            Dono = this, Dia = partida.Dia,
        };
        _voltarPapo = new Button { Text = "‹ Conversas", SizeFlagsHorizontal = Control.SizeFlags.ShrinkBegin };
        _voltarPapo.Pressed += () => { _papoPc.Voltar(); AtualizarPapo(); };
        corpo.AddChild(_voltarPapo);
        _rolagemPapo = new ScrollContainer { HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled, SizeFlagsVertical = Control.SizeFlags.ExpandFill };
        corpo.AddChild(_rolagemPapo);
        _corpoPapo = new VBoxContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        _corpoPapo.AddThemeConstantOverride("separation", 10);
        _rolagemPapo.AddChild(_corpoPapo);
        _papoPc.Leituras.Mudou += AgendarPapo;
        _janPapo.VisibilityChanged += AgendarPapo;
    }

    void MontarSeloPapo(Button botao)
    {
        _seloPapo = new Label { HorizontalAlignment = HorizontalAlignment.Center, MouseFilter = Control.MouseFilterEnum.Ignore };
        _seloPapo.AddThemeFontSizeOverride("font_size", 11);
        _seloPapo.AddThemeColorOverride("font_color", Colors.White);
        _seloPapo.AddThemeStyleboxOverride("normal", TemaMourisco.Caixa(Color.FromHtml("#a3452e"), 8, 4, 1));
        botao.AddChild(_seloPapo);
        _seloPapo.SetAnchorsPreset(Control.LayoutPreset.TopRight);
        _seloPapo.OffsetLeft = -20;
        _seloPapo.OffsetRight = 3;
        _seloPapo.OffsetTop = -4;
    }

    void AbrirPapo(string? contato = null)
    {
        _papoPc.Focar(contato);
        _janPapo.Mostrar();
        AtualizarPapo();
    }

    void AgendarPapo()
    {
        if (_papoAgendado || !IsInsideTree()) return;
        _papoAgendado = true;
        Callable.From(() => { _papoAgendado = false; AtualizarPapo(); }).CallDeferred();
    }

    void AtualizarPapo(bool forcar = false)
    {
        if (_corpoPapo is null) return;
        if (!ContaConectada)
        {
            if (_seloPapo is not null) _seloPapo.Visible = false;
            _voltarPapo.Visible = false;
            LimparDesktop(_corpoPapo);
            _corpoPapo.AddChild(TextoDesktop("Entre com sua conta no painel superior para acessar suas conversas.", true));
            return;
        }
        var naoLidas = _papoPc.Selo(_contextoPapoPc);
        if (_seloPapo is not null)
        {
            _seloPapo.Text = naoLidas > 99 ? "99+" : naoLidas.ToString();
            _seloPapo.Visible = naoLidas > 0;
        }
        // Uma conversa escondida não marca mensagens como lidas.
        if (!Aberta || !_janPapo.Visible) return;
        _papoPc.GuardarFoco();
        LimparDesktop(_corpoPapo);
        _papoPc.Montar(_corpoPapo, _contextoPapoPc);
        _voltarPapo.Visible = _papoPc.RolarParaFim;
        if (!_papoPc.RolarParaFim) _rolagemPapo.ScrollVertical = 0;
        else Callable.From(() => _rolagemPapo.ScrollVertical = (int)_rolagemPapo.GetVScrollBar().MaxValue).CallDeferred();
    }
}
