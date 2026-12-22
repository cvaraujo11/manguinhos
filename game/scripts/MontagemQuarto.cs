using System.Collections.Generic;
using Godot;

namespace Manguinhos.Jogo;

/// <summary>
/// Quarto do protagonista em Manguinhos, em low-poly com a paleta de docs/IDENTIDADE_VISUAL.md (seção 9.1):
/// parede de bloco aparente, janela com grade e vista da laje vizinha, PC de peças usadas com tampa articulada,
/// roteador na prateleira, notebook velho como servidor, luz do dia entrando pela janela. Os objetos vão sendo
/// trocados por modelos em cenas/Quarto.tscn (móveis de IA em assets/modelos/ia/moveis); o que ainda não tem modelo é montado aqui com primitivas.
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
    DirectionalLight3D _sol = null!;
    OmniLight3D _monitor = null!, _rebatida = null!, _lampada = null!;
    readonly StandardMaterial3D _vizinha = new()
    {
        AlbedoColor = Paleta.Grafite, EmissionEnabled = true, Emission = new Color("#FFBE78"),
    };
    readonly StandardMaterial3D _bulbo = new() { AlbedoColor = Colors.White, Roughness = 0.3f, EmissionEnabled = true, Emission = new Color("#FFE2B0") };

    public MontagemQuarto(Node3D raiz) => _raiz = raiz;

    /// <summary>Monta o que a cena (cenas/Quarto.tscn) ainda não traz como modelo: hoje a mesa, o monitor, o teclado, o mouse, a cama, a estante com livros e caixa e o notebook-servidor vêm da cena.</summary>
    public void Montar()
    {
        CriarLuz();
        CriarComodo();
        CriarJanela();
        CriarVista();
        CriarGabinete();
        CriarRoteador();
        CriarCadeira();
        CriarUniformeEMochila();
        CriarVentilador();
        CriarObjetosDeVida();
        CriarParedesEObjetosDeIa();
        // A luz segue o relógio do jogo; à noite, a lâmpada do teto acende (LuzDoDia).
        LuzDoDia.Ligar(_raiz, _sol, doDia: new[] { _rebatida }, daNoite: new[] { _lampada },
            aoEscurecer: noite =>
            {
                _bulbo.EmissionEnergyMultiplier = 0.05f + 2.5f * noite;
                _vizinha.EmissionEnergyMultiplier = noite * 0.65f;
                _monitor.LightEnergy = 0.12f + 0.32f * noite;
            }, janela: new LuzJanela(_raiz));
    }

    // ---------- Luz ----------

    void CriarLuz()
    {
        var ambiente = Iluminacao.Interior(0.31f);
        _raiz.AddChild(new WorldEnvironment { Name = "Ambiente", Environment = ambiente });

        // A trajetória da manhã cruza o tampo. Ao meio-dia a luz desce para o piso.
        _raiz.AddChild(_sol = new DirectionalLight3D
        {
            Name = "Sol",
            RotationDegrees = new Vector3(-45, -75, 0),
            LightColor = Paleta.SolDia,
            LightEnergy = 2.35f,
            LightAngularDistance = 0.52f,
            ShadowEnabled = true,
            ShadowBlur = 1.15f,
            ShadowBias = 0.03f,
            ShadowNormalBias = 0.8f,
            DirectionalShadowMode = DirectionalLight3D.ShadowMode.Orthogonal,
            DirectionalShadowMaxDistance = 6,
        });

        // Preenchimento local também disponível sem SSIL.
        _raiz.AddChild(_rebatida = new OmniLight3D { Name = "LuzRebatida", Position = new Vector3(-1.63f, 1.62f, -0.31f), OmniRange = 3.7f, LightEnergy = 0.68f, LightColor = new Color("#FFEBCC") });
        _raiz.AddChild(_monitor = new OmniLight3D { Name = "BrilhoMonitor", Position = new Vector3(-0.15f, 1.1f, -1.2f), OmniRange = 1.08f, LightEnergy = 0.12f, LightColor = new Color("#B6DFFF") });
        // As sombras da lâmpada entram aos poucos ao anoitecer.
        _raiz.AddChild(_lampada = new OmniLight3D { Name = "Lampada", Position = new Vector3(0, 2.3f, 0), OmniRange = 4.5f, LightEnergy = 0.86f, LightColor = new Color("#FFE1BB"), ShadowBlur = 1.8f });
    }

    /// <summary>Argumento de linha de comando que desliga o SSAO, para comparar o FPS: <c>godot --path game --print-fps -- --sem-ssao</c>.</summary>
    public const string ArgumentoSemSsao = "--sem-ssao";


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
        // Parede da frente com o vão da porta de 0,8 m (abertura de x = -1.4 a -0.6 m)
        var zFrente = MeiaProfundidade + 0.05f;
        Solido(_raiz, "ParedeFrenteEsquerda", new Vector3(0.7f, PeDireito, 0.1f), new Vector3(-1.75f, PeDireito / 2, zFrente), reboco);
        Solido(_raiz, "ParedeFrenteDireita", new Vector3(2.7f, PeDireito, 0.1f), new Vector3(0.75f, PeDireito / 2, zFrente), reboco);
        Solido(_raiz, "ParedeFrenteLintel", new Vector3(0.8f, PeDireito - 2.1f, 0.1f), new Vector3(-1.0f, (PeDireito + 2.1f) / 2, zFrente), reboco);
        Solido(_raiz, "ParedeDireita", new Vector3(0.1f, PeDireito, 2 * MeiaProfundidade), new Vector3(MeiaLargura + 0.05f, PeDireito / 2, 0), reboco);

        // Parede esquerda com o vão da janela: z de −0,9 a 0,3 e y de 1,0 a 2,1.
        var x = -MeiaLargura - 0.05f;
        Solido(_raiz, "ParedeEsquerdaBaixo", new Vector3(0.1f, 1.0f, 3.4f), new Vector3(x, 0.5f, 0), reboco);
        Solido(_raiz, "ParedeEsquerdaAlto", new Vector3(0.1f, 0.5f, 3.4f), new Vector3(x, 2.35f, 0), reboco);
        Solido(_raiz, "ParedeEsquerdaFundo", new Vector3(0.1f, 1.1f, 0.8f), new Vector3(x, 1.55f, -1.3f), reboco);
        Solido(_raiz, "ParedeEsquerdaFrente", new Vector3(0.1f, 1.1f, 1.4f), new Vector3(x, 1.55f, 1.0f), reboco);

        // Batente fixo da porta
        var batente = Grupo(_raiz, "BatentePorta", new Vector3(-1.0f, 0, MeiaProfundidade - 0.02f));
        Caixa(batente, new Vector3(0.06f, 2.16f, 0.05f), new Vector3(-0.43f, 1.08f, 0.005f), Cor(Paleta.Madeira));
        Caixa(batente, new Vector3(0.06f, 2.16f, 0.05f), new Vector3(0.43f, 1.08f, 0.005f), Cor(Paleta.Madeira));
        Caixa(batente, new Vector3(0.92f, 0.06f, 0.05f), new Vector3(0, 2.13f, 0.005f), Cor(Paleta.Madeira));

        // Dobradiça interativa no batente esquerdo (x = -1.4 m)
        var dobradica = Grupo(_raiz, "DobradicaPortaCasa", new Vector3(-1.4f, 0, MeiaProfundidade - 0.02f));
        var folha = new StaticBody3D { Name = "PortaCasa" };
        folha.SetMeta("interacao", "porta_casa");
        dobradica.AddChild(folha);
        folha.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = new Vector3(0.8f, 2.1f, 0.04f) }, Position = new Vector3(0.4f, 1.05f, 0) });
        Caixa(folha, new Vector3(0.8f, 2.1f, 0.04f), new Vector3(0.4f, 1.05f, 0), Cor(Paleta.MadeiraClara, 0.8f));
        Caixa(folha, new Vector3(0.1f, 0.02f, 0.03f), new Vector3(0.72f, 1.0f, -0.04f), Cor(Paleta.ChapaAco, 0.4f));
        Caixa(folha, new Vector3(0.1f, 0.02f, 0.03f), new Vector3(0.72f, 1.0f, 0.04f), Cor(Paleta.ChapaAco, 0.4f));

        // Trecho de corredor e parede em frente à porta para compor a visão através do vão aberto
        Caixa(_raiz, new Vector3(1.6f, 0.2f, 1.5f), new Vector3(-1.0f, -0.1f, MeiaProfundidade + 0.75f), Cor(new Color("#B8B3A9"), 0.72f));
        Solido(_raiz, "ParedeCorredorFrente", new Vector3(2.6f, PeDireito, 0.1f), new Vector3(-1.0f, PeDireito / 2, MeiaProfundidade + 1.45f), reboco);

        // Lâmpada no teto, apagada de dia e acesa à noite (LuzDoDia).
        Cabo(_raiz, new Vector3(0, PeDireito, 0), new Vector3(0, 2.45f, 0), 0.006f, Cor(Paleta.FioPreto));
        Cilindro(_raiz, 0.025f, 0.05f, new Vector3(0, 2.44f, 0), Cor(Paleta.PlasticoBranco));
        Caixa(_raiz, Vector3.One * 0.07f, new Vector3(0, 2.39f, 0), _bulbo, malha: new SphereMesh { Radius = 0.04f, Height = 0.08f, RadialSegments = 8, Rings = 4 })
            .CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;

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

        // Janelas do bloco do PAC. O brilho acompanha o anoitecer sem luzes adicionais.
        foreach (var y in new[] { 1.3f, 3.7f, 6.1f })
            foreach (var z in new[] { -6.5f, -8.7f, -10.9f, -13.1f })
            {
                var centro = new Vector3(-9.49f, y, z);
                var acesa = (y < 2 && z > -8) || (y > 3 && z < -8 && z > -10);
                Caixa(fora, new Vector3(.04f, 1f, 1.15f), centro, acesa ? _vizinha : janelaEscura);
                Caixa(fora, new Vector3(.16f, .07f, 1.3f), centro + new Vector3(.04f, -.5f, 0), concreto);
            }

        // Castelo Mourisco no alto da colina de Manguinhos, voltado para a janela (NAHM.md, seção 8).
        var castelo = CasteloMourisco.Criar();
        castelo.Position = new Vector3(-78, chao + 3.5f, -24);
        castelo.RotationDegrees = new Vector3(0, -18, 0);
        fora.AddChild(castelo);
    }

    // ---------- Móveis ----------

    StaticBody3D CriarGabinete()
    {
        // Gabinete bege antigo com tampa lateral articulada e baia frontal removível.
        var gabinete = Corpo("Gabinete", new Vector3(0.62f, AlturaMesa + 0.21f, -1.38f), new Vector3(0.2f, 0.42f, 0.42f));
        var aco = new StandardMaterial3D { AlbedoColor = Paleta.ChapaAco, Roughness = .43f, Metallic = .36f };
        var bege = Cor(Paleta.BegePc, 0.56f);
        var escuro = Cor(Paleta.Grafite, 0.7f);
        Caixa(gabinete, new Vector3(0.01f, 0.42f, 0.42f), new Vector3(0.095f, 0, 0), aco);
        Caixa(gabinete, new Vector3(0.2f, 0.01f, 0.42f), new Vector3(0, 0.205f, 0), aco);
        Caixa(gabinete, new Vector3(0.2f, 0.01f, 0.42f), new Vector3(0, -0.205f, 0), aco);
        Caixa(gabinete, new Vector3(0.2f, 0.42f, 0.01f), new Vector3(0, 0, -0.205f), escuro);
        Caixa(gabinete, new Vector3(0.2f, 0.42f, 0.014f), new Vector3(0, 0, 0.205f), bege);
        var botao = Alvo(gabinete, "Botao", "energia_pc", new(0,.02f,.223f), new(.067f,.055f,.026f));
        Caixa(botao, new(.052f,.042f,.018f), Vector3.Zero, escuro);
        Caixa(botao, new(.005f,.017f,.003f), new(0,.006f,.011f), bege);
        Caixa(gabinete, new(.013f,.013f,.006f), new(.052f,.02f,.215f), Brilho(Paleta.Fosforo)).Name = "LedPc";
        var baia = Alvo(gabinete, "Baia", "baia", new(0,.13f,.22f), new(.16f,.058f,.023f));
        Caixa(baia, new(.147f,.045f,.014f), Vector3.Zero, escuro);
        Caixa(baia, new(.085f,.008f,.01f), new(0,.002f,.009f), Cor(Paleta.AmareloComercio));
        Caixa(baia, new(.12f,.029f,.148f), new(0,0,-.081f), aco);
        Caixa(baia, new(.094f,.002f,.092f), new(0,.015f,-.082f), Cor(Paleta.PlasticoBranco));
        for (int i = 0; i < 5; i++)
            Caixa(baia, new(.003f,.001f,.04f), new(-.03f+.006f*i,.017f,-.082f), escuro);
        var tampa = Grupo(gabinete, "Tampa", new(-.104f,.207f,0));
        var vidro = new StandardMaterial3D { Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
            AlbedoColor = new Color(.28f,.43f,.45f,.24f), Roughness = .33f };
        Caixa(tampa, new(.005f,.39f,.4f), new(0,-.205f,0), vidro);
        foreach (var lado in new[] { -1, 1 })
        {
            Caixa(tampa, new(.009f,.41f,.022f), new(0,-.205f,.195f*lado), aco);
            Caixa(tampa, new(.009f,.022f,.41f), new(0,-.205f+.194f*lado,0), aco);
        }
        Caixa(tampa, new(.016f,.024f,.11f), new(-.008f,-.377f,0), escuro);

        // Dentro: placa-mãe, cooler, memórias, placa de vídeo, fonte e cabos.
        Caixa(gabinete, new Vector3(0.004f, 0.30f, 0.30f), new Vector3(0.088f, 0.04f, -0.03f), Cor(Paleta.PlacaMae, 0.6f));
        Cilindro(gabinete, 0.045f, 0.035f, new Vector3(0.068f, 0.10f, -0.04f), escuro, lados: 8, rotacao: new Vector3(0, 0, 90));
        foreach (var z in new[] { 0.04f, 0.055f })
            Caixa(gabinete, new Vector3(0.03f, 0.13f, 0.005f), new Vector3(0.072f, 0.09f, z), Cor(Paleta.FioPreto));
        Caixa(gabinete, new Vector3(0.11f, 0.025f, 0.24f), new Vector3(0.03f, -0.04f, -0.02f), Cor(Paleta.VermelhoTijolo.Darkened(0.4f), 0.6f));
        Caixa(gabinete, new Vector3(0.15f, 0.085f, 0.14f), new Vector3(0, -0.155f, -0.125f), escuro);
        foreach (var (cor, dz) in new[] { (Paleta.AmareloComercio, 0f), (Paleta.VermelhoTijolo, 0.01f), (Paleta.FioPreto, 0.02f) })
            Cabo(gabinete, new Vector3(-0.02f, -0.11f, -0.06f + dz), new Vector3(0.07f, 0.02f, 0.09f + dz), 0.003f, Cor(cor));

        var rotor = Grupo(gabinete, "Cooler", new(.046f,.10f,-.04f));
        Cilindro(rotor,.012f,.012f,Vector3.Zero,aco,rotacao:new(0,0,90));
        for (int i = 0; i < 7; i++)
        {
            var eixo = Grupo(rotor, "Pa"+i, Vector3.Zero);
            eixo.RotationDegrees = new(360f*i/7,0,0);
            Caixa(eixo,new(.004f,.031f,.012f),new(0,.026f,0),bege,new(12,25,0));
        }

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

        // Roteador da operadora (modelo de IA): branco, duas antenas, LEDs verdes acesos na frente.
        var roteador = Corpo("Roteador", new Vector3(-1.4f, 1.46f, -1.56f), new Vector3(0.24f, 0.06f, 0.17f));
        Modelo(roteador, "quarto/roteador_domestico", new Vector3(0, -0.0175f, 0));
        for (var i = 0; i < 4; i++)
            Caixa(roteador, new Vector3(0.008f, 0.004f, 0.004f), new Vector3(-0.06f + 0.03f * i, 0.0f, 0.085f), Brilho(Paleta.Fosforo)).Name = $"Led{i}";
        var chave = Alvo(roteador, "Chave", "energia_rede", new(.201f,.02f,.05f), new(.07f,.078f,.065f));
        Caixa(chave, new(.065f,.074f,.062f), Vector3.Zero, Cor(Paleta.Grafite));
        Caixa(chave, new(.041f,.05f,.019f), new(0,0,.034f), Cor(Paleta.AmareloComercio)).Name = "Tecla";

        // Indicador de funcionamento do notebook-servidor, na borda frontal da base.
        Caixa(_raiz.GetNode<Node3D>("Servidor"), new Vector3(.013f, .004f, .004f),
            new Vector3(.103f, .016f, .128f), Brilho(Paleta.AzulEstacao, 2.6f)).Name = "LedPortal";

        // Cabo de energia descendo a parede até a tomada.
        var fio = Cor(Paleta.FioPreto);
        Cabo(_raiz, new Vector3(-1.32f, 1.45f, -1.64f), new Vector3(-1.2f, 1.44f, -1.69f), 0.004f, fio);
        Cabo(_raiz, new Vector3(-1.2f, 1.44f, -1.69f), new Vector3(-1.15f, 0.36f, -1.69f), 0.004f, fio);
        return roteador;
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

    void CriarUniformeEMochila()
    {
        // A cama de solteiro (parede direita) vem da cena; aqui fica o uniforme da escola dobrado em cima dela.
        Caixa(_raiz, new Vector3(0.3f, 0.03f, 0.25f), new Vector3(1.45f, 0.495f, 1.12f), Cor(Colors.White), new Vector3(0, 12, 0));
        Caixa(_raiz, new Vector3(0.3f, 0.008f, 0.05f), new Vector3(1.45f, 0.513f, 1.04f), Cor(Paleta.AzulCaixaDagua), new Vector3(0, 12, 0));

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
        var chave = Alvo(ventilador, "Chave", "ventilador", new(0,.82f,.025f), new(.095f,.14f,.082f));
        Caixa(chave, new(.061f,.12f,.06f),Vector3.Zero,branco);
        Caixa(chave, new(.038f,.054f,.018f),new(0,0,.035f),preto).Name = "Tecla";
    }

    void CriarObjetosDeVida()
    {
        var topo = AlturaMesa;
        // Na mesa: caneca e o caderno de anotações (teclado e mouse vêm da cena).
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
    }

    /// <summary>Peças geradas por IA (ferramentas/ia3d, licenças em assets/modelos/ia/quarto/LICENCAS.md). Pôsteres e bandeira têm nomes fictícios (ferramentas/ia3d/nomes_ficticios.json).</summary>
    void CriarParedesEObjetosDeIa()
    {
        // Parede: os glb têm a frente em +Z e a origem no centro da base.
        Modelo(_raiz, "quarto/mapa_estado_rj", new Vector3(-0.2f, 1.45f, -MeiaProfundidade + 0.014f));
        Modelo(_raiz, "quarto/poster_banda_reggae", new Vector3(MeiaLargura - 0.005f, 1.3f, 0.2f), -90);
        Modelo(_raiz, "quarto/poster_banda_punk", new Vector3(MeiaLargura - 0.005f, 1.3f, 0.8f), -90);
        Modelo(_raiz, "quarto/bandeira_clube", new Vector3(0.65f, 1.3f, MeiaProfundidade - 0.023f), 180);
        Modelo(_raiz, "quarto/quadro_modernista", new Vector3(-MeiaLargura + 0.014f, 1.3f, 1.0f), 90);

        // Objetos: luminária na mesa, jiboia no peitoril da janela, chinelos ao lado da cama, apostilas no chão.
        Modelo(_raiz, "quarto/luminaria_articulada", new Vector3(-0.5f, AlturaMesa, -1.5f), 25);
        Modelo(_raiz, "quarto/jiboia_vaso", new Vector3(-1.88f, 1.04f, 0.05f), 0, 0.65f);
        Modelo(_raiz, "quarto/chinelo_dedo", new Vector3(0.9f, 0, 0.35f), -70);
        Modelo(_raiz, "quarto/pilha_apostilas", new Vector3(-0.95f, 0, -1.45f), 12);
    }

    // ---------- Primitivas ----------

    static void Modelo(Node3D pai, string nome, Vector3 posicao, float giroY = 0, float escala = 1)
    {
        var modelo = GD.Load<PackedScene>($"res://assets/modelos/ia/{nome}.glb").Instantiate<Node3D>();
        modelo.Position = posicao;
        modelo.RotationDegrees = new Vector3(0, giroY, 0);
        modelo.Scale = Vector3.One * escala;
        pai.AddChild(modelo);
    }

    StandardMaterial3D Cor(Color cor, float aspereza = 0.9f)
    {
        if (!_materiais.TryGetValue((cor, aspereza), out var material))
            _materiais[(cor, aspereza)] = material = new StandardMaterial3D { AlbedoColor = cor, Roughness = aspereza };
        return material;
    }

    static StandardMaterial3D Brilho(Color cor, float energia = 3.1f) =>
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

    static StaticBody3D Alvo(Node3D pai, string nome, string acao, Vector3 posicao, Vector3 tamanho)
    {
        var alvo = new StaticBody3D { Name = nome, Position = posicao };
        alvo.SetMeta("interacao", acao);
        alvo.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = tamanho } });
        pai.AddChild(alvo);
        return alvo;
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
