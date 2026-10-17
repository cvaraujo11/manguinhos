using Godot;
using Manguinhos.Motor;

namespace Manguinhos.Jogo;

/// <summary>
/// Quarto do protagonista em versão provisória (caixas cinzas), montado em código.
/// Serve para testar o ciclo andar → usar o computador → trabalhar no motor; os modelos definitivos
/// devem substituir estas caixas no editor.
/// </summary>
public partial class Quarto : Node3D
{
    Label _telaTexto = null!;

    public override void _Ready()
    {
        Entradas.Registrar();
        CriarAmbiente();
        CriarComodo();
        CriarMoveis();

        var hud = new CanvasLayer();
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
        estacao.MundoMudou += AtualizarTela;

        var jogador = new Jogador { Name = "Jogador", Position = new Vector3(0, 0.05f, 0.8f) };
        jogador.Configurar(aviso);
        AddChild(jogador);

        // Tela inicial, tutorial de abertura, celular e cabo de rede (game/scripts/Tutorial.cs).
        var tutorial = new Tutorial();
        AddChild(tutorial);
        tutorial.Montar(this, estacao, jogador);

        AtualizarTela(estacao.Mundo);
    }

    void CriarAmbiente()
    {
        var ambiente = new Godot.Environment
        {
            BackgroundMode = Godot.Environment.BGMode.Color,
            BackgroundColor = new Color(0.05f, 0.05f, 0.07f),
            AmbientLightSource = Godot.Environment.AmbientSource.Color,
            AmbientLightColor = new Color(0.55f, 0.55f, 0.6f),
            AmbientLightEnergy = 0.5f,
            TonemapMode = Godot.Environment.ToneMapper.Filmic,
        };
        AddChild(new WorldEnvironment { Environment = ambiente });
        AddChild(new OmniLight3D { Position = new Vector3(0, 2.3f, 0), OmniRange = 6, LightEnergy = 1.2f, LightColor = new Color(1f, 0.9f, 0.75f), ShadowEnabled = true });
    }

    void CriarComodo()
    {
        var piso = new Color(0.42f, 0.36f, 0.3f);
        var parede = new Color(0.78f, 0.74f, 0.66f);
        Caixa("Piso", new Vector3(6, 0.2f, 5), new Vector3(0, -0.1f, 0), piso);
        Caixa("Teto", new Vector3(6, 0.1f, 5), new Vector3(0, 2.65f, 0), parede);
        Caixa("ParedeFundo", new Vector3(6, 2.6f, 0.1f), new Vector3(0, 1.3f, -2.5f), parede);
        Caixa("ParedeFrente", new Vector3(6, 2.6f, 0.1f), new Vector3(0, 1.3f, 2.5f), parede);
        Caixa("ParedeEsquerda", new Vector3(0.1f, 2.6f, 5), new Vector3(-3, 1.3f, 0), parede);
        Caixa("ParedeDireita", new Vector3(0.1f, 2.6f, 5), new Vector3(3, 1.3f, 0), parede);
    }

    void CriarMoveis()
    {
        var madeira = new Color(0.55f, 0.4f, 0.25f);
        var escuro = new Color(0.12f, 0.12f, 0.13f);

        // Mesa encostada na parede do fundo.
        Caixa("Mesa", new Vector3(1.6f, 0.06f, 0.7f), new Vector3(0, 0.75f, -2.1f), madeira);
        foreach (var x in new[] { -0.75f, 0.75f })
            foreach (var z in new[] { -2.4f, -1.8f })
                Caixa("PernaMesa", new Vector3(0.05f, 0.75f, 0.05f), new Vector3(x, 0.375f, z), madeira);

        // Computador montado com peças usadas.
        var gabinete = Caixa("Gabinete", new Vector3(0.2f, 0.42f, 0.42f), new Vector3(0.6f, 0.99f, -2.15f), escuro);
        gabinete.SetMeta("interacao", "computador");
        var monitor = Caixa("Monitor", new Vector3(0.6f, 0.38f, 0.04f), new Vector3(-0.05f, 1.06f, -2.25f), escuro);
        monitor.SetMeta("interacao", "computador");
        Caixa("PeMonitor", new Vector3(0.06f, 0.1f, 0.06f), new Vector3(-0.05f, 0.83f, -2.25f), escuro);
        Caixa("Teclado", new Vector3(0.42f, 0.02f, 0.14f), new Vector3(-0.05f, 0.79f, -1.95f), escuro);
        CriarTela(new Vector3(-0.05f, 1.06f, -2.228f));
        Rotulo("Computador · Fedora", new Vector3(0.6f, 1.35f, -2.15f));

        // Prateleira com o roteador e o pequeno servidor.
        Caixa("Prateleira", new Vector3(0.5f, 0.04f, 0.9f), new Vector3(-2.7f, 1.0f, -1.5f), madeira);
        var roteador = Caixa("Roteador", new Vector3(0.25f, 0.05f, 0.18f), new Vector3(-2.7f, 1.045f, -1.8f), new Color(0.9f, 0.9f, 0.9f));
        roteador.SetMeta("interacao", "roteador");
        var servidor = Caixa("Servidor", new Vector3(0.3f, 0.12f, 0.3f), new Vector3(-2.7f, 1.08f, -1.25f), escuro);
        servidor.SetMeta("interacao", "servidor");
        Rotulo("Roteador", new Vector3(-2.7f, 1.25f, -1.8f));
        Rotulo("Servidor", new Vector3(-2.7f, 1.3f, -1.25f));

        // Cama no canto, só para dar escala ao quarto.
        Caixa("Cama", new Vector3(1.0f, 0.45f, 2.0f), new Vector3(2.4f, 0.225f, 1.4f), new Color(0.3f, 0.4f, 0.55f));
    }

    void CriarTela(Vector3 posicao)
    {
        var viewport = new SubViewport { Size = new Vector2I(640, 400), RenderTargetUpdateMode = SubViewport.UpdateMode.Always };
        AddChild(viewport);
        viewport.AddChild(new ColorRect { Color = new Color(0.04f, 0.08f, 0.06f), Size = new Vector2(640, 400) });
        _telaTexto = new Label { Position = new Vector2(24, 24), Size = new Vector2(592, 352), AutowrapMode = TextServer.AutowrapMode.WordSmart };
        _telaTexto.AddThemeColorOverride("font_color", new Color(0.55f, 0.95f, 0.65f));
        _telaTexto.AddThemeFontSizeOverride("font_size", 26);
        viewport.AddChild(_telaTexto);

        var material = new StandardMaterial3D { AlbedoTexture = viewport.GetTexture(), ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded };
        AddChild(new MeshInstance3D { Mesh = new QuadMesh { Size = new Vector2(0.55f, 0.34f) }, MaterialOverride = material, Position = posicao });
    }

    void AtualizarTela(Mundo mundo) =>
        _telaTexto.Text = $"NODO · Fedora Linux\n\n" + (mundo.CaboPcConectado ? "" : "SEM REDE · eth0 sem sinal\n\n") +
            $"Etapa: {mundo.Etapa}\n\n{Homelab.ObjetivoAtual(mundo)}";

    StaticBody3D Caixa(string nome, Vector3 tamanho, Vector3 posicao, Color cor)
    {
        var corpo = new StaticBody3D { Name = nome, Position = posicao };
        corpo.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = tamanho } });
        corpo.AddChild(new MeshInstance3D
        {
            Mesh = new BoxMesh { Size = tamanho },
            MaterialOverride = new StandardMaterial3D { AlbedoColor = cor, Roughness = 0.9f },
        });
        AddChild(corpo);
        return corpo;
    }

    void Rotulo(string texto, Vector3 posicao) =>
        AddChild(new Label3D { Text = texto, Position = posicao, PixelSize = 0.0015f, Billboard = BaseMaterial3D.BillboardModeEnum.Enabled, FontSize = 32 });
}
