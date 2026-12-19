using System;
using System.Linq;
using Godot;
using Manguinhos.Motor;

namespace Manguinhos.Jogo;

public partial class Estacao
{
    MaquinaId _pcDesktop;
    Dia _diaDesktop = null!;
    PanelContainer _painelEstado = null!, _notificacaoDesktop = null!;
    readonly VBoxContainer _avisosEstacao = new() { Name = "AvisosEstacao", MouseFilter = Control.MouseFilterEnum.Ignore };
    Label _textoEstado = null!;
    Button _abrirNotificacao = null!;
    double _tempoNotificacao;
    bool _notificacaoEhChamado;

    (bool Link, bool Rede) RedeDesktop()
    {
        if (EhDoTelecentro) return (true, Computadores.RedeDisponivel(Mundo, Computador));
        if (EhOPcDeCasa) return (Mundo.CaboPcConectado, Mundo.CaboPcConectado && Mundo.RoteadorLigado);
        if (EhDoLaboratorio)
        {
            var link = LaboratorioColegio.TemLink(Mundo.Laboratorio, _pcDesktop);
            return (link, link);
        }
        return (true, !Mundo.Grafica.RoteadorTravado);
    }

    string ResumoRedeDesktop()
    {
        var (link, rede) = RedeDesktop();
        var pc = Homelab.DaMaquina(_pcDesktop);
        return $"{pc.Nome}\nIP configurado: {pc.Ip}\n\nEnlace cabeado: {(link ? "com sinal" : "sem sinal")}\nRede local: {(rede ? "disponível" : "sem comunicação")}\n{EstadoServicoDesktop()}";
    }

    string EstadoServicoDesktop()
    {
        if (!EhOPcDeCasa) return "Serviços: consulte as ferramentas da estação";
        if (Mundo.UltimaEvidencia is not { } e || e.Geracao != Mundo.Geracao || e.Origem != MaquinaId.Pc || e.Url != Homelab.UrlPortal)
            return "Portal: sem teste atual pelo nome";
        return e.Status == 200 && e.PortalIdentificado ? "Portal: identificado no último teste" : e.Status == 0 ? "Portal: último teste sem resposta" : "Portal: resposta não identificou o serviço";
    }

    void MontarEstadoDesktop()
    {
        _raiz.AddChild(_avisosEstacao);
        _avisosEstacao.MinimumSizeChanged += AjustarSobreposicoes;
        _raiz.Resized += AjustarSobreposicoes;
        _painelEstado = new PanelContainer { Visible = false };
        _raiz.AddChild(_painelEstado);
        var corpo = CorpoFlutuante(_painelEstado);
        MontarContextoEstacao(corpo);
        _botaoConta = Botao(corpo, "", AlternarConta);
        _textoEstado = TextoDesktop("");
        corpo.AddChild(_textoEstado);
        Botao(corpo, "Central de notificações", () => Partida.Atual.CentralAvisos.Abrir());
        Botao(corpo, "Configurações de rede", () => { _painelEstado.Visible = false; AbrirConfiguracoes("Rede"); });
        Botao(corpo, "Fechar", AlternarEstadoDesktop);

        _notificacaoDesktop = new PanelContainer { Visible = false, CustomMinimumSize = new Vector2(330, 0) };
        _raiz.AddChild(_notificacaoDesktop);
        var aviso = CorpoFlutuante(_notificacaoDesktop);
        _abrirNotificacao = new Button { Alignment = HorizontalAlignment.Left, AutowrapMode = TextServer.AutowrapMode.WordSmart, CustomMinimumSize = new Vector2(290, 0) };
        _abrirNotificacao.Pressed += () => { _abasCorreio.CurrentTab = _notificacaoEhChamado ? 1 : 0; _janCorreio.Mostrar(); AtualizarCorreioDesktop(); _notificacaoDesktop.Visible = false; };
        aviso.AddChild(_abrirNotificacao);
        Botao(aviso, "Dispensar", () => _notificacaoDesktop.Visible = false);
    }

    void AlternarEstadoDesktop()
    {
        AtualizarEstadoDesktop();
        FecharMenuAplicativos(devolverFoco: false);
        _painelEstado.Visible = !_painelEstado.Visible;
        _notificacaoDesktop.Visible = false;
        _painelEstado.MoveToFront();
        AjustarSobreposicoes();
        if (_painelEstado.Visible) _botaoConta.GrabFocus();
        else _botaoRede.GrabFocus();
    }

    void AtualizarEstadoDesktop()
    {
        AtualizarContextoEstacao();
        if (_botaoRede is null) return;
        var (link, rede) = RedeDesktop();
        _botaoRede.Text = TerminalProdutividade.HostMaquina(_pcDesktop);
        _botaoRede.Icon = Paleta.Icone(link ? "lan" : "lan-x");
        _botaoRede.TooltipText = $"{Homelab.DaMaquina(_pcDesktop).Nome} · {(rede ? "Rede local disponível" : link ? "Enlace com sinal; rede indisponível" : "Sem sinal no cabo")}\nClique para detalhes";
        if (_textoEstado is null) return;
        _textoEstado.Text = ResumoRedeDesktop();
        _botaoRede.AddThemeColorOverride("icon_normal_color", rede ? TemaMourisco.EscuroPadrao.Secundario : Colors.White);
        _painelEstado.AddThemeStyleboxOverride("panel", CaixaSobrepostaDesktop());
        _notificacaoDesktop.AddThemeStyleboxOverride("panel", _cores.CartaoAviso(_notificacaoEhChamado ? _cores.Alerta : _cores.Sucesso));
    }

    StyleBoxFlat CaixaSobrepostaDesktop() => _cores.Sobreposicao();

    static VBoxContainer CorpoFlutuante(PanelContainer painel)
    {
        var rolagem = new ScrollContainer { FollowFocus = true, HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled };
        painel.AddChild(rolagem);
        var corpo = new VBoxContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        corpo.AddThemeConstantOverride("separation", 8);
        rolagem.AddChild(corpo);
        return corpo;
    }

    Rect2 LimitesVisiveis()
    {
        var rolagem = (ScrollContainer)_envolventeDesktop.GetParent();
        var origem = new Vector2(rolagem.ScrollHorizontal, rolagem.ScrollVertical) / _raiz.Scale;
        // Uma barra oculta conserva a última página rolável ao ampliar a janela.
        var h = rolagem.GetHScrollBar();
        var v = rolagem.GetVScrollBar();
        var tamanho = (rolagem.Size - new Vector2(v.Visible ? v.Size.X : 0, h.Visible ? h.Size.Y : 0)) / _raiz.Scale;
        var topo = Mathf.Max(0, TemaMourisco.AlturaPainel - origem.Y);
        return new Rect2(origem + new Vector2(12, topo + 12), (tamanho - new Vector2(24, topo + 24)).Max(Vector2.Zero));
    }

    void AjustarSobreposicoes()
    {
        if (_menuContextoDesktop is null) return;
        var limites = LimitesVisiveis();
        _avisosEstacao.Size = new Vector2(Mathf.Min(350, limites.Size.X), 0);
        _avisosEstacao.Position = new Vector2(limites.End.X - _avisosEstacao.Size.X, limites.Position.Y);
        if (_menuAplicativos.Visible) AjustarMenuAplicativos();
        if (_menuContextoDesktop.Visible) PosicionarMenuContexto();
        foreach (var painel in new[] { _painelEstado, _notificacaoDesktop })
        {
            if (!painel.Visible) continue;
            painel.Size = new Vector2(350, painel == _painelEstado ? 440 : 132).Min(limites.Size);
            painel.Position = new Vector2(limites.End.X - painel.Size.X, limites.Position.Y);
        }
    }

    void MontarRedeConfiguracoes()
    {
        _paginaConfiguracoes.AddChild(TextoDesktop(ResumoRedeDesktop()));
        _paginaConfiguracoes.AddChild(TextoDesktop("O enlace, a rede local e o acesso a um serviço são verificações diferentes. Use o Terminal para testar a partir da máquina certa.", true));
        Botao(_paginaConfiguracoes, "Abrir ferramentas de rede", () => { _janRede.Mostrar(); AtualizarRede(); }, sugerido: true);
        Botao(_paginaConfiguracoes, "Abrir Terminal", () => { _janTerminal.Mostrar(); _entrada.GrabFocus(); });
    }

    object? _caixaPapoVista;
    void AoMudarRotinaDesktop(Rotina rotina)
    {
        AtualizarCorreioDesktop();
        if (Aberta) AtualizarTextoObjetivo();
        if (ReferenceEquals(_caixaPapoVista, rotina.Caixa)) return;
        _caixaPapoVista = rotina.Caixa;
        AgendarPapo();
    }

    void AoChegarDesktop(string de, string assunto, bool chamado)
    {
        if (!Aberta || !ContaConectada || de == AppPapo.RemetenteMae) return;
        _notificacaoEhChamado = chamado;
        _abrirNotificacao.Text = $"{(chamado ? "Novo chamado" : "Novo e-mail")} · {de}\n{assunto}";
        _notificacaoDesktop.Visible = true;
        _notificacaoDesktop.MoveToFront();
        _painelEstado.Visible = false;
        AtualizarEstadoDesktop();
        AjustarSobreposicoes();
        _tempoNotificacao = 7;
    }

    void AtualizarTempoDesktop(double delta)
    {
        _avisosEstacao.Visible = !_painelEstado.Visible && !_notificacaoDesktop.Visible && !_menuAplicativos.Visible && !_menuContextoDesktop.Visible;
        if (!_notificacaoDesktop.Visible) return;
        _tempoNotificacao -= delta;
        if (_tempoNotificacao <= 0) _notificacaoDesktop.Visible = false;
    }
}
