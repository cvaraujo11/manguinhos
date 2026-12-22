using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Manguinhos.Motor;

namespace Manguinhos.Jogo;

/// <summary>
/// Autoload (project.godot) dono do estado que sobrevive à troca de cena: o <see cref="Motor.Mundo"/>, o <see cref="Dia"/>,
/// os <see cref="PrimeirosPassos"/> e o <see cref="SaveJogo"/>, mais o celular e o painel do canto, que andam com a
/// protagonista. As cenas (quarto, laboratório, gráfica) só leem e aplicam por aqui. O Mapa do celular chama
/// <see cref="IrPara"/>: a ação vai ao motor e a cena do lugar carrega atrás de uma tela de carregamento, sem vinheta
/// de trajeto (roadmap.md, M2a).
/// </summary>
public partial class Partida : Node
{
    /// <summary>
    /// Cena de cada lugar. As de fora de casa têm um marcador "Entrada" e um nó "Jogador" (lugares/MontadorSala.cs):
    /// ao chegar, a jogadora fica na entrada, virada como o marcador, olhando para dentro da sala.
    /// </summary>
    public static readonly IReadOnlyDictionary<Local, string> Cenas = new Dictionary<Local, string>
    {
        [Local.Quarto] = "res://cenas/Quarto.tscn",
        [Local.Colegio] = "res://cenas/Laboratorio.tscn",
        [Local.Grafica] = "res://cenas/Grafica.tscn",
        [Local.Telecentro] = "res://cenas/Telecentro.tscn",
    };

    public static Partida Atual { get; private set; } = null!;

    public Mundo Mundo { get; private set; } = null!;
    public PrimeirosPassos Passos { get; private set; } = null!;
    public Dia Dia { get; private set; } = null!;
    public Celular Celular { get; private set; } = null!;
    public Sons Sons { get; private set; } = null!;
    /// <summary>O jogador já escolheu na tela inicial (continuar ou jogo novo). Antes disso o relógio não anda e nada é gravado.</summary>
    public bool Iniciada { get; private set; }
    /// <summary>A tela de carregamento está na frente: relógio parado, celular fechado, save em espera.</summary>
    public bool Carregando { get; private set; }
    public EstadoJogo Estado => new(Mundo, Dia.Rotina, Passos);

    /// <summary>O mundo mudou, por ação de qualquer cena, do celular ou de um save.</summary>
    public event Action<Mundo>? MundoMudou;
    /// <summary>Toda ação aplicada ao mundo, com o resultado.</summary>
    public event Action<Acao, Resultado>? AcaoAplicada;
    /// <summary>O tutorial mudou: estado anterior e novo.</summary>
    public event Action<PrimeirosPassos, PrimeirosPassos>? PassosMudaram;
    public event Action? JogoRestaurado;

    Hud _painel = null!;
    internal Hud PainelJogo => _painel;
    public SaveJogo Arquivo { get; private set; } = null!;
    PassagemDeLugar _passagem = null!;
    CartaoChegada _chegada = null!;
    CanvasLayer _menuPausa = null!;
    CanvasLayer _janelaOpcoes = null!;
    CanvasLayer _janelaCreditos = null!;
    Func<bool>? _bloqueioDaCena;
    string? _caminhoCarregando;
    Local _localCarregando, _localAnterior;
    double _tempoCarregando;
    int _indiceDica;
    bool _trocaPedida;
    bool _capturarMouseAoFecharModal;
    bool _voltarParaPausa;
    /// <summary>Entre trocar a rotina e o mundo pelos do save: a rotina nova não deve mexer no mundo velho.</summary>
    bool _restaurando, _encerrando, _sairDepoisDaTroca;
    ulong _cenaVista;

    public ResultadoRotina? PreviaSono { get; private set; }

    public Central CentralAvisos { get; private set; } = null!;
    public bool OpcoesAberta => CentralAvisos?.Visible == true || _menuPausa?.Visible == true || _janelaOpcoes?.Visible == true || _janelaCreditos?.Visible == true;

    public override void _EnterTree() => Atual = this;

    public override void _Ready()
    {
        GetTree().AutoAcceptQuit = false;
        GetTree().Root.CloseRequested += SolicitarSaida;
        TreeExiting += () => GetTree().Root.CloseRequested -= SolicitarSaida;
        Opcoes.Carregar(GetTree());
        var contraste = new CanvasLayer { Name = "AltoContraste", Layer = 60, Visible = Opcoes.Atual.Contraste };
        AddChild(contraste);
        var filtro = new ColorRect { MouseFilter = Control.MouseFilterEnum.Ignore };
        contraste.AddChild(filtro);
        filtro.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        filtro.Material = new ShaderMaterial { Shader = new Shader { Code = """
            shader_type canvas_item;
            render_mode unshaded;
            uniform sampler2D tela : hint_screen_texture, filter_nearest, repeat_disable;
            void fragment() {
                vec3 cor = texture(tela, SCREEN_UV).rgb;
                COLOR = vec4(clamp((cor - 0.5) * 1.35 + 0.5, 0.0, 1.0), 1.0);
            }
            """ } };
        void AtualizarContraste() => contraste.Visible = Opcoes.Atual.Contraste;
        Opcoes.Mudou += AtualizarContraste;
        TreeExiting += () => Opcoes.Mudou -= AtualizarContraste;
        Sons = new Sons { Name = "Sons" };
        AddChild(Sons);
        var novo = EstadoJogo.Novo();
        Mundo = novo.Mundo;
        Passos = novo.PrimeirosPassos;

        Dia = new Dia { Name = "Dia" };
        AddChild(Dia);
        Dia.Configurar(() => Mundo, () => !Iniciada || !Passos.Concluido || Carregando || OpcoesAberta ||
            Dia.Rotina.FimDaDemo || (Opcoes.Atual.Ritmo == RitmoJogo.Aprendizado && Celular.Aberto));

        _painel = new Hud { Name = "Hud", Visible = false };
        AddChild(_painel);
        Dia.Mudou += _painel.Mostrar;
        Dia.Notificar += (aviso, total) =>
        {
            if (_restaurando || (_esperando && aviso.Tipo != TipoAviso.Tecnico)) return;
            var tocarSomAlerta = aviso.Tipo == TipoAviso.Atraso || (aviso.Tipo == TipoAviso.Oferta && Opcoes.Atual.SomCelular);
            if (tocarSomAlerta)
                Sons.TocarChamado(vencido: aviso.Tipo == TipoAviso.Atraso);
            if (total == 1 && (aviso.Tipo is TipoAviso.Oferta or TipoAviso.Mensagem) && Celular?.Aberto == false) return;
            _painel.Notificar(aviso, total);
        };
        Dia.Mudou += _ => SincronizarGrafica();
        Dia.Mudou += r => { if (r.FimDaDemo) MostrarFimDaDemo(r); };
        _painel.Mostrar(Dia.Rotina);

        Celular = new Celular { Name = "Celular" };
        AddChild(Celular);
        Celular.Configurar(this);

        Arquivo = new SaveJogo { Name = "SaveJogo" };
        AddChild(Arquivo);
        Arquivo.Configurar(() => Estado, () => Iniciada && !Carregando);

        Arquivo.Gravacao += ok =>
        {
            if (!ok) Dia.Registrar(TipoAviso.Tecnico, "Não foi possível salvar · Confira o espaço livre. Vou tentar de novo.");
            else _painel.IndicarSave(Arquivo.Espaco);
        };

        _passagem = new PassagemDeLugar { Name = "PassagemDeLugar" };
        AddChild(_passagem);
        _chegada = new CartaoChegada { Name = "CartaoChegada" };
        AddChild(_chegada);
        CentralAvisos = new Central { Name = "Central", Visible = false, Layer = 28 };
        AddChild(CentralAvisos);
        _menuPausa = Menu.CriarPausa(
            this,
            aoContinuar: FecharPausa,
            aoAbrirOpcoes: () => AbrirOpcoes(capturarAoFechar: false),
            aoAbrirCreditos: () => AbrirCreditos(capturarAoFechar: false));
        _janelaOpcoes = Opcoes.CriarCamada(this, AoFecharModal);
        _janelaCreditos = Menu.CriarCreditos(this, AoFecharModal);
    }

    public void AbrirOpcoes(bool capturarAoFechar = false)
    {
        _voltarParaPausa = _menuPausa.Visible;
        _menuPausa.Visible = false;
        _capturarMouseAoFecharModal = capturarAoFechar;
        _janelaCreditos.Visible = false;
        _janelaOpcoes.Visible = true;
        Input.MouseMode = Input.MouseModeEnum.Visible;
    }

    public void AbrirCreditos(bool capturarAoFechar = false)
    {
        _voltarParaPausa = _menuPausa.Visible;
        _menuPausa.Visible = false;
        _capturarMouseAoFecharModal = capturarAoFechar;
        _janelaOpcoes.Visible = false;
        _janelaCreditos.Visible = true;
        Input.MouseMode = Input.MouseModeEnum.Visible;
    }

    void AoFecharModal()
    {
        if (_voltarParaPausa)
        {
            _voltarParaPausa = false;
            _menuPausa.Visible = true;
            return;
        }
        if (_capturarMouseAoFecharModal) Input.MouseMode = Input.MouseModeEnum.Captured;
    }

    public void PrepararSono()
    {
        if (!Passos.Concluido)
        {
            Dia.Registrar(TipoAviso.Incompleto, "Primeiros passos · Termine o tutorial antes de dormir.");
            return;
        }
        var previa = Dia.Rotina.Dormir(Mundo);
        if (!previa.Aceita)
        {
            Dia.Registrar(TipoAviso.Indisponivel, "Ainda não · " + previa.Saida);
            return;
        }
        PreviaSono = previa;
        _menuPausa.Visible = true;
        Input.MouseMode = Input.MouseModeEnum.Visible;
    }

    public void ConfirmarSono()
    {
        if (PreviaSono is null) return;
        FecharPausa();
        _esperando = true;
        try
        {
            var resultado = Dia.Dormir();
            Arquivo.Gravar(Estado);
            if (!resultado.Rotina.FimDaDemo) _painel.Avisar("Bom dia · Resumo", resultado.Saida + "\n" +
                Dia.Rotina.Diario.Balanco(Dia.Rotina.Dia - 1).Texto(), Paleta.AzulEstacao, compromisso: true);
        }
        finally { _esperando = false; }
    }

    bool _esperando;

    public void Esperar()
    {
        _esperando = true;
        try { Dia.Esperar(); Arquivo.Gravar(Estado); }
        finally { _esperando = false; }
        var r = Dia.Rotina;
        var pendentes = r.Chamados.Count(c => c.Pendente);
        Avisar(r.Relogio, $"Chamados pendentes: {pendentes} · Reputação: {r.Reputacao}%  [C]", Paleta.AzulEstacao);
    }

    public bool SalvarESair()
    {
        if (!Arquivo.Gravar(Estado)) return false;
        Encerrar(0);
        return true;
    }

    void SolicitarSaida()
    {
        if (_encerrando) return;
        if (!Iniciada) { Encerrar(0); return; }
        if (Carregando) { _sairDepoisDaTroca = true; return; }
        if (GetNodeOrNull("FalhaAoSair") is not null || SalvarESair()) return;

        var pausada = GetTree().Paused;
        var mouse = Input.MouseMode;
        Input.MouseMode = Input.MouseModeEnum.Visible;
        var aviso = new ConfirmationDialog
        {
            Name = "FalhaAoSair", Title = "Progresso não salvo",
            DialogText = "Não foi possível gravar a partida. Sair mesmo assim perde as alterações desde a última gravação.",
            OkButtonText = "Sair sem salvar", CancelButtonText = "Voltar ao jogo",
            Exclusive = true, ProcessMode = ProcessModeEnum.Always,
        };
        AddChild(aviso);
        GetTree().Paused = true;
        aviso.Confirmed += () => Encerrar(0);
        aviso.Canceled += () =>
        {
            GetTree().Paused = pausada;
            Input.MouseMode = mouse;
            aviso.QueueFree();
        };
        aviso.PopupCentered(new Vector2I(460, 160));
        aviso.GetCancelButton().GrabFocus();
    }

    // Pare as fontes antes de desmontar o mixer. A pausa impede outra ação ou gravação durante a saída.
    public void Encerrar(int codigo)
    {
        if (_encerrando) return;
        _encerrando = true;
        var arvore = GetTree();
        Sons.Parar();
        arvore.CurrentScene?.GetNodeOrNull<SonsEquipamentos>("SonsEquipamentos")?.Parar();
        arvore.CurrentScene?.GetNodeOrNull<PaisagemSonora>("PaisagemSonora")?.Parar();
        foreach (var no in arvore.Root.FindChildren("*", "AudioStreamPlayer", true, false))
        {
            var player = (AudioStreamPlayer)no;
            player.Stop();
            player.Stream = null;
        }
        arvore.Paused = true;
        _ = AguardarAudio(arvore, codigo);
    }

    async System.Threading.Tasks.Task AguardarAudio(SceneTree arvore, int codigo)
    {
        // O primeiro quadro após uma troca de cena pode consumir um timer inteiro.
        // O mixer roda em tempo real e precisa concluir os playbacks antes do Quit.
        var inicio = Time.GetTicksMsec();
        do
        {
            await ToSignal(arvore, SceneTree.SignalName.ProcessFrame);
        } while (Time.GetTicksMsec() - inicio < 250);
        GC.Collect();
        GC.WaitForPendingFinalizers();
        await ToSignal(arvore, SceneTree.SignalName.ProcessFrame);
        await ToSignal(arvore, SceneTree.SignalName.ProcessFrame);
        arvore.Quit(codigo);
    }

    void FecharPausa()
    {
        PreviaSono = null;
        _voltarParaPausa = false;
        _menuPausa.Visible = false;
        Input.MouseMode = Input.MouseModeEnum.Captured;
    }

    public override void _Input(InputEvent evento)
    {
        if (Opcoes.Capturar(evento)) GetViewport().SetInputAsHandled();
    }

    public override void _UnhandledInput(InputEvent evento)
    {
        if (evento is not InputEventKey { Pressed: true, Echo: false, Keycode: Key.Escape }) return;
        if (_janelaCreditos.Visible)
        {
            GetViewport().SetInputAsHandled();
            _janelaCreditos.Visible = false;
            AoFecharModal();
            return;
        }
        if (_janelaOpcoes.Visible)
        {
            GetViewport().SetInputAsHandled();
            _janelaOpcoes.Visible = false;
            AoFecharModal();
            return;
        }
        if (_menuPausa.Visible)
        {
            GetViewport().SetInputAsHandled();
            FecharPausa();
            return;
        }
        if (!Iniciada || Carregando || Celular.Aberto || _bloqueioDaCena?.Invoke() == true || Dia.Rotina.FimDaDemo) return;
        GetViewport().SetInputAsHandled();
        _menuPausa.Visible = true;
        Input.MouseMode = Input.MouseModeEnum.Visible;
    }

    // ---------- Ouvintes das cenas ----------

    /// <summary>
    /// Liga os ouvintes de uma cena aos eventos da partida e os desliga quando <paramref name="dono"/> sai da árvore,
    /// para a cena que ficou para trás não receber nada depois de liberada.
    /// </summary>
    public void Ouvir(Node dono, Action<Mundo>? mundo = null, Action<PrimeirosPassos, PrimeirosPassos>? passos = null, Action<Rotina>? rotina = null, Action? restaurou = null)
    {
        if (mundo is not null) MundoMudou += mundo;
        if (passos is not null) PassosMudaram += passos;
        if (rotina is not null) Dia.Mudou += rotina;
        if (restaurou is not null) JogoRestaurado += restaurou;
        dono.TreeExiting += () =>
        {
            if (mundo is not null) MundoMudou -= mundo;
            if (passos is not null) PassosMudaram -= passos;
            if (rotina is not null) Dia.Mudou -= rotina;
            if (restaurou is not null) JogoRestaurado -= restaurou;
        };
    }

    /// <summary>A cena diz quando o celular não abre (estação ou tela inicial na frente). Vale enquanto <paramref name="dono"/> existir.</summary>
    public void BloquearCelular(Node dono, Func<bool> bloqueado)
    {
        _bloqueioDaCena = bloqueado;
        dono.TreeExiting += () => { if (_bloqueioDaCena == bloqueado) _bloqueioDaCena = null; };
    }

    public bool CelularBloqueado => Dia.Rotina.FimDaDemo || Carregando || OpcoesAberta || _bloqueioDaCena?.Invoke() == true;

    // ---------- Estado ----------

    /// <summary>Aplica uma ação ao mundo. O tutorial observa o resultado, e o dia, o celular e as cenas ficam sabendo.</summary>
    public Resultado Aplicar(Acao acao)
    {
        var r = Homelab.Aplicar(Mundo, acao);
        if (!r.Aceita && r.Saida.Length > 0)
        {
            var tipo = Aviso.Falha(acao);
            Dia.Registrar(tipo, tipo == TipoAviso.Tecnico ? "Consulte a saída do terminal para corrigir a operação." : r.Saida);
        }
        else if (r.Mundo.Etapa != Mundo.Etapa && r.Mundo.Etapa is Etapa.Operacao or Etapa.Concluido)
            Dia.Registrar(TipoAviso.Conclusao, r.Mundo.Etapa == Etapa.Operacao ? "Implantação do portal comprovada" : "Portal recuperado");
        Sons.AoAplicar(Mundo, acao, r);
        AtualizarImpressora(r.Mundo);
        var mudou = !ReferenceEquals(r.Mundo, Mundo);
        Mundo = r.Mundo;
        MudarPassos(Passos.Observar(acao, r));
        AcaoAplicada?.Invoke(acao, r);
        if (mudou) AvisarMundo();
        return r;
    }

    public void MudarPassos(PrimeirosPassos novo)
    {
        if (novo == Passos) return;
        var antes = Passos;
        Passos = novo;
        PassosMudaram?.Invoke(antes, novo);
        if (antes.Atual != novo.Atual || antes.Resposta != novo.Resposta) Celular.Atualizar();
        if (novo.Concluido && !antes.Concluido)
        {
            if (!novo.Pulado) Dia.Registrar(TipoAviso.Conclusao, "Primeiros passos");
            Dia.ConcluirTutorial();
        }
    }

    /// <summary>Chamado da gráfica ou do laboratório que acabou de chegar traz a sua falha para o mundo (Sincronizar, idempotente).</summary>
    void SincronizarGrafica()
    {
        if (_restaurando) return;
        var m = ServidorCasa.Sincronizar(LaboratorioColegio.Sincronizar(GraficaBairro.Sincronizar(Mundo, Dia.Rotina), Dia.Rotina), Dia.Rotina);
        if (ReferenceEquals(m, Mundo)) return;
        AtualizarImpressora(m);
        Mundo = m;
        AvisarMundo();
    }

    /// <summary>Jogo novo, com ou sem tutorial: o save passa a gravar e o relógio aguarda o fim do tutorial.</summary>
    public void Iniciar()
    {
        Iniciada = true;
        _painel.Visible = true;
        _chegada.Mostrar(Mundo.Local, Dia.Rotina);
    }

    /// <summary>
    /// Continuar: troca tudo pelo save, sem aplicar ação nenhuma. A rotina volta antes do mundo, para o dia não receber
    /// de novo o que já tinha chegado. Se o save é de outro lugar, a cena desse lugar carrega em seguida.
    /// </summary>
    public void Restaurar(EstadoJogo e)
    {
        Iniciada = true;
        _painel.Visible = true;
        _restaurando = true;
        Dia.Restaurar(e.Rotina);
        Mundo = e.Mundo;
        _restaurando = false;
        var antes = Passos;
        Passos = e.PrimeirosPassos;
        Celular.Reiniciar();
        PassosMudaram?.Invoke(antes, Passos);
        AvisarMundo();
        if (Passos.Concluido) Dia.ConcluirTutorial();
        SincronizarGrafica();
        JogoRestaurado?.Invoke();
        if (LocalDaCena(GetTree().CurrentScene) != Mundo.Local) Carregar(Mundo.Local);
        else _chegada.Mostrar(Mundo.Local, Dia.Rotina);
    }

    void AtualizarImpressora(Mundo depois)
    {
        if (Mundo.Local == Local.Grafica && !ReferenceEquals(Mundo.Grafica, depois.Grafica))
            GetTree().CurrentScene?.GetNodeOrNull<SonsEquipamentos>("SonsEquipamentos")?.Imprimir(Mundo.Grafica, depois.Grafica);
    }

    void AvisarMundo()
    {
        Dia.Observar(Mundo);
        Celular.Atualizar();
        MundoMudou?.Invoke(Mundo);
    }

    // ---------- Troca de cena ----------

    /// <summary>Vai a outro lugar pelo Mapa. Falso quando o motor recusa (já está lá) ou uma troca já está em andamento.</summary>
    public bool IrPara(Local destino)
    {
        if (Carregando) return false;
        if (destino != Mundo.Local && Dia.Rotina.MotivoFechado(destino) is { } fechado)
        {
            Dia.Registrar(TipoAviso.Indisponivel, "Fechado agora · " + fechado);
            return false;
        }
        if (!Aplicar(new Acao.IrPara(destino)).Aceita) return false;
        Celular.Fechar();
        Carregar(destino);
        return true;
    }

    void Carregar(Local local)
    {
        _chegada.Esconder();
        Carregando = true;
        _localCarregando = local;
        _tempoCarregando = 0;
        _trocaPedida = false;
        Input.MouseMode = Input.MouseModeEnum.Captured;
        var atual = GetTree().CurrentScene;
        _cenaVista = atual?.GetInstanceId() ?? 0;
        _localAnterior = LocalDaCena(atual) ?? Local.Quarto;
        _passagem.Comecar(_localAnterior, local, Dia.Rotina, Menu.DicasCarregamento[_indiceDica++ % Menu.DicasCarregamento.Length]);
        var caminho = Cenas[local];
        _caminhoCarregando = ResourceLoader.LoadThreadedRequest(caminho) == Error.Ok ? caminho : null;
        if (_caminhoCarregando is null) Desistir(caminho, "o pedido de carregamento foi recusado");
    }

    /// <summary>A cena não carregou: a jogadora fica onde estava, e o mundo volta a dizer isso.</summary>
    void Desistir(string caminho, string motivo)
    {
        GD.PushError($"Partida: não deu para carregar {caminho} ({motivo}); a jogadora fica onde estava.");
        _caminhoCarregando = null;
        if (Mundo.Local != _localAnterior) Aplicar(new Acao.IrPara(_localAnterior));
        _passagem.Revelar(() => Carregando = false);
        Dia.Registrar(TipoAviso.Tecnico, $"Não foi possível ir · Você continua em {IdentidadeVisual.Nome(_localAnterior)}. Tente novamente pelo mapa.");
    }

    Rotina? _rotinaVista;
    Mundo? _mundoVisto;
    Passo? _passoVisto;

    public override void _Process(double delta)
    {
        if (_sairDepoisDaTroca && !Carregando)
        {
            _sairDepoisDaTroca = false;
            SolicitarSaida();
            return;
        }
        var cena = GetTree().CurrentScene;
        var rotina = Iniciada && Opcoes.Atual.Orientacoes && !Celular.Aberto && !CelularBloqueado ? Dia.Rotina : null;
        if (!ReferenceEquals(rotina, _rotinaVista) || !ReferenceEquals(Mundo, _mundoVisto) || _passoVisto != Passos.Atual
            || cena?.GetInstanceId() != _cenaVista)
        {
            _rotinaVista = rotina;
            _mundoVisto = Mundo;
            _passoVisto = Passos.Atual;
            var guia = Passos.Concluido ? rotina?.Acompanhamento(Mundo) : null;
            var historia = rotina is null || guia is not null ? null : JornadaDemo.Atual(rotina, Mundo, Passos);
            var alvo = guia is not null ? JornadaDemo.AlvoDoChamado(guia, Mundo)
                : historia?.Destino == Mundo.Local ? historia.Alvo : null;
            _painel.Acompanhar(guia, Passos.Concluido ? historia : null, alvo);
        }
        if (cena is not null && cena.GetInstanceId() != _cenaVista)
        {
            _cenaVista = cena.GetInstanceId();
            AoEntrarNaCena(cena);
        }
        if (!Carregando || _trocaPedida || _caminhoCarregando is not { } caminho) return;
        _tempoCarregando += delta;

        var progresso = new Godot.Collections.Array();
        var status = ResourceLoader.LoadThreadedGetStatus(caminho, progresso);
        _passagem.Atualizar(progresso.Count > 0 ? progresso[0].AsDouble() * 100 : 0, _tempoCarregando);
        if (status is ResourceLoader.ThreadLoadStatus.InvalidResource or ResourceLoader.ThreadLoadStatus.Failed)
        {
            Desistir(caminho, status.ToString());
            return;
        }
        if (status != ResourceLoader.ThreadLoadStatus.Loaded || !_passagem.Coberta) return;

        _caminhoCarregando = null;
        if (ResourceLoader.LoadThreadedGet(caminho) is not PackedScene pacote)
        {
            Desistir(caminho, "o arquivo não é uma cena");
            return;
        }
        _trocaPedida = true;
        Sons.TocarPorta();
        var erro = GetTree().ChangeSceneToPacked(pacote);
        if (erro != Error.Ok) Desistir(caminho, erro.ToString());
    }

    /// <summary>
    /// A cena nova entrou: a jogadora vai para a "Entrada", a tela de carregamento sai e o jogador da cena para de andar
    /// com o celular aberto.
    /// </summary>
    void AoEntrarNaCena(Node cena)
    {
        Opcoes.AplicarLuzNaArvore(cena);
        var local = LocalDaCena(cena);
        Sons.DefinirAmbiente(local);
        if (local is not null) cena.AddChild(new SonsEquipamentos { Name = "SonsEquipamentos" });
        if (local is not null || cena is Casa) cena.AddChild(new PaisagemSonora { Name = "PaisagemSonora" });
        // Cena aberta direto pelo editor ou pela linha de comando: o mundo passa a estar nela, sem gravar nada.
        if (!Iniciada && local is { } l && l != Mundo.Local) Mundo = Homelab.Aplicar(Mundo, new Acao.IrPara(l)).Mundo;
        if (cena.FindChild("Jogador", recursive: true, owned: false) is Jogador jogador)
        {
            var ocupado = jogador.Ocupado;
            jogador.Ocupado = () => Dia.Rotina.FimDaDemo || ocupado() || Celular.Aberto || Carregando || OpcoesAberta;
            if (cena.FindChild("Entrada", recursive: true, owned: false) is Node3D entrada)
            {
                // O marcador fica no piso; o jogador, 5 cm acima, como a sala o cria. Só o giro em Y: a câmera começa no nível.
                jogador.GlobalPosition = entrada.GlobalPosition + new Vector3(0, 0.05f, 0);
                jogador.GlobalRotation = new Vector3(0, entrada.GlobalRotation.Y, 0);
            }
        }
        if (Carregando && local == _localCarregando)
        {
            _passagem.Revelar(() =>
            {
                Carregando = false;
                Celular.Atualizar();
                _chegada.Mostrar(local.Value, Dia.Rotina);
            });
        }
    }

    static Local? LocalDaCena(Node? cena)
    {
        if (cena is null) return null;
        foreach (var (local, caminho) in Cenas)
            if (cena.SceneFilePath == caminho) return local;
        return null;
    }

    // ---------- Aviso e fim da demo ----------

    /// <summary>Aviso no canto da tela, o mesmo das mensagens e chamados que chegam.</summary>
    public void Avisar(string titulo, string texto, Color cor) => _painel.Avisar(titulo, texto, cor);

    CanvasLayer? _fimDaDemo;

    /// <summary>Ela dormiu na noite da segunda: o relógio para e aparece o resumo dos três dias.</summary>
    void MostrarFimDaDemo(Rotina r)
    {
        if (_fimDaDemo is not null) return;
        _fimDaDemo = new CanvasLayer { Name = "FimDaDemo", Layer = 20 };
        AddChild(_fimDaDemo);
        var fundo = new ColorRect { Color = new Color(0.07f, 0.08f, 0.09f, 0.94f) };
        fundo.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        _fimDaDemo.AddChild(fundo);
        var centro = new CenterContainer();
        centro.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        Opcoes.ComRolagem(_fimDaDemo, centro);
        var coluna = new VBoxContainer { Theme = Paleta.Tema(20) };
        coluna.AddThemeConstantOverride("separation", 14);
        centro.AddChild(coluna);
        var resolvidos = r.Chamados.Count(c => c.Estado == EstadoChamado.Resolvido);
        var recusados = r.Chamados.Count(c => c.Estado == EstadoChamado.Recusado);
        var vencidos = r.Chamados.Where(c => c.Estado == EstadoChamado.Expirado).ToList();
        var compromissos = vencidos.Count(c => c.AssumidoAoVencer == true);
        var ofertas = vencidos.Count(c => c.AssumidoAoVencer == false);
        var antigos = vencidos.Count - compromissos - ofertas;
        // Rótulo com quebra de linha dentro de CenterContainer precisa de largura mínima, senão quebra palavra a palavra.
        coluna.CustomMinimumSize = new Vector2(600, 0);
        coluna.AddChild(Paleta.Rotulo("MANGUINHOS   /   FIM DA DEMO", Paleta.AmbarAlerta, 16));
        coluna.AddChild(Paleta.Rotulo("Três dias no bairro", Paleta.RebocoGasto, 40));
        var destaque = r.Chamados.LastOrDefault(c => c.Estado == EstadoChamado.Resolvido);
        var lembranca = destaque is null
            ? "Na próxima partida, abra Chamados no celular e escolha seu primeiro atendimento."
            : $"Um problema que você resolveu para {destaque.Cliente}: {destaque.Titulo}";
        coluna.AddChild(Paleta.Rotulo(lembranca, Paleta.RebocoGasto, 20));
        coluna.AddChild(Paleta.Rotulo(
            $"Resolvidos: {resolvidos} · recusados: {recusados}\n" +
            $"Compromissos vencidos: {compromissos}\nOfertas expiradas sem penalidade: {ofertas}\n" +
            (antigos > 0 ? $"Vencidos sem registro de aceite: {antigos}\n" : "") +
            $"Nível {r.Nivel} · {r.Experiencia} de experiência · reputação {r.Reputacao}%\n" +
            $"Simulado do Colégio Imperial: {(r.SimuladoFeito ? "concluído" : "ausente")}\n\nObrigado por jogar Manguinhos.", Paleta.RebocoGasto, 22));
        foreach (var rotulo in coluna.GetChildren().OfType<Label>()) rotulo.CustomMinimumSize = new Vector2(600, 0);
        var resumo = new Button { Text = "Resumo por dia" };
        resumo.Pressed += () => CentralAvisos.Abrir(2);
        coluna.AddChild(resumo);
        var sair = new Button { Text = "Sair do jogo", FocusMode = Control.FocusModeEnum.All, SizeFlagsHorizontal = Control.SizeFlags.ShrinkBegin };
        sair.Pressed += () =>
        {
            if (!SalvarESair()) sair.Text = "Falha ao salvar · tentar de novo";
        };
        coluna.AddChild(sair);
        Input.MouseMode = Input.MouseModeEnum.Visible;
        sair.CallDeferred(Control.MethodName.GrabFocus);
    }
}
