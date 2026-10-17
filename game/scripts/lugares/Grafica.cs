using Godot;

namespace Manguinhos.Jogo;

/// <summary>
/// PROVISÓRIA: a gráfica do bairro, em Manguinhos, como sala simples para o Mapa ter aonde levar no M2a.
/// Balcão com o PC do atendimento, a multifuncional e a prateleira de papel. A cena de verdade, com a densidade do IT
/// e os chamados presenciais, é do M2b (roadmap.md, seção 2); esta deve ser substituída, não acabada.
/// Rode sozinha com <c>godot --path game res://cenas/Grafica.tscn</c>.
/// Medidas em metros. O interior vai de x −2,5 a 2,5, z −2,25 a 2,25 e y 0 a 3; a porta de enrolar dá para a rua em z 2,25.
/// </summary>
public partial class Grafica : Node3D
{
    const float MeiaLargura = 2.5f, MeiaProfundidade = 2.25f, PeDireito = 3.0f;
    const float VaoInicio = -1.9f, VaoFim = 1.3f, VaoAlto = 2.6f;
    const string Ia = "res://assets/modelos/ia/";
    const string Moveis = Ia + "moveis/";
    const string Sede = Ia + "sede/";
    const string Carioca = "res://assets/modelos/carioca/";
    const uint CamadaFora = 2;

    MontadorSala _m = null!;

    public override void _Ready()
    {
        Entradas.Registrar();
        SetMeta("provisoria", true);
        _m = new MontadorSala(this);
        CriarLuz();
        CriarSala();
        CriarRua();
        CriarBalcao();
        CriarFundo();
        // Na calçada, entrando pela porta de enrolar.
        _m.CriarJogador(new Vector3(-0.3f, 0, 2.9f), 0);
    }

    void CriarLuz()
    {
        // O sol vem por trás da gráfica e bate nas casas do outro lado da rua; dentro, duas calhas e a claridade da porta.
        var sol = _m.Ambiente(new Vector3(-62, 170, 0), sombraMaxima: 30);
        sol.LightCullMask = CamadaFora;
        _m.Calha(new Vector3(-0.6f, PeDireito, -0.6f), energia: 0.8f);
        _m.Calha(new Vector3(1.2f, PeDireito, -0.6f), energia: 0.8f);
        AddChild(new OmniLight3D { Name = "Claridade", Position = new Vector3(-0.3f, 2.0f, 1.6f), OmniRange = 3.5f, LightEnergy = 0.6f, LightColor = Paleta.SolDia });
    }

    void CriarSala()
    {
        // Piso cerâmico, paredes de reboco pintado e a porta de enrolar recolhida no alto do vão.
        _m.Bloco(new Vector3(-MeiaLargura - 0.15f, -0.1f, -MeiaProfundidade - 0.15f), new Vector3(MeiaLargura + 0.15f, 0, MeiaProfundidade + 0.15f), MontadorSala.Cor("#B7A48C", 0.6f));
        _m.Bloco(new Vector3(-MeiaLargura - 0.15f, PeDireito, -MeiaProfundidade - 0.15f), new Vector3(MeiaLargura + 0.15f, PeDireito + 0.08f, MeiaProfundidade + 0.15f), MontadorSala.Cor("#EEEDE6"), comColisao: false);
        var tinta = MontadorSala.Cor("#F0E2B8");
        _m.Bloco(new Vector3(-MeiaLargura - 0.15f, 0, -MeiaProfundidade - 0.15f), new Vector3(MeiaLargura + 0.15f, PeDireito, -MeiaProfundidade), tinta);
        _m.Bloco(new Vector3(-MeiaLargura - 0.15f, 0, -MeiaProfundidade), new Vector3(-MeiaLargura, PeDireito, MeiaProfundidade), tinta);
        _m.Bloco(new Vector3(MeiaLargura, 0, -MeiaProfundidade), new Vector3(MeiaLargura + 0.15f, PeDireito, MeiaProfundidade), tinta);
        float z0 = MeiaProfundidade, z1 = MeiaProfundidade + 0.15f;
        _m.Bloco(new Vector3(-MeiaLargura - 0.15f, 0, z0), new Vector3(VaoInicio, PeDireito, z1), tinta);
        _m.Bloco(new Vector3(VaoFim, 0, z0), new Vector3(MeiaLargura + 0.15f, PeDireito, z1), tinta);
        _m.Bloco(new Vector3(VaoInicio, VaoAlto, z0), new Vector3(VaoFim, PeDireito, z1), tinta);
        _m.Caixa(new Vector3(VaoFim - VaoInicio, 0.3f, 0.3f), new Vector3((VaoInicio + VaoFim) / 2, VaoAlto - 0.15f, z0 - 0.15f), MontadorSala.Cor("#9A9A96", 0.5f), comColisao: false);
        _m.Caixa(new Vector3(2 * MeiaLargura, 0.1f, 0.01f), new Vector3(0, 0.05f, -MeiaProfundidade + 0.005f), MontadorSala.Cor("#6B5A48"), comColisao: false);

        _m.Texto("CENA PROVISÓRIA\na gráfica de verdade chega no M2b", new Vector3(-MeiaLargura + 0.01f, 2.45f, -0.6f), 90, 16, "#FFFFFF", fundo: "#C23B33", largura: 0.5f);
    }

    void CriarRua()
    {
        // Calçada, rua e as casas do outro lado, numa malha só; caixa d'água azul em cima de cada uma.
        var fora = new MalhaColorida();
        fora.Caixa(new Vector3(0, -0.05f, 3.4f), new Vector3(40, 0.1f, 2f), new Color("#BDB6A8"));
        fora.Caixa(new Vector3(0, -0.2f, 7.4f), new Vector3(40, 0.1f, 6f), new Color("#6E6E6C"));
        fora.Caixa(new Vector3(0, -0.05f, 11.4f), new Vector3(40, 0.1f, 2f), new Color("#BDB6A8"));
        // Fachada da própria gráfica para quem olha da calçada.
        fora.Caixa(new Vector3(0, PeDireito + 0.4f, MeiaProfundidade + 0.2f), new Vector3(2 * MeiaLargura + 0.3f, 0.8f, 0.1f), Paleta.AmareloComercio);
        string[] cores = { "#D9CBB0", "#B5653F", "#9BC49A", "#E8C35A", "#7FB3C8", "#D98C8C", "#B5653F", "#E8D9B8" };
        var x = -16f;
        for (var i = 0; x < 16; i++)
        {
            var largura = 4f + i * 37 % 5 * 0.5f;
            var andares = 1 + i % 3;
            var alto = andares * 2.9f;
            var cor = new Color(cores[i % cores.Length]);
            var centro = x + largura / 2;
            fora.Caixa(new Vector3(centro, alto / 2, 16.5f), new Vector3(largura - 0.05f, alto, 9), cor);
            fora.Caixa(new Vector3(centro - largura * 0.2f, 1.1f, 11.97f), new Vector3(1.4f, 2.2f, 0.06f), Paleta.VerdePortao);
            for (var a = 0; a < andares; a++)
                fora.Caixa(new Vector3(centro + largura * 0.2f, 1.5f + a * 2.9f, 11.97f), new Vector3(1.1f, 1.0f, 0.06f), new Color("#2A2522"));
            fora.Caixa(new Vector3(centro + largura * 0.25f, alto + 0.5f, 15.5f), new Vector3(1.0f, 1.0f, 1.0f), Paleta.AzulCaixaDagua);
            x += largura;
        }
        // Chão firme na calçada da gráfica; a rua fica fora do alcance (meio-fio invisível).
        var chao = new StaticBody3D { Position = new Vector3(0, -0.05f, 3.4f) };
        chao.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = new Vector3(40, 0.1f, 2f) } });
        chao.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = new Vector3(40, 3f, 0.1f) }, Position = new Vector3(0, 1.5f, 1.0f) });
        AddChild(chao);
        var malha = fora.Criar();
        malha.Name = "Rua";
        malha.Layers = CamadaFora;
        AddChild(malha);
        AddChild(new Label3D
        {
            Text = "GRÁFICA",
            FontSize = 64,
            PixelSize = 0.006f,
            Modulate = new Color("#2A2A2C"),
            OutlineSize = 0,
            Position = new Vector3(0, PeDireito + 0.4f, MeiaProfundidade + 0.26f),
            Font = Paleta.AdwaitaSansNegrito,
            DoubleSided = false,
        });
    }

    void CriarBalcao()
    {
        // Balcão de MDF com tampo de granito, o PC do atendimento e o gabinete bege no chão, atrás.
        var madeira = MontadorSala.Cor("#8B6440");
        _m.Caixa(new Vector3(2.4f, 1.0f, 0.55f), new Vector3(-0.4f, 0.5f, 0.6f), madeira);
        _m.Caixa(new Vector3(2.5f, 0.04f, 0.65f), new Vector3(-0.4f, 1.02f, 0.6f), MontadorSala.Cor("#3B3B3D", 0.3f), comColisao: false);
        const float tampo = 1.04f;
        _m.Colocar(Moveis + "monitor_lcd.glb", new Vector3(0.3f, tampo, 0.5f), 200, comColisao: false);
        _m.Colocar(Moveis + "teclado.glb", new Vector3(0.25f, tampo, 0.75f), 180, comColisao: false);
        _m.Colocar(Moveis + "mouse.glb", new Vector3(-0.05f, tampo, 0.75f), 180, comColisao: false);
        _m.Colocar(Ia + "gabinete_bege.glb", new Vector3(0.5f, 0, 0.1f), 180, comColisao: false);
        _m.Papel(new Vector3(-0.9f, tampo + 0.002f, 0.65f), 10);
        _m.Papel(new Vector3(-0.85f, tampo + 0.004f, 0.62f), 25);
        _m.Colocar(Carioca + "caneca_branca.glb", new Vector3(-0.3f, tampo, 0.45f), 40, comColisao: false);
        _m.Texto("Cópia P&B ........ R$ 0,30\nImpressão cor .... R$ 2,00\nPlastificação .... R$ 5,00\nEncadernação ... R$ 8,00",
            new Vector3(-1.2f, 0.7f, 0.88f), 0, 14, "#2A2A2C", fundo: "#FFFFFF", largura: 0.4f);
        _m.Colocar(Sede + "cadeira_giratoria.glb", new Vector3(0.25f, 0, -0.05f), 170);
    }

    void CriarFundo()
    {
        // Multifuncional em cima do móvel baixo, feita de caixas até o M2b: corpo, scanner, bandejas e painel.
        var movel = _m.Colocar(Moveis + "estante_baixa.glb", new Vector3(1.4f, 0, -1.95f), 0);
        var y = MontadorSala.Topo(movel);
        var cinza = MontadorSala.Cor("#C9C9C4", 0.5f);
        _m.Caixa(new Vector3(0.55f, 0.42f, 0.48f), new Vector3(1.4f, y + 0.21f, -1.95f), cinza);
        _m.Caixa(new Vector3(0.55f, 0.08f, 0.48f), new Vector3(1.4f, y + 0.46f, -1.95f), MontadorSala.Cor("#4A4A4C", 0.4f), comColisao: false);
        _m.Caixa(new Vector3(0.4f, 0.02f, 0.2f), new Vector3(1.4f, y + 0.16f, -1.65f), MontadorSala.Cor("#9A9A96"), comColisao: false);
        _m.Caixa(new Vector3(0.12f, 0.06f, 0.08f), new Vector3(1.6f, y + 0.4f, -1.69f), MontadorSala.Cor("#2A2A2C", 0.3f), comColisao: false);
        _m.Caixa(new Vector3(0.012f, 0.012f, 0.004f), new Vector3(1.56f, y + 0.41f, -1.649f), MontadorSala.Brilho("#59D97A", 3f), comColisao: false);
        _m.Papel(new Vector3(1.4f, y + 0.172f, -1.6f), 0);

        // Prateleira de aço com resmas de papel coloridas e caixas de toner.
        _m.Colocar(Sede + "estante_aco.glb", new Vector3(-1.4f, 0, -1.95f), 0);
        string[] resmas = { "#F7F7F2", "#F7F7F2", "#FFE07A", "#9FD3F0", "#FFB3C7", "#A8E6A1" };
        foreach (var (prateleira, i0) in new[] { (0.422f, 0), (0.752f, 2), (1.082f, 4) })
            for (var i = 0; i < 4; i++)
                _m.Caixa(new Vector3(0.21f, 0.06f, 0.3f), new Vector3(-1.75f + i * 0.23f, prateleira + 0.03f, -1.95f), MontadorSala.Cor(resmas[(i0 + i) % resmas.Length]), comColisao: false);
        _m.Colocar(Moveis + "caixa_papelao.glb", new Vector3(-0.4f, 0, -1.95f), 5, 1.2f);

        _m.Texto("CÓPIAS · IMPRESSÃO · PLASTIFICAÇÃO\nENCADERNAÇÃO · CURRÍCULO", new Vector3(-0.2f, 2.35f, -MeiaProfundidade + 0.01f), 0, 26, "#FFFFFF", fundo: "#1E3A8A", largura: 1.4f);
        _m.Texto("Aceitamos Pix", new Vector3(MeiaLargura - 0.01f, 1.6f, 0.2f), -90, 20, "#2A2A2C", fundo: "#A8E6A1", largura: 0.3f);
        _m.Colocar(Carioca + "filtro_linha.glb", new Vector3(0.9f, 0, -2.0f), 0, comColisao: false);
    }
}
