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
        _painelEstado = new PanelContainer { Visible = false };
        _raiz.AddChild(_painelEstado);
        _painelEstado.SetAnchorsPreset(Control.LayoutPreset.TopRight);
        _painelEstado.OffsetLeft = -350;
        _painelEstado.OffsetRight = -12;
        _painelEstado.OffsetTop = 42;
        var corpo = new VBoxContainer();
        corpo.AddThemeConstantOverride("separation", 14);
        _painelEstado.AddChild(corpo);
        _textoEstado = TextoDesktop("");
        corpo.AddChild(_textoEstado);
        Botao(corpo, "Central de notificações", () => Partida.Atual.CentralAvisos.Abrir());
        Botao(corpo, "Configurações de rede", () => { _painelEstado.Visible = false; AbrirConfiguracoes("Rede"); });
        Botao(corpo, "Fechar", () => _painelEstado.Visible = false);

        _notificacaoDesktop = new PanelContainer { Visible = false, CustomMinimumSize = new Vector2(330, 0) };
        _raiz.AddChild(_notificacaoDesktop);
        _notificacaoDesktop.SetAnchorsPreset(Control.LayoutPreset.TopRight);
        _notificacaoDesktop.OffsetLeft = -350;
        _notificacaoDesktop.OffsetRight = -12;
        _notificacaoDesktop.OffsetTop = 42;
        var aviso = new VBoxContainer();
        _notificacaoDesktop.AddChild(aviso);
        _abrirNotificacao = new Button { Alignment = HorizontalAlignment.Left, AutowrapMode = TextServer.AutowrapMode.WordSmart, CustomMinimumSize = new Vector2(290, 0) };
        _abrirNotificacao.Pressed += () => { _abasCorreio.CurrentTab = _notificacaoEhChamado ? 1 : 0; _janCorreio.Mostrar(); AtualizarCorreioDesktop(); _notificacaoDesktop.Visible = false; };
        aviso.AddChild(_abrirNotificacao);
        Botao(aviso, "Dispensar", () => _notificacaoDesktop.Visible = false);
    }

    void AlternarEstadoDesktop()
    {
        AtualizarEstadoDesktop();
        _painelEstado.Visible = !_painelEstado.Visible;
        _notificacaoDesktop.Visible = false;
        _painelEstado.MoveToFront();
    }

    void AtualizarEstadoDesktop()
    {
        AtualizarContextoEstacao();
        if (_botaoRede is null) return;
        var (link, rede) = RedeDesktop();
        _botaoRede.Icon = Paleta.Icone(link ? "lan" : "lan-x");
        _botaoRede.TooltipText = $"{Homelab.DaMaquina(_pcDesktop).Nome} · {(rede ? "Rede local disponível" : link ? "Enlace com sinal; rede indisponível" : "Sem sinal no cabo")}\nClique para detalhes";
        if (_textoEstado is null) return;
        _textoEstado.Text = ResumoRedeDesktop();
        _painelEstado.AddThemeStyleboxOverride("panel", CaixaSobrepostaDesktop());
        _notificacaoDesktop.AddThemeStyleboxOverride("panel", CaixaSobrepostaDesktop());
    }

    StyleBoxFlat CaixaSobrepostaDesktop()
    {
        var caixa = TemaMourisco.Caixa(_cores.FundoVista, 12, 18, 16);
        caixa.ShadowColor = _cores.Sombra;
        caixa.ShadowSize = 12;
        caixa.BorderColor = _cores.Borda;
        caixa.SetBorderWidthAll(1);
        return caixa;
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
        _tempoNotificacao = 7;
    }

    void AtualizarTempoDesktop(double delta)
    {
        if (!_notificacaoDesktop.Visible) return;
        _tempoNotificacao -= delta;
        if (_tempoNotificacao <= 0) _notificacaoDesktop.Visible = false;
    }
}
