using Godot;

namespace Manguinhos.Jogo;

/// <summary>
/// Reconstrução em malha única (<see cref="MalhaColorida"/>, 1 draw call) do Castelo Mourisco para o horizonte da
/// janela do quarto, guiada pelas referências de <c>NAHM.md</c> (seção 8): planta frontal com duas torres laterais de
/// tijolo terracota e janelas geminadas (bíforas) em moldura de estuque (alfiz), corpo central recuado com três
/// galerias de arcos polilobados e balaustradas, torreão central mais alto com pilastras de tijolo e ameias mouriscas,
/// tambores octogonais creme, cúpulas bulbosas de cobre oxidado verde com nervuras, escadaria frontal e palmeiras imperiais.
/// </summary>
public static class CasteloMourisco
{
    static readonly Color Terracota = Paleta.TerracotaCastelo;
    static readonly Color TerracotaEscura = Paleta.TerracotaCastelo.Darkened(0.18f);
    static readonly Color Creme = Paleta.CremeCastelo;
    static readonly Color CremeSombra = Paleta.CremeCastelo.Darkened(0.14f);
    static readonly Color PedraBase = new("#C5BEB0");
    static readonly Color PedraEscura = new("#9E9789");
    static readonly Color Cobre = Paleta.CobreOxidado;
    static readonly Color CobreNervura = Paleta.CobreOxidado.Lightened(0.16f);
    static readonly Color CobreBase = Paleta.CobreOxidado.Darkened(0.18f);
    static readonly Color FundoGaleria = new("#261C18");
    static readonly Color VidroEscuro = new("#20262B");
    static readonly Color Azulejo = new("#3B6E8C");
    static readonly Color OcreMosaico = new("#D49B3B");
    static readonly Color CopaVerde = new("#365935");
    static readonly Color CopaEscura = new("#284528");
    static readonly Color CopaClara = new("#486E43");

    /// <summary>Cria o conjunto do Castelo com a frente voltada para <c>+X</c> local (gire o nó para enquadrar da janela).</summary>
    public static MeshInstance3D Criar()
    {
        var m = new MalhaColorida();

        CriarColinaEArvores(m);
        CriarEmbasamentoEEscadaria(m);
        CriarCorpoCentralEGalerias(m);
        CriarTorreaoCentral(m);
        foreach (var sinal in new[] { -1f, 1f })
        {
            CriarTorreLateral(m, sinal * 14.2f);
            CriarTamborECupula(m, sinal * 14.2f);
            CriarPalmeiraImperial(m, new Vector3(9.2f, 0f, sinal * 10.6f));
        }

        var no = m.Criar(aspereza: 0.85f);
        no.Name = "Castelo";
        return no;
    }

    static void CriarColinaEArvores(MalhaColorida m)
    {
        // Colina arborizada de Manguinhos na base do Castelo, escondendo a transição com o chão urbano.
        m.Caixa(new Vector3(0, -1.8f, 0), new Vector3(28, 3.6f, 46), CopaEscura);
        var blocosMata = new (Vector3 pos, Vector3 tam, Color cor)[]
        {
            (new(-2, 1.2f, -21f), new(14, 5.5f, 9), CopaVerde),
            (new(3, 0.8f, -19.5f), new(10, 4.2f, 7), CopaClara),
            (new(-2, 1.4f, 21f), new(14, 5.8f, 9), CopaVerde),
            (new(3, 0.9f, 19.5f), new(10, 4.4f, 7), CopaClara),
            (new(-9, 2.2f, 0), new(8, 7.0f, 38), CopaEscura),
            (new(6.5f, 0.4f, -15.5f), new(5, 2.8f, 5), CopaVerde),
            (new(6.5f, 0.4f, 15.5f), new(5, 2.8f, 5), CopaVerde),
        };
        foreach (var (pos, tam, cor) in blocosMata)
            m.Caixa(pos, tam, cor);
    }

    static void CriarEmbasamentoEEscadaria(MalhaColorida m)
    {
        // Embasamento de cantaria cinza-creme sob todo o edifício (y de 0 a 3,6 m).
        m.Caixa(new Vector3(0, 1.8f, 0), new Vector3(11.6f, 3.6f, 21.6f), PedraBase);
        m.Caixa(new Vector3(0.4f, 3.5f, 0), new Vector3(12.2f, 0.45f, 22.2f), Creme);

        // Escadaria monumental frontal avançando em +X (x de 5,8 a 11,2).
        const int degraus = 9;
        for (var i = 0; i < degraus; i++)
        {
            var t = i / (float)degraus;
            var altura = 3.4f * (1f - t);
            var x = 6.1f + i * 0.55f;
            var larguraZ = 7.6f + i * 0.22f;
            m.Caixa(new Vector3(x, altura / 2f, 0), new Vector3(0.6f, altura, larguraZ), i % 2 == 0 ? PedraBase : PedraEscura);
        }
        // Guarda-corpos em rampa e pedestais da escadaria.
        var inclinacao = new Basis(Vector3.Back, Mathf.DegToRad(-32));
        foreach (var s in new[] { -1f, 1f })
        {
            m.Caixa(new Vector3(8.3f, 2.1f, s * 4.2f), new Vector3(5.6f, 0.75f, 0.45f), Creme, inclinacao);
            m.Caixa(new Vector3(10.9f, 0.85f, s * 4.5f), new Vector3(0.85f, 1.7f, 0.85f), Creme);
            m.Caixa(new Vector3(5.9f, 4.1f, s * 3.8f), new Vector3(0.75f, 1.1f, 0.75f), Creme);
        }
    }

    static void CriarCorpoCentralEGalerias(MalhaColorida m)
    {
        // Volume recuado das galerias (y de 3,6 a 19,2; z de -10,4 a 10,4): fundo escuro, azulejos e 3 andares de arcos.
        m.Caixa(new Vector3(-0.6f, 11.4f, 0), new Vector3(8.8f, 15.6f, 20.8f), TerracotaEscura);
        m.Caixa(new Vector3(3.9f, 11.4f, 0), new Vector3(0.4f, 15.0f, 20.4f), FundoGaleria);

        float[] pisos = { 3.6f, 8.6f, 13.6f };
        foreach (var y0 in pisos)
        {
            // Piso da varanda, friso de entablamento e barrado interno de azulejos/mosaico.
            m.Caixa(new Vector3(4.6f, y0 + 0.2f, 0), new Vector3(2.2f, 0.4f, 20.8f), Creme);
            m.Caixa(new Vector3(4.05f, y0 + 1.0f, 0), new Vector3(0.2f, 1.2f, 20.2f), Azulejo);
            m.Caixa(new Vector3(4.08f, y0 + 0.45f, 0), new Vector3(0.22f, 0.2f, 20.2f), OcreMosaico);

            // Três vãos de arcos polilobados de cada lado do torreão central (z de ±3,5 a ±10,1).
            foreach (var lado in new[] { -1f, 1f })
            {
                for (var v = 0; v < 3; v++)
                {
                    var zCentro = lado * (4.6f + v * 2.2f);
                    CriarVaoPolilobado(m, xFrente: 5.45f, yPiso: y0 + 0.4f, zCentro: zCentro, largura: 2.0f, altura: 4.4f);
                }
            }
        }

        // Cornija superior do corpo central, friso mourisco e platibanda com ameias escalonadas.
        m.Caixa(new Vector3(4.8f, 18.8f, 0), new Vector3(2.6f, 0.65f, 21.0f), Creme);
        m.Caixa(new Vector3(5.2f, 19.45f, 0), new Vector3(1.8f, 0.7f, 20.8f), Terracota);
        m.Caixa(new Vector3(5.55f, 20.0f, 0), new Vector3(1.2f, 0.45f, 21.0f), Creme);
        for (var z = -10.0f; z <= 10.0f; z += 1.0f)
        {
            if (Mathf.Abs(z) < 3.4f) continue;
            AmeiaMourisca(m, new Vector3(5.85f, 20.55f, z), 0.42f);
        }
    }

    static void CriarVaoPolilobado(MalhaColorida m, float xFrente, float yPiso, float zCentro, float largura, float altura)
    {
        var meia = largura / 2f;
        // Colunas gêmeas e guarda-corpo balaustrada na base do vão.
        foreach (var s in new[] { -1f, 1f })
            m.Caixa(new Vector3(xFrente, yPiso + altura * 0.48f, zCentro + s * (meia - 0.14f)), new Vector3(0.32f, altura * 0.96f, 0.28f), Creme);

        // Balaustrada vazada (peitoril + balaústres verticais).
        m.Caixa(new Vector3(xFrente, yPiso + 0.95f, zCentro), new Vector3(0.30f, 0.16f, largura - 0.2f), Creme);
        m.Caixa(new Vector3(xFrente, yPiso + 0.12f, zCentro), new Vector3(0.30f, 0.24f, largura - 0.2f), CremeSombra);
        for (var b = -2; b <= 2; b++)
            m.Caixa(new Vector3(xFrente, yPiso + 0.52f, zCentro + b * 0.32f), new Vector3(0.18f, 0.68f, 0.14f), CremeSombra);

        // Arco polilobado: verga creme com intradorso recortado em degraus/lóbulos mouriscos.
        m.Caixa(new Vector3(xFrente, yPiso + altura - 0.28f, zCentro), new Vector3(0.34f, 0.56f, largura), Creme);
        m.Caixa(new Vector3(xFrente + 0.03f, yPiso + altura - 0.12f, zCentro), new Vector3(0.38f, 0.16f, largura - 0.1f), CremeSombra);
        foreach (var s in new[] { -1f, 1f })
        {
            m.Caixa(new Vector3(xFrente, yPiso + altura - 0.72f, zCentro + s * (meia - 0.34f)), new Vector3(0.30f, 0.42f, 0.36f), Creme);
            m.Caixa(new Vector3(xFrente, yPiso + altura - 1.05f, zCentro + s * (meia - 0.22f)), new Vector3(0.28f, 0.32f, 0.22f), CremeSombra);
        }
        // Luminária pendente preta no centro do arco.
        m.Caixa(new Vector3(xFrente - 0.2f, yPiso + altura - 0.95f, zCentro), new Vector3(0.18f, 0.55f, 0.18f), VidroEscuro);
    }

    static void CriarTorreaoCentral(MalhaColorida m)
    {
        // Torreão central de entrada (z de -3,3 a 3,3; avança até x = 6,3 e sobe até y = 24,2).
        m.Caixa(new Vector3(2.8f, 12.0f, 0), new Vector3(6.4f, 24.0f, 6.6f), Terracota);
        m.Caixa(new Vector3(5.4f, 11.4f, 0), new Vector3(1.4f, 19.6f, 4.4f), FundoGaleria);

        // Duas pilastras gigantes de tijolo terracota emoldurando o eixo central, com frisos creme.
        foreach (var s in new[] { -1f, 1f })
        {
            m.Caixa(new Vector3(5.85f, 12.0f, s * 2.65f), new Vector3(1.1f, 24.0f, 1.3f), Terracota);
            m.Caixa(new Vector3(6.35f, 12.0f, s * 2.65f), new Vector3(0.2f, 23.6f, 0.85f), Creme);
        }

        // Arcos monumentais nos 3 primeiros níveis do torreão central.
        foreach (var y0 in new[] { 3.6f, 8.6f, 13.6f })
        {
            m.Caixa(new Vector3(6.0f, y0 + 0.25f, 0), new Vector3(1.1f, 0.5f, 6.8f), Creme);
            CriarVaoPolilobado(m, xFrente: 5.95f, yPiso: y0 + 0.4f, zCentro: 0, largura: 3.8f, altura: 4.4f);
        }

        // 4º pavimento do torreão central (mirante acima do corpo das varandas, y de 19,0 a 24,0).
        m.Caixa(new Vector3(5.9f, 21.3f, 0), new Vector3(1.0f, 4.4f, 4.2f), Creme);
        foreach (var dz in new[] { -1.1f, 0f, 1.1f })
            m.Caixa(new Vector3(6.32f, 21.2f, dz), new Vector3(0.25f, 2.2f, 0.65f), VidroEscuro);
        m.Caixa(new Vector3(6.1f, 23.7f, 0), new Vector3(1.4f, 0.55f, 7.0f), Creme);

        // Ameias mouriscas e pináculos no topo do torreão central.
        for (var z = -2.8f; z <= 2.8f; z += 0.93f)
            AmeiaMourisca(m, new Vector3(6.35f, 24.3f, z), 0.45f);
        foreach (var s in new[] { -1f, 1f })
            m.Caixa(new Vector3(6.2f, 24.9f, s * 2.85f), new Vector3(0.65f, 1.6f, 0.65f), Creme);
    }

    static void CriarTorreLateral(MalhaColorida m, float zTorre)
    {
        // Corpo quadrado da torre lateral (7,6 × 22,2 × 7,6 m), avançado em +X (centro em x = 2,6, frente em x = 6,4).
        const float xCentro = 2.6f, largura = 7.6f, xFrente = xCentro + largura / 2f;
        m.Caixa(new Vector3(xCentro, 1.8f, zTorre), new Vector3(largura + 0.5f, 3.6f, largura + 0.5f), PedraBase);
        m.Caixa(new Vector3(xCentro, 12.9f, zTorre), new Vector3(largura, 18.6f, largura), Terracota);

        // Cunhais verticais creme nos quatro cantos da torre.
        foreach (var sx in new[] { -1f, 1f })
            foreach (var sz in new[] { -1f, 1f })
                m.Caixa(new Vector3(xCentro + sx * (largura / 2f - 0.25f), 12.9f, zTorre + sz * (largura / 2f - 0.25f)),
                    new Vector3(0.6f, 18.6f, 0.6f), Creme);

        // Três pavimentos na torre: faixas horizontais creme e janelas geminadas (bíforas) em moldura alfiz.
        foreach (var y0 in new[] { 3.6f, 9.2f, 14.8f })
        {
            m.Caixa(new Vector3(xCentro, y0 + 0.22f, zTorre), new Vector3(largura + 0.4f, 0.45f, largura + 0.4f), Creme);

            // Bífora na face frontal (+X): moldura retangular de estuque (alfiz), duas aberturas escuras e coluna central.
            m.Caixa(new Vector3(xFrente + 0.08f, y0 + 2.8f, zTorre), new Vector3(0.25f, 3.9f, 3.4f), Creme);
            m.Caixa(new Vector3(xFrente + 0.16f, y0 + 2.65f, zTorre - 0.72f), new Vector3(0.22f, 2.7f, 1.05f), VidroEscuro);
            m.Caixa(new Vector3(xFrente + 0.16f, y0 + 2.65f, zTorre + 0.72f), new Vector3(0.22f, 2.7f, 1.05f), VidroEscuro);
            m.Caixa(new Vector3(xFrente + 0.22f, y0 + 2.55f, zTorre), new Vector3(0.26f, 2.6f, 0.28f), CremeSombra);
            m.Caixa(new Vector3(xFrente + 0.24f, y0 + 1.15f, zTorre), new Vector3(0.35f, 0.45f, 3.2f), CremeSombra);

            // Bífora também nas faces laterais externa e interna (±Z) da torre.
            foreach (var sz in new[] { -1f, 1f })
            {
                var zFace = zTorre + sz * (largura / 2f + 0.08f);
                m.Caixa(new Vector3(xCentro, y0 + 2.8f, zFace), new Vector3(3.2f, 3.8f, 0.25f), Creme);
                m.Caixa(new Vector3(xCentro - 0.68f, y0 + 2.65f, zFace + sz * 0.06f), new Vector3(0.95f, 2.6f, 0.22f), VidroEscuro);
                m.Caixa(new Vector3(xCentro + 0.68f, y0 + 2.65f, zFace + sz * 0.06f), new Vector3(0.95f, 2.6f, 0.22f), VidroEscuro);
            }
        }

        // Cornija de coroamento do corpo quadrado (y = 22,2), terraço, ameias e 4 pináculos de canto (18-45-22.png).
        m.Caixa(new Vector3(xCentro, 22.1f, zTorre), new Vector3(largura + 0.9f, 0.7f, largura + 0.9f), Creme);
        m.Caixa(new Vector3(xCentro, 22.65f, zTorre), new Vector3(largura + 0.5f, 0.5f, largura + 0.5f), CremeSombra);
        for (var d = -2.7f; d <= 2.7f; d += 1.08f)
        {
            AmeiaMourisca(m, new Vector3(xFrente + 0.2f, 23.2f, zTorre + d), 0.44f);
            AmeiaMourisca(m, new Vector3(xCentro + d, 23.2f, zTorre + Mathf.Sign(zTorre) * (largura / 2f + 0.2f)), 0.44f);
        }
        foreach (var sx in new[] { -1f, 1f })
            foreach (var sz in new[] { -1f, 1f })
            {
                var p = new Vector3(xCentro + sx * (largura / 2f + 0.1f), 23.6f, zTorre + sz * (largura / 2f + 0.1f));
                m.Caixa(p, new Vector3(0.7f, 1.4f, 0.7f), Creme);
                m.Caixa(p + new Vector3(0, 1.0f, 0), new Vector3(0.42f, 0.7f, 0.42f), CremeSombra);
            }
    }

    static void CriarTamborECupula(MalhaColorida m, float zTorre)
    {
        // Tambor octogonal creme (y de 22,8 a 28,2) + cúpula bulbosa de cobre verde com 8 nervuras (y de 28,2 a 34,2).
        var centro = new Vector3(2.6f, 22.8f, zTorre);
        var g45 = new Basis(Vector3.Up, Mathf.DegToRad(45));

        // Base octogonal composta por dois prismas cruzados a 45°.
        foreach (var g in new[] { Basis.Identity, g45 })
        {
            m.Caixa(centro + new Vector3(0, 0.8f, 0), new Vector3(5.0f, 1.6f, 5.0f), CremeSombra, g);
            m.Caixa(centro + new Vector3(0, 3.1f, 0), new Vector3(4.6f, 3.2f, 4.6f), Creme, g);
            m.Caixa(centro + new Vector3(0, 5.0f, 0), new Vector3(5.1f, 0.65f, 5.1f), Creme, g);
        }

        // Janelas arqueadas nas 8 faces do tambor e colunetas nos 8 cantos.
        for (var i = 0; i < 8; i++)
        {
            var ang = i * Mathf.Pi / 4f;
            var gFace = new Basis(Vector3.Up, ang);
            var dir = new Vector3(Mathf.Cos(ang), 0, -Mathf.Sin(ang));
            m.Caixa(centro + dir * 2.32f + new Vector3(0, 3.0f, 0), new Vector3(0.22f, 2.1f, 1.15f), VidroEscuro, gFace);

            var angCanto = ang + Mathf.Pi / 8f;
            var dirCanto = new Vector3(Mathf.Cos(angCanto), 0, -Mathf.Sin(angCanto));
            m.Caixa(centro + dirCanto * 2.48f + new Vector3(0, 3.1f, 0), new Vector3(0.32f, 3.4f, 0.32f), CremeSombra);
        }

        // Cúpula bulbosa (zimbório) em anéis octogonais de cobre oxidado verde + 8 nervuras salientes.
        var (alturas, larguras) = (
            new[] { 5.6f, 6.3f, 7.1f, 7.9f, 8.6f, 9.2f },
            new[] { 4.4f, 4.7f, 4.3f, 3.5f, 2.4f, 1.2f }
        );
        for (var n = 0; n < alturas.Length; n++)
        {
            var corAnel = n == 0 ? CobreBase : Cobre;
            var w = larguras[n];
            foreach (var g in new[] { Basis.Identity, g45 })
                m.Caixa(centro + new Vector3(0, alturas[n], 0), new Vector3(w, 0.85f, w), corAnel, g);
        }
        for (var i = 0; i < 8; i++)
        {
            var ang = i * Mathf.Pi / 4f;
            var gNervura = new Basis(Vector3.Up, ang);
            var dir = new Vector3(Mathf.Cos(ang), 0, -Mathf.Sin(ang));
            m.Caixa(centro + dir * 2.25f + new Vector3(0, 6.8f, 0), new Vector3(0.24f, 2.8f, 0.22f), CobreNervura, gNervura);
            m.Caixa(centro + dir * 1.55f + new Vector3(0, 8.4f, 0), new Vector3(0.22f, 1.4f, 0.20f), CobreNervura, gNervura);
        }
        // Lanternim e agulha de cobre no topo da cúpula.
        m.Caixa(centro + new Vector3(0, 9.9f, 0), new Vector3(0.65f, 0.9f, 0.65f), CobreNervura);
        m.Caixa(centro + new Vector3(0, 10.9f, 0), new Vector3(0.18f, 1.4f, 0.18f), CobreBase);
    }

    static void CriarPalmeiraImperial(MalhaColorida m, Vector3 basePos)
    {
        // Fuste anelado cinza-claro (18 m) e coroa de frondes arqueadas.
        const int segmentos = 6;
        for (var i = 0; i < segmentos; i++)
        {
            var l = 0.62f - i * 0.05f;
            m.Caixa(basePos + new Vector3(0, 1.5f + i * 2.8f, 0), new Vector3(l, 2.9f, l), i % 2 == 0 ? PedraBase : PedraEscura);
        }
        var topo = basePos + new Vector3(0, 18.2f, 0);
        m.Caixa(topo, new Vector3(0.7f, 1.4f, 0.7f), CopaVerde);
        for (var i = 0; i < 8; i++)
        {
            var yaw = i * Mathf.Pi / 4f;
            var dir = new Vector3(Mathf.Cos(yaw), 0, -Mathf.Sin(yaw));
            var g = new Basis(Vector3.Up, yaw) * new Basis(Vector3.Forward, Mathf.DegToRad(-22));
            m.Caixa(topo + dir * 1.8f + new Vector3(0, 0.3f, 0), new Vector3(3.4f, 0.25f, 0.75f), i % 2 == 0 ? CopaVerde : CopaClara, g);
            var gPonta = new Basis(Vector3.Up, yaw) * new Basis(Vector3.Forward, Mathf.DegToRad(18));
            m.Caixa(topo + dir * 3.5f + new Vector3(0, -0.35f, 0), new Vector3(1.8f, 0.22f, 0.55f), CopaEscura, gPonta);
        }
    }

    static void AmeiaMourisca(MalhaColorida m, Vector3 baseAmeia, float largura)
    {
        m.Caixa(baseAmeia, new Vector3(0.32f, 0.45f, largura), Creme);
        m.Caixa(baseAmeia + new Vector3(0, 0.32f, 0), new Vector3(0.28f, 0.28f, largura * 0.55f), Creme);
    }
}
