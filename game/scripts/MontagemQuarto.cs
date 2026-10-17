using System.Collections.Generic;
using Godot;

namespace Manguinhos.Jogo;

/// <summary>Nós do quarto que outros scripts usam: objetos interativos e o lugar da tela do monitor.</summary>
public sealed record MoveisDoQuarto(StaticBody3D Gabinete, StaticBody3D Monitor, StaticBody3D Roteador, StaticBody3D Servidor, Vector3 CentroTela, Vector2 TamanhoTela);

/// <summary>
/// Quarto do protagonista em Manguinhos, modelado em low-poly com primitivas e a paleta de
/// docs/IDENTIDADE_VISUAL.md (seção 9.1): parede de bloco aparente, janela com grade e vista da laje
/// vizinha, mesa de tábua sobre cavaletes, PC de peças usadas com a tampa aberta, roteador na
/// prateleira, notebook velho como servidor, luz do dia entrando pela janela.
/// Medidas em metros. O interior vai de x −2 a 2, z −1,7 a 1,7 e y 0 a 2,6; a mesa fica na parede do fundo (z −1,7).
/// </summary>
public sealed class MontagemQuarto
{
    const float MeiaLargura = 2f;
    const float MeiaProfundidade = 1.7f;
    const float PeDireito = 2.6f;
    const float AlturaMesa = 0.76f;

    readonly Node3D _raiz;
    readonly Dictionary<(Color, float), StandardMaterial3D> _materiais = new();

    public MontagemQuarto(Node3D raiz) => _raiz = raiz;

    public MoveisDoQuarto Montar()
    {
        CriarLuz();
        CriarComodo();
        CriarJanela();
        CriarVista();
        CriarMesa();
        var monitor = CriarMonitor(out var centroTela, out var tamanhoTela);
        var gabinete = CriarGabinete();
        var roteador = CriarRoteador();
        var servidor = CriarServidor();
        CriarCadeira();
        CriarCama();
        CriarVentilador();
        CriarObjetosDeVida();
        return new MoveisDoQuarto(gabinete, monitor, roteador, servidor, centroTela, tamanhoTela);
    }

    // ---------- Luz ----------

    void CriarLuz()
    {
        // Dia (guia, seção 5): sol quente com sombra entrando pela janela da parede esquerda; ambiente azulado fraco.
        // Pós-processamento leve para a RX 580: AgX segura o branco da janela sem estourar, SSAO escurece os cantos
        // e o pé dos móveis, glow só nos LEDs e no sol forte (limiar acima de 1, a tela do monitor não brilha).
        // Para medir o custo do SSAO: rode com "-- --sem-ssao" (veja ArgumentoSemSsao).
        var ambiente = new Godot.Environment
        {
            BackgroundMode = Godot.Environment.BGMode.Color,
            BackgroundColor = Paleta.CeuMeioDia,
            AmbientLightSource = Godot.Environment.AmbientSource.Color,
            AmbientLightColor = Paleta.CeuMeioDia.Lerp(Paleta.RebocoGasto, 0.5f),
            AmbientLightEnergy = 0.5f,

            TonemapMode = Godot.Environment.ToneMapper.Agx,
            TonemapExposure = 1.1f,
            TonemapWhite = 6f,

            SsaoEnabled = !SemSsao(),
            SsaoRadius = 0.6f,
            SsaoIntensity = 1.6f,
            SsaoPower = 1.4f,
            SsaoDetail = 0.4f,
            SsaoLightAffect = 0.1f,

            GlowEnabled = true,
            GlowIntensity = 0.35f,
            GlowStrength = 0.9f,
            GlowBloom = 0.02f,
            GlowHdrThreshold = 1.1f,
            GlowBlendMode = Godot.Environment.GlowBlendModeEnum.Softlight,

            // AgX tira um pouco de saturação; devolve parte para os tons de tijolo, madeira e verde do portão.
            AdjustmentEnabled = true,
            AdjustmentBrightness = 1.0f,
            AdjustmentContrast = 1.05f,
            AdjustmentSaturation = 1.12f,
        };
        _raiz.AddChild(new WorldEnvironment { Name = "Ambiente", Environment = ambiente });

        // A única luz com sombra da cena. Aponta para +x, para baixo e um pouco para o fundo:
        // a mancha de sol cai no piso entre a janela e a cadeira. O ângulo aparente do sol dá penumbra
        // às sombras da grade e dos móveis (PCSS no Forward+); o bias evita listras na parede de bloco.
        _raiz.AddChild(new DirectionalLight3D
        {
            Name = "Sol",
            RotationDegrees = new Vector3(-45, -75, 0),
            LightColor = Paleta.SolDia,
            LightEnergy = 1.6f,
            LightAngularDistance = 1.2f,
            ShadowEnabled = true,
            ShadowBlur = 1.5f,
            ShadowBias = 0.03f,
            ShadowNormalBias = 1.2f,
            DirectionalShadowMode = DirectionalLight3D.ShadowMode.Orthogonal,
            DirectionalShadowMaxDistance = 14,
        });

        // Sem GI: duas luzes sem sombra fazem o papel da luz rebatida da janela e do brilho do monitor.
        _raiz.AddChild(new OmniLight3D { Name = "LuzRebatida", Position = new Vector3(-1.3f, 1.4f, -0.3f), OmniRange = 4.5f, LightEnergy = 0.55f, LightColor = Paleta.SolDia });
        _raiz.AddChild(new OmniLight3D { Name = "BrilhoMonitor", Position = new Vector3(-0.15f, 1.1f, -1.2f), OmniRange = 1.3f, LightEnergy = 0.3f, LightColor = Paleta.Fosforo });
    }

    /// <summary>Argumento de linha de comando que desliga o SSAO, para comparar o FPS: <c>godot --path game --print-fps -- --sem-ssao</c>.</summary>
    public const string ArgumentoSemSsao = "--sem-ssao";

    static bool SemSsao() => System.Array.IndexOf(OS.GetCmdlineUserArgs(), ArgumentoSemSsao) >= 0;

    // ---------- Cômodo ----------

    void CriarComodo()
    {
        var reboco = Cor(Paleta.RebocoGasto);
        var tijolo = Blocos(Paleta.TijoloCru, Paleta.Argamassa, new Vector2(0.30f, 0.20f), 0.015f, 0.5f, 0.12f, 0.95f);
        var piso = Blocos(Paleta.Ceramica, Paleta.RejunteCeramica, new Vector2(0.40f, 0.40f), 0.006f, 0f, 0.05f, 0.55f);
        var largura = 2 * MeiaLargura + 0.2f;

        Solido(_raiz, "Piso", new Vector3(largura, 0.2f, 2 * MeiaProfundidade + 0.2f), new Vector3(0, -0.1f, 0), piso);
        Solido(_raiz, "Teto", new Vector3(largura, 0.1f, 2 * MeiaProfundidade + 0.2f), new Vector3(0, PeDireito + 0.05f, 0), Cor(Paleta.RebocoGasto.Lightened(0.15f)));
        // A parede do fundo ainda não foi rebocada (guia, 9.1.1).
        Solido(_raiz, "ParedeFundo", new Vector3(largura, PeDireito, 0.1f), new Vector3(0, PeDireito / 2, -MeiaProfundidade - 0.05f), tijolo);
        Solido(_raiz, "ParedeFrente", new Vector3(largura, PeDireito, 0.1f), new Vector3(0, PeDireito / 2, MeiaProfundidade + 0.05f), reboco);
        Solido(_raiz, "ParedeDireita", new Vector3(0.1f, PeDireito, 2 * MeiaProfundidade), new Vector3(MeiaLargura + 0.05f, PeDireito / 2, 0), reboco);

        // Parede esquerda com o vão da janela: z de −0,9 a 0,3 e y de 1,0 a 2,1.
        var x = -MeiaLargura - 0.05f;
        Solido(_raiz, "ParedeEsquerdaBaixo", new Vector3(0.1f, 1.0f, 3.4f), new Vector3(x, 0.5f, 0), reboco);
        Solido(_raiz, "ParedeEsquerdaAlto", new Vector3(0.1f, 0.5f, 3.4f), new Vector3(x, 2.35f, 0), reboco);
        Solido(_raiz, "ParedeEsquerdaFundo", new Vector3(0.1f, 1.1f, 0.8f), new Vector3(x, 1.55f, -1.3f), reboco);
        Solido(_raiz, "ParedeEsquerdaFrente", new Vector3(0.1f, 1.1f, 1.4f), new Vector3(x, 1.55f, 1.0f), reboco);

        // Porta de madeira na parede da frente, com batente e maçaneta.
        var porta = Grupo(_raiz, "Porta", new Vector3(-1.0f, 0, MeiaProfundidade - 0.02f));
        Caixa(porta, new Vector3(0.8f, 2.1f, 0.04f), new Vector3(0, 1.05f, 0), Cor(Paleta.MadeiraClara, 0.8f));
        Caixa(porta, new Vector3(0.06f, 2.16f, 0.05f), new Vector3(-0.43f, 1.08f, 0.005f), Cor(Paleta.Madeira));
        Caixa(porta, new Vector3(0.06f, 2.16f, 0.05f), new Vector3(0.43f, 1.08f, 0.005f), Cor(Paleta.Madeira));
        Caixa(porta, new Vector3(0.92f, 0.06f, 0.05f), new Vector3(0, 2.13f, 0.005f), Cor(Paleta.Madeira));
        Caixa(porta, new Vector3(0.1f, 0.02f, 0.03f), new Vector3(0.32f, 1.0f, -0.04f), Cor(Paleta.ChapaAco, 0.4f));

        // Lâmpada no teto, apagada de dia.
        Cabo(_raiz, new Vector3(0, PeDireito, 0), new Vector3(0, 2.45f, 0), 0.006f, Cor(Paleta.FioPreto));
        Cilindro(_raiz, 0.025f, 0.05f, new Vector3(0, 2.44f, 0), Cor(Paleta.PlasticoBranco));
        Caixa(_raiz, Vector3.One * 0.07f, new Vector3(0, 2.39f, 0), Cor(Colors.White, 0.3f), malha: new SphereMesh { Radius = 0.04f, Height = 0.08f, RadialSegments = 8, Rings = 4 });

        // Tomadas na parede do fundo.
        foreach (var tx in new[] { -1.15f, 1.15f })
            Caixa(_raiz, new Vector3(0.08f, 0.12f, 0.008f), new Vector3(tx, 0.3f, -MeiaProfundidade + 0.004f), Cor(Paleta.PlasticoBranco));
    }

    void CriarJanela()
    {
        var x = -MeiaLargura - 0.05f;
        var grade = Cor(Paleta.VerdePortao, 0.6f);
        Caixa(_raiz, new Vector3(0.26f, 0.04f, 1.3f), new Vector3(x + 0.03f, 1.02f, -0.3f), Cor(Paleta.CinzaConcreto));
        // Grade de ferro: barras verticais a cada 15 cm e duas travessas.
        for (var i = 1; i <= 7; i++)
            Caixa(_raiz, new Vector3(0.016f, 1.1f, 0.016f), new Vector3(x, 1.55f, -0.9f + 0.15f * i), grade);
        foreach (var y in new[] { 1.35f, 1.78f })
            Caixa(_raiz, new Vector3(0.016f, 0.016f, 1.2f), new Vector3(x, y, -0.3f), grade);
        foreach (var y in new[] { 1.0f, 2.1f })
            Caixa(_raiz, new Vector3(0.03f, 0.03f, 1.2f), new Vector3(x, y, -0.3f), grade);
        foreach (var z in new[] { -0.9f, 0.3f })
            Caixa(_raiz, new Vector3(0.03f, 1.1f, 0.03f), new Vector3(x, 1.55f, z), grade);
    }

    /// <summary>O que se vê pela janela: a laje do vizinho com caixa d'água, o poste com fiação e, longe, o Castelo da Fiocruz.</summary>
    void CriarVista()
    {
        var fora = Grupo(_raiz, "Vista", Vector3.Zero);
        var tijolo = Blocos(Paleta.TijoloCru, Paleta.Argamassa, new Vector2(0.30f, 0.20f), 0.02f, 0.5f, 0.14f, 0.95f);
        var concreto = Cor(Paleta.CinzaConcreto);
        const float chao = -3f;

        Caixa(fora, new Vector3(60, 0.2f, 60), new Vector3(-22, chao - 0.1f, 0), concreto);

        // Casa vizinha, um andar abaixo da janela: laje usada como terraço.
        Caixa(fora, new Vector3(6, 3.2f, 8), new Vector3(-5.8f, chao + 1.6f, 0), tijolo);
        Caixa(fora, new Vector3(6.2f, 0.12f, 8.2f), new Vector3(-5.8f, 0.26f, 0), concreto);
        var laje = 0.32f;
        // Caixa d'água azul de polietileno.
        Cilindro(fora, 0.55f, 0.75f, new Vector3(-4.6f, laje + 0.375f, -1.2f), Cor(Paleta.AzulCaixaDagua, 0.6f), lados: 10, raioBase: 0.45f);
        Cilindro(fora, 0.58f, 0.06f, new Vector3(-4.6f, laje + 0.78f, -1.2f), Cor(Paleta.AzulCaixaDagua.Darkened(0.25f), 0.6f), lados: 10);
        // Pilares com ferro de espera para o próximo andar.
        foreach (var z in new[] { -3.6f, 0.4f, 3.6f })
        {
            Caixa(fora, new Vector3(0.2f, 0.3f, 0.2f), new Vector3(-3.2f, laje + 0.15f, z), concreto);
            foreach (var (dx, dz) in new[] { (-0.06f, -0.06f), (0.06f, -0.06f), (-0.06f, 0.06f), (0.06f, 0.06f) })
                Cilindro(fora, 0.007f, 0.6f, new Vector3(-3.2f + dx, laje + 0.6f, z + dz), Cor(Paleta.TijoloCru.Darkened(0.5f), 0.5f), lados: 4);
        }
        // Varal com roupa.
        var varalA = new Vector3(-6.5f, laje + 1.5f, -2.5f);
        var varalB = new Vector3(-6.5f, laje + 1.5f, 2.0f);
        Cilindro(fora, 0.02f, 1.5f, new Vector3(varalA.X, laje + 0.75f, varalA.Z), concreto, lados: 4);
        Cilindro(fora, 0.02f, 1.5f, new Vector3(varalB.X, laje + 0.75f, varalB.Z), concreto, lados: 4);
        Cabo(fora, varalA, varalB, 0.005f, Cor(Paleta.FioPreto));
        var roupas = new[] { Paleta.AmareloComercio, Colors.White, Paleta.AzulCaixaDagua, Paleta.VermelhoTijolo };
        for (var i = 0; i < roupas.Length; i++)
            Caixa(fora, new Vector3(0.02f, 0.5f, 0.45f), new Vector3(-6.5f, laje + 1.25f, -1.8f + i * 0.95f), Cor(roupas[i]));

        // Poste de concreto e fiação aérea; um ramal chega à parede do quarto.
        Cilindro(fora, 0.11f, 7f, new Vector3(-3.1f, chao + 3.5f, -2.6f), concreto, lados: 6, raioBase: 0.14f);
        Caixa(fora, new Vector3(0.1f, 0.1f, 1.2f), new Vector3(-3.1f, 3.6f, -2.6f), concreto);
        var fio = Cor(Paleta.FioPreto);
        foreach (var (dz, y) in new[] { (-0.5f, 3.6f), (0f, 3.6f), (0.5f, 3.6f), (0f, 3.1f) })
            Cabo(fora, new Vector3(-3.1f, y, -16f), new Vector3(-3.1f, y, 16f), 0.008f, fio);
        Cabo(fora, new Vector3(-3.1f, 3.1f, -2.6f), new Vector3(-2.12f, 2.45f, -1.5f), 0.006f, fio);

        // Casas mais altas ao fundo e um bloco do PAC.
        Caixa(fora, new Vector3(5, 5, 7), new Vector3(-12, chao + 2.5f, -1), tijolo);
        Caixa(fora, new Vector3(5, 6, 6), new Vector3(-11.5f, chao + 3, 7), Cor(Paleta.RebocoGasto.Darkened(0.05f)));
        Cilindro(fora, 0.55f, 0.75f, new Vector3(-11f, 0.4f, 6f), Cor(Paleta.AzulCaixaDagua, 0.6f), lados: 10, raioBase: 0.45f);
        Caixa(fora, new Vector3(7, 10, 9), new Vector3(-13, chao + 5, -10), Cor(Paleta.CinzaConcreto.Lightened(0.1f)));
        var janelaEscura = Cor(Paleta.Grafite);
        foreach (var (y, z) in new[] { (0.9f, -2.5f), (0.9f, 0.5f), (0.8f, 7.5f), (2.5f, 6f) })
            Caixa(fora, new Vector3(0.04f, 0.9f, 0.8f), new Vector3(z > 4 ? -8.99f : -9.49f, y, z), janelaEscura);

        // Castelo Mourisco da Fiocruz no horizonte, em silhueta (guia, 7 e 9.3).
        var castelo = Grupo(fora, "Castelo", new Vector3(-95, chao, -32));
        var terracota = Cor(Paleta.TerracotaCastelo);
        var creme = Cor(Paleta.CremeCastelo);
        var cobre = Cor(Paleta.CobreOxidado, 0.5f);
        Caixa(castelo, new Vector3(10, 16, 30), new Vector3(0, 8, 0), terracota);
        Caixa(castelo, new Vector3(10.4f, 0.8f, 30.4f), new Vector3(0, 11, 0), creme);
        foreach (var z in new[] { -14f, 14f })
        {
            Caixa(castelo, new Vector3(7, 24, 7), new Vector3(0, 12, z), terracota);
            Caixa(castelo, new Vector3(7.4f, 0.8f, 7.4f), new Vector3(0, 20, z), creme);
            Caixa(castelo, Vector3.One, new Vector3(0, 26.5f, z), cobre, malha: new SphereMesh { Radius = 3.4f, Height = 6.8f, RadialSegments = 8, Rings = 4 });
        }
    }

    // ---------- Móveis ----------

    void CriarMesa()
    {
        // Tábua sobre dois cavaletes, encostada na parede de bloco.
        var mesa = Grupo(_raiz, "Mesa", new Vector3(0.1f, 0, -1.33f));
        Colisao(mesa, new Vector3(1.5f, AlturaMesa, 0.66f), new Vector3(0, AlturaMesa / 2, 0));
        var madeira = Cor(Paleta.Madeira);
        Caixa(mesa, new Vector3(1.5f, 0.03f, 0.66f), new Vector3(0, AlturaMesa - 0.015f, 0), Cor(Paleta.MadeiraClara, 0.85f));
        foreach (var x in new[] { -0.6f, 0.6f })
        {
            Caixa(mesa, new Vector3(0.06f, 0.05f, 0.6f), new Vector3(x, AlturaMesa - 0.055f, 0), madeira);
            foreach (var z in new[] { -0.24f, 0.24f })
                foreach (var lado in new[] { -1f, 1f })
                    Caixa(mesa, new Vector3(0.04f, 0.72f, 0.04f), new Vector3(x + lado * 0.07f, 0.35f, z), madeira, new Vector3(0, 0, lado * 11));
        }
    }

    StaticBody3D CriarMonitor(out Vector3 centroTela, out Vector2 tamanhoTela)
    {
        var posicao = new Vector3(-0.15f, 1.08f, -1.5f);
        var monitor = Corpo("Monitor", posicao, new Vector3(0.58f, 0.42f, 0.06f));
        var grafite = Cor(Paleta.Grafite, 0.6f);
        Caixa(monitor, new Vector3(0.58f, 0.40f, 0.05f), Vector3.Zero, grafite);
        Caixa(monitor, new Vector3(0.05f, 0.12f, 0.03f), new Vector3(0, -0.24f, -0.01f), grafite);
        Caixa(monitor, new Vector3(0.22f, 0.02f, 0.16f), new Vector3(0, AlturaMesa + 0.01f - posicao.Y, 0.02f), grafite);
        Caixa(monitor, new Vector3(0.012f, 0.008f, 0.004f), new Vector3(0.25f, -0.185f, 0.026f), Brilho(Paleta.Fosforo));

        centroTela = posicao + new Vector3(0, 0.01f, 0.026f);
        tamanhoTela = new Vector2(0.52f, 0.325f);
        return monitor;
    }

    StaticBody3D CriarGabinete()
    {
        // Gabinete bege antigo com a tampa lateral aberta para o lado do monitor: dá para ver as peças usadas.
        var gabinete = Corpo("Gabinete", new Vector3(0.62f, AlturaMesa + 0.21f, -1.38f), new Vector3(0.2f, 0.42f, 0.42f));
        var aco = Cor(Paleta.ChapaAco, 0.5f);
        var bege = Cor(Paleta.BegePc, 0.7f);
        var escuro = Cor(Paleta.Grafite, 0.7f);
        Caixa(gabinete, new Vector3(0.01f, 0.42f, 0.42f), new Vector3(0.095f, 0, 0), aco);
        Caixa(gabinete, new Vector3(0.2f, 0.01f, 0.42f), new Vector3(0, 0.205f, 0), aco);
        Caixa(gabinete, new Vector3(0.2f, 0.01f, 0.42f), new Vector3(0, -0.205f, 0), aco);
        Caixa(gabinete, new Vector3(0.2f, 0.42f, 0.01f), new Vector3(0, 0, -0.205f), escuro);
        Caixa(gabinete, new Vector3(0.2f, 0.42f, 0.014f), new Vector3(0, 0, 0.205f), bege);
        Caixa(gabinete, new Vector3(0.15f, 0.04f, 0.004f), new Vector3(0, 0.13f, 0.213f), Cor(Paleta.BegePc.Darkened(0.2f), 0.7f));
        Caixa(gabinete, new Vector3(0.03f, 0.03f, 0.006f), new Vector3(0, 0.02f, 0.213f), Cor(Paleta.BegePc.Darkened(0.1f), 0.7f));
        Caixa(gabinete, new Vector3(0.01f, 0.01f, 0.006f), new Vector3(0.05f, 0.02f, 0.213f), Brilho(Paleta.Fosforo));

        // Dentro: placa-mãe, cooler, memórias, placa de vídeo, fonte e cabos.
        Caixa(gabinete, new Vector3(0.004f, 0.30f, 0.30f), new Vector3(0.088f, 0.04f, -0.03f), Cor(Paleta.PlacaMae, 0.6f));
        Cilindro(gabinete, 0.045f, 0.035f, new Vector3(0.068f, 0.10f, -0.04f), escuro, lados: 8, rotacao: new Vector3(0, 0, 90));
        foreach (var z in new[] { 0.04f, 0.055f })
            Caixa(gabinete, new Vector3(0.03f, 0.13f, 0.005f), new Vector3(0.072f, 0.09f, z), Cor(Paleta.FioPreto));
        Caixa(gabinete, new Vector3(0.11f, 0.025f, 0.24f), new Vector3(0.03f, -0.04f, -0.02f), Cor(Paleta.VermelhoTijolo.Darkened(0.4f), 0.6f));
        Caixa(gabinete, new Vector3(0.15f, 0.085f, 0.14f), new Vector3(0, -0.155f, -0.125f), escuro);
        foreach (var (cor, dz) in new[] { (Paleta.AmareloComercio, 0f), (Paleta.VermelhoTijolo, 0.01f), (Paleta.FioPreto, 0.02f) })
            Cabo(gabinete, new Vector3(-0.02f, -0.11f, -0.06f + dz), new Vector3(0.07f, 0.02f, 0.09f + dz), 0.003f, Cor(cor));

        // A tampa lateral, encostada na parede debaixo da mesa.
        Caixa(_raiz, new Vector3(0.42f, 0.42f, 0.01f), new Vector3(1.05f, 0.205f, -1.65f), aco, new Vector3(-8, 0, 0));

        // Extensão com benjamim no chão e os cabos de energia subindo por trás da mesa.
        var plastico = Cor(Paleta.PlasticoBranco);
        var fio = Cor(Paleta.FioPreto);
        Caixa(_raiz, new Vector3(0.3f, 0.035f, 0.06f), new Vector3(0.75f, 0.018f, -1.55f), plastico);
        Caixa(_raiz, new Vector3(0.05f, 0.045f, 0.05f), new Vector3(0.64f, 0.055f, -1.55f), plastico);
        Cabo(_raiz, new Vector3(0.9f, 0.02f, -1.56f), new Vector3(1.15f, 0.02f, -1.68f), 0.005f, fio);
        Cabo(_raiz, new Vector3(1.15f, 0.02f, -1.68f), new Vector3(1.15f, 0.25f, -1.69f), 0.005f, fio);
        Cabo(_raiz, new Vector3(0.68f, 0.03f, -1.56f), new Vector3(0.62f, 0.03f, -1.68f), 0.005f, fio);
        Cabo(_raiz, new Vector3(0.62f, 0.03f, -1.68f), new Vector3(0.62f, 0.86f, -1.68f), 0.005f, fio);
        Cabo(_raiz, new Vector3(0.62f, 0.86f, -1.68f), new Vector3(0.62f, 0.9f, -1.59f), 0.005f, fio);
        Cabo(_raiz, new Vector3(0.6f, 0.03f, -1.56f), new Vector3(-0.15f, 0.03f, -1.68f), 0.005f, fio);
        Cabo(_raiz, new Vector3(-0.15f, 0.03f, -1.68f), new Vector3(-0.15f, 0.95f, -1.68f), 0.005f, fio);
        Cabo(_raiz, new Vector3(-0.15f, 0.95f, -1.68f), new Vector3(-0.15f, 0.98f, -1.53f), 0.005f, fio);
        return gabinete;
    }

    StaticBody3D CriarRoteador()
    {
        // Prateleira com mão-francesa na parede do fundo, à esquerda da mesa.
        var madeira = Cor(Paleta.Madeira);
        Caixa(_raiz, new Vector3(0.5f, 0.025f, 0.24f), new Vector3(-1.4f, 1.43f, -1.58f), madeira);
        foreach (var x in new[] { -1.58f, -1.22f })
            Caixa(_raiz, new Vector3(0.02f, 0.12f, 0.02f), new Vector3(x, 1.36f, -1.69f), madeira);

        // Roteador da operadora: branco, duas antenas, LEDs verdes.
        var roteador = Corpo("Roteador", new Vector3(-1.4f, 1.46f, -1.56f), new Vector3(0.24f, 0.06f, 0.17f));
        var branco = Cor(Paleta.PlasticoBranco, 0.5f);
        Caixa(roteador, new Vector3(0.22f, 0.035f, 0.15f), Vector3.Zero, branco);
        foreach (var lado in new[] { -1f, 1f })
            Caixa(roteador, new Vector3(0.012f, 0.15f, 0.012f), new Vector3(lado * 0.08f, 0.09f, -0.065f), branco, new Vector3(0, 0, -lado * 8));
        for (var i = 0; i < 4; i++)
            Caixa(roteador, new Vector3(0.008f, 0.004f, 0.004f), new Vector3(-0.06f + 0.03f * i, 0.004f, 0.076f), Brilho(Paleta.Fosforo));

        // Cabo de energia descendo a parede até a tomada.
        var fio = Cor(Paleta.FioPreto);
        Cabo(_raiz, new Vector3(-1.32f, 1.45f, -1.64f), new Vector3(-1.2f, 1.44f, -1.69f), 0.004f, fio);
        Cabo(_raiz, new Vector3(-1.2f, 1.44f, -1.69f), new Vector3(-1.15f, 0.36f, -1.69f), 0.004f, fio);
        return roteador;
    }

    StaticBody3D CriarServidor()
    {
        // Estante baixa com livros; em cima, o notebook velho que faz de servidor.
        var estante = Grupo(_raiz, "Estante", new Vector3(-1.4f, 0, -1.5f));
        Colisao(estante, new Vector3(0.5f, 0.62f, 0.34f), new Vector3(0, 0.31f, 0));
        var madeira = Cor(Paleta.Madeira);
        foreach (var x in new[] { -0.24f, 0.24f })
            Caixa(estante, new Vector3(0.02f, 0.62f, 0.34f), new Vector3(x, 0.31f, 0), madeira);
        foreach (var y in new[] { 0.01f, 0.3f, 0.61f })
            Caixa(estante, new Vector3(0.5f, 0.02f, 0.34f), new Vector3(0, y, 0), madeira);
        Caixa(estante, new Vector3(0.5f, 0.62f, 0.01f), new Vector3(0, 0.31f, -0.165f), Cor(Paleta.Madeira.Darkened(0.2f)));
        var livros = new[] { Paleta.AzulCaixaDagua, Paleta.VermelhoTijolo, Paleta.AmareloComercio, Paleta.VerdePortao, Paleta.CremeCastelo, Paleta.Mochila };
        var bx = -0.2f;
        for (var i = 0; i < livros.Length; i++)
        {
            var altura = 0.18f + 0.02f * (i % 3);
            var espessura = 0.03f + 0.01f * (i % 2);
            Caixa(estante, new Vector3(espessura, altura, 0.2f), new Vector3(bx + espessura / 2, 0.32f + altura / 2, 0.02f), Cor(livros[i]));
            bx += espessura + 0.004f;
        }
        Caixa(estante, new Vector3(0.3f, 0.22f, 0.26f), new Vector3(-0.05f, 0.13f, 0.01f), Cor(Paleta.Papelao));

        var servidor = Corpo("Servidor", new Vector3(-1.4f, 0.62f, -1.45f), new Vector3(0.34f, 0.24f, 0.26f), new Vector3(0, 0.12f, 0));
        var carcaca = Cor(Paleta.Grafite.Lightened(0.1f), 0.6f);
        Caixa(servidor, new Vector3(0.34f, 0.022f, 0.24f), new Vector3(0, 0.011f, 0), carcaca);
        var tampa = new Node3D { Position = new Vector3(0, 0.022f, -0.12f), RotationDegrees = new Vector3(-10, 0, 0) };
        servidor.AddChild(tampa);
        Caixa(tampa, new Vector3(0.34f, 0.22f, 0.012f), new Vector3(0, 0.11f, 0), carcaca);
        Caixa(tampa, new Vector3(0.30f, 0.18f, 0.002f), new Vector3(0, 0.115f, 0.007f), Brilho(Paleta.FundoEstacao, 1f));
        tampa.AddChild(new Label3D
        {
            Text = "fedora server\n$ uptime\n up 12 days",
            Position = new Vector3(-0.13f, 0.18f, 0.009f),
            HorizontalAlignment = HorizontalAlignment.Left,
            VerticalAlignment = VerticalAlignment.Top,
            PixelSize = 0.0008f,
            FontSize = 24,
            OutlineSize = 0,
            Modulate = Paleta.Fosforo,
        });
        return servidor;
    }

    void CriarCadeira()
    {
        // Cadeira de plástico branca.
        var cadeira = Grupo(_raiz, "Cadeira", new Vector3(-0.1f, 0, -0.72f), 8);
        Colisao(cadeira, new Vector3(0.46f, 0.45f, 0.46f), new Vector3(0, 0.225f, 0));
        var plastico = Cor(Paleta.PlasticoBranco, 0.6f);
        Caixa(cadeira, new Vector3(0.44f, 0.035f, 0.42f), new Vector3(0, 0.44f, 0), plastico);
        foreach (var x in new[] { -0.19f, 0.19f })
            foreach (var z in new[] { -0.18f, 0.18f })
                Cilindro(cadeira, 0.018f, 0.44f, new Vector3(x, 0.22f, z), plastico, lados: 6);
        Caixa(cadeira, new Vector3(0.44f, 0.36f, 0.03f), new Vector3(0, 0.66f, 0.21f), plastico, new Vector3(10, 0, 0));
        foreach (var x in new[] { -0.21f, 0.21f })
            Caixa(cadeira, new Vector3(0.03f, 0.03f, 0.36f), new Vector3(x, 0.6f, 0.01f), plastico);
    }

    void CriarCama()
    {
        // Cama de solteiro na parede direita, com o uniforme da escola dobrado em cima.
        var cama = Grupo(_raiz, "Cama", new Vector3(1.53f, 0, 0.62f));
        Colisao(cama, new Vector3(0.92f, 0.5f, 1.95f), new Vector3(0, 0.25f, 0));
        var madeira = Cor(Paleta.Madeira);
        Caixa(cama, new Vector3(0.92f, 0.18f, 1.95f), new Vector3(0, 0.2f, 0), madeira);
        foreach (var x in new[] { -0.42f, 0.42f })
            foreach (var z in new[] { -0.93f, 0.93f })
                Caixa(cama, new Vector3(0.06f, 0.11f, 0.06f), new Vector3(x, 0.055f, z), madeira);
        Caixa(cama, new Vector3(0.88f, 0.16f, 1.9f), new Vector3(0, 0.37f, 0), Cor(Paleta.CremeCastelo));
        Caixa(cama, new Vector3(0.9f, 0.04f, 1.3f), new Vector3(0, 0.46f, 0.3f), Cor(Paleta.Lencol));
        Caixa(cama, new Vector3(0.6f, 0.1f, 0.34f), new Vector3(0, 0.5f, -0.75f), Cor(Colors.White));
        Caixa(cama, new Vector3(0.92f, 0.55f, 0.04f), new Vector3(0, 0.45f, -0.995f), madeira);
        Caixa(cama, new Vector3(0.3f, 0.03f, 0.25f), new Vector3(-0.08f, 0.495f, 0.5f), Cor(Colors.White), new Vector3(0, 12, 0));
        Caixa(cama, new Vector3(0.3f, 0.008f, 0.05f), new Vector3(-0.08f, 0.513f, 0.42f), Cor(Paleta.AzulCaixaDagua), new Vector3(0, 12, 0));

        // Mochila no chão, encostada nos pés da cama.
        var mochila = Grupo(_raiz, "Mochila", new Vector3(0.9f, 0, 1.45f), 20);
        Caixa(mochila, new Vector3(0.3f, 0.4f, 0.16f), new Vector3(0, 0.2f, 0), Cor(Paleta.Mochila));
        Caixa(mochila, new Vector3(0.24f, 0.18f, 0.04f), new Vector3(0, 0.13f, 0.09f), Cor(Paleta.Mochila.Darkened(0.2f)));
    }

    void CriarVentilador()
    {
        // Ventilador de coluna virado para a mesa, com a hélice girando.
        var ventilador = Grupo(_raiz, "Ventilador", new Vector3(-1.55f, 0, 0.9f), 138);
        var preto = Cor(Paleta.Grafite, 0.6f);
        var branco = Cor(Paleta.PlasticoBranco, 0.5f);
        Cilindro(ventilador, 0.16f, 0.04f, new Vector3(0, 0.02f, 0), preto, lados: 8, raioBase: 0.18f);
        Cilindro(ventilador, 0.015f, 1.05f, new Vector3(0, 0.565f, 0), branco, lados: 6);
        Cilindro(ventilador, 0.06f, 0.12f, new Vector3(0, 1.12f, -0.05f), branco, lados: 8, rotacao: new Vector3(90, 0, 0));
        foreach (var z in new[] { 0.03f, 0.12f })
            Caixa(ventilador, Vector3.One, new Vector3(0, 1.12f, z), preto, new Vector3(90, 0, 0), new TorusMesh { InnerRadius = 0.19f, OuterRadius = 0.205f, Rings = 12, RingSegments = 4 });

        var helice = new Node3D { Name = "Helice", Position = new Vector3(0, 1.12f, 0.075f) };
        ventilador.AddChild(helice);
        for (var i = 0; i < 3; i++)
        {
            var pa = new Node3D { RotationDegrees = new Vector3(0, 0, 120 * i) };
            helice.AddChild(pa);
            Caixa(pa, new Vector3(0.08f, 0.16f, 0.006f), new Vector3(0, 0.1f, 0), Cor(Paleta.AzulCaixaDagua, 0.4f), new Vector3(0, 15, 0));
        }
        var giro = helice.CreateTween().SetLoops();
        giro.TweenProperty(helice, "rotation:z", -Mathf.Tau, 0.35).AsRelative();
    }

    void CriarObjetosDeVida()
    {
        var topo = AlturaMesa;
        // Na mesa: teclado, mouse, caneca e o caderno de anotações.
        Caixa(_raiz, new Vector3(0.44f, 0.022f, 0.15f), new Vector3(-0.15f, topo + 0.011f, -1.17f), Cor(Paleta.Grafite, 0.7f));
        Caixa(_raiz, new Vector3(0.4f, 0.004f, 0.11f), new Vector3(-0.15f, topo + 0.024f, -1.165f), Cor(Paleta.Grafite.Lightened(0.15f), 0.7f));
        Caixa(_raiz, new Vector3(0.06f, 0.03f, 0.1f), new Vector3(0.22f, topo + 0.015f, -1.13f), Cor(Paleta.Grafite, 0.5f));
        Cilindro(_raiz, 0.04f, 0.095f, new Vector3(0.36f, topo + 0.0475f, -1.12f), Cor(Paleta.AmareloComercio, 0.4f), lados: 8);
        Caixa(_raiz, new Vector3(0.15f, 0.012f, 0.21f), new Vector3(-0.58f, topo + 0.006f, -1.2f), Cor(Paleta.AzulCaixaDagua), new Vector3(0, -10, 0));
        Cilindro(_raiz, 0.004f, 0.14f, new Vector3(-0.5f, topo + 0.016f, -1.15f), Cor(Paleta.VermelhoTijolo), lados: 4, rotacao: new Vector3(90, 30, 0));

        // Horário de aulas preso na parede de bloco, acima da mesa.
        Caixa(_raiz, new Vector3(0.21f, 0.297f, 0.004f), new Vector3(0.55f, 1.45f, -MeiaProfundidade + 0.012f), Cor(Colors.White));
        _raiz.AddChild(new Label3D
        {
            Text = "HORÁRIO\nseg  mat  port\nter  fís  hist\nqua  quí  ed.f",
            Position = new Vector3(0.55f, 1.5f, -MeiaProfundidade + 0.016f),
            PixelSize = 0.0008f,
            FontSize = 28,
            OutlineSize = 0,
            Modulate = Paleta.Grafite,
            Shaded = true,
        });

        // Cartaz de roda de samba acima da cama.
        var cartaz = Grupo(_raiz, "Cartaz", new Vector3(MeiaLargura - 0.004f, 1.6f, 0.5f), -90);
        Caixa(cartaz, new Vector3(0.42f, 0.6f, 0.006f), Vector3.Zero, Cor(Paleta.AmareloComercio));
        Caixa(cartaz, new Vector3(0.36f, 0.24f, 0.002f), new Vector3(0, 0.1f, 0.004f), Cor(Paleta.VermelhoTijolo));
        Caixa(cartaz, Vector3.One, new Vector3(0, 0.1f, 0.006f), Cor(Paleta.AzulCaixaDagua), new Vector3(90, 0, 0), new CylinderMesh { TopRadius = 0.08f, BottomRadius = 0.08f, Height = 0.002f, RadialSegments = 10 });
        cartaz.AddChild(new Label3D
        {
            Text = "RODA DE SAMBA\nSÁBADO · 16H",
            Position = new Vector3(0, -0.17f, 0.005f),
            PixelSize = 0.0012f,
            FontSize = 32,
            OutlineSize = 0,
            Modulate = Paleta.FioPreto,
            Shaded = true,
        });
    }

    // ---------- Primitivas ----------

    StandardMaterial3D Cor(Color cor, float aspereza = 0.9f)
    {
        if (!_materiais.TryGetValue((cor, aspereza), out var material))
            _materiais[(cor, aspereza)] = material = new StandardMaterial3D { AlbedoColor = cor, Roughness = aspereza };
        return material;
    }

    static StandardMaterial3D Brilho(Color cor, float energia = 1.5f) =>
        new() { AlbedoColor = cor, EmissionEnabled = true, Emission = cor, EmissionEnergyMultiplier = energia };

    static ShaderMaterial Blocos(Color bloco, Color junta, Vector2 tamanho, float larguraJunta, float desencontro, float variacao, float aspereza)
    {
        var material = new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/blocos.gdshader") };
        material.SetShaderParameter("cor_bloco", bloco);
        material.SetShaderParameter("cor_junta", junta);
        material.SetShaderParameter("tamanho", tamanho);
        material.SetShaderParameter("junta", larguraJunta);
        material.SetShaderParameter("desencontro", desencontro);
        material.SetShaderParameter("variacao", variacao);
        material.SetShaderParameter("aspereza", aspereza);
        return material;
    }

    static Node3D Grupo(Node3D pai, string nome, Vector3 posicao, float giroY = 0)
    {
        var grupo = new Node3D { Name = nome, Position = posicao, RotationDegrees = new Vector3(0, giroY, 0) };
        pai.AddChild(grupo);
        return grupo;
    }

    /// <summary>Corpo estático com uma caixa de colisão; os objetos interativos são achados pelo raio do jogador por aqui.</summary>
    StaticBody3D Corpo(string nome, Vector3 posicao, Vector3 tamanhoColisao, Vector3? centroColisao = null)
    {
        var corpo = new StaticBody3D { Name = nome, Position = posicao };
        _raiz.AddChild(corpo);
        corpo.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = tamanhoColisao }, Position = centroColisao ?? Vector3.Zero });
        return corpo;
    }

    static void Colisao(Node3D grupo, Vector3 tamanho, Vector3 centro)
    {
        var corpo = new StaticBody3D();
        grupo.AddChild(corpo);
        corpo.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = tamanho }, Position = centro });
    }

    static void Solido(Node3D pai, string nome, Vector3 tamanho, Vector3 posicao, Material material)
    {
        var corpo = new StaticBody3D { Name = nome, Position = posicao };
        pai.AddChild(corpo);
        corpo.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = tamanho } });
        corpo.AddChild(new MeshInstance3D { Mesh = new BoxMesh { Size = tamanho }, MaterialOverride = material });
    }

    static MeshInstance3D Caixa(Node3D pai, Vector3 tamanho, Vector3 posicao, Material material, Vector3? rotacao = null, Mesh? malha = null)
    {
        var instancia = new MeshInstance3D
        {
            Mesh = malha ?? new BoxMesh { Size = tamanho },
            MaterialOverride = material,
            Position = posicao,
            RotationDegrees = rotacao ?? Vector3.Zero,
        };
        pai.AddChild(instancia);
        return instancia;
    }

    static MeshInstance3D Cilindro(Node3D pai, float raio, float altura, Vector3 posicao, Material material, int lados = 8, float? raioBase = null, Vector3? rotacao = null) =>
        Caixa(pai, Vector3.Zero, posicao, material, rotacao,
            new CylinderMesh { TopRadius = raio, BottomRadius = raioBase ?? raio, Height = altura, RadialSegments = lados, Rings = 1 });

    /// <summary>Cilindro fino esticado entre dois pontos (fios, cabos, varal).</summary>
    static void Cabo(Node3D pai, Vector3 de, Vector3 ate, float raio, Material material)
    {
        var eixo = ate - de;
        var y = eixo.Normalized();
        var referencia = Mathf.Abs(y.Dot(Vector3.Up)) > 0.9f ? Vector3.Right : Vector3.Up;
        var x = y.Cross(referencia).Normalized();
        var z = x.Cross(y);
        pai.AddChild(new MeshInstance3D
        {
            Mesh = new CylinderMesh { TopRadius = raio, BottomRadius = raio, Height = eixo.Length(), RadialSegments = 4, Rings = 1 },
            MaterialOverride = material,
            Transform = new Transform3D(new Basis(x, y, z), (de + ate) / 2),
        });
    }
}
