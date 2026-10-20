using Godot;

namespace Manguinhos.Jogo;

/// <summary>Exterior fechado da casa 24, no envelope aprovado, sem carregar a cena interna.</summary>
public static class CasaProtagonistaRua
{
    public static void Montar(Node3D raiz, LotesRua lotes, Transform3D transformacao)
    {
        var caixa = new BoxMesh { Size = Vector3.One };
        StandardMaterial3D Pbr(string nome, Color cor) => new()
        {
            ResourceName = "Casa24_" + nome, AlbedoColor = cor, Metallic = 0, Roughness = 1,
            AlbedoTexture = GD.Load<Texture2D>($"res://assets/texturas/rua_manguinhos/rua_{nome}_albedo.png"),
            NormalEnabled = true, NormalTexture = GD.Load<Texture2D>($"res://assets/texturas/rua_manguinhos/rua_{nome}_normal.png"),
            RoughnessTexture = GD.Load<Texture2D>($"res://assets/texturas/rua_manguinhos/rua_{nome}_orm.png"),
            RoughnessTextureChannel = BaseMaterial3D.TextureChannel.Green,
            AOEnabled = true, AOTexture = GD.Load<Texture2D>($"res://assets/texturas/rua_manguinhos/rua_{nome}_orm.png"),
            AOTextureChannel = BaseMaterial3D.TextureChannel.Red,
            Uv1Triplanar = true, Uv1WorldTriplanar = true,
            Uv1Scale = nome == "metal_pintado" ? Vector3.One : new Vector3(0.5f, 0.5f, 0.5f),
        };
        var reboco = Pbr("reboco_pintado", new Color("#CBC8B6"));
        var concreto = Pbr("concreto", new Color("#C4C1B4"));
        var ferro = Pbr("metal_pintado", new Color("#4A7564"));
        var sombra = new StandardMaterial3D { AlbedoColor = new Color("#182824"), Metallic = 0, Roughness = 0.78f };
        void Caixa(Vector3 centro, Vector3 tamanho, Material material) =>
            lotes.Adicionar(caixa, material, transformacao * new Transform3D(Basis.Identity.Scaled(tamanho), centro), true);

        // Parede recuada 8 cm sob a laje; todo detalhe cabe nos 9,40 × 3,05 × 6,80 m.
        Caixa(new Vector3(0, 1.425f, 0), new Vector3(9.24f, 2.85f, 6.64f), reboco);
        Caixa(new Vector3(0, 2.95f, 0), new Vector3(9.4f, 0.2f, 6.8f), concreto);
        Caixa(new Vector3(0, 0.14f, 3.326f), new Vector3(9.22f, 0.28f, 0.028f), concreto);
        Caixa(new Vector3(0, 2.853f, 3.383f), new Vector3(9.30f, 0.018f, 0.018f), sombra);
        // Porta alinhada ao portão N3, com moldura, chapa e puxador.
        Caixa(new Vector3(2.3f, 1.11f, 3.332f), new Vector3(1.04f, 2.22f, 0.025f), sombra);
        Caixa(new Vector3(2.3f, 1.06f, 3.352f), new Vector3(0.9f, 2.10f, 0.025f), ferro);
        Caixa(new Vector3(2.0f, 1.02f, 3.379f), new Vector3(0.025f, 0.17f, 0.025f), concreto);
        Caixa(new Vector3(2.3f, 0.035f, 3.30f), new Vector3(1.12f, 0.07f, 0.18f), concreto);
        // Janela opaca com sombra recuada, peitoril e grade de barras; sem vidro transparente.
        const float x = 0.75f, baseJanela = 1.45f, largura = 1.72f, altura = 1.02f;
        Caixa(new Vector3(x, baseJanela + altura / 2, 3.334f), new Vector3(largura, altura, 0.025f), sombra);
        foreach (var dx in new[] { -largura / 2, largura / 2 })
            Caixa(new Vector3(x + dx, baseJanela + altura / 2, 3.357f), new Vector3(0.045f, altura + 0.08f, 0.045f), concreto);
        foreach (var y in new[] { baseJanela - 0.025f, baseJanela + altura + 0.025f })
            Caixa(new Vector3(x, y, 3.357f), new Vector3(largura + 0.05f, 0.045f, 0.045f), concreto);
        Caixa(new Vector3(x, baseJanela - 0.06f, 3.30f), new Vector3(largura + 0.22f, 0.08f, 0.17f), concreto);
        for (var i = 0; i <= 9; i++)
            Caixa(new Vector3(x - 0.79f + i * 0.175f, baseJanela + altura / 2, 3.383f), new Vector3(0.018f, altura, 0.018f), ferro);
        foreach (var y in new[] { baseJanela + 0.12f, baseJanela + altura - 0.12f })
            Caixa(new Vector3(x, y, 3.383f), new Vector3(largura, 0.025f, 0.018f), ferro);
        GD.Print("RUA_CASA24 fachada=procedural envelope=9.40x3.05x6.80 colisao=original caixa_dagua=N3_caixa_dagua");
    }
}
