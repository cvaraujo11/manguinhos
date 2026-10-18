using Godot;

namespace Manguinhos.Jogo;

/// <summary>
/// Reconstrução em malha única (<see cref="MalhaColorida"/>, 1 draw call) da paisagem da Urca e do Pão de Açúcar vista da
/// janela da Guanabara Jr. (<c>game/scripts/poc/SalaGuanabaraJr.cs</c>), seguindo o padrão de <see cref="CasteloMourisco"/>:
/// análise de elementos e silhueta em vez de detalhe fino. Inclui o plano da Baía de Guanabara / Praia Vermelha, a mureta
/// de pedra e o calçadão da Urca com o casario baixo art déco/anos 1930 da Av. Pasteur na base, o Morro da Urca (220 m,
/// dorso arredondado arborizado, escarpa de gnaisse e estação intermediária do teleférico), a sela da Pista Cláudio Coutinho,
/// o monolito assimétrico do Pão de Açúcar (396 m, face oeste vertical, face norte inclinada, calota de mata no topo e estação
/// superior) e os dois vãos de cabos do bondinho com as cabines vermelhas.
/// </summary>
public static class VistaUrca
{
    static readonly Color MarBaia = new("#367599");
    static readonly Color MarRaso = new("#4B8EAD");
    static readonly Color Espuma = new("#D9E6EC");
    static readonly Color Areia = new("#D8C7A6");
    static readonly Color Granito = new("#7C7A75");
    static readonly Color GranitoEscuro = new("#5B5955");
    static readonly Color GranitoClaro = new("#96938C");
    static readonly Color Mata = new("#355B34");
    static readonly Color MataEscura = new("#264426");
    static readonly Color MataClara = new("#477042");
    static readonly Color Concreto = new("#CFCAC0");
    static readonly Color Telhado = new("#B86346");
    static readonly Color FachadaUrca1 = new("#EFE8D8");
    static readonly Color FachadaUrca2 = new("#E4D2B4");
    static readonly Color FachadaUrca3 = new("#D9C5B2");
    static readonly Color Cabo = new("#1E1E22");
    static readonly Color Bondinho = new("#C8322B");
    static readonly Color VidroEstacao = new("#232B32");

    /// <summary>
    /// Cria a paisagem com origem sob o Pão de Açúcar (mesmo referencial de <c>vista_urca.glb</c>, que na cena fica em
    /// <c>(-760, -8, -2300)</c> girada <c>180°</c> em Y: <c>+X</c> local vai para a esquerda da janela, <c>+Y</c> local é a altura).
    /// </summary>
    public static MeshInstance3D Criar()
    {
        var m = new MalhaColorida();

        CriarMarEPraia(m);
        CriarOrlaECasarioUrca(m);
        CriarMorroDaUrca(m);
        CriarPaoDeAcucar(m);
        CriarTeleferico(m);

        var no = m.Criar(aspereza: 0.88f);
        no.Name = "VistaUrca";
        return no;
    }

    static void CriarMarEPraia(MalhaColorida m)
    {
        // Espelho d'água da Baía de Guanabara / enseada de Botafogo e faixa costeira mais rasa perto das rochas.
        m.Caixa(new Vector3(-200, -2.5f, 400), new Vector3(6400, 3f, 6400), MarBaia);
        m.Caixa(new Vector3(-220, -0.7f, -210), new Vector3(1100, 0.8f, 360), MarRaso);
        m.Caixa(new Vector3(-220, -0.2f, -155), new Vector3(980, 0.3f, 28), Espuma);

        // Costão rochoso da Pista Cláudio Coutinho e enseada da Praia Vermelha na sela entre os dois morros.
        m.Caixa(new Vector3(-165, 6f, -110), new Vector3(260, 14f, 95), GranitoEscuro);
        m.Caixa(new Vector3(-205, 2.2f, -142), new Vector3(150, 4.4f, 42), Areia);
        m.Caixa(new Vector3(-165, 16f, -75), new Vector3(190, 18f, 80), MataEscura);
    }

    static void CriarOrlaECasarioUrca(MalhaColorida m)
    {
        // Mureta da Urca, calçadão e faixa de casario baixo (3 a 4 andares, telha cerâmica) ao pé do Morro da Urca (x de -520 a -920).
        m.Caixa(new Vector3(-720, 2.2f, -165), new Vector3(440, 4.5f, 55), GranitoEscuro);
        m.Caixa(new Vector3(-720, 5.2f, -188), new Vector3(440, 1.8f, 6), Concreto);

        var predios = new (float x, float largura, float altura, Color cor)[]
        {
            (-555f, 38f, 16f, FachadaUrca1),
            (-602f, 42f, 20f, FachadaUrca2),
            (-652f, 44f, 15f, FachadaUrca3),
            (-705f, 48f, 22f, FachadaUrca1),
            (-760f, 46f, 18f, FachadaUrca2),
            (-815f, 42f, 16f, FachadaUrca1),
            (-868f, 46f, 21f, FachadaUrca3),
        };
        foreach (var (x, l, h, cor) in predios)
        {
            m.Caixa(new Vector3(x, 4f + h / 2f, -158), new Vector3(l, h, 26f), cor);
            m.Caixa(new Vector3(x, 4f + h + 2.0f, -158), new Vector3(l + 2f, 4.0f, 28f), Telhado);
            for (var y = 8f; y < 4f + h - 2f; y += 4.2f)
                m.Caixa(new Vector3(x, y, -171.5f), new Vector3(l * 0.82f, 1.6f, 1.2f), VidroEstacao);
        }

        // Antigo Cassino da Urca / Instituto na Praia Vermelha (volume clássico rosado/creme perto da estação da base, x ~ -330).
        m.Caixa(new Vector3(-330, 11f, -150), new Vector3(68, 18f, 36f), FachadaUrca2);
        m.Caixa(new Vector3(-330, 21.5f, -150), new Vector3(72, 3.2f, 38f), Concreto);
        m.Caixa(new Vector3(-330, 24.5f, -150), new Vector3(54, 4.5f, 30f), Telhado);
    }

    static void CriarMorroDaUrca(MalhaColorida m)
    {
        // Morro da Urca (altitude real ~220 m), à direita da janela (x em torno de -430): perfil em trapézio alongado,
        // encosta voltada para a baía rasgada por paredão de gnaisse e topo coberto de Mata Atlântica.
        var g15 = new Basis(Vector3.Up, Mathf.DegToRad(15));
        var g35 = new Basis(Vector3.Up, Mathf.DegToRad(-22));

        // Saia florestal na base e corpo principal escalonado.
        var camadasMata = new (Vector3 c, Vector3 t, Color cor, Basis g)[]
        {
            (new(-455, 28, -20), new(460, 56, 260), MataEscura, Basis.Identity),
            (new(-445, 68, -10), new(410, 62, 235), Mata, g15),
            (new(-435, 112, -5), new(355, 58, 205), Mata, Basis.Identity),
            (new(-428, 152, 0), new(295, 52, 175), MataClara, g35),
            (new(-420, 184, 5), new(235, 42, 145), Mata, Basis.Identity),
            (new(-415, 206, 8), new(170, 26, 115), MataClara, g15),
        };
        foreach (var (c, t, cor, g) in camadasMata)
            m.Caixa(c, t, cor, g);

        // Escarpa de rocha nua na face norte/leste do Morro da Urca (voltada para a janela e para a sela).
        var escarpa = new Basis(Vector3.Right, Mathf.DegToRad(12)) * new Basis(Vector3.Forward, Mathf.DegToRad(-14));
        m.Caixa(new Vector3(-365, 95, -62), new Vector3(175, 135, 95), Granito, escarpa);
        m.Caixa(new Vector3(-435, 118, -72), new Vector3(145, 115, 80), GranitoEscuro, g15);
        m.Caixa(new Vector3(-325, 72, -55), new Vector3(110, 95, 85), GranitoClaro, g35);

        // Estação do Morro da Urca (220 m) no ombro leste do morro, de onde parte o segundo trecho do bondinho.
        m.Caixa(new Vector3(-355, 218, -18), new Vector3(44, 14, 28), Concreto);
        m.Caixa(new Vector3(-355, 226, -18), new Vector3(48, 3.5f, 32), Concreto.Lightened(0.1f));
        m.Caixa(new Vector3(-348, 219, -32.5f), new Vector3(32, 7f, 2f), VidroEstacao);
    }

    static void CriarPaoDeAcucar(MalhaColorida m)
    {
        // Monolito de gnaisse do Pão de Açúcar (altitude real ~396 m), à esquerda da vista (x ~ 0):
        // silhueta cônica assimétrica — parede direita (oeste, voltada para o Morro da Urca, -X) quase vertical,
        // e dorso esquerdo (leste, +X) descendo em curva mais suave até a entrada da baía.
        var g25 = new Basis(Vector3.Up, Mathf.DegToRad(25));
        var g50 = new Basis(Vector3.Up, Mathf.DegToRad(-30));

        // Colar de Mata Atlântica no embasamento costeiro (0 a 95 m).
        m.Caixa(new Vector3(15, 24, -10), new Vector3(310, 48, 230), MataEscura);
        m.Caixa(new Vector3(5, 58, -5), new Vector3(265, 46, 195), Mata, g25);
        m.Caixa(new Vector3(-10, 84, 0), new Vector3(220, 34, 165), MataClara, g50);

        // Fatias verticais do domo de granito: o centro em X desloca-se gradualmente para -X conforme sobe,
        // reproduzindo o paredão íngreme voltado para a Urca (-X) e a encosta abaulada do lado da baía (+X).
        var fatias = new (float yCentro, float altura, float xCentro, float larguraX, float profZ, Color cor)[]
        {
            (65f, 70f, 18f, 248f, 185f, GranitoEscuro),
            (115f, 62f, 12f, 228f, 172f, Granito),
            (162f, 56f, 6f, 208f, 158f, Granito),
            (206f, 52f, 0f, 188f, 144f, GranitoClaro),
            (248f, 48f, -5f, 168f, 130f, Granito),
            (286f, 44f, -9f, 146f, 116f, GranitoClaro),
            (320f, 38f, -12f, 122f, 98f, Granito),
            (350f, 32f, -14f, 96f, 80f, GranitoClaro),
            (374f, 24f, -15f, 68f, 58f, Granito),
        };
        foreach (var (yc, h, xc, lx, pz, cor) in fatias)
        {
            m.Caixa(new Vector3(xc, yc, 0), new Vector3(lx, h, pz), cor);
            // Segundo prisma girado a 35° para quebrar a quina retangular e dar seção octogonal/arredondada ao domo.
            var gOct = new Basis(Vector3.Up, Mathf.DegToRad(35));
            m.Caixa(new Vector3(xc, yc, 0), new Vector3(lx * 0.86f, h * 0.96f, pz * 0.86f), cor.Darkened(0.05f), gOct);
        }

        // Contrafortes inclinados na face leste (+X) e parede escarpada escura na face oeste (-X, paredão dos escaladores).
        var inclinaLeste = new Basis(Vector3.Back, Mathf.DegToRad(24));
        m.Caixa(new Vector3(78, 175, -8), new Vector3(68, 220, 128), Granito, inclinaLeste);
        var inclinaOeste = new Basis(Vector3.Back, Mathf.DegToRad(-8));
        m.Caixa(new Vector3(-72, 210, -18), new Vector3(44, 250, 112), GranitoEscuro, inclinaOeste);

        // Fendas verticais / diedros escuros na face norte voltada para a janela (-Z).
        m.Caixa(new Vector3(-28, 225, -68), new Vector3(14, 195, 16), GranitoEscuro);
        m.Caixa(new Vector3(24, 195, -72), new Vector3(12, 165, 14), GranitoEscuro);

        // Calota de vegetação no cume do Pão de Açúcar e estação superior do teleférico no ombro oeste (~390 m).
        m.Caixa(new Vector3(-12, 389, 2), new Vector3(54, 12, 46), Mata);
        m.Caixa(new Vector3(-8, 395, 4), new Vector3(36, 8, 32), MataClara);
        m.Caixa(new Vector3(-34, 384, -8), new Vector3(28, 11, 22), Concreto);
        m.Caixa(new Vector3(-34, 390.5f, -8), new Vector3(31, 2.5f, 24), Concreto.Lightened(0.1f));
        m.Caixa(new Vector3(-34, 385, -19.5f), new Vector3(20, 5f, 1.5f), VidroEstacao);
    }

    static void CriarTeleferico(MalhaColorida m)
    {
        // Trecho 2 (principal na vista): Estação do Morro da Urca (-355, 222, -18) → Estação do Pão de Açúcar (-42, 385, -8).
        var a2 = new Vector3(-345, 223, -18);
        var b2 = new Vector3(-44, 385, -8);
        CaboSuspenso(m, a2, b2, espessura: 1.3f);
        CaboSuspenso(m, a2 + new Vector3(0, -3.5f, -6), b2 + new Vector3(0, -3.5f, -6), espessura: 1.1f);

        // Duas cabines do bondinho cruzando o vão em sentidos opostos.
        CabineBondinho(m, a2.Lerp(b2, 0.36f) + new Vector3(0, -6f, 0));
        CabineBondinho(m, a2.Lerp(b2, 0.72f) + new Vector3(0, -9.5f, -6));

        // Trecho 1: Praia Vermelha (-285, 24, -135) → Morro da Urca (-365, 218, -22).
        var a1 = new Vector3(-285, 24, -135);
        var b1 = new Vector3(-365, 218, -22);
        CaboSuspenso(m, a1, b1, espessura: 1.1f);
        CabineBondinho(m, a1.Lerp(b1, 0.55f) + new Vector3(0, -5.5f, 0));
    }

    static void CaboSuspenso(MalhaColorida m, Vector3 a, Vector3 b, float espessura)
    {
        var delta = b - a;
        var comp = delta.Length();
        var dir = delta / comp;
        var eixoX = dir;
        var eixoZ = eixoX.Cross(Vector3.Up).Normalized();
        var eixoY = eixoZ.Cross(eixoX).Normalized();
        var g = new Basis(eixoX, eixoY, eixoZ);
        m.Caixa((a + b) * 0.5f, new Vector3(comp, espessura, espessura), Cabo, g);
    }

    static void CabineBondinho(MalhaColorida m, Vector3 centro)
    {
        // Haste de suspensão e cabine panorâmica visível na escala de 2,3 km.
        m.Caixa(centro + new Vector3(0, 4.2f, 0), new Vector3(1.2f, 5.5f, 1.2f), Cabo);
        m.Caixa(centro, new Vector3(7.5f, 5.2f, 5.0f), Bondinho);
        m.Caixa(centro + new Vector3(0, 0.4f, 0), new Vector3(7.8f, 2.4f, 5.2f), VidroEstacao);
    }
}
