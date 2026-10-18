using Godot;
using System;
using System.Collections.Generic;
using System.Linq;

namespace Manguinhos.Jogo.Poc;

/// <summary>
/// Prova de interior: o conjunto ampliado da Guanabara Jr., empresa júnior de computação da Universidade Federal da Guanabara,
/// na Urca (Salas 204 e 206, ~72 m² úteis). Integra:
/// 1. NOC e Desenvolvimento (Sala 204, noroeste)
/// 2. Lab de Redes da Fundação Manguinhos (Sala 206, nordeste)
/// 3. Hall de Integração UFGB (Sala 204, sudoeste)
/// 4. Sala de Reunião da Diretoria (Sala 206, sudeste)
/// Pelas amplas janelas da fachada norte, a vista da Enseada de Botafogo, Morro da Urca e Pão de Açúcar.
/// Rode com: <c>godot-mono --path game res://cenas/poc/SalaGuanabaraJr.tscn</c>.
/// </summary>
public partial class SalaGuanabaraJr : Node3D
{
    const float MeiaLargura = 6.0f, MeiaProfundidade = 3.2f, PeDireito = 2.8f;
    const float DivisoriaZ = 0.8f; // Z da divisória horizontal entre fundos e frente
    const string Carioca = "res://assets/modelos/carioca/";
    const string Ia = "res://assets/modelos/ia/";
    const string Sede = Ia + "sede/";
    const string Moveis = Ia + "moveis/";
    const string Lab = Ia + "laboratorio/";
    const float Pixel = 0.0017f;

    public override void _Ready()
    {
        Entradas.Registrar();
        CriarLuzECeu();
        CriarSala();
        CriarJanelasEVista();
        CriarNocEDev();
        CriarLabRedes();
        CriarReuniaoDiretoria();
        CriarHallUFGB();

        var hud = new CanvasLayer();
        AddChild(hud);
        var aviso = new Label();
        hud.AddChild(aviso);
        var mira = new Label { Text = "·" };
        mira.SetAnchorsPreset(Control.LayoutPreset.Center);
        mira.AddThemeFontSizeOverride("font_size", 28);
        hud.AddChild(mira);

        // Jogador inicia no Hall UFGB em frente à entrada principal da Sala 204
        var jogador = new Jogador { Name = "Jogador", Position = new Vector3(-3.0f, 0.05f, 2.7f), RotationDegrees = new Vector3(0, 0, 0) };
        jogador.Configurar(aviso);
        AddChild(jogador);
    }

    // ---------- Luz e Ambiente ----------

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
            DirectionalShadowMaxDistance = 24,
        });

        // Calhas de luz fluorescente distribuídas pelos 4 setores
        var luminarias = new[]
        {
            new Vector3(-4.4f, PeDireito, -1.2f),
            new Vector3(-1.8f, PeDireito, -1.2f),
            new Vector3(1.8f, PeDireito, -1.2f),
            new Vector3(4.4f, PeDireito, -1.2f),
            new Vector3(-3.0f, PeDireito, 2.0f),
            new Vector3(3.0f, PeDireito, 2.0f),
        };
        foreach (var p in luminarias)
        {
            Caixa(new Vector3(0.3f, 0.04f, 1.25f), new Vector3(p.X, p.Y - 0.03f, p.Z), Cor("#D9D9D4"), comColisao: false);
            Caixa(new Vector3(0.22f, 0.01f, 1.15f), new Vector3(p.X, p.Y - 0.055f, p.Z), Brilho("#FFFDF5", 2.5f), comColisao: false);
            AddChild(new OmniLight3D { Position = new Vector3(p.X, p.Y - 0.3f, p.Z), OmniRange = 5.2f, LightEnergy = 1.1f, LightColor = new Color("#FFF8EC") });
        }
    }

    // ---------- Estrutura, Alvenaria e Portas ----------

    void CriarSala()
    {
        // Piso de granilite claro (12m x 6.4m)
        Caixa(new Vector3(2 * MeiaLargura + 0.2f, 0.1f, 2 * MeiaProfundidade + 0.2f), new Vector3(0, -0.05f, 0), Cor("#B9B6AE", 0.5f));
        var junta = Cor("#8E8B84", 0.6f);
        for (var x = -MeiaLargura + 0.4f; x < MeiaLargura; x += 0.4f)
            Caixa(new Vector3(0.008f, 0.002f, 2 * MeiaProfundidade), new Vector3(x, 0.001f, 0), junta, comColisao: false);
        for (var z = -MeiaProfundidade + 0.4f; z < MeiaProfundidade; z += 0.4f)
            Caixa(new Vector3(2 * MeiaLargura, 0.002f, 0.008f), new Vector3(0, 0.001f, z), junta, comColisao: false);

        // Teto de forro rebaixado
        Caixa(new Vector3(2 * MeiaLargura, 0.05f, 2 * MeiaProfundidade), new Vector3(0, PeDireito + 0.025f, 0), Cor("#EEEDE6"), comColisao: false);

        var barrado = Cor("#7FA38A", 0.4f);
        var tinta = Cor("#ECE6D6");

        // Parede frontal (Sul, voltada para o corredor do campus): duas portas de acesso (Sala 204 e Sala 206)
        // Com rotY = 180, x local invertido: x global -3.0 fica em +3.0 local; x global +3.0 fica em -3.0 local.
        Parede(new Vector3(0, 0, MeiaProfundidade), 2 * MeiaLargura, 180, barrado, tinta, 3.0f, -3.0f);

        // Paredes laterais externas (Oeste e Leste)
        Parede(new Vector3(-MeiaLargura, 0, 0), 2 * MeiaProfundidade, 90, barrado, tinta);
        Parede(new Vector3(MeiaLargura, 0, 0), 2 * MeiaProfundidade, -90, barrado, tinta);

        // Parede divisória central entre Sala 204 e Sala 206 (X = 0):
        // Vão de passagem NOC <-> Lab (z = -1.2, x local = 1.2) e Hall <-> Reunião (z = +2.0, x local = -2.0)
        Parede(new Vector3(0, 0, 0), 2 * MeiaProfundidade, 90, barrado, tinta, 1.2f, -2.0f);

        // Parede divisória horizontal entre fundos (NOC/Lab) e frente (Hall/Reunião) em Z = DivisoriaZ:
        // Vão de passagem Hall <-> NOC (x = -3.0) e Reunião <-> Lab (x = +3.0)
        Parede(new Vector3(0, 0, DivisoriaZ), 2 * MeiaLargura, 0, barrado, tinta, -3.0f, 3.0f);

        // Portas de madeira entreabertas e placas indicativas
        CriarPorta(-3.0f, MeiaProfundidade, 180, 30, "Sala 204\nGuanabara Jr.", "UFGB · Instituto de Computação");
        CriarPorta(3.0f, MeiaProfundidade, 180, -30, "Sala 206\nLab Fundação Manguinhos\nDiretoria", "Fundação Manguinhos · Cooperação");
        CriarPorta(-3.0f, DivisoriaZ, 0, 35, "NOC & Desenvolvimento\nPostos 01 a 04", null);
        CriarPorta(3.0f, DivisoriaZ, 0, -35, "Lab de Redes\nFundação Manguinhos", null);
        CriarPortaCentral(0, -1.2f, 35, "Passagem Técnica\nNOC ↔ Lab Redes");
        CriarPortaCentral(0, 2.0f, -35, "Sala de Reunião\nDiretoria Guanabara Jr.");

        // Rodapés escuros nos perímetros das 4 salas
        var rodapeCor = Cor("#3F4A43");
        Caixa(new Vector3(2 * MeiaLargura, 0.1f, 0.01f), new Vector3(0, 0.05f, -MeiaProfundidade + 0.065f), rodapeCor, comColisao: false);
        Caixa(new Vector3(2 * MeiaLargura, 0.1f, 0.01f), new Vector3(0, 0.05f, MeiaProfundidade - 0.065f), rodapeCor, comColisao: false);
        Caixa(new Vector3(0.01f, 0.1f, 2 * MeiaProfundidade), new Vector3(-MeiaLargura + 0.065f, 0.05f, 0), rodapeCor, comColisao: false);
        Caixa(new Vector3(0.01f, 0.1f, 2 * MeiaProfundidade), new Vector3(MeiaLargura - 0.065f, 0.05f, 0), rodapeCor, comColisao: false);
        Caixa(new Vector3(0.01f, 0.1f, 2 * MeiaProfundidade), new Vector3(0.065f, 0.05f, 0), rodapeCor, comColisao: false);
        Caixa(new Vector3(2 * MeiaLargura, 0.1f, 0.01f), new Vector3(0, 0.05f, DivisoriaZ - 0.065f), rodapeCor, comColisao: false);
    }

    void CriarPorta(float x, float z, float rotParede, float anguloGiro, string textoPlaca, string? subtitulo)
    {
        var porta = Caixa(new Vector3(0.84f, 2.1f, 0.04f), Vector3.Zero, Cor("#8B6440"));
        var rad = Mathf.DegToRad(anguloGiro);
        porta.Position = new Vector3(x - 0.42f * Mathf.Cos(rad), 1.05f, z - 0.42f * Mathf.Sin(rad));
        porta.RotationDegrees = new Vector3(0, anguloGiro, 0);

        var posPlaca = new Vector3(x, 2.2f, z - 0.065f);
        Texto(textoPlaca, posPlaca, rotParede, 20, "#2A2A2C", fundo: "#F2C230", largura: 0.38f);
    }

    void CriarPortaCentral(float x, float z, float anguloGiro, string textoPlaca)
    {
        var porta = Caixa(new Vector3(0.04f, 2.1f, 0.84f), Vector3.Zero, Cor("#8B6440"));
        var rad = Mathf.DegToRad(anguloGiro);
        porta.Position = new Vector3(x - 0.42f * Mathf.Sin(rad), 1.05f, z - 0.42f * Mathf.Cos(rad));
        porta.RotationDegrees = new Vector3(0, anguloGiro, 0);

        Texto(textoPlaca, new Vector3(x + 0.065f, 2.2f, z), 90, 16, "#2A2A2C", fundo: "#E2EEF1", largura: 0.36f);
    }

    void Parede(Vector3 centro, float largura, float rotY, Material barrado, Material tinta, params float[] vaosPorta)
    {
        var grupo = new Node3D { Position = centro, RotationDegrees = new Vector3(0, rotY, 0) };
        AddChild(grupo);
        void Trecho(float x0, float x1, float y0, float y1, Material m)
        {
            if (x1 <= x0) return;
            var corpo = new StaticBody3D { Position = new Vector3((x0 + x1) / 2, (y0 + y1) / 2, 0) };
            var tam = new Vector3(x1 - x0, y1 - y0, 0.12f);
            corpo.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = tam } });
            corpo.AddChild(new MeshInstance3D { Mesh = new BoxMesh { Size = tam }, MaterialOverride = m });
            grupo.AddChild(corpo);
        }

        var meia = largura / 2;
        var vaos = (vaosPorta ?? Array.Empty<float>()).OrderBy(v => v).ToList();
        var intervalos = new List<(float a, float b)>();
        float atual = -meia;
        foreach (var v in vaos)
        {
            float p0 = v - 0.45f;
            float p1 = v + 0.45f;
            if (p0 > atual)
                intervalos.Add((atual, p0));
            atual = Mathf.Max(atual, p1);
        }
        if (atual < meia)
            intervalos.Add((atual, meia));

        foreach (var (a, b) in intervalos)
        {
            Trecho(a, b, 0, 1.2f, barrado);
            Trecho(a, b, 1.2f, PeDireito, tinta);
        }
        foreach (var v in vaos)
        {
            Trecho(v - 0.45f, v + 0.45f, 2.1f, PeDireito, tinta);
        }

        // Filete escuro separador
        Caixa(new Vector3(largura, 0.025f, 0.01f), Vector3.Zero, Cor("#4F6B57"), comColisao: false, pai: grupo).Position = new Vector3(0, 1.2f, 0.065f);
    }

    // ---------- Fachada Panorâmica e Vista Urca ----------

    void CriarJanelasEVista()
    {
        var barrado = Cor("#7FA38A", 0.4f);
        var tinta = Cor("#ECE6D6");
        float z = -MeiaProfundidade, y0 = 1.0f, y1 = 2.3f;

        void Bloco(float a, float b, float c, float d, Material m) =>
            Caixa(new Vector3(b - a, d - c, 0.12f), new Vector3((a + b) / 2, (c + d) / 2, z), m);

        // Parede norte abaixo das janelas
        Bloco(-MeiaLargura, MeiaLargura, 0, y0, barrado);

        // Paredes cegas laterais e central entre as janelas
        var segmentos = new[] { (-MeiaLargura, -4.5f), (-1.5f, 1.5f), (4.5f, MeiaLargura) };
        foreach (var (a, b) in segmentos)
        {
            Bloco(a, b, y0, 1.2f, barrado);
            Bloco(a, b, 1.2f, PeDireito, tinta);
        }
        // Vigas superiores sobre as janelas
        Bloco(-4.5f, -1.5f, y1, PeDireito, tinta);
        Bloco(1.5f, 4.5f, y1, PeDireito, tinta);

        // Duas janelas de alumínio de 3,0 m x 1,3 m
        MontarJanelaAluminio(-4.5f, -1.5f, y0, y1, z);
        MontarJanelaAluminio(1.5f, 4.5f, y0, y1, z);

        // Cenário 3D da Urca, Baía e Pão de Açúcar a 2,3 km
        var vista = VistaUrca.Criar();
        vista.Position = new Vector3(-760, -8, -2300);
        vista.RotationDegrees = new Vector3(0, 180, 0);
        AddChild(vista);

        // Vasinhos nos peitoris das duas salas
        Colocar(Sede + "cacto_pequeno.glb", new Vector3(-4.0f, y0 + 0.04f, z + 0.08f), 0, 1, comColisao: false);
        Colocar(Sede + "suculenta_copo.glb", new Vector3(-2.0f, y0 + 0.04f, z + 0.08f), 30, 1, comColisao: false);
        Colocar(Sede + "cacto_pequeno.glb", new Vector3(2.0f, y0 + 0.04f, z + 0.08f), 15, 1, comColisao: false);
        Colocar(Sede + "suculenta_copo.glb", new Vector3(4.0f, y0 + 0.04f, z + 0.08f), -20, 1, comColisao: false);
    }

    void MontarJanelaAluminio(float x0, float x1, float y0, float y1, float z)
    {
        Caixa(new Vector3(x1 - x0 + 0.1f, 0.04f, 0.22f), new Vector3((x0 + x1) / 2, y0 + 0.02f, z + 0.05f), Cor("#D8D2C4"));
        var aluminio = Cor("#B9BDC0", 0.35f);
        for (var i = 0; i <= 4; i++)
            Caixa(new Vector3(0.03f, y1 - y0, 0.05f), new Vector3(x0 + i * (x1 - x0) / 4, (y0 + y1) / 2, z), aluminio, comColisao: false);
        foreach (var y in new[] { y0, y0 + 0.45f, y0 + 0.9f, y1 })
            Caixa(new Vector3(x1 - x0, 0.03f, 0.05f), new Vector3((x0 + x1) / 2, y, z), aluminio, comColisao: false);

        var vidro = new StandardMaterial3D { AlbedoColor = new Color(0.8f, 0.9f, 0.95f, 0.18f), Transparency = BaseMaterial3D.TransparencyEnum.Alpha, Roughness = 0.05f };
        for (var i = 0; i < 4; i++)
        {
            var b = Caixa(new Vector3((x1 - x0) / 4 - 0.04f, 0.42f, 0.006f), Vector3.Zero, vidro, comColisao: false);
            b.Position = new Vector3(x0 + (i + 0.5f) * (x1 - x0) / 4, y0 + 0.9f + 0.22f, z + 0.06f);
            b.RotationDegrees = new Vector3(-25, 0, 0);
        }
    }

    // ---------- 1. NOC e Desenvolvimento (Sala 204) ----------

    void CriarNocEDev()
    {
        var gabinetes = new[] { "gabinete_bege", "gabinete_preto", "gabinete_prata", "gabinete_bege" };
        var posicoes = new[]
        {
            new Vector3(-4.4f, 0, -1.8f),
            new Vector3(-4.4f, 0, -0.65f),
            new Vector3(-2.2f, 0, -1.8f),
            new Vector3(-2.2f, 0, -0.65f),
        };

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
            Colocar(Carioca + gabinetes[i] + ".glb", new Vector3(p.X - 0.2f, 0, p.Z + 0.42f), 90, 1, comColisao: false);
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

        // Canto do café Guanabara Jr.
        var frigobar = Colocar(Sede + "frigobar.glb", new Vector3(-0.45f, 0, -2.6f), -90, 1);
        Colocar(Carioca + "garrafa_termica.glb", new Vector3(-0.45f, Topo(frigobar), -2.6f), -90, 1, comColisao: false);
        Colocar(Carioca + "bebedouro_galao.glb", new Vector3(-0.45f, 0, -2.0f), -90, 1);
        Texto("Café da Jr.: quem tomar o último\nfaz o próximo!", new Vector3(-0.1f, 1.55f, -2.6f), -90, 18, "#2A2A2C", fundo: "#FFF7C2", largura: 0.42f);
        Colocar(Ia + "espada_sao_jorge.glb", new Vector3(-0.45f, 0, -3.0f), 0, 1);

        // Infraestrutura de rede e backup do NOC
        Colocar(Carioca + "rack_parede.glb", new Vector3(-MeiaLargura + 0.07f, 1.75f, -2.5f), 90, 1, comColisao: false, naBase: false);
        Colocar(Carioca + "nobreak.glb", new Vector3(-5.8f, 0, -2.5f), 90, 1, comColisao: false);
        Texto("NOC GUANABARA JR.\nSwitch Gateway 10.20.4.1", new Vector3(-MeiaLargura + 0.07f, 1.42f, -2.5f), 90, 18, "#FFFFFF", fundo: "#C23B33", largura: 0.36f);

        var estante = Colocar(Sede + "estante_aco.glb", new Vector3(-MeiaLargura + 0.25f, 0, -1.2f), 90, 1);
        Colocar(Moveis + "livros_estante.glb", new Vector3(-MeiaLargura + 0.25f, 0.422f, -1.3f), 90, 1, comColisao: false);
        Colocar(Moveis + "livros_estante.glb", new Vector3(-MeiaLargura + 0.25f, 0.752f, -1.1f), 90, 1, comColisao: false);
        Colocar(Moveis + "caixa_papelao.glb", new Vector3(-MeiaLargura + 0.35f, 0, -0.4f), 15, 1.75f);

        // Quadro Kanban operacional na parede divisória sul (Z = DivisoriaZ)
        var paredeZ = DivisoriaZ - 0.07f;
        Caixa(new Vector3(2.2f, 1.05f, 0.03f), new Vector3(-4.4f, 1.55f, paredeZ), Cor("#F7F7F5", 0.3f), comColisao: false);
        Texto("A FAZER          FAZENDO          FEITO", new Vector3(-4.4f, 1.98f, paredeZ - 0.02f), 180, 24, "#1E3A8A", largura: 2.1f);
        var notas = new (string texto, float x, float y, string cor)[]
        {
            ("Fund. Manguinhos:\ninventário dos\nswitches prédio 3", -3.6f, 1.72f, "#FFF27A"),
            ("Backup NAS da\nsecretaria PPGI", -3.6f, 1.38f, "#FFB3C7"),
            ("Portal PPGI:\ncertificado vence\ndia 30", -4.4f, 1.72f, "#A8E6A1"),
            ("Reunião Fundação\nsexta 14h sala 206", -4.4f, 1.38f, "#FFF27A"),
            ("Wi-Fi sala 204\ne 206 ✔", -5.2f, 1.72f, "#9FD3F0"),
        };
        foreach (var (t, x, y, c) in notas)
            Texto(t, new Vector3(x, y, paredeZ - 0.02f), 180, 12, "#2A2A2C", fundo: c, largura: 0.24f);

        Texto("SEMANA ACADÊMICA\nDE COMPUTAÇÃO\nUFGB · 2027", new Vector3(-1.8f, 1.6f, paredeZ), 180, 20, "#FFFFFF", fundo: "#1E3A8A", largura: 0.45f);
        Colocar(Ia + "caixa_som_festa.glb", new Vector3(-5.4f, 0, 0.2f), 160, 1);
        Colocar(Sede + "lixeira_escritorio.glb", new Vector3(-3.5f, 0, 0.2f), 0, 1);
    }

    // ---------- 2. Lab de Redes da Fundação Manguinhos (Sala 206) ----------

    void CriarLabRedes()
    {
        // Placa institucional da parceria no laboratório
        Texto("FUNDAÇÃO MANGUINHOS\nLaboratório de Redes e Infraestrutura Distribuída\nCooperação Técnica PPGI / UFGB",
            new Vector3(3.0f, 2.35f, -MeiaProfundidade + 0.07f), 0, 18, "#FFFFFF", fundo: "#0A4E5C", largura: 1.4f);

        // Bancada 1: Posto de Homologação e Monitoramento Zabbix
        var b1 = Colocar(Lab + "bancada_laboratorio.glb", new Vector3(1.8f, 0, -1.8f), 0, 1);
        var t1 = Topo(b1);
        Colocar(Moveis + "monitor_lcd.glb", new Vector3(1.8f, t1, -1.95f), 0, 1, comColisao: false);
        Colocar(Moveis + "teclado.glb", new Vector3(1.8f, t1, -1.65f), 0, 1, comColisao: false);
        Colocar(Moveis + "mouse.glb", new Vector3(2.15f, t1, -1.65f), 0, 1, comColisao: false);
        Colocar(Carioca + "gabinete_preto.glb", new Vector3(1.1f, 0, -1.8f), 0, 1, comColisao: false);
        Colocar(Lab + "cadeira_polipropileno_azul.glb", new Vector3(1.8f, 0, -1.05f), 180, 1);
        Texto("ZABBIX · NMS\nCore Switches 10.20.6.1", new Vector3(1.8f, t1 + 0.35f, -1.94f), 0, 9, "#10B981", fundo: "#1E293B", largura: 0.3f);

        // Bancada 2: Ferramentas, Crimpagem e Medição de Hardware
        var b2 = Colocar(Lab + "bancada_laboratorio.glb", new Vector3(4.2f, 0, -1.8f), 0, 1);
        var t2 = Topo(b2);
        Colocar(Lab + "chamados/caixa_cabo_rede.glb", new Vector3(3.75f, t2, -1.8f), 10, 1, comColisao: false);
        Colocar(Lab + "chamados/kit_crimpagem.glb", new Vector3(4.2f, t2, -1.8f), 25, 1, comColisao: false);
        Colocar(Lab + "chamados/caixa_ferramentas.glb", new Vector3(4.65f, t2, -1.8f), -15, 1, comColisao: false);
        Colocar(Lab + "cadeira_polipropileno_azul.glb", new Vector3(4.2f, 0, -1.05f), 180, 1);
        Texto("BANCADA DE CABEAMENTO\nCat6 UTP / Patch Panels", new Vector3(4.2f, t2 + 0.15f, -1.94f), 0, 11, "#2A2A2C", fundo: "#FFF27A", largura: 0.35f);

        // Rack enterprise de telecomunicações da Fundação Manguinhos
        Colocar(Carioca + "rack_parede.glb", new Vector3(MeiaLargura - 0.07f, 1.75f, -2.2f), -90, 1, comColisao: false, naBase: false);
        Colocar(Carioca + "nobreak.glb", new Vector3(MeiaLargura - 0.2f, 0, -2.2f), -90, 1, comColisao: false);
        Texto("RACK TELECOM · FIOCRUZ\nVLAN 100/200 · DMZ Manguinhos", new Vector3(MeiaLargura - 0.07f, 1.4f, -2.2f), -90, 16, "#FFFFFF", fundo: "#C23B33", largura: 0.38f);

        // Estante de switches sobressalentes e manuais de rede
        Colocar(Sede + "estante_aco.glb", new Vector3(MeiaLargura - 0.25f, 0, -0.9f), -90, 1);
        Colocar(Moveis + "livros_estante.glb", new Vector3(MeiaLargura - 0.25f, 0.422f, -1.0f), -90, 1, comColisao: false);
        Colocar(Sede + "caixa_papelao_aberta.glb", new Vector3(MeiaLargura - 0.25f, 1.54f, -0.9f), -90, 1, comColisao: false);

        // Ar condicionado e extintor de incêndio para ambiente de data lab
        Colocar(Carioca + "ar_condicionado_janela.glb", new Vector3(MeiaLargura - 0.1f, 2.0f, 0.0f), -90, 1, comColisao: false, naBase: false);
        Colocar(Carioca + "extintor.glb", new Vector3(0.5f, 0.25f, -MeiaProfundidade + 0.15f), 0, 1, comColisao: false);
        Texto("EXTINTOR CO2", new Vector3(0.5f, 1.15f, -MeiaProfundidade + 0.07f), 0, 16, "#FFFFFF", fundo: "#C8262B", largura: 0.26f);

        // Quadro de topologia de rede na parede sul
        var zSul = DivisoriaZ - 0.07f;
        Caixa(new Vector3(1.8f, 1.0f, 0.03f), new Vector3(1.8f, 1.55f, zSul), Cor("#F7F7F5", 0.3f), comColisao: false);
        Texto("TOPOLOGIA DA COOPERAÇÃO\nCore Manguinhos: 10.20.6.1\nVLAN 100 - Servidores Telecentro\nVLAN 200 - Pós-Graduação PPGI",
            new Vector3(1.8f, 1.55f, zSul - 0.02f), 180, 13, "#0F172A", fundo: "#E0F2FE", largura: 1.6f);
    }

    // ---------- 3. Sala de Reunião da Diretoria (Sala 206) ----------

    void CriarReuniaoDiretoria()
    {
        // Mesa diretiva de alinhamento com 4 cadeiras fixas
        var reuniao = Colocar(Sede + "mesa_reuniao.glb", new Vector3(3.0f, 0, 2.0f), 0, 1);
        Colocar(Sede + "cadeira_fixa.glb", new Vector3(2.25f, 0, 2.0f), 90, 1);
        Colocar(Sede + "cadeira_fixa.glb", new Vector3(3.75f, 0, 2.0f), -90, 1);
        Colocar(Sede + "cadeira_fixa.glb", new Vector3(3.0f, 0, 1.45f), 180, 1);
        Colocar(Sede + "cadeira_fixa.glb", new Vector3(3.0f, 0, 2.55f), 0, 1);
        Colocar(Moveis + "notebook_servidor.glb", new Vector3(2.8f, Topo(reuniao), 2.0f), 45, 1, comColisao: false);

        // Tela de projeção / monitor grande de apresentação na parede leste
        Caixa(new Vector3(0.03f, 1.1f, 1.9f), new Vector3(MeiaLargura - 0.07f, 1.65f, 2.0f), Cor("#F8FAFC"), comColisao: false);
        Texto("GUANABARA JR. · DIRETORIA EXECUTIVA\nAlinhamento Estratégico & Gestão de Projetos\nParceria Fundação Manguinhos 2026/2027",
            new Vector3(MeiaLargura - 0.09f, 1.65f, 2.0f), -90, 16, "#1E3A8A", largura: 1.7f);

        // Armário de aço de contratos e estatuto social
        Colocar(Carioca + "armario_aco.glb", new Vector3(MeiaLargura - 0.25f, 0, 2.85f), -90, 1);
        Texto("DIRETORIA EXECUTIVA\nAtas, Estatuto & Convênios", new Vector3(MeiaLargura - 0.48f, 1.5f, 2.85f), -90, 13, "#2A2A2C", fundo: "#FFFFFF", largura: 0.26f);

        // Relógio e ar-condicionado da diretoria
        Colocar(Carioca + "relogio_parede.glb", new Vector3(3.0f, 2.45f, DivisoriaZ + 0.07f), 180, 1, comColisao: false, naBase: false);
        Colocar(Carioca + "ar_condicionado_janela.glb", new Vector3(MeiaLargura - 0.1f, 2.0f, 1.1f), -90, 1, comColisao: false, naBase: false);
        Texto("Desliguem o ar\nao sair!", new Vector3(MeiaLargura - 0.07f, 1.62f, 1.1f), -90, 16, "#1E3A8A", fundo: "#FFFFFF", largura: 0.28f);

        // Quadro de pauta semanal da diretoria
        Texto("PAUTA SEMANAL DA DIRETORIA\n1. Renovação convênio Fundação Manguinhos\n2. Edital bolsas extensão 2026.2\n3. Apresentação técnica no PPGI",
            new Vector3(1.2f, 1.6f, DivisoriaZ + 0.07f), 0, 13, "#2A2A2C", fundo: "#FEF3C7", largura: 0.65f);
    }

    // ---------- 4. Hall de Integração UFGB (Sala 204) ----------

    void CriarHallUFGB()
    {
        // Painel institucional solene na parede oeste do Hall
        Texto("UNIVERSIDADE FEDERAL DA GUANABARA\nInstituto de Computação · Campus Urca\nSede da Guanabara Jr. · Gestão 2026/2027",
            new Vector3(-MeiaLargura + 0.07f, 1.85f, 2.0f), 90, 22, "#FFFFFF", fundo: "#1E3A8A", largura: 1.5f);

        // Placa direcional das salas
        Texto("← SALA 204: NOC & Desenvolvimento\n→ SALA 206: Diretoria & Lab de Redes",
            new Vector3(-3.0f, 2.3f, DivisoriaZ + 0.07f), 0, 16, "#2A2A2C", fundo: "#E2EEF1", largura: 0.8f);

        // Cadeiras de espera e apoio a visitantes
        Colocar(Sede + "cadeira_fixa.glb", new Vector3(-5.0f, 0, 1.8f), 90, 1);
        Colocar(Sede + "cadeira_fixa.glb", new Vector3(-5.0f, 0, 2.4f), 90, 1);
        Colocar(Carioca + "bebedouro_galao.glb", new Vector3(-5.6f, 0, 2.85f), 90, 1);
        Colocar(Sede + "cabideiro.glb", new Vector3(-1.0f, 0, 2.8f), 0, 1);
        Colocar(Ia + "mochila.glb", new Vector3(-1.0f, 0.4f, 2.8f), 45, 1, comColisao: false);

        // Extintor de incêndio com demarcação oficial
        Colocar(Carioca + "extintor.glb", new Vector3(-3.8f, 0.25f, MeiaProfundidade - 0.15f), 180, 1, comColisao: false);
        Texto("EXTINTOR", new Vector3(-3.8f, 1.15f, MeiaProfundidade - 0.07f), 180, 18, "#FFFFFF", fundo: "#C8262B", largura: 0.24f);
        Caixa(new Vector3(0.36f, 0.36f, 0.01f), new Vector3(-3.8f, 0.43f, MeiaProfundidade - 0.065f), Cor("#C8262B"), comColisao: false);

        // Mural de avisos acadêmicos e do campus
        Caixa(new Vector3(1.2f, 0.8f, 0.02f), new Vector3(-1.8f, 1.55f, MeiaProfundidade - 0.07f), Cor("#B98B5B", 0.95f), comColisao: false);
        Texto("Horário de plantão\nseg-sex 9h-17h", new Vector3(-1.5f, 1.72f, MeiaProfundidade - 0.09f), 180, 12, "#2A2A2C", fundo: "#FFFFFF", largura: 0.24f);
        Texto("Wi-Fi: GUANABARA-JR\nUFGB-VISITANTE", new Vector3(-1.5f, 1.48f, MeiaProfundidade - 0.09f), 180, 12, "#2A2A2C", fundo: "#9FD3F0", largura: 0.26f);
        Texto("Bandejão hoje:\nfeijoada\nR$ 2,00", new Vector3(-2.1f, 1.72f, MeiaProfundidade - 0.09f), 180, 12, "#2A2A2C", fundo: "#FFFFFF", largura: 0.22f);
        Texto("Ônibus 107 → Central\nmetrô Botafogo", new Vector3(-2.1f, 1.48f, MeiaProfundidade - 0.09f), 180, 11, "#2A2A2C", fundo: "#FFF27A", largura: 0.22f);
    }

    // ---------- Auxiliares ----------

    static Node3D Instanciar(string caminho) => GD.Load<PackedScene>(caminho).Instantiate<Node3D>();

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

    void Papel(Vector3 posicao, float rotY) =>
        Caixa(new Vector3(0.21f, 0.002f, 0.297f), posicao, Cor("#F7F7F2", 0.9f), comColisao: false).RotationDegrees = new Vector3(0, rotY, 0);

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
