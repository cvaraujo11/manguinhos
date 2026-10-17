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

    public override void _Ready()
    {
        Entradas.Registrar();
        new MontagemQuarto(this).Montar();
        GetNode("Gabinete").SetMeta("interacao", "computador");
        GetNode("Monitor").SetMeta("interacao", "computador");
        GetNode("Roteador").SetMeta("interacao", "roteador");
        GetNode("Servidor").SetMeta("interacao", "servidor");
        // Marcador no centro da área visível da tela do modelo; a meta "tamanho" dá largura e altura em metros.
        var tela = GetNode<Node3D>("Monitor/Tela");
        CriarTela(ToLocal(tela.GlobalPosition), tela.GetMeta("tamanho").AsVector2());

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

        var jogador = new Jogador { Name = "Jogador", Position = new Vector3(0.3f, 0.05f, 0.7f) };
        jogador.Configurar(aviso);
        AddChild(jogador);

        // Tela inicial, tutorial de abertura, celular e cabo de rede (game/scripts/Tutorial.cs).
        var tutorial = new Tutorial();
        AddChild(tutorial);
        // Relógio, caixa de entrada e chamados (Rotina, no motor), com o painel no canto da tela.
        var dia = new Dia { Name = "Dia" };
        AddChild(dia);
        var painel = new Hud();
        AddChild(painel);
        tutorial.Montar(this, estacao, jogador, dia);
        dia.Configurar(() => estacao.Mundo, () => tutorial.TelaInicialAberta);
        estacao.MundoMudou += dia.Observar;
        dia.Mudou += painel.Mostrar;
        dia.Chegou += (de, assunto, chamado) =>
            painel.Avisar(chamado ? "Novo chamado" : "Nova mensagem", $"{de} · {assunto}  [C]", chamado ? Paleta.AmbarAlerta : Paleta.AzulEstacao);
        dia.Expirou += c => painel.Avisar("Chamado vencido", $"{c.Cliente} · {c.Titulo}", Paleta.VermelhoTijolo);
        painel.Mostrar(dia.Rotina);

        AtualizarTela(estacao.Mundo);
    }

    void CriarTela(Vector3 posicao, Vector2 tamanho)
    {
        var viewport = new SubViewport { Size = new Vector2I(640, 400), RenderTargetUpdateMode = SubViewport.UpdateMode.Always };
        AddChild(viewport);
        viewport.AddChild(new ColorRect { Color = new Color(0.04f, 0.08f, 0.06f), Size = new Vector2(640, 400) });
        _telaTexto = new Label { Position = new Vector2(24, 24), Size = new Vector2(592, 352), AutowrapMode = TextServer.AutowrapMode.WordSmart };
        _telaTexto.AddThemeColorOverride("font_color", new Color(0.55f, 0.95f, 0.65f));
        _telaTexto.AddThemeFontSizeOverride("font_size", 26);
        viewport.AddChild(_telaTexto);

        var material = new StandardMaterial3D { AlbedoTexture = viewport.GetTexture(), ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded };
        AddChild(new MeshInstance3D { Mesh = new QuadMesh { Size = tamanho }, MaterialOverride = material, Position = posicao });
    }

    void AtualizarTela(Mundo mundo) =>
        _telaTexto.Text = $"NODO · Fedora Linux\n\n" + (mundo.CaboPcConectado ? "" : "SEM REDE · eth0 sem sinal\n\n") +
            $"Etapa: {mundo.Etapa}\n\n{Homelab.ObjetivoAtual(mundo)}";
}
