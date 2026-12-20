using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Manguinhos.Motor;

namespace Manguinhos.Jogo;

/// <summary>
/// Celular da protagonista, aberto com [C]: barra de status, tela inicial, recentes e seis apps (Papo, Chamados, Mapa,
/// E-mail, Horário e Som, em game/scripts/celular/). Faz o papel do tablet do IT Specialist Simulator. Com o celular
/// guardado, avisos entram pela borda da tela e [C] abre direto no app do aviso. Mora no autoload
/// <see cref="Partida"/>, então segue aberto no mesmo app quando a protagonista troca de lugar.
/// </summary>
public partial class Celular : CanvasLayer
{
    /// <summary>Bateria cosmética: cai devagar com o relógio do jogo, sem regra no motor.</summary>
    const int MinutosPorPontoDeBateria = 12;
    const int LimitePilha = 12;
    const int MargemFimRolagem = 36;

    sealed class SessaoApp
    {
        public int ScrollVertical { get; set; }
        public bool NoFim { get; set; } = true;
    }

    readonly List<AppCelular> _apps = new()
    {
        new AppPapo(), new AppChamados(), new AppMapa(), new AppEmail(), new AppHorario(), new AppSom(),
    };
    public AppPapo Papo => _apps.OfType<AppPapo>().Single();
    public IReadOnlyList<AppCelular> Aplicativos => _apps;
    public IReadOnlyList<string> Recentes => _recentes;
    public string? AppAtualId => _mostrandoRecentes ? "recentes" : _app?.Id;
    public bool MostrandoRecentes => _mostrandoRecentes;

    Control _aparelho = null!;
    BarraStatus _barra = null!;
    FundoTela _fundo = null!;
    PanelContainer _folha = null!;
    ScrollContainer _rolagem = null!;
    VBoxContainer _corpo = null!;
    NotificacaoBorda _notificacao = null!;
    Button _btnVoltar = null!;
    Button _btnInicio = null!;
    Button _btnRecentes = null!;
    Button _btnGuardar = null!;

    // Controles do Início atualizados no lugar em ticks de minuto sem reconstruir nem roubar foco.
    Label? _horaInicio;
    Label? _dataInicio;

    ContextoCelular _contexto = null!;
    Func<Mundo> _mundo = null!;
    Func<PrimeirosPassos> _estado = null!;
    Func<bool> _bloqueado = () => false;
    Dia? _dia;
    object? _visto;
    bool _vistoConfigurado;

    AppCelular? _app;
    bool _mostrandoRecentes;
    (string? App, string? Detalhe)? _retornoRecentes;
    (string App, string? Detalhe)? _aviso;
    int _cobraAvisada;
    bool _graficaAvisada;
    int _versaoRender;
    Tween? _pulsoTween;
    Vector2 _posicaoBaseOffsets;

    // Estado transitório de navegação e sessão (zerado em Reiniciar / troca de partida).
    readonly List<string> _recentes = new();
    readonly Stack<(string? App, string? Detalhe)> _pilhaNavegacao = new();
    readonly Dictionary<string, SessaoApp> _sessoes = new();

    Action? _aoMudarMusica;
    Action<Rotina>? _aoMudarDia;
    Action<string, string, bool>? _aoChegar;
    Action? _aoMudarOpcoes;
    Action? _aoRedimensionar;
    Action<bool>? _aoVibrar;

    public bool Aberto { get; private set; }
    public bool PulsoVisualAtivo { get; private set; }

    /// <summary>
    /// Prioridade do chamado ativo:
    /// 1) <see cref="Rotina.ChamadoFixado"/>, se ainda <see cref="EstadoChamado.EmAndamento"/>;
    /// 2) caso contrário, o chamado <see cref="EstadoChamado.EmAndamento"/> de prazo mais próximo (desempate: ordem da lista).
    /// </summary>
    public static Chamado? ResolverChamadoAtivo(Rotina? rotina, out bool fixado)
    {
        fixado = false;
        if (rotina is null) return null;
        if (rotina.ChamadoFixado is { } idFixado &&
            rotina.Chamados.FirstOrDefault(c => c.Id == idFixado && c.Estado == EstadoChamado.EmAndamento) is { } cf)
        {
            fixado = true;
            return cf;
        }
        return rotina.Chamados
            .Where(c => c.Estado == EstadoChamado.EmAndamento)
            .OrderBy(c => c.Prazo)
            .FirstOrDefault();
    }

    public void AbrirAppExterna(string id, string? detalhe = null)
    {
        if (_bloqueado()) return;
        if (_apps.All(a => a.Id != id))
        {
            _aviso = null;
            if (!Aberto) Abrir();
            else { IrParaInicio(); }
            return;
        }
        // Destino explícito tem prioridade sobre aviso pendente e sessão anterior.
        _app?.AoOcultar();
        _aviso = null;
        _mostrandoRecentes = false;
        _retornoRecentes = null;
        _pilhaNavegacao.Clear();
        Escolher(id, detalhe, registrarRecente: true);
        if (!Aberto)
        {
            Sons.Atual?.TocarClique();
            _notificacao.EsconderImediato();
            _aparelho.Visible = Aberto = true;
            Input.MouseMode = Input.MouseModeEnum.Visible;
            AtualizarBarra();
        }
        Redesenhar();
    }

    /// <summary>Liga o celular à partida (autoload): ele anda com a protagonista de uma cena para outra.</summary>
    public void Configurar(Partida partida)
    {
        var dia = partida.Dia;
        _dia = dia;
        _estado = () => partida.Passos;
        _mundo = () => partida.Mundo;
        _bloqueado = () => partida.CelularBloqueado;
        Papo.Leituras.Mudou += AoMudarLeiturasPapo;
        Reiniciar();
        var musica = new Musica { Name = "Musica" };
        AddChild(musica);
        _contexto = new ContextoCelular
        {
            Mundo = _mundo,
            Estado = _estado,
            ResponderGrafica = id => partida.MudarPassos(partida.Passos.Responder(id)),
            Aplicar = acao => partida.Aplicar(acao),
            IrPara = partida.IrPara,
            Redesenhar = RedesenharPreservandoRolagem,
            AbrirApp = (id, det) => AbrirApp(id, det),
            AbrirComOrigem = AbrirComOrigem,
            VoltarOrigem = VoltarOrigem,
            TemOrigem = () => _pilhaNavegacao.Count > 0,
            RotuloOrigem = RotuloDaOrigem,
            CelularVisivel = () => Aberto && !_mostrandoRecentes,
            SolicitarPulsoAlerta = () => AcionarAlerta(tocarSom: true, ehChamado: false),
            Dono = this,
            Dia = dia,
            Musica = musica,
        };
        _aoMudarMusica = () =>
        {
            AtualizarBarra();
            if (_app is AppSom && Aberto && !_mostrandoRecentes) RedesenharPreservandoRolagem();
        };
        musica.Mudou += _aoMudarMusica;

        _aoMudarDia = r =>
        {
            AtualizarBarra();
            var visto = (r.Caixa, r.Chamados, r.ChamadoFixado);
            if (_vistoConfigurado && Equals(visto, _visto))
            {
                if (!Aberto) return;
                if (_mostrandoRecentes) return;
                if (_app is null)
                {
                    AtualizarRelogioInicio();
                    return;
                }
                if (_app is AppHorario || (_app is AppMapa && r.Minuto % 60 == 0))
                    RedesenharPreservandoRolagem();
                return;
            }
            _vistoConfigurado = true;
            _visto = visto;
            if (Aberto && !_mostrandoRecentes) RedesenharPreservandoRolagem(ehChegadaExterna: true);
        };
        dia.Mudou += _aoMudarDia;

        _aoChegar = AoChegar;
        dia.Chegou += _aoChegar;
    }

    /// <summary>O mundo foi trocado pelo de um save ou nova partida: limpa sessão transitória e evita avisos repetidos.</summary>
    public void Reiniciar()
    {
        _versaoRender++;
        var estado = _estado();
        _cobraAvisada = _mundo().Cobra.Historico.Select(m => m.Id).DefaultIfEmpty(0).Max();
        _graficaAvisada = estado.Resposta is not null || estado.Concluido || estado.Atual > Passo.Celular;
        _aviso = null;
        _visto = null;
        _vistoConfigurado = false;
        _app = null;
        _mostrandoRecentes = false;
        _retornoRecentes = null;
        _recentes.Clear();
        _pilhaNavegacao.Clear();
        _sessoes.Clear();
        foreach (var app in _apps) app.LimparSessao();
        Papo.Leituras.Reiniciar();
        _notificacao?.EsconderImediato();
    }

    void AoMudarLeiturasPapo()
    {
        if (!Aberto || _mostrandoRecentes) return;
        Callable.From(RedesenharPreservandoRolagem).CallDeferred();
    }

    public override void _ExitTree()
    {
        _versaoRender++;
        _pulsoTween?.Kill();
        Papo.Leituras.Mudou -= AoMudarLeiturasPapo;
        if (_contexto?.Musica is { } m && _aoMudarMusica is not null) m.Mudou -= _aoMudarMusica;
        if (_dia is not null)
        {
            if (_aoMudarDia is not null) _dia.Mudou -= _aoMudarDia;
            if (_aoChegar is not null) _dia.Chegou -= _aoChegar;
        }
        if (_aoMudarOpcoes is not null) Opcoes.Mudou -= _aoMudarOpcoes;
        if (_aoRedimensionar is not null && GetViewport() is { } vp) vp.SizeChanged -= _aoRedimensionar;
        if (_aoVibrar is not null) VibracaoCelular.Solicitada -= _aoVibrar;
    }

    public override void _Ready()
    {
        Layer = 8;
        _notificacao = new NotificacaoBorda();
        AddChild(_notificacao);

        _aparelho = new PanelContainer { Name = "Aparelho", Theme = TemaCelular.Tema(), Visible = false };
        var moldura = TemaCelular.Caixa(TemaCelular.Moldura, 32, 12, Color.FromHtml("#505057"));
        moldura.ShadowColor = new Color(0, 0, 0, .4f);
        moldura.ShadowSize = 18;
        moldura.ShadowOffset = new Vector2(0, 5);
        _aparelho.AddThemeStyleboxOverride("panel", moldura);
        _aparelho.SetAnchorsPreset(Control.LayoutPreset.CenterRight);
        _aparelho.OffsetLeft = -TemaCelular.LarguraTela - 24 - 48;
        _aparelho.OffsetRight = -48;
        _posicaoBaseOffsets = new Vector2(_aparelho.OffsetLeft, _aparelho.OffsetRight);
        AddChild(_aparelho);

        void AjustarTela()
        {
            var altura = Math.Min(TemaCelular.AlturaTela + 24, GetViewport().GetVisibleRect().Size.Y - 16);
            _aparelho.OffsetTop = -altura / 2;
            _aparelho.OffsetBottom = altura / 2;
        }
        AjustarTela();
        _aoRedimensionar = AjustarTela;
        GetViewport().SizeChanged += _aoRedimensionar;

        var tela = new Control { ClipContents = true, CustomMinimumSize = new Vector2(TemaCelular.LarguraTela, 0) };
        _aparelho.AddChild(tela);
        _fundo = new FundoTela();
        _fundo.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        tela.AddChild(_fundo);

        var coluna = new VBoxContainer();
        coluna.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        coluna.AddThemeConstantOverride("separation", 0);
        tela.AddChild(coluna);
        _barra = new BarraStatus();
        coluna.AddChild(_barra);

        // A folha clara cobre o fundo de tela quando um app ou Recentes está aberto.
        _folha = new PanelContainer { SizeFlagsVertical = Control.SizeFlags.ExpandFill };
        coluna.AddChild(_folha);
        _rolagem = new ScrollContainer
        {
            HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled,
            FollowFocus = true,
        };
        _folha.AddChild(_rolagem);
        _corpo = new VBoxContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        _corpo.AddThemeConstantOverride("separation", 10);
        _rolagem.AddChild(_corpo);

        coluna.AddChild(BarraNavegacao());

        _aoVibrar = animar => ExecutarPulsoVisual(animar);
        VibracaoCelular.Solicitada += _aoVibrar;
    }

    Control BarraNavegacao()
    {
        var painel = new PanelContainer { Name = "BarraNavegacao" };
        painel.AddThemeStyleboxOverride("panel", TemaCelular.Caixa(new Color(TemaCelular.Moldura, 0.9f), 0, 6));
        var linha = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center };
        linha.AddThemeConstantOverride("separation", 4);
        painel.AddChild(linha);
        _btnVoltar = Navegar("‹ Voltar", Voltar);
        _btnVoltar.Name = "NavVoltar";
        _btnInicio = Navegar("Início", IrParaInicio);
        _btnInicio.Name = "NavInicio";
        _btnRecentes = Navegar("Recentes", AlternarRecentes);
        _btnRecentes.Name = "NavRecentes";
        _btnGuardar = Navegar("", Fechar);
        _btnGuardar.Name = "NavGuardar";
        linha.AddChild(_btnVoltar);
        linha.AddChild(_btnInicio);
        linha.AddChild(_btnRecentes);
        linha.AddChild(_btnGuardar);
        void Atalho()
        {
            _btnGuardar.Text = Entradas.Instrucao("[C]");
            _btnGuardar.TooltipText = Entradas.Instrucao("Guardar celular ([C])");
        }
        Atalho();
        _aoMudarOpcoes = Atalho;
        Opcoes.Mudou += _aoMudarOpcoes;
        return painel;
    }

    static Button Navegar(string texto, Action acao)
    {
        var b = TemaCelular.Botao(texto, acao, quebrar: false);
        b.Flat = true;
        b.Alignment = HorizontalAlignment.Center;
        b.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        b.AddThemeStyleboxOverride("normal", TemaCelular.Caixa(Colors.Transparent, 8, 6));
        b.AddThemeStyleboxOverride("hover", TemaCelular.Caixa(new Color(1, 1, 1, .14f), 8, 6));
        b.AddThemeStyleboxOverride("pressed", TemaCelular.Caixa(new Color(1, 1, 1, .22f), 8, 6));
        b.AddThemeStyleboxOverride("focus", TemaCelular.EstiloFoco(TemaCelular.FocoClaro, 8, 6));
        foreach (var estado in new[] { "font_color", "font_hover_color", "font_pressed_color", "font_focus_color" })
            b.AddThemeColorOverride(estado, TemaCelular.Branco);
        b.AddThemeFontSizeOverride("font_size", 13);
        return b;
    }

    void AtualizarEstiloNavegacao()
    {
        if (_btnInicio is null) return;
        void Marcar(Button b, bool ativo)
        {
            b.AddThemeStyleboxOverride("normal",
                TemaCelular.Caixa(ativo ? new Color(1, 1, 1, .16f) : Colors.Transparent, 8, 6));
        }
        Marcar(_btnInicio, !_mostrandoRecentes && _app is null);
        Marcar(_btnRecentes, _mostrandoRecentes);
        _btnVoltar.Disabled = !_mostrandoRecentes && _app is null && _pilhaNavegacao.Count == 0;
        _btnVoltar.FocusMode = _btnVoltar.Disabled ? Control.FocusModeEnum.None : Control.FocusModeEnum.All;
    }

    public override void _UnhandledInput(InputEvent evento)
    {
        if (!Aberto && !_bloqueado() && _dia is not null && AtalhoChamados(evento))
        {
            GetViewport().SetInputAsHandled();
            _aviso = ("chamados", ResolverChamadoAtivo(_dia.Rotina, out _)?.Id);
            Abrir();
            return;
        }
        if (Aberto && AtalhoChamados(evento))
        {
            GetViewport().SetInputAsHandled();
            AbrirAppExterna("chamados", ResolverChamadoAtivo(_dia?.Rotina, out _)?.Id);
            return;
        }
        if (Aberto && evento is InputEventKey { Pressed: true, Echo: false, Keycode: Key.Escape })
        {
            GetViewport().SetInputAsHandled();
            TratarEscape();
            return;
        }
        if (!evento.IsActionPressed("celular") || _bloqueado()) return;
        GetViewport().SetInputAsHandled();
        if (Aberto) Fechar(); else Abrir();
    }

    static bool AtalhoChamados(InputEvent evento) =>
        evento.IsActionPressed("chamados") ||
        (evento is InputEventKey { Pressed: true, Echo: false, PhysicalKeycode: Key.None } k &&
         Opcoes.Atual.Teclas.TryGetValue("chamados", out var tecla) && k.Keycode == tecla);

    void TratarEscape()
    {
        if (_mostrandoRecentes)
        {
            FecharRecentes();
            return;
        }
        if (_app is not null)
        {
            Voltar();
            return;
        }
        Fechar();
    }

    /// <summary>Abre o celular: no app do último aviso, se houver; senão, retoma a sessão onde estava.</summary>
    public void Abrir()
    {
        if (_bloqueado()) return;
        Sons.Atual?.TocarClique();
        if (_aviso is var (app, detalhe))
        {
            _mostrandoRecentes = false;
            _retornoRecentes = null;
            _pilhaNavegacao.Clear();
            Escolher(app, detalhe, registrarRecente: true);
        }
        _aviso = null;
        _notificacao.EsconderImediato();
        _aparelho.Visible = Aberto = true;
        Input.MouseMode = Input.MouseModeEnum.Visible;
        AtualizarBarra();
        Redesenhar(retomarSessao: true);
    }

    public void Fechar()
    {
        SalvarSessaoAtual();
        if (Aberto) Sons.Atual?.TocarClique();
        _versaoRender++;
        _aparelho.Visible = Aberto = false;
        _pulsoTween?.Kill();
        _aparelho.OffsetLeft = _posicaoBaseOffsets.X;
        _aparelho.OffsetRight = _posicaoBaseOffsets.Y;
        PulsoVisualAtivo = false;
        Input.MouseMode = Input.MouseModeEnum.Captured;
    }

    /// <summary>O mundo ou o tutorial mudou: confere avisos novos e redesenha se o celular estiver aberto.</summary>
    public void Atualizar()
    {
        if (_contexto is null) return;
        ConferirAvisos();
        AtualizarBarra();
        if (Aberto && !_mostrandoRecentes) RedesenharPreservandoRolagem(ehChegadaExterna: true);
    }

    void SalvarSessaoAtual()
    {
        if (_app is null || _mostrandoRecentes || _rolagem is null || !GodotObject.IsInstanceValid(_rolagem)) return;
        _app.AoOcultar();
        var s = ObterSessao(_app.Id);
        s.ScrollVertical = _rolagem.ScrollVertical;
        var barra = _rolagem.GetVScrollBar();
        var visivel = Math.Max(1, _rolagem.Size.Y);
        s.NoFim = barra.MaxValue <= visivel + MargemFimRolagem ||
                  _rolagem.ScrollVertical + visivel >= barra.MaxValue - MargemFimRolagem;
    }

    SessaoApp ObterSessao(string id)
    {
        if (!_sessoes.TryGetValue(id, out var s))
            _sessoes[id] = s = new SessaoApp();
        return s;
    }

    void RegistrarRecente(string id)
    {
        if (_apps.All(a => a.Id != id)) return;
        _recentes.Remove(id);
        _recentes.Insert(0, id);
    }

    void Redesenhar() => Redesenhar(retomarSessao: false, ehChegadaExterna: false);

    void RedesenharPreservandoRolagem() => Redesenhar(retomarSessao: true, ehChegadaExterna: false);

    void RedesenharPreservandoRolagem(bool ehChegadaExterna) => Redesenhar(retomarSessao: true, ehChegadaExterna: ehChegadaExterna);

    void Redesenhar(bool retomarSessao, bool ehChegadaExterna = false)
    {
        if (_corpo is null || !Aberto) return;
        if (retomarSessao && !_mostrandoRecentes && _app is not null) SalvarSessaoAtual();
        var versao = ++_versaoRender;
        _horaInicio = null;
        _dataInicio = null;
        foreach (var filho in _corpo.GetChildren()) { _corpo.RemoveChild(filho); filho.QueueFree(); }
        _folha.AddThemeStyleboxOverride("panel", !_mostrandoRecentes && _app is null
            ? TemaCelular.Caixa(Colors.Transparent, 0, 14)
            : TemaCelular.Caixa(TemaCelular.Superficie, 0, 14));
        AtualizarEstiloNavegacao();

        if (_mostrandoRecentes)
        {
            MontarRecentes();
            AgendarRolagem(versao, 0, rolarParaFim: false);
            return;
        }
        if (_app is null)
        {
            MontarInicio();
            AgendarRolagem(versao, 0, rolarParaFim: false);
            return;
        }

        _app.Montar(_corpo, _contexto);
        var sessao = ObterSessao(_app.Id);
        if (_app.RolarParaFim)
        {
            // Se chegou mensagem nova enquanto o leitor lia histórico acima, preserve a posição.
            if (ehChegadaExterna && !sessao.NoFim)
                AgendarRolagem(versao, sessao.ScrollVertical, rolarParaFim: false);
            else if (!retomarSessao || sessao.NoFim)
                AgendarRolagem(versao, 0, rolarParaFim: true);
            else
                AgendarRolagem(versao, sessao.ScrollVertical, rolarParaFim: false);
        }
        else
        {
            AgendarRolagem(versao, retomarSessao ? sessao.ScrollVertical : 0, rolarParaFim: false);
        }
    }

    async void AgendarRolagem(int versao, int destinoY, bool rolarParaFim)
    {
        await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        if (versao != _versaoRender || !Aberto || !GodotObject.IsInstanceValid(_rolagem)) return;
        await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        if (versao != _versaoRender || !Aberto || !GodotObject.IsInstanceValid(_rolagem)) return;
        var barra = _rolagem.GetVScrollBar();
        if (rolarParaFim)
        {
            _rolagem.ScrollVertical = (int)barra.MaxValue;
            if (_app is not null && !_mostrandoRecentes) ObterSessao(_app.Id).NoFim = true;
        }
        else
        {
            var max = Math.Max(0, (int)(barra.MaxValue - _rolagem.Size.Y));
            _rolagem.ScrollVertical = Math.Clamp(destinoY, 0, max);
        }
    }

    void AtualizarRelogioInicio()
    {
        if (_horaInicio is null || !GodotObject.IsInstanceValid(_horaInicio)) return;
        var minuto = _dia?.Rotina.Minuto ?? Rotina.Inicio;
        _horaInicio.Text = TemaCelular.Hora(minuto);
        if (_dataInicio is not null && GodotObject.IsInstanceValid(_dataInicio))
            _dataInicio.Text = _dia?.Rotina.Relogio.Split(" · ")[0] ?? "";
    }

    void MontarInicio()
    {
        var minuto = _dia?.Rotina.Minuto ?? Rotina.Inicio;
        var rotina = _dia?.Rotina;

        _corpo.AddChild(new Control { CustomMinimumSize = new Vector2(0, 6) });
        _horaInicio = TemaCelular.Rotulo(TemaCelular.Hora(minuto), 48, TemaCelular.Branco);
        _horaInicio.Name = "RelogioInicio";
        _horaInicio.HorizontalAlignment = HorizontalAlignment.Center;
        _horaInicio.AddThemeColorOverride("font_shadow_color", new Color(0, 0, 0, 0.55f));
        _horaInicio.AddThemeConstantOverride("shadow_offset_y", 2);
        _corpo.AddChild(_horaInicio);

        _dataInicio = TemaCelular.Rotulo(rotina?.Relogio.Split(" · ")[0] ?? "", 15, TemaCelular.Branco);
        _dataInicio.HorizontalAlignment = HorizontalAlignment.Center;
        _dataInicio.AddThemeColorOverride("font_shadow_color", new Color(0, 0, 0, 0.55f));
        _dataInicio.AddThemeConstantOverride("shadow_offset_y", 1);
        _corpo.AddChild(_dataInicio);

        // Cartão discreto de pendências (sem duplicar o HUD do jogo).
        var naoLidasPapo = _apps.First(a => a.Id == "papo").Selo(_contexto);
        var naoLidasEmail = _apps.First(a => a.Id == "email").Selo(_contexto);
        var totalMensagens = naoLidasPapo + naoLidasEmail;
        var chamadosNovos = _apps.First(a => a.Id == "chamados").Selo(_contexto);
        var avisosNovos = rotina?.Diario.Novos ?? 0;

        var pendencias = new PanelContainer { Name = "ResumoPendencias" };
        pendencias.AddThemeStyleboxOverride("panel", TemaCelular.Caixa(new Color(.08f, .09f, .11f, .72f), 16, 10, new Color(1, 1, 1, .14f)));
        var colPend = new VBoxContainer();
        colPend.AddThemeConstantOverride("separation", 6);
        pendencias.AddChild(colPend);

        var linhaContagens = new HFlowContainer();
        linhaContagens.AddThemeConstantOverride("h_separation", 6);
        linhaContagens.AddThemeConstantOverride("v_separation", 4);
        if (totalMensagens > 0)
            linhaContagens.AddChild(TemaCelular.Pilula(
                totalMensagens == 1 ? "1 mensagem não lida" : $"{totalMensagens} mensagens não lidas",
                TemaCelular.Destaque, TemaCelular.Branco, 11));
        if (chamadosNovos > 0)
            linhaContagens.AddChild(TemaCelular.Pilula(
                chamadosNovos == 1 ? "1 chamado novo" : $"{chamadosNovos} chamados novos",
                TemaCelular.Aviso, TemaCelular.Branco, 11));
        if (totalMensagens == 0 && chamadosNovos == 0)
            colPend.AddChild(TemaCelular.Rotulo("Sem pendências de mensagens ou novos chamados.", 12, new Color(1, 1, 1, .84f)));
        else
            colPend.AddChild(linhaContagens);

        var linhaCentral = new HBoxContainer();
        linhaCentral.AddThemeConstantOverride("separation", 6);
        var btnCentral = TemaCelular.Botao(
            avisosNovos > 0 ? $"Notificações ({avisosNovos})" : "Notificações",
            () => Partida.Atual.CentralAvisos.Abrir(), quebrar: false);
        btnCentral.Name = "BotaoCentralInicio";
        btnCentral.Alignment = HorizontalAlignment.Center;
        btnCentral.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        btnCentral.AddThemeFontSizeOverride("font_size", 12);
        btnCentral.AddThemeStyleboxOverride("normal", TemaCelular.Caixa(new Color(1, 1, 1, .14f), 10, 6));
        btnCentral.AddThemeStyleboxOverride("hover", TemaCelular.Caixa(new Color(1, 1, 1, .24f), 10, 6));
        btnCentral.AddThemeStyleboxOverride("pressed", TemaCelular.Caixa(new Color(1, 1, 1, .30f), 10, 6));
        btnCentral.AddThemeStyleboxOverride("focus", TemaCelular.EstiloFoco(TemaCelular.FocoClaro, 10, 6));
        foreach (var est in new[] { "font_color", "font_hover_color", "font_pressed_color", "font_focus_color" })
            btnCentral.AddThemeColorOverride(est, TemaCelular.Branco);
        linhaCentral.AddChild(btnCentral);
        colPend.AddChild(linhaCentral);
        _corpo.AddChild(pendencias);

        // Cartão de ações rápidas do chamado ativo (quando existir).
        if (ResolverChamadoAtivo(rotina, out var fixado) is { } ativo)
        {
            var guia = Orientacao.Criar(ativo, rotina!, _mundo());
            var cardAtivo = new PanelContainer { Name = "CardChamadoAtivo" };
            cardAtivo.AddThemeStyleboxOverride("panel", TemaCelular.Caixa(new Color(.08f, .09f, .11f, .78f), 16, 10, new Color(TemaCelular.FocoClaro, .4f)));
            var colAtivo = new VBoxContainer();
            colAtivo.AddThemeConstantOverride("separation", 5);
            cardAtivo.AddChild(colAtivo);

            var tag = fixado ? "Chamado fixado" : "Em andamento";
            colAtivo.AddChild(TemaCelular.Rotulo($"{tag} · {guia.Tempo}", 11, TemaCelular.FocoClaro, quebrar: false));
            colAtivo.AddChild(TemaCelular.Rotulo(ativo.Titulo, 14, TemaCelular.Branco));

            var acoes = new HFlowContainer();
            acoes.AddThemeConstantOverride("h_separation", 4);
            acoes.AddThemeConstantOverride("v_separation", 4);
            var idAtivo = ativo.Id;
            Button AcaoRapida(string txt, Action fn)
            {
                var b = TemaCelular.Botao(txt, fn, quebrar: false);
                b.AddThemeFontSizeOverride("font_size", 11);
                b.AddThemeStyleboxOverride("normal", TemaCelular.Caixa(new Color(1, 1, 1, .16f), 8, 5));
                b.AddThemeStyleboxOverride("hover", TemaCelular.Caixa(new Color(1, 1, 1, .28f), 8, 5));
                b.AddThemeStyleboxOverride("focus", TemaCelular.EstiloFoco(TemaCelular.FocoClaro, 8, 5));
                foreach (var est in new[] { "font_color", "font_hover_color", "font_pressed_color", "font_focus_color" })
                    b.AddThemeColorOverride(est, TemaCelular.Branco);
                return b;
            }
            acoes.AddChild(AcaoRapida("Detalhes", () => AbrirChamadoValidado(idAtivo)));
            acoes.AddChild(AcaoRapida("Mapa", () => AbrirDestinoChamadoValidado(idAtivo, paraHorario: false)));
            acoes.AddChild(AcaoRapida("Horário", () => AbrirDestinoChamadoValidado(idAtivo, paraHorario: true)));
            acoes.AddChild(AcaoRapida("Cobra", () => AbrirComOrigem("papo", AppPapo.Cobra)));
            colAtivo.AddChild(acoes);
            _corpo.AddChild(cardAtivo);
        }

        _corpo.AddChild(new Control { SizeFlagsVertical = Control.SizeFlags.ExpandFill, CustomMinimumSize = new Vector2(0, 8) });

        var bandeja = new PanelContainer { Name = "BandejaApps", SizeFlagsHorizontal = Control.SizeFlags.ShrinkCenter };
        bandeja.AddThemeStyleboxOverride("panel", TemaCelular.Caixa(new Color(.08f, .09f, .11f, .72f), 20, 12));
        _corpo.AddChild(bandeja);

        var grade = new GridContainer { Name = "GradeApps", Columns = 3, SizeFlagsHorizontal = Control.SizeFlags.ShrinkCenter };
        grade.AddThemeConstantOverride("h_separation", 18);
        grade.AddThemeConstantOverride("v_separation", 14);
        bandeja.AddChild(grade);
        foreach (var app in _apps) grade.AddChild(Icone(app));
    }

    void AbrirChamadoValidado(string id)
    {
        if (_dia?.Rotina.Chamados.Any(c => c.Id == id) == true)
            AbrirApp("chamados", id);
        else
            AbrirApp("chamados", id); // AppChamados exibe recuperação clara para ID removido.
    }

    void AbrirDestinoChamadoValidado(string id, bool paraHorario)
    {
        if (_dia?.Rotina.Chamados.FirstOrDefault(c => c.Id == id) is not { } chamado)
        {
            AbrirApp("chamados", id);
            return;
        }
        if (paraHorario)
        {
            AbrirComOrigem("horario", chamado.Id);
            return;
        }
        var guia = Orientacao.Criar(chamado, _dia.Rotina, _mundo());
        AbrirComOrigem("mapa", guia.Destino.ToString().ToLowerInvariant());
    }

    Control Icone(AppCelular app)
    {
        var coluna = new VBoxContainer { Name = "App_" + app.Id };
        coluna.AddThemeConstantOverride("separation", 4);
        var selo = app.Selo(_contexto);
        var botao = new Button
        {
            Name = "Icone_" + app.Id,
            Icon = Paleta.Icone(app.Icone),
            IconAlignment = HorizontalAlignment.Center,
            FocusMode = Control.FocusModeEnum.All,
            CustomMinimumSize = new Vector2(60, 60),
            SizeFlagsHorizontal = Control.SizeFlags.ShrinkCenter,
            TooltipText = selo > 0 ? $"{app.Nome} · {app.DescricaoSelo(selo)}" : app.Nome,
        };
        botao.AddThemeConstantOverride("icon_max_width", 30);
        botao.AddThemeStyleboxOverride("normal", TemaCelular.Caixa(app.Cor, 16, 0));
        botao.AddThemeStyleboxOverride("hover", TemaCelular.Caixa(app.Cor.Lightened(0.12f), 16, 0));
        botao.AddThemeStyleboxOverride("pressed", TemaCelular.Caixa(app.Cor.Darkened(0.15f), 16, 0));
        var estiloFocoIcone = TemaCelular.EstiloFoco(TemaCelular.FocoClaro, 16, 0);
        estiloFocoIcone.SetBorderWidthAll(3);
        botao.AddThemeStyleboxOverride("focus", estiloFocoIcone);
        foreach (var estado in new[] { "icon_normal_color", "icon_hover_color", "icon_pressed_color", "icon_focus_color" })
            botao.AddThemeColorOverride(estado, TemaCelular.Branco);
        // Abrir pelo ícone retoma a sessão do app sem limpar a seleção.
        botao.Pressed += () => AbrirOuRetomarApp(app.Id);
        coluna.AddChild(botao);

        if (selo > 0)
        {
            var textoSelo = selo > 99 ? "99+" : selo.ToString();
            var marca = new PanelContainer
            {
                Name = "Selo_" + app.Id,
                Position = new Vector2(40, -6),
                MouseFilter = Control.MouseFilterEnum.Ignore,
            };
            var estiloMarca = TemaCelular.Caixa(app.CorSelo, 10, 2, TemaCelular.Branco);
            estiloMarca.ContentMarginLeft = 6;
            estiloMarca.ContentMarginRight = 6;
            marca.AddThemeStyleboxOverride("panel", estiloMarca);
            marca.AddChild(TemaCelular.Rotulo(textoSelo, 11, TemaCelular.Branco, quebrar: false));
            botao.AddChild(marca);
        }
        var nome = TemaCelular.Rotulo(app.Nome, 13, TemaCelular.Branco);
        nome.HorizontalAlignment = HorizontalAlignment.Center;
        nome.AutowrapMode = TextServer.AutowrapMode.Off;
        nome.AddThemeColorOverride("font_shadow_color", new Color(0, 0, 0, 0.75f));
        nome.AddThemeConstantOverride("shadow_offset_y", 1);
        coluna.AddChild(nome);
        return coluna;
    }

    void MontarRecentes()
    {
        _corpo.AddChild(TemaCelular.Rotulo("Recentes", 22));
        _corpo.AddChild(TemaCelular.Rotulo("Retome os aplicativos abertos nesta partida.", 13, TemaCelular.TextoSuave));

        if (_recentes.Count == 0)
        {
            var vazio = new VBoxContainer();
            vazio.AddThemeConstantOverride("separation", 8);
            vazio.AddChild(TemaCelular.Rotulo("Nenhum aplicativo aberto recentemente.", 15, TemaCelular.TextoSuave));
            vazio.AddChild(TemaCelular.BotaoPrincipal("Voltar ao Início", IrParaInicio));
            _corpo.AddChild(TemaCelular.EmCartao(vazio));
            return;
        }

        foreach (var id in _recentes)
        {
            var app = _apps.FirstOrDefault(a => a.Id == id);
            if (app is null) continue;
            var resumo = app.ResumoSessao(_contexto);
            var selo = app.Selo(_contexto);

            var linha = new HBoxContainer();
            linha.AddThemeConstantOverride("separation", 10);
            var iconeBox = new PanelContainer
            {
                CustomMinimumSize = new Vector2(40, 40),
                SizeFlagsVertical = Control.SizeFlags.ShrinkCenter,
                MouseFilter = Control.MouseFilterEnum.Ignore,
            };
            iconeBox.AddThemeStyleboxOverride("panel", TemaCelular.Caixa(app.Cor, 12, 8));
            iconeBox.AddChild(new TextureRect
            {
                Texture = Paleta.Icone(app.Icone),
                Modulate = TemaCelular.Branco,
                ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
                StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
                MouseFilter = Control.MouseFilterEnum.Ignore,
            });
            linha.AddChild(iconeBox);

            var textos = new VBoxContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill, SizeFlagsVertical = Control.SizeFlags.ShrinkCenter, MouseFilter = Control.MouseFilterEnum.Ignore };
            textos.AddThemeConstantOverride("separation", 2);
            textos.AddChild(TemaCelular.Rotulo(app.Nome, 15, quebrar: false));
            if (!string.IsNullOrWhiteSpace(resumo))
            {
                var lblResumo = TemaCelular.Rotulo(resumo, 12, TemaCelular.TextoSuave, quebrar: false);
                lblResumo.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;
                textos.AddChild(lblResumo);
            }
            linha.AddChild(textos);

            if (selo > 0)
                linha.AddChild(TemaCelular.Pilula(app.DescricaoSelo(selo), app.CorSelo, TemaCelular.Branco, 11));

            var appId = app.Id;
            var cardBtn = TemaCelular.Botao("", () => AbrirOuRetomarApp(appId), quebrar: false);
            cardBtn.Name = "Recente_" + appId;
            cardBtn.TooltipText = string.IsNullOrWhiteSpace(resumo) ? app.Nome : $"{app.Nome} · {resumo}";
            cardBtn.CustomMinimumSize = new Vector2(0, 68);
            cardBtn.AddChild(linha);
            linha.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
            linha.OffsetLeft = 8;
            linha.OffsetRight = -8;
            linha.OffsetTop = 6;
            linha.OffsetBottom = -6;
            linha.MouseFilter = Control.MouseFilterEnum.Ignore;
            _corpo.AddChild(cardBtn);
        }

        _corpo.AddChild(TemaCelular.Botao("Cancelar", FecharRecentes, quebrar: false));
    }

    void IrParaInicio()
    {
        SalvarSessaoAtual();
        _mostrandoRecentes = false;
        _retornoRecentes = null;
        _pilhaNavegacao.Clear();
        _app = null;
        Redesenhar(retomarSessao: false);
    }

    void AlternarRecentes()
    {
        if (_mostrandoRecentes)
        {
            FecharRecentes();
            return;
        }
        SalvarSessaoAtual();
        _retornoRecentes = (_app?.Id, _app?.DetalheSessao());
        _mostrandoRecentes = true;
        Redesenhar(retomarSessao: false);
    }

    void FecharRecentes()
    {
        if (!_mostrandoRecentes) return;
        _mostrandoRecentes = false;
        if (_retornoRecentes is var (appId, _))
            _app = appId is null ? null : _apps.FirstOrDefault(a => a.Id == appId);
        _retornoRecentes = null;
        Redesenhar(retomarSessao: true);
    }

    void Voltar()
    {
        if (_mostrandoRecentes)
        {
            FecharRecentes();
            return;
        }
        if (_app is null)
        {
            if (_pilhaNavegacao.Count > 0) VoltarOrigem();
            return;
        }
        if (_app.Voltar())
        {
            Redesenhar(retomarSessao: false);
            return;
        }
        if (_pilhaNavegacao.Count > 0)
        {
            VoltarOrigem();
            return;
        }
        SalvarSessaoAtual();
        _app = null;
        Redesenhar(retomarSessao: false);
    }

    void AbrirComOrigem(string id, string? detalhe)
    {
        if (_apps.All(a => a.Id != id)) return;
        SalvarSessaoAtual();
        if (!_mostrandoRecentes && _app is not null)
        {
            var topo = (_app.Id, _app.DetalheSessao());
            if (_app.Id != id && (_pilhaNavegacao.Count == 0 || _pilhaNavegacao.Peek() != topo))
            {
                _pilhaNavegacao.Push(topo);
                while (_pilhaNavegacao.Count > LimitePilha)
                {
                    var itens = _pilhaNavegacao.ToList();
                    itens.RemoveAt(itens.Count - 1);
                    _pilhaNavegacao.Clear();
                    foreach (var it in itens.AsEnumerable().Reverse()) _pilhaNavegacao.Push(it);
                }
            }
        }
        _mostrandoRecentes = false;
        _retornoRecentes = null;
        Escolher(id, detalhe, registrarRecente: true);
        Redesenhar(retomarSessao: false);
    }

    void VoltarOrigem()
    {
        if (_pilhaNavegacao.Count == 0)
        {
            IrParaInicio();
            return;
        }
        SalvarSessaoAtual();
        var (id, detalhe) = _pilhaNavegacao.Pop();
        _mostrandoRecentes = false;
        _retornoRecentes = null;
        if (id is null || _apps.All(a => a.Id != id))
        {
            _app = null;
            Redesenhar(retomarSessao: false);
            return;
        }
        Escolher(id, detalhe, registrarRecente: true);
        Redesenhar(retomarSessao: true);
    }

    string? RotuloDaOrigem()
    {
        if (_pilhaNavegacao.Count == 0) return null;
        var (id, _) = _pilhaNavegacao.Peek();
        return id is null ? "Início" : _apps.FirstOrDefault(a => a.Id == id)?.Nome;
    }

    void Escolher(string id, string? detalhe) => Escolher(id, detalhe, registrarRecente: true);

    void Escolher(string id, string? detalhe, bool registrarRecente)
    {
        var alvo = _apps.FirstOrDefault(a => a.Id == id);
        if (alvo is null)
        {
            _app = null;
            return;
        }
        _app = alvo;
        _app.Focar(detalhe);
        if (registrarRecente) RegistrarRecente(alvo.Id);
    }

    void AbrirOuRetomarApp(string id)
    {
        var alvo = _apps.FirstOrDefault(a => a.Id == id);
        if (alvo is null) return;
        SalvarSessaoAtual();
        _mostrandoRecentes = false;
        _retornoRecentes = null;
        _app = alvo;
        RegistrarRecente(alvo.Id);
        Redesenhar(retomarSessao: true);
    }

    void AbrirApp(string id, string? detalhe)
    {
        SalvarSessaoAtual();
        _mostrandoRecentes = false;
        _retornoRecentes = null;
        Escolher(id, detalhe, registrarRecente: true);
        Redesenhar(retomarSessao: detalhe is null);
    }

    void AtualizarBarra()
    {
        if (_contexto is null) return;
        var mundo = _mundo();
        var minuto = _dia?.Rotina.Minuto ?? Rotina.Inicio;
        var bateria = Math.Clamp(100 - (minuto - Rotina.Inicio) / MinutosPorPontoDeBateria, 5, 100);
        var pausa = !_estado().Concluido || Opcoes.Atual.Ritmo == RitmoJogo.Aprendizado;
        _barra.Mostrar(TemaCelular.Hora(minuto) + (pausa ? " · pausado" : ""), Rede.WifiConectado(mundo), Rede.SinalWifi(mundo), bateria, _contexto.Musica?.Tocando == true);
    }

    // ---------- Avisos ----------

    void AcionarAlerta(bool tocarSom, bool ehChamado)
    {
        if (tocarSom && Opcoes.Atual.SomCelular)
        {
            if (ehChamado) Sons.Atual?.TocarChamado(vencido: false);
            else Sons.Atual?.TocarVibracao();
        }
        VibracaoCelular.Disparar();
    }

    void ExecutarPulsoVisual(bool animar)
    {
        if (_aparelho is null || !Aberto) return;
        _pulsoTween?.Kill();
        _aparelho.OffsetLeft = _posicaoBaseOffsets.X;
        _aparelho.OffsetRight = _posicaoBaseOffsets.Y;
        if (!animar)
        {
            PulsoVisualAtivo = true;
            var versao = _versaoRender;
            GetTree().CreateTimer(0.25).Timeout += () => { if (versao == _versaoRender) PulsoVisualAtivo = false; };
            return;
        }
        PulsoVisualAtivo = true;
        _pulsoTween = CreateTween();
        _pulsoTween.TweenProperty(_aparelho, "offset_left", _posicaoBaseOffsets.X - 5, 0.04);
        _pulsoTween.Parallel().TweenProperty(_aparelho, "offset_right", _posicaoBaseOffsets.Y - 5, 0.04);
        _pulsoTween.TweenProperty(_aparelho, "offset_left", _posicaoBaseOffsets.X + 5, 0.04);
        _pulsoTween.Parallel().TweenProperty(_aparelho, "offset_right", _posicaoBaseOffsets.Y + 5, 0.04);
        _pulsoTween.TweenProperty(_aparelho, "offset_left", _posicaoBaseOffsets.X, 0.04);
        _pulsoTween.Parallel().TweenProperty(_aparelho, "offset_right", _posicaoBaseOffsets.Y, 0.04);
        _pulsoTween.TweenCallback(Callable.From(() => PulsoVisualAtivo = false));
    }

    void Avisar(string app, string? detalhe, string titulo, string texto)
    {
        var dono = _apps.FirstOrDefault(a => a.Id == app);
        if (dono is null) return;
        // Com o celular aberto no mesmo app, o aviso não precisa aparecer nem vibrar de fora.
        if (Aberto && !_mostrandoRecentes && _app == dono) return;
        var vibrar = VibracaoCelular.Disparar();
        if (app != "chamados" && Opcoes.Atual.SomCelular) Sons.Atual?.TocarVibracao();
        _aviso = (app, detalhe);
        if (!Aberto) _notificacao.Mostrar(dono.Nome, dono.Icone, dono.Cor, titulo, texto, vibrar && !Opcoes.Atual.ReduzirMovimento);
    }

    void AoChegar(string de, string assunto, bool chamado)
    {
        if (_dia is null) return;
        if (chamado)
        {
            var c = _dia.Rotina.Chamados.LastOrDefault(x => x.Cliente == de && x.Titulo == assunto);
            Avisar("chamados", c?.Id, $"Novo chamado · {de}", assunto);
            return;
        }
        if (de == AppPapo.RemetenteMae)
        {
            var m = _dia.Rotina.Caixa.LastOrDefault(x => x.De == de && x.Assunto == assunto);
            Avisar("papo", AppPapo.Mae, de, m?.Corpo ?? assunto);
            return;
        }
        var e = _dia.Rotina.Caixa.LastOrDefault(x => x.De == de && x.Assunto == assunto);
        Avisar("email", e?.Id, de, assunto);
    }

    void ConferirAvisos()
    {
        var estado = _estado();
        if (!_graficaAvisada && estado.Atual == Passo.Celular && estado.Resposta is null)
        {
            _graficaAvisada = true;
            Avisar("papo", AppPapo.Grafica, "Gráfica do bairro", Narrativa.MensagemGrafica);
        }
        var nova = _mundo().Cobra.Historico.LastOrDefault(m => m.Autor == AutorCobra.Cobra);
        if (nova is null || nova.Id <= _cobraAvisada) return;
        _cobraAvisada = nova.Id;
        if (!Aberto) Avisar("papo", AppPapo.Cobra, "Cobra", nova.Texto);
    }
}
