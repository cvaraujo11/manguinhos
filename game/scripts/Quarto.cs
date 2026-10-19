using Godot;
using Manguinhos.Motor;

namespace Manguinhos.Jogo;

/// <summary>
/// Quarto do protagonista em Manguinhos. Os modelos ficam em cenas/Quarto.tscn; o que ainda é primitiva, os materiais
/// e a luz ficam em <see cref="MontagemQuarto"/>. Aqui se ligam os objetos interativos, a tela do monitor, o HUD e o jogador.
/// Os nós Gabinete, Monitor, Roteador, Servidor e ParedeFundo são achados pelo nome, venham da cena ou da montagem.
/// </summary>
public partial class Quarto : Node3D
{
    Label _telaTexto = null!;
    CanvasLayer _indicadores = null!;
    Node3D _dobradicaPorta = null!;

    public bool PortaAberta { get; private set; }

    public void AlternarPorta()
    {
        PortaAberta = !PortaAberta;
        var tween = CreateTween();
        var angulo = PortaAberta ? -95f : 0f;
        tween.TweenProperty(_dobradicaPorta, "rotation_degrees:y", angulo, 0.35)
             .SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.Out);
        Partida.Atual?.Sons?.TocarPorta();
    }

    bool _trocandoCena;

    public void IrParaCasa()
    {
        if (_trocandoCena) return;
        _trocandoCena = true;
        Partida.Atual?.Sons?.TocarPorta();
        Callable.From(() => GetTree().ChangeSceneToFile("res://cenas/Casa.tscn")).CallDeferred();
    }

    public override void _Ready()
    {
        Entradas.Registrar();
        new MontagemQuarto(this).Montar();
        GetNode("Gabinete").SetMeta("interacao", "computador");
        GetNode("Monitor").SetMeta("interacao", "computador");
        GetNode("Roteador").SetMeta("interacao", "roteador");
        GetNode("Servidor").SetMeta("interacao", "servidor");
        GetNode("Cama").SetMeta("interacao", "cama");
        _dobradicaPorta = GetNode<Node3D>("DobradicaPortaCasa");

        // Passagem para a casa: ao cruzar o vão com a porta aberta
        var passagem = new Area3D { Name = "PassagemParaCasa", Position = new Vector3(-1.0f, 1.05f, 1.85f) };
        passagem.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = new Vector3(0.8f, 2.1f, 0.5f) } });
        AddChild(passagem);
        passagem.BodyEntered += corpo =>
        {
            if (corpo is Jogador && PortaAberta)
                IrParaCasa();
        };

        // Marcador no centro da área visível da tela do modelo; a meta "tamanho" dá largura e altura em metros.
        var tela = GetNode<Node3D>("Monitor/Tela");
        CriarTela(ToLocal(tela.GlobalPosition), tela.GetMeta("tamanho").AsVector2());

        var hud = new CanvasLayer { Name = "IndicadoresQuarto", Visible = Partida.Atual.Iniciada };
        _indicadores = hud;
        AddChild(hud);
        var aviso = new Label { HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
        aviso.SetAnchorsPreset(Control.LayoutPreset.Center);
        aviso.Position += new Vector2(-150, 40);
        aviso.CustomMinimumSize = new Vector2(300, 30);
        aviso.AddThemeFontSizeOverride("font_size", 20);
        hud.AddChild(aviso);
        var mira = new Label { Text = "·" };
        mira.SetAnchorsPreset(Control.LayoutPreset.Center);
        mira.AddThemeFontSizeOverride("font_size", 28);
        hud.AddChild(mira);

        var estacao = new Estacao();
        AddChild(estacao);

        var jogador = new Jogador { Name = "Jogador", Position = new Vector3(0.3f, 0.05f, 0.7f) };
        jogador.Configurar(aviso);
        AddChild(jogador);
        jogador.Interagiu += alvo =>
        {
            if (alvo == "porta_casa") AlternarPorta();
            else if (alvo == "passagem_casa") IrParaCasa();
        };

        // Tela inicial, tutorial de abertura e cabo de rede (game/scripts/Tutorial.cs). O relógio, o celular e o painel
        // do canto ficam na partida (Partida.cs), que sobrevive à troca de cena.
        var tutorial = new Tutorial();
        AddChild(tutorial);
        tutorial.Montar(this, estacao, jogador);

        // Na manhã da segunda, o recado da mãe fica colado na folha da porta
        var recado = new Node3D { Name = "RecadoMae" };
        _dobradicaPorta.AddChild(recado);
        new MontadorSala(this).Bilhete("Café na mesa.\nDocumento com foto!\nBeijo, mãe", new Vector3(0.48f, 1.42f, -0.025f), 180, recado,
            fundo: "#FFFFFF", largura: 0.18f, tamanho: 20);
        void MostrarRecado(Rotina r)
        {
            var dia = r.Minuto / Calendario.MinutosNoDia + 1;
            var hora = Calendario.HoraDoDia(r.Minuto);
            recado.Visible = dia == Calendario.Segunda && hora is >= Calendario.Acordar and < 12 * 60;
        }

        Partida.Atual.Ouvir(this, mundo: AtualizarTela, rotina: MostrarRecado);
        AtualizarTela(Partida.Atual.Mundo);
        MostrarRecado(Partida.Atual.Dia.Rotina);
    }

    public override void _Process(double delta) => _indicadores.Visible = Partida.Atual.Iniciada && !Partida.Atual.Carregando && !Partida.Atual.OpcoesAberta;

    void CriarTela(Vector3 posicao, Vector2 tamanho)
    {
        // A mesma cara da estação, vista de longe: papel de parede do MouriscoOS, painel superior e um terminal.
        var cores = TemaMourisco.Claro;
        var viewport = new SubViewport { Size = new Vector2I(640, 400), RenderTargetUpdateMode = SubViewport.UpdateMode.Always };
        AddChild(viewport);
        viewport.AddChild(new TextureRect
        {
            Size = new Vector2(640, 400),
            ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
            StretchMode = TextureRect.StretchModeEnum.Scale,
            Texture = new GradientTexture2D
            {
                Width = 64,
                Height = 64,
                FillTo = new Vector2(0.6f, 1),
                Gradient = new Gradient { Colors = new[] { cores.FundoTelaTopo, cores.FundoTelaBase } },
            },
        });
        viewport.AddChild(new ColorRect { Color = TemaMourisco.FundoPainel, Size = new Vector2(640, 26) });
        var atividades = new Label { Text = "Atividades", Position = new Vector2(10, 2) };
        atividades.AddThemeFontOverride("font", Paleta.AdwaitaSansNegrito);
        atividades.AddThemeFontSizeOverride("font_size", 15);
        atividades.AddThemeColorOverride("font_color", TemaMourisco.TextoPainel);
        viewport.AddChild(atividades);

        var terminal = new Panel { Position = new Vector2(40, 52), Size = new Vector2(560, 310) };
        terminal.AddThemeStyleboxOverride("panel", TemaMourisco.Caixa(TemaMourisco.FundoTerminal, 12));
        viewport.AddChild(terminal);
        _telaTexto = new Label { Position = new Vector2(58, 68), Size = new Vector2(524, 280), AutowrapMode = TextServer.AutowrapMode.WordSmart };
        _telaTexto.AddThemeFontOverride("font", Paleta.AdwaitaMono);
        _telaTexto.AddThemeColorOverride("font_color", TemaMourisco.TextoTerminal);
        _telaTexto.AddThemeFontSizeOverride("font_size", 22);
        viewport.AddChild(_telaTexto);

        var material = new StandardMaterial3D { AlbedoTexture = viewport.GetTexture(), ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded };
        AddChild(new MeshInstance3D { Mesh = new QuadMesh { Size = tamanho }, MaterialOverride = material, Position = posicao });
    }

    void AtualizarTela(Mundo mundo) =>
        _telaTexto.Text = $"{Narrativa.Sistema}\n\n" + (mundo.CaboPcConectado ? "" : "SEM REDE · eth0 sem sinal\n\n") +
            $"Etapa: {mundo.Etapa}\n\n{Homelab.ObjetivoAtual(mundo)}";
}
