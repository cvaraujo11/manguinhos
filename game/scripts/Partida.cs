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

    /// <summary>Cena de cada lugar. Laboratorio.tscn e Grafica.tscn vêm da thread dos destinos; sem elas, entra uma sala provisória.</summary>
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
    Local _localCarregando;
    double _tempoCarregando;
    bool _trocaPedida;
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
        Dia.Configurar(() => Mundo, () => !Iniciada || Carregando);

        _painel = new Hud { Name = "Hud" };
        AddChild(_painel);
        Dia.Mudou += _painel.Mostrar;
        Dia.Chegou += (de, assunto, chamado) =>
            _painel.Avisar(chamado ? "Novo chamado" : "Nova mensagem", $"{de} · {assunto}  [C]", chamado ? Paleta.AmbarAlerta : Paleta.AzulEstacao);
        Dia.Expirou += c => _painel.Avisar("Chamado vencido", $"{c.Cliente} · {c.Titulo}", Paleta.VermelhoTijolo);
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
        Dia.Restaurar(e.Rotina);
        Mundo = e.Mundo;
        var antes = Passos;
        Passos = e.PrimeirosPassos;
        Celular.Reiniciar();
        PassosMudaram?.Invoke(antes, Passos);
        AvisarMundo();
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
        _cenaVista = GetTree().CurrentScene?.GetInstanceId() ?? 0;
        var caminho = Cenas[local];
        _caminhoCarregando = ResourceLoader.Exists(caminho) && ResourceLoader.LoadThreadedRequest(caminho) == Error.Ok ? caminho : null;
    }

    public override void _Process(double delta)
    {
        var cena = GetTree().CurrentScene;
        if (cena is not null && cena.GetInstanceId() != _cenaVista)
        {
            _cenaVista = cena.GetInstanceId();
            AoEntrarNaCena(cena);
        }
        if (!Carregando || _trocaPedida) return;
        _tempoCarregando += delta;

        var pronto = true;
        if (_caminhoCarregando is { } caminho)
        {
            var progresso = new Godot.Collections.Array();
            var status = ResourceLoader.LoadThreadedGetStatus(caminho, progresso);
            if (progresso.Count > 0) _progresso.Value = Math.Max(_progresso.Value, progresso[0].AsDouble() * 100);
            if (status is ResourceLoader.ThreadLoadStatus.InvalidResource or ResourceLoader.ThreadLoadStatus.Failed)
            {
                GD.PushError($"Partida: não deu para carregar {caminho} ({status}); entra a sala provisória.");
                _caminhoCarregando = null;
            }
            pronto = status == ResourceLoader.ThreadLoadStatus.Loaded;
        }
        else _progresso.Value = Math.Min(100, _tempoCarregando / SegundosMinimosCarregando * 100);
        if (!pronto || _tempoCarregando < SegundosMinimosCarregando) return;

        _progresso.Value = 100;
        _trocaPedida = true;
        if (_caminhoCarregando is { } c && ResourceLoader.LoadThreadedGet(c) is PackedScene pacote) GetTree().ChangeSceneToPacked(pacote);
        else GetTree().ChangeSceneToNode(LugarProvisorio(_localCarregando));
        _caminhoCarregando = null;
    }

    /// <summary>A cena nova entrou: a tela de carregamento sai e o jogador da cena para de andar com o celular aberto.</summary>
    void AoEntrarNaCena(Node cena)
    {
        var local = LocalDaCena(cena);
        // Cena aberta direto pelo editor ou pela linha de comando: o mundo passa a estar nela, sem gravar nada.
        if (!Iniciada && local is { } l && l != Mundo.Local) Mundo = Homelab.Aplicar(Mundo, new Acao.IrPara(l)).Mundo;
        if (cena.FindChild("Jogador", recursive: true, owned: false) is Jogador jogador)
        {
            var ocupado = jogador.Ocupado;
            jogador.Ocupado = () => ocupado() || Celular.Aberto || Carregando;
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
        if (cena.HasMeta("local")) return (Local)cena.GetMeta("local").AsInt32();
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

    /// <summary>
    /// Sala vazia para testar a troca de cena enquanto a cena do lugar não existe no projeto: piso, luz, uma placa e o jogador.
    /// Sai quando Laboratorio.tscn e Grafica.tscn entram.
    /// </summary>
    static Node3D LugarProvisorio(Local local)
    {
        var sala = new Node3D { Name = $"Provisorio{local}" };
        sala.SetMeta("local", (int)local);
        sala.AddChild(new WorldEnvironment
        {
            Environment = new Godot.Environment
            {
                BackgroundMode = Godot.Environment.BGMode.Color,
                BackgroundColor = new Color("#2B2A28"),
                AmbientLightSource = Godot.Environment.AmbientSource.Color,
                AmbientLightColor = new Color("#E9E4D8"),
                AmbientLightEnergy = 0.5f,
            },
        });
        sala.AddChild(new DirectionalLight3D { RotationDegrees = new Vector3(-55, 30, 0), LightEnergy = 0.9f });
        var piso = new StaticBody3D { Name = "Piso" };
        piso.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = new Vector3(8, 0.2f, 8) }, Position = new Vector3(0, -0.1f, 0) });
        piso.AddChild(new MeshInstance3D
        {
            Mesh = new PlaneMesh { Size = new Vector2(8, 8) },
            MaterialOverride = new StandardMaterial3D { AlbedoColor = new Color("#8C8270") },
        });
        sala.AddChild(piso);
        sala.AddChild(new Label3D
        {
            Text = $"{Homelab.NomeDe(local)}\n(sala provisória: a cena deste lugar ainda não está no projeto)\nVolte pelo Mapa do celular [C].",
            Position = new Vector3(0, 1.6f, -2.5f),
            PixelSize = 0.004f,
            FontSize = 48,
            Modulate = Paleta.AmareloComercio,
        });

        var hud = new CanvasLayer();
        sala.AddChild(hud);
        var aviso = new Label();
        hud.AddChild(aviso);
        var jogador = new Jogador { Name = "Jogador", Position = new Vector3(0, 0.05f, 2) };
        jogador.Configurar(aviso);
        sala.AddChild(jogador);
        return sala;
    }
}
