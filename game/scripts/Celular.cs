using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Manguinhos.Motor;

namespace Manguinhos.Jogo;

/// <summary>
/// Celular da protagonista, aberto com [C]: barra de status, tela inicial e cinco apps (Papo, Chamados, Mapa, E-mail e
/// Horário, em game/scripts/celular/). Faz o papel do tablet do IT Specialist Simulator. Com o celular guardado,
/// avisos entram pela borda da tela e [C] abre direto no app do aviso (roadmap.md, seção 4). Mora no autoload
/// <see cref="Partida"/>, então segue aberto no mesmo app quando a protagonista troca de lugar.
/// </summary>
public partial class Celular : CanvasLayer
{
    /// <summary>Bateria em cosmética: cai devagar com o relógio do jogo, sem regra no motor.</summary>
    const int MinutosPorPontoDeBateria = 12;

    readonly List<AppCelular> _apps = new() { new AppPapo(), new AppChamados(), new AppMapa(), new AppEmail(), new AppHorario(), new AppSom() };
    public AppPapo Papo => _apps.OfType<AppPapo>().Single();

    Control _aparelho = null!;
    BarraStatus _barra = null!;
    FundoTela _fundo = null!;
    PanelContainer _folha = null!;
    ScrollContainer _rolagem = null!;
    VBoxContainer _corpo = null!;
    NotificacaoBorda _notificacao = null!;

    ContextoCelular _contexto = null!;
    Func<Mundo> _mundo = null!;
    Func<PrimeirosPassos> _estado = null!;
    Func<bool> _bloqueado = () => false;
    Dia? _dia;
    object? _visto;

    AppCelular? _app;
    (string App, string? Detalhe)? _aviso;
    int _cobraAvisada;
    bool _graficaAvisada;

    public bool Aberto { get; private set; }

    public void AbrirAppExterna(string id, string? detalhe = null)
    {
        if (!Aberto) Abrir();
        AbrirApp(id, detalhe);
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
            Redesenhar = Redesenhar,
            AbrirApp = AbrirApp,
            Dono = this,
            Dia = dia,
            Musica = musica,
        };
        musica.Mudou += () =>
        {
            AtualizarBarra();
            if (_app is AppSom) Redesenhar();
        };
        dia.Mudou += r =>
        {
            AtualizarBarra();
            // Atualize também a jornada e os horários de abertura sem perder a posição de leitura.
            var visto = (r.Caixa, r.Chamados);
            if (Equals(visto, _visto))
            {
                if (Aberto && (_app is AppHorario || _app is AppMapa && r.Minuto % 60 == 0))
                {
                    var posicao = _rolagem.ScrollVertical;
                    Redesenhar();
                    _rolagem.ScrollVertical = posicao;
                }
                return;
            }
            _visto = visto;
            Redesenhar();
        };
        dia.Chegou += AoChegar;
    }

    /// <summary>O mundo foi trocado pelo de um save: o que já estava na conversa da Cobra não vira aviso.</summary>
    public void Reiniciar()
    {
        _cobraAvisada = _mundo().Cobra.Historico.Select(m => m.Id).DefaultIfEmpty(0).Max();
        Papo.Leituras.Reiniciar();
    }

    void AoMudarLeiturasPapo() => Callable.From(Redesenhar).CallDeferred();

    public override void _ExitTree() => Papo.Leituras.Mudou -= AoMudarLeiturasPapo;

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
        AddChild(_aparelho);
        void AjustarTela()
        {
            var altura = Math.Min(TemaCelular.AlturaTela + 24, GetViewport().GetVisibleRect().Size.Y - 16);
            _aparelho.OffsetTop = -altura / 2;
            _aparelho.OffsetBottom = altura / 2;
        }
        AjustarTela();
        GetViewport().SizeChanged += AjustarTela;
        TreeExiting += () => GetViewport().SizeChanged -= AjustarTela;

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

        // A folha clara cobre o fundo de tela quando um app está aberto.
        _folha = new PanelContainer { SizeFlagsVertical = Control.SizeFlags.ExpandFill };
        coluna.AddChild(_folha);
        _rolagem = new ScrollContainer { HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled };
        _folha.AddChild(_rolagem);
        _corpo = new VBoxContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        _corpo.AddThemeConstantOverride("separation", 10);
        _rolagem.AddChild(_corpo);

        coluna.AddChild(BarraNavegacao());

    }

    Control BarraNavegacao()
    {
        var painel = new PanelContainer();
        painel.AddThemeStyleboxOverride("panel", TemaCelular.Caixa(new Color(TemaCelular.Moldura, 0.85f), 0, 6));
        var linha = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center };
        linha.AddThemeConstantOverride("separation", 8);
        painel.AddChild(linha);
        linha.AddChild(Navegar("‹ Voltar", Voltar));
        linha.AddChild(Navegar("Início", () => { _app = null; Redesenhar(); }));
        var guardar = TemaCelular.Rotulo("", 12, TemaCelular.Branco, quebrar: false);
        linha.AddChild(guardar);
        void Atalho() => guardar.Text = Entradas.Instrucao("[C] guardar");
        Atalho();
        Opcoes.Mudou += Atalho;
        TreeExiting += () => Opcoes.Mudou -= Atalho;
        return painel;
    }

    static Button Navegar(string texto, Action acao)
    {
        var b = TemaCelular.Botao(texto, acao, quebrar: false);
        b.Flat = true;
        b.AddThemeStyleboxOverride("hover", TemaCelular.Caixa(new Color(1, 1, 1, .12f), 8, 10));
        b.AddThemeStyleboxOverride("pressed", TemaCelular.Caixa(new Color(1, 1, 1, .2f), 8, 10));
        foreach (var estado in new[] { "font_color", "font_hover_color", "font_pressed_color" })
            b.AddThemeColorOverride(estado, TemaCelular.Branco);
        b.AddThemeFontSizeOverride("font_size", 14);
        return b;
    }

    public override void _UnhandledInput(InputEvent evento)
    {
        if (!Aberto && !_bloqueado() && _dia is not null &&
            (evento.IsActionPressed("chamados") || evento is InputEventKey { Pressed: true, Echo: false, PhysicalKeycode: Key.None } k &&
             k.Keycode == Opcoes.Atual.Teclas["chamados"]))
        {
            GetViewport().SetInputAsHandled();
            _aviso = ("chamados", _dia.Rotina.ChamadoFixado);
            Abrir();
            return;
        }
        var fechar = Aberto && evento is InputEventKey { Pressed: true, Echo: false, Keycode: Key.Escape };
        if (!fechar && (!evento.IsActionPressed("celular") || _bloqueado())) return;
        GetViewport().SetInputAsHandled();
        if (Aberto || fechar) Fechar(); else Abrir();
    }

    /// <summary>Abre o celular: no app do último aviso, se houver; senão, onde estava.</summary>
    public void Abrir()
    {
        Sons.Atual?.TocarClique();
        if (_aviso is var (app, detalhe)) Escolher(app, detalhe);
        _aviso = null;
        _notificacao.Esconder();
        _aparelho.Visible = Aberto = true;
        Input.MouseMode = Input.MouseModeEnum.Visible;
        AtualizarBarra();
        Redesenhar();
    }

    public void Fechar()
    {
        if (Aberto) Sons.Atual?.TocarClique();
        _aparelho.Visible = Aberto = false;
        Input.MouseMode = Input.MouseModeEnum.Captured;
    }

    /// <summary>O mundo ou o tutorial mudou: confere avisos novos e redesenha se o celular estiver aberto.</summary>
    public void Atualizar()
    {
        if (_contexto is null) return;
        ConferirAvisos();
        AtualizarBarra();
        Redesenhar();
    }

    void Redesenhar()
    {
        if (_corpo is null || !Aberto) return;
        foreach (var filho in _corpo.GetChildren()) filho.QueueFree();
        _folha.AddThemeStyleboxOverride("panel", _app is null
            ? TemaCelular.Caixa(Colors.Transparent, 0, 18)
            : TemaCelular.Caixa(TemaCelular.Superficie, 0, 16));
        if (_app is null) MontarInicio();
        else _app.Montar(_corpo, _contexto);
        if (_app?.RolarParaFim == true) RolarParaFim();
        else _rolagem.ScrollVertical = 0;
    }

    async void RolarParaFim()
    {
        await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        _rolagem.ScrollVertical = (int)_rolagem.GetVScrollBar().MaxValue;
    }

    void MontarInicio()
    {
        var minuto = _dia?.Rotina.Minuto ?? Rotina.Inicio;
        _corpo.AddChild(new Control { CustomMinimumSize = new Vector2(0, 24) });
        var hora = TemaCelular.Rotulo(TemaCelular.Hora(minuto), 56, TemaCelular.Branco);
        hora.HorizontalAlignment = HorizontalAlignment.Center;
        _corpo.AddChild(hora);
        var data = TemaCelular.Rotulo(_dia?.Rotina.Relogio.Split(" · ")[0] ?? "", 16, TemaCelular.Branco);
        data.HorizontalAlignment = HorizontalAlignment.Center;
        _corpo.AddChild(data);
        var central = new Button { Text = "Central de notificações" };
        central.Pressed += () => Partida.Atual.CentralAvisos.Abrir();
        _corpo.AddChild(central);
        _corpo.AddChild(new Control { CustomMinimumSize = new Vector2(0, 72) });

        var bandeja = new PanelContainer { SizeFlagsHorizontal = Control.SizeFlags.ShrinkCenter };
        bandeja.AddThemeStyleboxOverride("panel", TemaCelular.Caixa(new Color(.08f, .09f, .11f, .66f), 20, 14));
        _corpo.AddChild(bandeja);

        var grade = new GridContainer { Columns = 3, SizeFlagsHorizontal = Control.SizeFlags.ShrinkCenter };
        grade.AddThemeConstantOverride("h_separation", 20);
        grade.AddThemeConstantOverride("v_separation", 16);
        bandeja.AddChild(grade);
        foreach (var app in _apps) grade.AddChild(Icone(app));
    }

    Control Icone(AppCelular app)
    {
        var coluna = new VBoxContainer();
        coluna.AddThemeConstantOverride("separation", 4);
        var botao = new Button
        {
            Icon = Paleta.Icone(app.Icone),
            IconAlignment = HorizontalAlignment.Center,
            FocusMode = Control.FocusModeEnum.None,
            CustomMinimumSize = new Vector2(60, 60),
            SizeFlagsHorizontal = Control.SizeFlags.ShrinkCenter,
        };
        botao.AddThemeConstantOverride("icon_max_width", 30);
        botao.AddThemeStyleboxOverride("normal", TemaCelular.Caixa(app.Cor, 16, 0));
        botao.AddThemeStyleboxOverride("hover", TemaCelular.Caixa(app.Cor.Lightened(0.12f), 16, 0));
        botao.AddThemeStyleboxOverride("pressed", TemaCelular.Caixa(app.Cor.Darkened(0.15f), 16, 0));
        foreach (var estado in new[] { "icon_normal_color", "icon_hover_color", "icon_pressed_color" })
            botao.AddThemeColorOverride(estado, TemaCelular.Branco);
        botao.Pressed += () => AbrirApp(app.Id, null);
        coluna.AddChild(botao);

        var selo = app.Selo(_contexto);
        if (selo > 0)
        {
            var marca = new PanelContainer { Position = new Vector2(44, -6), MouseFilter = Control.MouseFilterEnum.Ignore };
            marca.AddThemeStyleboxOverride("panel", TemaCelular.Caixa(TemaCelular.Erro, 10, 3));
            marca.AddChild(TemaCelular.Rotulo(selo.ToString(), 12, TemaCelular.Branco, quebrar: false));
            botao.AddChild(marca);
        }
        var nome = TemaCelular.Rotulo(app.Nome, 14, TemaCelular.Branco);
        nome.HorizontalAlignment = HorizontalAlignment.Center;
        nome.AutowrapMode = TextServer.AutowrapMode.Off;
        // Sombra para o nome não sumir nas partes claras do fundo de tela.
        nome.AddThemeColorOverride("font_shadow_color", new Color(0, 0, 0, 0.7f));
        nome.AddThemeConstantOverride("shadow_offset_y", 1);
        coluna.AddChild(nome);
        return coluna;
    }

    void Voltar()
    {
        if (_app is null) return;
        if (!_app.Voltar()) _app = null;
        Redesenhar();
    }

    void Escolher(string id, string? detalhe)
    {
        _app = _apps.First(a => a.Id == id);
        _app.Focar(detalhe);
    }

    void AbrirApp(string id, string? detalhe)
    {
        Escolher(id, detalhe);
        Redesenhar();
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

    void Avisar(string app, string? detalhe, string titulo, string texto)
    {
        var dono = _apps.First(a => a.Id == app);
        // Com o celular aberto no mesmo app, o aviso não precisa aparecer.
        if (Aberto && _app == dono) return;
        if (app != "chamados") Sons.Atual?.TocarVibracao();
        _aviso = (app, detalhe);
        if (!Aberto) _notificacao.Mostrar(dono.Nome, dono.Icone, dono.Cor, titulo, texto);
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
        // Fala nova da Cobra, por exemplo um comentário quando a verificação no PC recusa um falso sucesso.
        var nova = _mundo().Cobra.Historico.LastOrDefault(m => m.Autor == AutorCobra.Cobra);
        if (nova is null || nova.Id <= _cobraAvisada) return;
        _cobraAvisada = nova.Id;
        if (!Aberto) Avisar("papo", AppPapo.Cobra, "Cobra", nova.Texto);
    }
}
