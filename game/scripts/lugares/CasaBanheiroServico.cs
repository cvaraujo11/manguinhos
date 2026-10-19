using Godot;

namespace Manguinhos.Jogo;

/// <summary>Mobília do banheiro, área de serviço, laje e corredor da casa da protagonista.</summary>
public static class CasaBanheiroServico
{
    const string Pasta = "res://assets/modelos/ia/casa/";

    public static void Montar(Node3D raiz)
    {
        var banheiro = Grupo(raiz, "Banheiro");
        MontarBanheiro(banheiro);

        var servico = Grupo(raiz, "AreaServico");
        MontarServico(servico);

        var laje = Grupo(raiz, "Laje");
        MontarLaje(laje);

        var corredor = Grupo(raiz, "Corredor");
        MontarQuadro(corredor);
    }

    static void MontarBanheiro(Node3D raiz)
    {
        // Banheiro: planta [2.3, 4.4, 1.6, 2.2] => X [-2.4, -0.8], Z [1.0, 3.2].
        // Chuveiro no fundo; louças nas laterais e faixa de entrada junto à porta no lado leste.
        ModeloOuFallback(raiz, "ChuveiroEletrico", "chuveiro_eletrico_tradicional.glb",
            new Vector3(-1.88f, 1.85f, 3.02f), 180f, () => ChuveiroFallback(raiz, new Vector3(-1.88f, 1.85f, 3.02f)));

        var posLavatorio = new Vector3(-1.04f, 0f, 2.35f);
        ModeloOuFallback(raiz, "LavatorioEspelho", "lavatorio_espelho_plastico.glb",
            posLavatorio, -90f, () =>
            {
                var fallback = Grupo(raiz, "LavatorioEspelhoFallback");
                fallback.Position = posLavatorio;
                fallback.RotationDegrees = new Vector3(0f, -90f, 0f);
                LavatorioFallback(fallback, Vector3.Zero);
            }, new Vector3(0.48f, 0.85f, 0.42f));

        VasoFallback(raiz, new Vector3(-2.02f, 0f, 2.18f));
        Caixa(raiz, "TapeteBanheiro", new Vector3(0.48f, 0.012f, 0.34f), new Vector3(-1.48f, 0.008f, 1.52f), "#9EAEB0", colisao: false);
    }

    static void MontarServico(Node3D raiz)
    {
        // Área: planta [0.15, 3.4, 2.0, 3.2] => X [-4.55, -2.55], Z [0, 3.2].
        // A entrada da cozinha fica no sul, perto do canto leste; os móveis ficam no fundo/oeste.
        ModeloOuFallback(raiz, "TanqueCimentoDuplo", "tanque_cimento_duplo.glb",
            new Vector3(-3.98f, 0f, 2.48f), 180f, () => TanqueFallback(raiz, new Vector3(-3.98f, 0f, 2.48f)),
            new Vector3(1.10f, 0.85f, 0.60f), interacao: "tanque");
        ModeloOuFallback(raiz, "TanquinhoLavadora", "tanquinho_lavadora_plastico.glb",
            new Vector3(-4.10f, 0f, 1.30f), 0f, () => LavadoraFallback(raiz, new Vector3(-4.10f, 0f, 1.30f)),
            new Vector3(0.52f, 0.88f, 0.56f));

        // Varal simples na parede de fundo, fora da faixa de circulação e da escada.
        Caixa(raiz, "VaralBarra", new Vector3(0.82f, 0.025f, 0.025f), new Vector3(-4.02f, 2.05f, 3.00f), "#777B7A", colisao: false);
        Caixa(raiz, "RoupaNoVaral1", new Vector3(0.31f, 0.55f, 0.035f), new Vector3(-4.20f, 1.72f, 2.98f), "#D3C2A2", colisao: false);
        Caixa(raiz, "RoupaNoVaral2", new Vector3(0.31f, 0.48f, 0.035f), new Vector3(-3.84f, 1.75f, 2.98f), "#7895A5", colisao: false);
    }

    static void MontarLaje(Node3D raiz)
    {
        // Sobre o banheiro/faixa adjacente, fora do vão e dos parapeitos: centro em planta (3.35, 4.65).
        // Laje aproximada em Y=2.75; a caixa apoia nela.
        ModeloOuFallback(raiz, "CaixaDagua1000L", "caixa_dagua_azul_1000l.glb",
            new Vector3(-1.35f, 2.75f, 1.25f), 0f, () => CaixaDaguaFallback(raiz, new Vector3(-1.35f, 2.75f, 1.25f)),
            new Vector3(1.55f, 1.10f, 1.55f));
    }

    static void MontarQuadro(Node3D raiz)
    {
        // Corredor: planta [4.0, 3.4, 1.3, 3.2] => X [-0.7, 0.6], Z [0, 3.2].
        // Na parede leste, voltado para o corredor. Origem do modelo no pé das canaletas.
        ModeloOuFallback(raiz, "QuadroDisjuntores", "quadro_disjuntores_embutir.glb",
            new Vector3(0.54f, 0f, 2.48f), -90f, () => QuadroFallback(raiz, new Vector3(0.54f, 0f, 2.48f)),
            new Vector3(0.12f, 1.45f, 0.35f), interacao: "quadro_luz");
    }

    static void ModeloOuFallback(Node3D pai, string nome, string arquivo, Vector3 posicao, float rotacaoY, System.Action fallback, Vector3? envelopeColisao = null, string? interacao = null)
    {
        var caminho = Pasta + arquivo;
        if (!ResourceLoader.Exists(caminho))
        {
            fallback();
        }
        else
        {
            var cena = GD.Load<PackedScene>(caminho);
            if (cena is null)
                fallback();
            else
            {
                var modelo = cena.Instantiate<Node3D>();
                modelo.Name = nome;
                modelo.Position = posicao;
                modelo.RotationDegrees = new Vector3(0f, rotacaoY, 0f);
                if (interacao is not null) modelo.SetMeta("interacao", interacao);
                pai.AddChild(modelo);
            }
        }

        if (envelopeColisao is Vector3 tamanho)
            ColisaoSimples(pai, nome + "Colisao", posicao, rotacaoY, tamanho, interacao);
    }

    static void ColisaoSimples(Node3D pai, string nome, Vector3 baseCentro, float rotacaoY, Vector3 tamanho, string? interacao = null)
    {
        var corpo = new StaticBody3D
        {
            Name = nome,
            Position = baseCentro,
            RotationDegrees = new Vector3(0f, rotacaoY, 0f),
        };
        if (interacao is not null) corpo.SetMeta("interacao", interacao);
        corpo.AddChild(new CollisionShape3D
        {
            Shape = new BoxShape3D { Size = tamanho },
            Position = new Vector3(0f, tamanho.Y / 2f, 0f),
        });
        pai.AddChild(corpo);
    }

    static Node3D Grupo(Node3D pai, string nome)
    {
        var grupo = new Node3D { Name = nome };
        pai.AddChild(grupo);
        return grupo;
    }

    static MeshInstance3D Caixa(Node3D pai, string nome, Vector3 tamanho, Vector3 posicao, string cor, bool colisao = false)
    {
        var mesh = new MeshInstance3D
        {
            Name = nome,
            Mesh = new BoxMesh { Size = tamanho },
            MaterialOverride = new StandardMaterial3D { AlbedoColor = new Color(cor), Roughness = 0.88f },
            Position = posicao,
        };
        pai.AddChild(mesh);
        if (colisao)
        {
            var corpo = new StaticBody3D { Name = nome + "Colisao", Position = posicao };
            corpo.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = tamanho } });
            pai.AddChild(corpo);
        }
        return mesh;
    }

    static void ChuveiroFallback(Node3D pai, Vector3 p)
    {
        Caixa(pai, "ChuveiroCaixa", new Vector3(0.30f, 0.18f, 0.16f), p, "#E5E2DC");
        Caixa(pai, "ChuveiroTubo", new Vector3(0.025f, 0.43f, 0.025f), p + new Vector3(0f, -0.27f, 0.08f), "#B8B8B2");
        Caixa(pai, "ChuveiroDucha", new Vector3(0.18f, 0.035f, 0.14f), p + new Vector3(0f, -0.50f, 0.02f), "#E8E5DE");
    }

    static void LavatorioFallback(Node3D pai, Vector3 p)
    {
        Caixa(pai, "GabineteLavatorio", new Vector3(0.40f, 0.72f, 0.34f), p + new Vector3(0f, 0.36f, 0.03f), "#E6E3DC");
        Caixa(pai, "CubaLavatorio", new Vector3(0.46f, 0.09f, 0.38f), p + new Vector3(0f, 0.77f, 0.02f), "#F3F1EB");
        Caixa(pai, "EspelhoPlastico", new Vector3(0.44f, 0.64f, 0.045f), p + new Vector3(0f, 1.30f, -0.12f), "#AFC5C9");
        Caixa(pai, "MolduraEspelho", new Vector3(0.49f, 0.69f, 0.035f), p + new Vector3(0f, 1.30f, -0.145f), "#E8E6DF");
    }

    static void VasoFallback(Node3D pai, Vector3 p)
    {
        Caixa(pai, "BaseVaso", new Vector3(0.37f, 0.38f, 0.55f), p + new Vector3(0f, 0.19f, 0f), "#F1F0E9");
        Caixa(pai, "AssentoVaso", new Vector3(0.40f, 0.055f, 0.58f), p + new Vector3(0f, 0.40f, 0f), "#E5E2DA");
        Caixa(pai, "CaixaVaso", new Vector3(0.36f, 0.42f, 0.17f), p + new Vector3(0f, 0.63f, -0.20f), "#F1F0E9");
    }

    static void TanqueFallback(Node3D pai, Vector3 p)
    {
        Caixa(pai, "CorpoTanque", new Vector3(1.02f, 0.78f, 0.52f), p + new Vector3(0f, 0.43f, 0f), "#B9B8B2");
        Caixa(pai, "BordaTanque", new Vector3(1.10f, 0.10f, 0.60f), p + new Vector3(0f, 0.84f, 0f), "#C9C8C2");
        Caixa(pai, "SeparadorTanque", new Vector3(0.025f, 0.06f, 0.46f), p + new Vector3(0f, 0.90f, 0f), "#92928E");
        Caixa(pai, "PernasTanque", new Vector3(0.92f, 0.12f, 0.42f), p + new Vector3(0f, 0.06f, 0f), "#A6A59F");
    }

    static void LavadoraFallback(Node3D pai, Vector3 p)
    {
        Caixa(pai, "CorpoTanquinho", new Vector3(0.50f, 0.70f, 0.52f), p + new Vector3(0f, 0.36f, 0f), "#E8E8E2");
        Caixa(pai, "TampaTanquinho", new Vector3(0.52f, 0.12f, 0.55f), p + new Vector3(0f, 0.77f, 0f), "#F4F3EE");
        Caixa(pai, "PainelTanquinho", new Vector3(0.34f, 0.045f, 0.012f), p + new Vector3(0f, 0.59f, 0.267f), "#B8C5C7");
    }

    static void CaixaDaguaFallback(Node3D pai, Vector3 p)
    {
        var material = new StandardMaterial3D { AlbedoColor = new Color("#287BAA"), Roughness = 0.55f };
        var corpo = new MeshInstance3D
        {
            Name = "CorpoCaixaDagua",
            Mesh = new CylinderMesh { TopRadius = 0.68f, BottomRadius = 0.74f, Height = 1.02f, RadialSegments = 20 },
            MaterialOverride = material,
            Position = p + new Vector3(0f, 0.55f, 0f),
        };
        pai.AddChild(corpo);
        var tampa = new MeshInstance3D
        {
            Name = "TampaCaixaDagua",
            Mesh = new CylinderMesh { TopRadius = 0.36f, BottomRadius = 0.36f, Height = 0.08f, RadialSegments = 20 },
            MaterialOverride = material,
            Position = p + new Vector3(0f, 1.10f, 0f),
        };
        pai.AddChild(tampa);
    }

    static void QuadroFallback(Node3D pai, Vector3 p)
    {
        // Na parede leste; os objetos são girados para apresentar a face ao corredor.
        var canaletaEsquerda = Caixa(pai, "CanaletaAzul1", new Vector3(0.055f, 1.22f, 0.035f), p + new Vector3(-0.12f, 0.61f, 0f), "#347CA5");
        var canaletaDireita = Caixa(pai, "CanaletaAzul2", new Vector3(0.055f, 1.22f, 0.035f), p + new Vector3(0.12f, 0.61f, 0f), "#347CA5");
        canaletaEsquerda.RotationDegrees = new Vector3(0f, -90f, 0f);
        canaletaDireita.RotationDegrees = new Vector3(0f, -90f, 0f);
        var caixa = Caixa(pai, "QuadroDisjuntoresGabinete", new Vector3(0.40f, 0.34f, 0.12f), p + new Vector3(0f, 1.39f, 0f), "#D6D5CE");
        caixa.RotationDegrees = new Vector3(0f, -90f, 0f);
        var porta = Caixa(pai, "PortaQuadro", new Vector3(0.32f, 0.27f, 0.025f), p + new Vector3(-0.075f, 1.39f, -0.07f), "#ECEBE5");
        porta.RotationDegrees = new Vector3(0f, -90f, 0f);
    }
}
