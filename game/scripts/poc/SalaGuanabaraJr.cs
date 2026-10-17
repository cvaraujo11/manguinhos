using Godot;

namespace Manguinhos.Jogo.Poc;

/// <summary>
/// Prova de interior: a sala da Guanabara Jr., empresa júnior de computação da Universidade Federal da Guanabara, na Urca.
/// Mede a densidade do IT Specialist Simulator com móveis gerados por IA (assets/modelos/ia) e peças cariocas feitas no Blender
/// (ferramentas/blender/pecas_cariocas.py). Pela janela, o Pão de Açúcar. Rode com:
/// <c>godot --path game res://cenas/poc/SalaGuanabaraJr.tscn</c>.
/// Medidas em metros. O interior vai de x −3 a 3, z −2,5 a 2,5 e y 0 a 2,8; a janela fica na parede do fundo (z −2,5).
/// </summary>
public partial class SalaGuanabaraJr : Node3D
{
    const float MeiaLargura = 3f, MeiaProfundidade = 2.5f, PeDireito = 2.8f;
    const string Carioca = "res://assets/modelos/carioca/";
    const string Ia = "res://assets/modelos/ia/";   // prévia das peças geradas por IA (FLUX + TRELLIS)
    const string Sede = Ia + "sede/";      // móveis de IA no lugar do Kenney, já na medida do kit (escala 1)
    const string Moveis = Ia + "moveis/";  // móveis de IA feitos para o quarto, reaproveitados aqui
    const float Pixel = 0.0017f;   // tamanho do pixel dos textos 3D: 22 px viram letras de ~3,7 cm

    public override void _Ready()
    {
        Entradas.Registrar();
        CriarLuzECeu();
        CriarSala();
        CriarJanelaEVista();
        CriarEstacoes();
        CriarCantos();
        CriarParedes();

        var hud = new CanvasLayer();
        AddChild(hud);
        var aviso = new Label();
        hud.AddChild(aviso);
        var mira = new Label { Text = "·" };
        mira.SetAnchorsPreset(Control.LayoutPreset.Center);
        mira.AddThemeFontSizeOverride("font_size", 28);
        hud.AddChild(mira);

        var jogador = new Jogador { Name = "Jogador", Position = new Vector3(2.2f, 0.05f, 2.0f), RotationDegrees = new Vector3(0, 40, 0) };
        jogador.Configurar(aviso);
        AddChild(jogador);
    }

    // ---------- Luz ----------

    void CriarLuzECeu()
    {
        var ceu = new ProceduralSkyMaterial
        {
            SkyTopColor = new Color("#4F8FD0"),
            SkyHorizonColor = new Color("#BFD9EE"),
            GroundHorizonColor = new Color("#BFD9EE"),
            GroundBottomColor = new Color("#3E7FA6"),
        };
        var ambiente = new Godot.Environment
        {
            BackgroundMode = Godot.Environment.BGMode.Sky,
            Sky = new Sky { SkyMaterial = ceu },
            AmbientLightSource = Godot.Environment.AmbientSource.Color,
            AmbientLightColor = new Color("#E9E4D8"),
            AmbientLightEnergy = 0.3f,
            TonemapMode = Godot.Environment.ToneMapper.Agx,
            TonemapExposure = 1.0f,
            SsaoEnabled = true,
            SsaoRadius = 0.6f,
            SsaoIntensity = 1.6f,
            GlowEnabled = true,
            GlowIntensity = 0.3f,
            GlowHdrThreshold = 1.1f,
            AdjustmentEnabled = true,
            AdjustmentContrast = 1.08f,
            AdjustmentSaturation = 1.25f,
            // Perspectiva aérea: o Pão de Açúcar fica azulado, a sala não muda.
            FogEnabled = true,
            FogMode = Godot.Environment.FogModeEnum.Depth,
            FogLightColor = new Color("#BFD9EE"),
            FogDepthBegin = 300,
            FogDepthEnd = 9000,
            FogDepthCurve = 1.2f,
        };
        AddChild(new WorldEnvironment { Environment = ambiente });

        AddChild(new DirectionalLight3D
        {
            Name = "Sol",
            RotationDegrees = new Vector3(-38, 160, 0),
            LightColor = Paleta.SolDia,
            LightEnergy = 1.5f,
            LightAngularDistance = 1.0f,
            ShadowEnabled = true,
            ShadowBlur = 1.5f,
            DirectionalShadowMode = DirectionalLight3D.ShadowMode.Orthogonal,
            DirectionalShadowMaxDistance = 16,
        });

        // Três calhas de fluorescente no teto, sem sombra.
        foreach (var x in new[] { -1.6f, 0.4f, 2.2f })
        {
            Caixa(new Vector3(0.3f, 0.04f, 1.25f), new Vector3(x, PeDireito - 0.03f, 0), Cor("#D9D9D4"), comColisao: false);
            Caixa(new Vector3(0.22f, 0.01f, 1.15f), new Vector3(x, PeDireito - 0.055f, 0), Brilho("#FFFDF5", 2.5f), comColisao: false);
            AddChild(new OmniLight3D { Position = new Vector3(x, PeDireito - 0.3f, 0), OmniRange = 4.5f, LightEnergy = 1.0f, LightColor = new Color("#FFF8EC") });
        }
    }

    // ---------- Cômodo ----------

    void CriarSala()
    {
        // Piso de granilite claro, teto de forro, parede com barrado verde até 1,2 m (prédio público).
        Caixa(new Vector3(2 * MeiaLargura + 0.2f, 0.1f, 2 * MeiaProfundidade + 0.2f), new Vector3(0, -0.05f, 0), Cor("#B9B6AE", 0.5f));
        var junta = Cor("#8E8B84", 0.6f);
        for (var x = -MeiaLargura + 0.4f; x < MeiaLargura; x += 0.4f)
            Caixa(new Vector3(0.008f, 0.002f, 2 * MeiaProfundidade), new Vector3(x, 0.001f, 0), junta, comColisao: false);
        for (var z = -MeiaProfundidade + 0.4f; z < MeiaProfundidade; z += 0.4f)
            Caixa(new Vector3(2 * MeiaLargura, 0.002f, 0.008f), new Vector3(0, 0.001f, z), junta, comColisao: false);
        Caixa(new Vector3(2 * MeiaLargura, 0.05f, 2 * MeiaProfundidade), new Vector3(0, PeDireito + 0.025f, 0), Cor("#EEEDE6"), comColisao: false);

        var barrado = Cor("#7FA38A", 0.4f);
        var tinta = Cor("#ECE6D6");
        // Parede da frente (porta), esquerda e direita: barrado em baixo, tinta clara em cima.
        // Girada 180°: o lado de dentro de cada parede é o +z local. Por isso o vão da porta fica em x local −1,9 (x 1,9 no mundo).
        Parede(new Vector3(0, 0, MeiaProfundidade), 2 * MeiaLargura, 180, barrado, tinta, vaoPorta: -1.9f);
        Parede(new Vector3(-MeiaLargura, 0, 0), 2 * MeiaProfundidade, 90, barrado, tinta);
        Parede(new Vector3(MeiaLargura, 0, 0), 2 * MeiaProfundidade, -90, barrado, tinta);

        // Porta de madeira entreaberta com o número da sala.
        var porta = Caixa(new Vector3(0.84f, 2.1f, 0.04f), Vector3.Zero, Cor("#8B6440"));
        porta.Position = new Vector3(1.9f - 0.42f * Mathf.Cos(Mathf.DegToRad(30)), 1.05f, MeiaProfundidade - 0.42f * Mathf.Sin(Mathf.DegToRad(30)));
        porta.RotationDegrees = new Vector3(0, 30, 0);
        Texto("Sala 204\nGuanabara Jr.", new Vector3(1.9f, 2.2f, MeiaProfundidade - 0.03f), 180, 22, "#2A2A2C", fundo: "#F2C230", largura: 0.36f);
    }

    /// <summary>Parede com barrado; <paramref name="rotY"/> gira a parede em torno do centro dela. Vão de porta opcional em x.</summary>
    void Parede(Vector3 centro, float largura, float rotY, Material barrado, Material tinta, float? vaoPorta = null)
    {
        var grupo = new Node3D { Position = centro, RotationDegrees = new Vector3(0, rotY, 0) };
        AddChild(grupo);
        void Trecho(float x0, float x1, float y0, float y1, Material m)
        {
            var corpo = new StaticBody3D { Position = new Vector3((x0 + x1) / 2, (y0 + y1) / 2, 0) };
            var tam = new Vector3(x1 - x0, y1 - y0, 0.12f);
            corpo.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = tam } });
            corpo.AddChild(new MeshInstance3D { Mesh = new BoxMesh { Size = tam }, MaterialOverride = m });
            grupo.AddChild(corpo);
        }
        var meia = largura / 2;
        var cortes = vaoPorta is { } px ? new[] { (-meia, px - 0.45f), (px + 0.45f, meia) } : new[] { (-meia, meia) };
        foreach (var (a, b) in cortes)
        {
            Trecho(a, b, 0, 1.2f, barrado);
            Trecho(a, b, 1.2f, PeDireito, tinta);
        }
        if (vaoPorta is { } p)
            Trecho(p - 0.45f, p + 0.45f, 2.1f, PeDireito, tinta);
        // Filete escuro entre o barrado e a tinta.
        Caixa(new Vector3(largura, 0.025f, 0.01f), Vector3.Zero, Cor("#4F6B57"), comColisao: false, pai: grupo).Position = new Vector3(0, 1.2f, 0.065f);
    }

    void CriarJanelaEVista()
    {
        // Parede do fundo com janela de alumínio de 2,4 m x 1,3 m, peitoril a 1 m.
        var barrado = Cor("#7FA38A", 0.4f);
        var tinta = Cor("#ECE6D6");
        float z = -MeiaProfundidade, x0 = -1.6f, x1 = 0.8f, y0 = 1.0f, y1 = 2.3f;
        void Bloco(float a, float b, float c, float d, Material m) =>
            Caixa(new Vector3(b - a, d - c, 0.12f), new Vector3((a + b) / 2, (c + d) / 2, z), m);
        Bloco(-MeiaLargura, MeiaLargura, 0, y0, barrado);
        Bloco(-MeiaLargura, x0, y0, 1.2f, barrado);
        Bloco(x1, MeiaLargura, y0, 1.2f, barrado);
        Bloco(-MeiaLargura, x0, 1.2f, PeDireito, tinta);
        Bloco(x1, MeiaLargura, 1.2f, PeDireito, tinta);
        Bloco(x0, x1, y1, PeDireito, tinta);
        Caixa(new Vector3(x1 - x0 + 0.1f, 0.04f, 0.22f), new Vector3((x0 + x1) / 2, y0 + 0.02f, z + 0.05f), Cor("#D8D2C4"));

        // Esquadria de alumínio com basculantes: montantes e travessas finos.
        var aluminio = Cor("#B9BDC0", 0.35f);
        for (var i = 0; i <= 4; i++)
            Caixa(new Vector3(0.03f, y1 - y0, 0.05f), new Vector3(x0 + i * (x1 - x0) / 4, (y0 + y1) / 2, z), aluminio, comColisao: false);
        foreach (var y in new[] { y0, y0 + 0.45f, y0 + 0.9f, y1 })
            Caixa(new Vector3(x1 - x0, 0.03f, 0.05f), new Vector3((x0 + x1) / 2, y, z), aluminio, comColisao: false);
        // Vidro só nos basculantes de cima, inclinados.
        var vidro = new StandardMaterial3D { AlbedoColor = new Color(0.8f, 0.9f, 0.95f, 0.18f), Transparency = BaseMaterial3D.TransparencyEnum.Alpha, Roughness = 0.05f };
        for (var i = 0; i < 4; i++)
        {
            var b = Caixa(new Vector3((x1 - x0) / 4 - 0.04f, 0.42f, 0.006f), Vector3.Zero, vidro, comColisao: false);
            b.Position = new Vector3(x0 + (i + 0.5f) * (x1 - x0) / 4, y0 + 0.9f + 0.22f, z + 0.06f);
            b.RotationDegrees = new Vector3(-25, 0, 0);
        }

        // O Pão de Açúcar a ~2,3 km, visto do segundo andar (o mar fica 8 m abaixo do piso).
        var vista = Instanciar(Carioca + "vista_urca.glb");
        vista.Position = new Vector3(-760, -8, -2300);
        vista.RotationDegrees = new Vector3(0, 180, 0);
        AddChild(vista);

        // Vasinhos no peitoril.
        Colocar(Sede + "cacto_pequeno.glb", new Vector3(-1.3f, y0 + 0.04f, z + 0.08f), 0, 1, comColisao: false);
        Colocar(Sede + "suculenta_copo.glb", new Vector3(0.5f, y0 + 0.04f, z + 0.08f), 30, 1, comColisao: false);
    }

    // ---------- Móveis ----------

    void CriarEstacoes()
    {
        // Duas ilhas de duas mesas, cada uma com monitor, teclado, mouse, cadeira e gabinete doado.
        var gabinetes = new[] { "gabinete_bege", "gabinete_preto", "gabinete_prata", "gabinete_bege" };
        var posicoes = new[] { new Vector3(-1.9f, 0, 0.4f), new Vector3(-1.9f, 0, 1.55f), new Vector3(0.3f, 0, 0.4f), new Vector3(0.3f, 0, 1.55f) };
        for (var i = 0; i < 4; i++)
        {
            var p = posicoes[i];
            var mesa = Colocar(Sede + "mesa_escritorio.glb", p, 90, 1);
            var tampo = Topo(mesa);
            if (i == 3)
                Colocar(Moveis + "notebook_servidor.glb", new Vector3(p.X - 0.05f, tampo, p.Z), 90, 1, comColisao: false);
            else
            {
                Colocar(Moveis + "monitor_lcd.glb", new Vector3(p.X - 0.2f, tampo, p.Z), 90, 1, comColisao: false);
                Colocar(Moveis + "teclado.glb", new Vector3(p.X + 0.12f, tampo, p.Z), 90, 1, comColisao: false);
                Colocar(Moveis + "mouse.glb", new Vector3(p.X + 0.14f, tampo, p.Z - 0.32f), 90, 1, comColisao: false);
            }
            Colocar(i == 1 ? Ia + "gabinete_bege.glb" : Carioca + gabinetes[i] + ".glb", new Vector3(p.X - 0.2f, 0, p.Z + 0.42f), 90, 1, comColisao: false);
            Colocar(Sede + "cadeira_giratoria.glb", new Vector3(p.X + 0.6f, 0, p.Z + (i % 2 == 0 ? 0.05f : -0.1f)), -90 + (i * 23 % 40 - 20), 1);
            Plaqueta(new Vector3(p.X + 0.38f, tampo - 0.06f, p.Z - 0.35f), 90, $"PATRIMÔNIO UFGB\n00{4512 + i}");
            var canecas = new[] { "caneca_flamengo", "caneca_branca", "caneca_amarela", "caneca_branca" };
            Colocar(Carioca + canecas[i] + ".glb", new Vector3(p.X + 0.05f, tampo, p.Z + 0.38f), i * 70, 1, comColisao: false);
            Papel(new Vector3(p.X + 0.1f, tampo + 0.002f, p.Z - 0.15f + i * 0.05f), 90 + i * 17);
            Colocar(Carioca + "filtro_linha.glb", new Vector3(p.X - 0.3f, 0, p.Z - 0.1f), 90, 1, comColisao: false);
            if (i == 0)
                Colocar(Carioca + "telefone_ip.glb", new Vector3(p.X - 0.1f, tampo, p.Z - 0.42f), 70, 1, comColisao: false);
            if (i == 2)
                Colocar(Ia + "mochila.glb", new Vector3(p.X + 0.75f, 0, p.Z - 0.5f), 200, 1, comColisao: false);
        }
    }

    void CriarCantos()
    {
        // Canto do café: frigobar com a garrafa térmica e os copinhos em cima.
        var frigobar = Colocar(Sede + "frigobar.glb", new Vector3(2.55f, 0, -1.9f), -90, 1);
        Colocar(Carioca + "garrafa_termica.glb", new Vector3(2.55f, Topo(frigobar), -1.9f), -90, 1, comColisao: false);
        Colocar(Carioca + "bebedouro_galao.glb", new Vector3(2.65f, 0, -1.1f), -90, 1);
        Texto("Café da Jr.: quem tomar o último\nfaz o próximo!", new Vector3(MeiaLargura - 0.07f, 1.55f, -1.9f), -90, 18, "#2A2A2C", fundo: "#FFF7C2", largura: 0.42f);

        // Estante com pastas, livros e caixas de cabos.
        // As prateleiras da estante de aço ficam em y 0,42, 0,75, 1,08 e 1,41.
        var estante = Colocar(Sede + "estante_aco.glb", new Vector3(-2.75f, 0, -1.75f), 90, 1);
        Colocar(Moveis + "livros_estante.glb", new Vector3(-2.75f, 0.422f, -1.85f), 90, 1, comColisao: false);
        Colocar(Moveis + "livros_estante.glb", new Vector3(-2.75f, 0.752f, -1.6f), 90, 1, comColisao: false);
        Colocar(Sede + "caixa_papelao_aberta.glb", new Vector3(-2.75f, Topo(estante), -1.75f), 90, 1, comColisao: false);
        Colocar(Moveis + "caixa_papelao.glb", new Vector3(-2.55f, 0, -0.95f), 15, 1.75f);
        Colocar(Moveis + "caixa_papelao.glb", new Vector3(-2.6f, 0.49f, -0.95f), -10, 1.4f, comColisao: false);
        Texto("CABOS\nRJ45", new Vector3(-2.33f, 0.28f, -0.88f), 15 + 90, 18, "#2A2A2C", fundo: "#D9C9A0", largura: 0.16f);

        // Infraestrutura da sala: rack de parede com switch, nobreak no chão e aviso.
        Colocar(Carioca + "rack_parede.glb", new Vector3(-MeiaLargura + 0.07f, 1.75f, -0.1f), 90, 1, comColisao: false, naBase: false);
        Colocar(Carioca + "nobreak.glb", new Vector3(-2.8f, 0, -0.1f), 90, 1, comColisao: false);
        Texto("NÃO DESLIGAR\nservidor de backup", new Vector3(-MeiaLargura + 0.07f, 1.42f, -0.1f), 90, 20, "#FFFFFF", fundo: "#C23B33", largura: 0.36f);

        // Ar-condicionado de janela atravessando a parede direita e ventilador de parede para quando ele pifa.
        Colocar(Carioca + "ar_condicionado_janela.glb", new Vector3(MeiaLargura - 0.1f, 2.0f, 0.9f), -90, 1, comColisao: false, naBase: false);
        Texto("Desliguem o ar\nao sair!!", new Vector3(MeiaLargura - 0.07f, 1.62f, 0.9f), -90, 18, "#1E3A8A", fundo: "#FFFFFF", largura: 0.3f);
        Colocar(Carioca + "ventilador_parede.glb", new Vector3(-MeiaLargura + 0.07f, 2.25f, 1.4f), 90, 1, comColisao: false, naBase: false);

        // Mesa de reunião perto da janela.
        var reuniao = Colocar(Sede + "mesa_reuniao.glb", new Vector3(-0.4f, 0, -1.55f), 0, 1);
        foreach (var (x, z, r) in new[] { (-1.0f, -1.55f, 90f), (0.2f, -1.55f, -90f), (-0.4f, -0.95f, 180f) })
            Colocar(Sede + "cadeira_fixa.glb", new Vector3(x, 0, z), r, 1);
        Colocar(Ia + "cadeira_plastico.glb", new Vector3(-0.4f, 0, -2.15f), 10, 1);
        Colocar(Moveis + "notebook_servidor.glb", new Vector3(-0.5f, Topo(reuniao), -1.5f), 160, 1, comColisao: false);

        // Vida: plantas, lixeiras, cabideiro com mochila, caixinha de som.
        Colocar(Ia + "espada_sao_jorge.glb", new Vector3(1.4f, 0, -2.1f), 0, 1);
        Colocar(Ia + "caixa_som_festa.glb", new Vector3(-2.0f, 0, 2.0f), 160, 1);
        Colocar(Sede + "lixeira_escritorio.glb", new Vector3(-1.25f, 0, 1.0f), 0, 1);
        Colocar(Sede + "lixeira_escritorio.glb", new Vector3(1.05f, 0, 1.0f), 40, 1);
        Colocar(Sede + "cabideiro.glb", new Vector3(2.6f, 0, 2.15f), 0, 1);
        Colocar(Sede + "caixinha_som_pc.glb", new Vector3(-2.75f, 0.752f, -1.95f), 90, 0.5f, comColisao: false);

        // Coisas de prédio público: armário de aço, extintor com placa, relógio, quadro de cortiça.
        Colocar(Carioca + "armario_aco.glb", new Vector3(MeiaLargura - 0.25f, 0, 0.0f), -90, 1);
        Texto("ARQUIVO\nContratos 2024-2027", new Vector3(MeiaLargura - 0.48f, 1.5f, 0.0f), -90, 14, "#2A2A2C", fundo: "#FFFFFF", largura: 0.22f);
        Colocar(Carioca + "extintor.glb", new Vector3(0.6f, 0.25f, MeiaProfundidade - 0.15f), 180, 1, comColisao: false);
        Texto("EXTINTOR", new Vector3(0.6f, 1.15f, MeiaProfundidade - 0.07f), 180, 18, "#FFFFFF", fundo: "#C8262B", largura: 0.24f);
        Caixa(new Vector3(0.36f, 0.36f, 0.01f), new Vector3(0.6f, 0.43f, MeiaProfundidade - 0.065f), Cor("#C8262B"), comColisao: false);
        Colocar(Carioca + "relogio_parede.glb", new Vector3(-0.4f, 2.45f, -MeiaProfundidade + 0.07f), 0, 1, comColisao: false, naBase: false);
        Caixa(new Vector3(0.9f, 0.6f, 0.02f), new Vector3(MeiaLargura - 0.07f, 1.55f, 1.65f), Cor("#B98B5B", 0.95f), comColisao: false).RotationDegrees = new Vector3(0, -90, 0);
        Texto("Horário de plantão\nseg-sex 9h-17h", new Vector3(MeiaLargura - 0.09f, 1.72f, 1.85f), -90, 12, "#2A2A2C", fundo: "#FFFFFF", largura: 0.24f);
        Texto("Wi-Fi: GUANABARA-JR\nsenha com a Jéssica", new Vector3(MeiaLargura - 0.09f, 1.5f, 1.45f), -90, 12, "#2A2A2C", fundo: "#9FD3F0", largura: 0.26f);
        Texto("Ônibus 107 → Central\nmetrô Botafogo", new Vector3(MeiaLargura - 0.09f, 1.42f, 1.88f), -90, 11, "#2A2A2C", fundo: "#FFF27A", largura: 0.2f);
        // Rodapé escuro em volta da sala.
        foreach (var (pos, tam) in new[]
        {
            (new Vector3(0, 0.05f, -MeiaProfundidade + 0.065f), new Vector3(2 * MeiaLargura, 0.1f, 0.01f)),
            (new Vector3(0, 0.05f, MeiaProfundidade - 0.065f), new Vector3(2 * MeiaLargura, 0.1f, 0.01f)),
            (new Vector3(-MeiaLargura + 0.065f, 0.05f, 0), new Vector3(0.01f, 0.1f, 2 * MeiaProfundidade)),
            (new Vector3(MeiaLargura - 0.065f, 0.05f, 0), new Vector3(0.01f, 0.1f, 2 * MeiaProfundidade)),
        })
            Caixa(tam, pos, Cor("#3F4A43"), comColisao: false);
    }

    /// <summary>Folha A4 solta sobre a mesa.</summary>
    void Papel(Vector3 posicao, float rotY) =>
        Caixa(new Vector3(0.21f, 0.002f, 0.297f), posicao, Cor("#F7F7F2", 0.9f), comColisao: false).RotationDegrees = new Vector3(0, rotY, 0);

    void CriarParedes()
    {
        // Quadro branco com o kanban dos projetos.
        var parede = MeiaProfundidade - 0.07f;
        Caixa(new Vector3(1.9f, 1.05f, 0.03f), new Vector3(-1.2f, 1.55f, parede), Cor("#F7F7F5", 0.3f), comColisao: false);
        Caixa(new Vector3(1.96f, 1.11f, 0.02f), new Vector3(-1.2f, 1.55f, parede + 0.01f), Cor("#B9BDC0", 0.35f), comColisao: false);
        Texto("A FAZER          FAZENDO          FEITO", new Vector3(-1.2f, 1.98f, parede - 0.02f), 180, 26, "#1E3A8A", largura: 1.8f);
        var notas = new (string texto, float x, float y, string cor)[]
        {
            ("Fund. Manguinhos:\ninventário dos\nswitches do\nprédio 3", -0.55f, 1.72f, "#FFF27A"),
            ("Backup do NAS\nda secretaria", -0.55f, 1.38f, "#FFB3C7"),
            ("Portal do\nPPGI: certificado\nvence dia 30", -1.2f, 1.72f, "#A8E6A1"),
            ("Reunião com a\nFundação\nsexta 14h", -1.2f, 1.38f, "#FFF27A"),
            ("Wi-Fi da sala\n204 ✔", -1.85f, 1.72f, "#9FD3F0"),
        };
        foreach (var (t, x, y, c) in notas)
            Texto(t, new Vector3(x, y, parede - 0.02f), 180, 13, "#2A2A2C", fundo: c, largura: 0.24f);

        // Cartazes no barrado e na parede de tinta.
        Texto("SEMANA ACADÊMICA\nDE COMPUTAÇÃO\nUFGB · 2027\n\npalestras · minicursos\nhackathon", new Vector3(0.9f, 1.6f, parede), 180, 22, "#FFFFFF", fundo: "#1E3A8A", largura: 0.5f);
        Texto("GUANABARA JR.\nProcesso seletivo\ninscrições abertas\n\ninfra · dev · dados", new Vector3(-MeiaLargura + 0.07f, 1.75f, 0.9f), 90, 22, "#2A2A2C", fundo: "#F2C230", largura: 0.5f);
        Texto("Bandejão hoje:\nfeijoada\nR$ 2,00", new Vector3(2.4f, 1.45f, parede), 180, 16, "#2A2A2C", fundo: "#FFFFFF", largura: 0.24f);
    }

    // ---------- Auxiliares ----------

    static Node3D Instanciar(string caminho) => GD.Load<PackedScene>(caminho).Instantiate<Node3D>();

    /// <summary>
    /// Coloca um modelo com a base centrada em <paramref name="posicao"/>, girado em y e em escala uniforme.
    /// A caixa é medida pelos nós internos do glTF; com colisão, ganha um corpo estático do tamanho dela.
    /// </summary>
    Node3D Colocar(string caminho, Vector3 posicao, float rotY, float escala, bool comColisao = true, bool naBase = true)
    {
        var modelo = Instanciar(caminho);
        var caixa = Medir(modelo, Transform3D.Identity);
        var giro = new Basis(Vector3.Up, Mathf.DegToRad(rotY)).Scaled(Vector3.One * escala);
        var ancora = new Vector3(caixa.GetCenter().X, naBase ? caixa.Position.Y : caixa.GetCenter().Y, caixa.GetCenter().Z);
        modelo.Transform = new Transform3D(giro, posicao - giro * ancora);
        AddChild(modelo);
        modelo.SetMeta("altura", caixa.Size.Y * escala + (naBase ? 0 : -caixa.Size.Y * escala / 2));
        modelo.SetMeta("base", posicao.Y);
        if (comColisao)
        {
            var corpo = new StaticBody3D { Position = posicao + new Vector3(0, caixa.Size.Y * escala / 2, 0), RotationDegrees = new Vector3(0, rotY, 0) };
            corpo.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = caixa.Size * escala } });
            AddChild(corpo);
        }
        return modelo;
    }

    /// <summary>Altura do topo de um modelo colocado por <see cref="Colocar"/>.</summary>
    static float Topo(Node3D modelo) => (float)modelo.GetMeta("base") + (float)modelo.GetMeta("altura");

    static Aabb Medir(Node no, Transform3D acumulado)
    {
        var caixa = new Aabb();
        var primeira = true;
        void Juntar(Aabb a)
        {
            caixa = primeira ? a : caixa.Merge(a);
            primeira = false;
        }
        foreach (var filho in no.GetChildren())
        {
            var t = filho is Node3D n3 ? acumulado * n3.Transform : acumulado;
            if (filho is MeshInstance3D m && m.Mesh is not null)
                Juntar(t * m.Mesh.GetAabb());
            var sub = Medir(filho, t);
            if (sub.Size != Vector3.Zero)
                Juntar(sub);
        }
        return caixa;
    }

    MeshInstance3D Caixa(Vector3 tamanho, Vector3 posicao, Material material, bool comColisao = true, Node3D? pai = null)
    {
        var malha = new MeshInstance3D { Mesh = new BoxMesh { Size = tamanho }, MaterialOverride = material, Position = posicao };
        (pai ?? this).AddChild(malha);
        if (comColisao)
        {
            var corpo = new StaticBody3D { Position = posicao };
            corpo.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = tamanho } });
            (pai ?? this).AddChild(corpo);
        }
        return malha;
    }

    /// <summary>Papel ou cartaz colado na parede: fundo colorido com texto em cima, de frente para a sala.</summary>
    void Texto(string texto, Vector3 posicao, float rotY, int tamanho, string cor, string? fundo = null, float largura = 0.4f)
    {
        var rotulo = new Label3D
        {
            Text = texto,
            FontSize = tamanho,
            PixelSize = Pixel,
            Modulate = new Color(cor),
            OutlineSize = 0,
            Width = largura / Pixel,
            AutowrapMode = TextServer.AutowrapMode.WordSmart,
            Position = posicao,
            RotationDegrees = new Vector3(0, rotY, 0),
            DoubleSided = false,
        };
        rotulo.Font = Paleta.Interface;
        AddChild(rotulo);
        if (fundo is null)
            return;
        var linhas = texto.Split('\n').Length;
        var altura = linhas * tamanho * Pixel * 1.3f + 0.04f;
        var papel = new MeshInstance3D
        {
            Mesh = new QuadMesh { Size = new Vector2(largura + 0.04f, altura) },
            MaterialOverride = Cor(fundo, 0.8f),
            Position = posicao - new Basis(Vector3.Up, Mathf.DegToRad(rotY)) * new Vector3(0, 0, 0.004f),
            RotationDegrees = new Vector3(0, rotY, 0),
        };
        AddChild(papel);
    }

    void Plaqueta(Vector3 posicao, float rotY, string texto) =>
        Texto(texto, posicao, rotY, 6, "#2A2A2C", fundo: "#C9CDD1", largura: 0.08f);

    static StandardMaterial3D Cor(string hex, float aspereza = 0.85f) => new() { AlbedoColor = new Color(hex), Roughness = aspereza };

    static StandardMaterial3D Brilho(string hex, float energia) => new()
    {
        AlbedoColor = new Color(hex),
        EmissionEnabled = true,
        Emission = new Color(hex),
        EmissionEnergyMultiplier = energia,
        ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
    };
}
