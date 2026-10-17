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
    /// <summary>A tela de carregamento fica pelo menos este tempo, para não piscar quando a cena já está na memória.</summary>
    const double SegundosMinimosCarregando = 0.6;

    /// <summary>
    /// Cena de cada lugar. As de fora de casa têm um marcador "Entrada" e um nó "Jogador" (lugares/MontadorSala.cs):
    /// ao chegar, a jogadora fica na entrada, virada como o marcador, olhando para dentro da sala.
    /// </summary>
    public static readonly IReadOnlyDictionary<Local, string> Cenas = new Dictionary<Local, string>
    {
        [Local.Quarto] = "res://cenas/Quarto.tscn",
        [Local.Colegio] = "res://cenas/Laboratorio.tscn",
        [Local.Grafica] = "res://cenas/Grafica.tscn",
    };

    public static Partida Atual { get; private set; } = null!;

    public Mundo Mundo { get; private set; } = null!;
    public PrimeirosPassos Passos { get; private set; } = null!;
    public Dia Dia { get; private set; } = null!;
    public Celular Celular { get; private set; } = null!;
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

    Hud _painel = null!;
    SaveJogo _save = null!;
    CanvasLayer _telaCarregando = null!;
    Label _destino = null!;
    ProgressBar _progresso = null!;
    Func<bool>? _bloqueioDaCena;
    string? _caminhoCarregando;
    Local _localCarregando, _localAnterior;
    double _tempoCarregando;
    bool _trocaPedida;
    /// <summary>Entre trocar a rotina e o mundo pelos do save: a rotina nova não deve mexer no mundo velho.</summary>
    bool _restaurando;
    ulong _cenaVista;

    public override void _EnterTree() => Atual = this;

    public override void _Ready()
    {
        Entradas.Registrar();
        var novo = EstadoJogo.Novo();
        Mundo = novo.Mundo;
        Passos = novo.PrimeirosPassos;

        Dia = new Dia { Name = "Dia" };
        AddChild(Dia);
        Dia.Configurar(() => Mundo, () => !Iniciada || Carregando || Dia.Rotina.FimDaDemo);

        _painel = new Hud { Name = "Hud" };
        AddChild(_painel);
        Dia.Mudou += _painel.Mostrar;
        Dia.Chegou += (de, assunto, chamado) =>
            _painel.Avisar(chamado ? "Novo chamado" : "Nova mensagem", $"{de} · {assunto}  [C]", chamado ? Paleta.AmbarAlerta : Paleta.AzulEstacao);
        Dia.Expirou += c => _painel.Avisar("Chamado vencido", $"{c.Cliente} · {c.Titulo}", Paleta.VermelhoTijolo);
        Dia.Mudou += _ => SincronizarGrafica();
        Dia.Mudou += r => { if (r.FimDaDemo) MostrarFimDaDemo(r); };
        _painel.Mostrar(Dia.Rotina);

        Celular = new Celular { Name = "Celular" };
        AddChild(Celular);
        Celular.Configurar(this);

        _save = new SaveJogo { Name = "SaveJogo" };
        AddChild(_save);
        _save.Configurar(() => Estado, () => Iniciada && !Carregando);

        MontarTelaCarregando();
    }

    // ---------- Ouvintes das cenas ----------

    /// <summary>
    /// Liga os ouvintes de uma cena aos eventos da partida e os desliga quando <paramref name="dono"/> sai da árvore,
    /// para a cena que ficou para trás não receber nada depois de liberada.
    /// </summary>
    public void Ouvir(Node dono, Action<Mundo>? mundo = null, Action<PrimeirosPassos, PrimeirosPassos>? passos = null)
    {
        if (mundo is not null) MundoMudou += mundo;
        if (passos is not null) PassosMudaram += passos;
        dono.TreeExiting += () =>
        {
            if (mundo is not null) MundoMudou -= mundo;
            if (passos is not null) PassosMudaram -= passos;
        };
    }

    /// <summary>A cena diz quando o celular não abre (estação ou tela inicial na frente). Vale enquanto <paramref name="dono"/> existir.</summary>
    public void BloquearCelular(Node dono, Func<bool> bloqueado)
    {
        _bloqueioDaCena = bloqueado;
        dono.TreeExiting += () => { if (_bloqueioDaCena == bloqueado) _bloqueioDaCena = null; };
    }

    public bool CelularBloqueado => Carregando || _bloqueioDaCena?.Invoke() == true;

    // ---------- Estado ----------

    /// <summary>Aplica uma ação ao mundo. O tutorial observa o resultado, e o dia, o celular e as cenas ficam sabendo.</summary>
    public Resultado Aplicar(Acao acao)
    {
        var r = Homelab.Aplicar(Mundo, acao);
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
        if (novo.Concluido && !antes.Concluido) Dia.ConcluirTutorial();
    }

    /// <summary>Chamado da gráfica ou do laboratório que acabou de chegar traz a sua falha para o mundo (Sincronizar, idempotente).</summary>
    void SincronizarGrafica()
    {
        if (_restaurando) return;
        var m = ServidorCasa.Sincronizar(LaboratorioColegio.Sincronizar(GraficaBairro.Sincronizar(Mundo, Dia.Rotina), Dia.Rotina), Dia.Rotina);
        if (ReferenceEquals(m, Mundo)) return;
        Mundo = m;
        AvisarMundo();
    }

    /// <summary>Jogo novo, com ou sem tutorial: o relógio começa a andar e o save passa a gravar.</summary>
    public void Iniciar() => Iniciada = true;

    /// <summary>
    /// Continuar: troca tudo pelo save, sem aplicar ação nenhuma. A rotina volta antes do mundo, para o dia não receber
    /// de novo o que já tinha chegado. Se o save é de outro lugar, a cena desse lugar carrega em seguida.
    /// </summary>
    public void Restaurar(EstadoJogo e)
    {
        Iniciada = true;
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
        if (LocalDaCena(GetTree().CurrentScene) != Mundo.Local) Carregar(Mundo.Local);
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
            Avisar("Fechado agora", fechado, Paleta.AmbarAlerta);
            return false;
        }
        if (!Aplicar(new Acao.IrPara(destino)).Aceita) return false;
        Celular.Fechar();
        Carregar(destino);
        return true;
    }

    void Carregar(Local local)
    {
        Carregando = true;
        _localCarregando = local;
        _tempoCarregando = 0;
        _trocaPedida = false;
        _destino.Text = $"Indo para {Homelab.NomeDe(local)}";
        _progresso.Value = 0;
        _telaCarregando.Visible = true;
        Input.MouseMode = Input.MouseModeEnum.Captured;
        var atual = GetTree().CurrentScene;
        _cenaVista = atual?.GetInstanceId() ?? 0;
        _localAnterior = LocalDaCena(atual) ?? Local.Quarto;
        var caminho = Cenas[local];
        _caminhoCarregando = ResourceLoader.LoadThreadedRequest(caminho) == Error.Ok ? caminho : null;
        if (_caminhoCarregando is null) Desistir(caminho, "o pedido de carregamento foi recusado");
    }

    /// <summary>A cena não carregou: a jogadora fica onde estava, e o mundo volta a dizer isso.</summary>
    void Desistir(string caminho, string motivo)
    {
        GD.PushError($"Partida: não deu para carregar {caminho} ({motivo}); a jogadora fica onde estava.");
        Carregando = false;
        _caminhoCarregando = null;
        _telaCarregando.Visible = false;
        if (Mundo.Local != _localAnterior) Aplicar(new Acao.IrPara(_localAnterior));
    }

    public override void _Process(double delta)
    {
        var cena = GetTree().CurrentScene;
        if (cena is not null && cena.GetInstanceId() != _cenaVista)
        {
            _cenaVista = cena.GetInstanceId();
            AoEntrarNaCena(cena);
        }
        if (!Carregando || _trocaPedida || _caminhoCarregando is not { } caminho) return;
        _tempoCarregando += delta;

        var progresso = new Godot.Collections.Array();
        var status = ResourceLoader.LoadThreadedGetStatus(caminho, progresso);
        if (progresso.Count > 0) _progresso.Value = Math.Max(_progresso.Value, progresso[0].AsDouble() * 100);
        if (status is ResourceLoader.ThreadLoadStatus.InvalidResource or ResourceLoader.ThreadLoadStatus.Failed)
        {
            Desistir(caminho, status.ToString());
            return;
        }
        if (status != ResourceLoader.ThreadLoadStatus.Loaded || _tempoCarregando < SegundosMinimosCarregando) return;

        _caminhoCarregando = null;
        if (ResourceLoader.LoadThreadedGet(caminho) is not PackedScene pacote)
        {
            Desistir(caminho, "o arquivo não é uma cena");
            return;
        }
        _progresso.Value = 100;
        _trocaPedida = true;
        GetTree().ChangeSceneToPacked(pacote);
    }

    /// <summary>
    /// A cena nova entrou: a jogadora vai para a "Entrada", a tela de carregamento sai e o jogador da cena para de andar
    /// com o celular aberto.
    /// </summary>
    void AoEntrarNaCena(Node cena)
    {
        var local = LocalDaCena(cena);
        // Cena aberta direto pelo editor ou pela linha de comando: o mundo passa a estar nela, sem gravar nada.
        if (!Iniciada && local is { } l && l != Mundo.Local) Mundo = Homelab.Aplicar(Mundo, new Acao.IrPara(l)).Mundo;
        if (cena.FindChild("Jogador", recursive: true, owned: false) is Jogador jogador)
        {
            var ocupado = jogador.Ocupado;
            jogador.Ocupado = () => ocupado() || Celular.Aberto || Carregando;
            if (cena.FindChild("Entrada", recursive: true, owned: false) is Node3D entrada)
            {
                // O marcador fica no piso; o jogador, 5 cm acima, como a sala o cria. Só o giro em Y: a câmera começa no nível.
                jogador.GlobalPosition = entrada.GlobalPosition + new Vector3(0, 0.05f, 0);
                jogador.GlobalRotation = new Vector3(0, entrada.GlobalRotation.Y, 0);
            }
        }
        if (Carregando && local == _localCarregando)
        {
            Carregando = false;
            _telaCarregando.Visible = false;
            Celular.Atualizar();
        }
    }

    static Local? LocalDaCena(Node? cena)
    {
        if (cena is null) return null;
        foreach (var (local, caminho) in Cenas)
            if (cena.SceneFilePath == caminho) return local;
        return null;
    }

    void MontarTelaCarregando()
    {
        _telaCarregando = new CanvasLayer { Layer = 30, Visible = false, Name = "TelaCarregando" };
        AddChild(_telaCarregando);
        var fundo = new ColorRect { Color = Paleta.TijoloCru };
        fundo.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        _telaCarregando.AddChild(fundo);
        var centro = new CenterContainer { Theme = Paleta.Tema(18) };
        centro.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        _telaCarregando.AddChild(centro);
        var coluna = new VBoxContainer { CustomMinimumSize = new Vector2(560, 0) };
        coluna.AddThemeConstantOverride("separation", 18);
        centro.AddChild(coluna);
        var titulo = Paleta.Rotulo("MANGUINHOS", Paleta.AmareloComercio, 48, Paleta.Letreiro);
        titulo.HorizontalAlignment = HorizontalAlignment.Center;
        titulo.AddThemeColorOverride("font_outline_color", Paleta.FioPreto);
        titulo.AddThemeConstantOverride("outline_size", 6);
        coluna.AddChild(titulo);
        _destino = Paleta.Rotulo("", Paleta.RebocoGasto, 26);
        _destino.HorizontalAlignment = HorizontalAlignment.Center;
        coluna.AddChild(_destino);
        _progresso = new ProgressBar { MaxValue = 100, ShowPercentage = false, CustomMinimumSize = new Vector2(560, 10) };
        _progresso.AddThemeStyleboxOverride("background", Paleta.Caixa(new Color(Paleta.RebocoGasto, 0.2f), null, 0, 4));
        _progresso.AddThemeStyleboxOverride("fill", Paleta.Caixa(Paleta.AmareloComercio, null, 0, 4));
        coluna.AddChild(_progresso);
    }

    // ---------- Aviso e fim da demo ----------

    /// <summary>Aviso no canto da tela, o mesmo das mensagens e chamados que chegam.</summary>
    public void Avisar(string titulo, string texto, Color cor) => _painel.Avisar(titulo, texto, cor);

    CanvasLayer? _fimDaDemo;

    /// <summary>Ela dormiu na noite da segunda: o relógio para e aparece o resumo dos dois dias.</summary>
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
        _fimDaDemo.AddChild(centro);
        var coluna = new VBoxContainer { Theme = Paleta.Tema(20) };
        coluna.AddThemeConstantOverride("separation", 14);
        centro.AddChild(coluna);
        var resolvidos = r.Chamados.Count(c => c.Estado == EstadoChamado.Resolvido);
        var vencidos = r.Chamados.Count(c => c.Estado == EstadoChamado.Expirado);
        // Rótulo com quebra de linha dentro de CenterContainer precisa de largura mínima, senão quebra palavra a palavra.
        coluna.CustomMinimumSize = new Vector2(680, 0);
        coluna.AddChild(Paleta.Rotulo("Fim da demo", Paleta.RebocoGasto, 40));
        coluna.AddChild(Paleta.Rotulo(
            $"Chamados resolvidos: {resolvidos} de {r.Chamados.Count} · vencidos: {vencidos}\n" +
            $"Nível {r.Nivel} · {r.Experiencia} de experiência · reputação {r.Reputacao}%\n" +
            $"Simulado: {(r.SimuladoFeito ? "feito" : "faltou")}\n\nObrigado por jogar Manguinhos.", Paleta.RebocoGasto, 22));
        foreach (var rotulo in coluna.GetChildren().OfType<Label>()) rotulo.CustomMinimumSize = new Vector2(680, 0);
        var sair = new Button { Text = "Sair do jogo", FocusMode = Control.FocusModeEnum.All, SizeFlagsHorizontal = Control.SizeFlags.ShrinkBegin };
        sair.Pressed += () => GetTree().Quit();
        coluna.AddChild(sair);
        Input.MouseMode = Input.MouseModeEnum.Visible;
        sair.CallDeferred(Control.MethodName.GrabFocus);
    }
}
