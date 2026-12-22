using Godot;

namespace Manguinhos.Jogo;

/// <summary>Mobiliário cenográfico da cozinha/copa e da sala da casa. Coordenadas locais seguem a planta da residência.</summary>
public static class CasaCozinhaSala
{
    const string Casa = "res://assets/modelos/ia/casa/";
    const string Carioca = "res://assets/modelos/carioca/";

    public static void Montar(Node3D raiz)
    {
        var m = new MontadorSala(raiz);
        Cozinha(m, raiz);
        Sala(m, raiz);
    }

    // planta (0.15..4.65, 0.15..3.25) -> Godot X (-4.55..-0.05), Z (-3.25..-0.15)
    static Vector3 P(float xPlanta, float y, float zPlanta) => new(xPlanta - 4.7f, y, zPlanta - 3.4f);

    static void Cozinha(MontadorSala m, Node3D raiz)
    {
        var geladeira = Casa + "geladeira_branca_suburbio.glb";
        if (ResourceLoader.Exists(geladeira))
            m.Colocar(geladeira, P(0.55f, 0, 0.75f), 90, comColisao: true, interacao: "geladeira");
        else
            GeladeiraFallback(m, raiz, P(0.55f, 0, 0.75f));

        var fogao = Casa + "fogao_4bocas_botijao.glb";
        if (ResourceLoader.Exists(fogao))
            m.Colocar(fogao, P(0.62f, 0, 1.85f), 90, comColisao: true, interacao: "fogao");
        else
        {
            FogaoFallback(m, raiz, P(0.62f, 0, 1.85f));
            BotijaoFallback(m, raiz, P(1.34f, 0, 1.88f));
        }
        MesaCopa(m, raiz, P(2.85f, 0, 1.55f));
    }

    static void Sala(MontadorSala m, Node3D raiz)
    {
        // Sofá e TV encaram um ao outro. O lado direito fica livre para a passagem da porta de entrada.
        var sofa = Casa + "sofa_2lugares_estampado.glb";
        if (ResourceLoader.Exists(sofa))
            m.Colocar(sofa, P(6.0f, 0, 2.70f), 180, comColisao: true);
        else
            SofaFallback(m, raiz, P(6.0f, 0, 2.70f));

        var rack = Casa + "rack_sala_tv_antiga.glb";
        if (ResourceLoader.Exists(rack))
            m.Colocar(rack, P(6.0f, 0, 0.65f), 0, comColisao: true);
        else
        {
            RackTvFallback(m, raiz, P(6.0f, 0, 0.65f));
            TvFallback(m, raiz, P(6.0f, 0, 0.65f));
        }

        // Suporte de parede à direita do rack; fica fora da faixa até a porta de entrada.
        var roteador = "res://assets/modelos/ia/quarto/roteador_domestico.glb";
        if (ResourceLoader.Exists(roteador))
        {
            m.Caixa(new Vector3(0.48f, 0.045f, 0.28f), P(7.5f, 0.78f, 1.15f), MontadorSala.Cor("#704D37"), comColisao: false);
            m.Colocar(roteador, P(7.5f, 0.81f, 1.15f), 0, escala: 0.65f, comColisao: false);
        }
    }

    static void GeladeiraFallback(MontadorSala m, Node3D raiz, Vector3 baseCentro)
    {
        var corpo = new Node3D { Name = "Fallback_Geladeira_Branca_Suburbio", Position = baseCentro, RotationDegrees = new Vector3(0, 90, 0) };
        m.Caixa(new Vector3(0.6f, 1.55f, 0.65f), new Vector3(0, 0.775f, 0), MontadorSala.Cor("#E5E4DF", 0.42f), true, corpo);
        m.Caixa(new Vector3(0.54f, 0.007f, 0.012f), new Vector3(0, 1.03f, 0.327f), MontadorSala.Cor("#A7A8A5", 0.45f), false, corpo);
        m.Caixa(new Vector3(0.025f, 0.26f, 0.025f), new Vector3(0.22f, 0.78f, 0.34f), MontadorSala.Cor("#B7B7B2", 0.4f), false, corpo);
        raiz.AddChild(corpo);
    }

    static void FogaoFallback(MontadorSala m, Node3D raiz, Vector3 baseCentro)
    {
        var fogao = new Node3D { Name = "Fallback_Fogao_4_Bocas", Position = baseCentro, RotationDegrees = new Vector3(0, 90, 0) };
        m.Caixa(new Vector3(0.62f, 0.82f, 0.58f), new Vector3(0, 0.46f, 0), MontadorSala.Cor("#E7E5DE", 0.5f), true, fogao);
        m.Caixa(new Vector3(0.64f, 0.06f, 0.6f), new Vector3(0, 0.89f, 0), MontadorSala.Cor("#D1D0C9", 0.35f), false, fogao);
        var boca = MontadorSala.Cor("#353634", 0.55f);
        foreach (var x in new[] { -0.17f, 0.17f })
            foreach (var z in new[] { -0.16f, 0.16f })
                m.Caixa(new Vector3(0.13f, 0.012f, 0.13f), new Vector3(x, 0.93f, z), boca, false, fogao);
        raiz.AddChild(fogao);
    }

    static void BotijaoFallback(MontadorSala m, Node3D raiz, Vector3 baseCentro)
    {
        var botijao = new Node3D { Name = "Fallback_Botijao_Gas_Com_Capa", Position = baseCentro };
        m.Caixa(new Vector3(0.3f, 0.48f, 0.3f), new Vector3(0, 0.24f, 0), MontadorSala.Cor("#637A55", 0.9f), true, botijao);
        m.Caixa(new Vector3(0.12f, 0.09f, 0.12f), new Vector3(0, 0.525f, 0), MontadorSala.Cor("#64645F"), false, botijao);
        raiz.AddChild(botijao);
    }

    static void MesaCopa(MontadorSala m, Node3D raiz, Vector3 baseCentro)
    {
        var mesa = new Node3D { Name = "Fallback_Mesa_Copa_4_Lugares", Position = baseCentro };
        var madeira = MontadorSala.Cor("#8A6244", 0.8f);
        m.Caixa(new Vector3(1.18f, 0.07f, 0.76f), new Vector3(0, 0.76f, 0), madeira, true, mesa);
        foreach (var x in new[] { -0.49f, 0.49f })
            foreach (var z in new[] { -0.29f, 0.29f })
                m.Caixa(new Vector3(0.055f, 0.72f, 0.055f), new Vector3(x, 0.36f, z), madeira, false, mesa);
        raiz.AddChild(mesa);

        // Quatro cadeiras leves, duas por lateral; os vãos entre elas mantêm a ida à porta de serviço.
        foreach (var z in new[] { -0.57f, 0.57f })
            CadeiraCopa(m, raiz, baseCentro + new Vector3(0, 0, z), z > 0 ? 180 : 0);
        foreach (var x in new[] { -0.78f, 0.78f })
            CadeiraCopa(m, raiz, baseCentro + new Vector3(x, 0, 0), x > 0 ? 90 : -90);

        var tampo = 0.795f;
        var garrafa = Carioca + "garrafa_termica.glb";
        var suporte = new StaticBody3D { Name = "Garrafa", Position = baseCentro + new Vector3(-.25f, tampo, -.1f) };
        suporte.SetMeta("interacao", "garrafa_termica");
        suporte.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = new(.13f,.25f,.13f) }, Position = new(0,.125f,0) });
        raiz.AddChild(suporte);
        if (ResourceLoader.Exists(garrafa))
            m.Colocar(garrafa, Vector3.Zero, 0, escala: .48f, comColisao: false, pai: suporte);
        else
            m.Caixa(new(.12f,.22f,.12f), new(0,.11f,0), MontadorSala.Cor("#B74332"), false, suporte);

        var caneca = Carioca + "caneca_branca.glb";
        if (ResourceLoader.Exists(caneca))
            m.Colocar(caneca, baseCentro + new Vector3(0.16f, tampo, 0.11f), 0, escala: 0.5f, comColisao: false);
        else
            m.Caixa(new Vector3(0.09f, 0.1f, 0.09f), baseCentro + new Vector3(0.16f, tampo + 0.05f, 0.11f), MontadorSala.Cor("#F5F1E8"), false);

        m.Caixa(new Vector3(0.08f, 0.09f, 0.08f), baseCentro + new Vector3(-0.12f, tampo + 0.045f, 0.14f), MontadorSala.Cor("#E7C657"), false);
    }

    static void CadeiraCopa(MontadorSala m, Node3D raiz, Vector3 baseCentro, float rotacao)
    {
        var cadeira = new Node3D
        {
            Name = "Fallback_Cadeira_Plasticos_Copa",
            Position = baseCentro,
            RotationDegrees = new Vector3(0, rotacao, 0),
        };
        var plastico = MontadorSala.Cor("#D8D5CB", 0.72f);
        m.Caixa(new Vector3(0.4f, 0.07f, 0.4f), new Vector3(0, 0.45f, 0), plastico, true, cadeira);
        m.Caixa(new Vector3(0.4f, 0.48f, 0.06f), new Vector3(0, 0.72f, -0.17f), plastico, false, cadeira);
        foreach (var x in new[] { -0.16f, 0.16f })
            foreach (var z in new[] { -0.15f, 0.15f })
                m.Caixa(new Vector3(0.035f, 0.44f, 0.035f), new Vector3(x, 0.22f, z), plastico, false, cadeira);
        raiz.AddChild(cadeira);
    }

    static void SofaFallback(MontadorSala m, Node3D raiz, Vector3 baseCentro)
    {
        var sofa = new Node3D { Name = "Fallback_Sofa_2_Lugares_Estampado", Position = baseCentro, RotationDegrees = new Vector3(0, 180, 0) };
        var tecido = MontadorSala.Cor("#78644F", 0.95f);
        m.Caixa(new Vector3(1.5f, 0.28f, 0.72f), new Vector3(0, 0.42f, 0), MontadorSala.Cor("#A58C70", 0.98f), true, sofa);
        m.Caixa(new Vector3(1.5f, 0.42f, 0.18f), new Vector3(0, 0.75f, -0.27f), tecido, false, sofa);
        m.Caixa(new Vector3(0.16f, 0.5f, 0.72f), new Vector3(-0.67f, 0.57f, 0), tecido, false, sofa);
        m.Caixa(new Vector3(0.16f, 0.5f, 0.72f), new Vector3(0.67f, 0.57f, 0), tecido, false, sofa);
        m.Caixa(new Vector3(0.68f, 0.22f, 0.49f), new Vector3(-0.36f, 0.67f, 0.04f), MontadorSala.Cor("#BAAA91", 0.98f), false, sofa);
        m.Caixa(new Vector3(0.68f, 0.22f, 0.49f), new Vector3(0.36f, 0.67f, 0.04f), MontadorSala.Cor("#9C8068", 0.98f), false, sofa);
        raiz.AddChild(sofa);
    }

    static void RackTvFallback(MontadorSala m, Node3D raiz, Vector3 baseCentro)
    {
        var rack = new Node3D { Name = "Fallback_Rack_Madeira_TV_Antiga", Position = baseCentro };
        var madeira = MontadorSala.Cor("#704D37", 0.78f);
        m.Caixa(new Vector3(1.1f, 0.58f, 0.5f), new Vector3(0, 0.29f, 0), madeira, true, rack);
        m.Caixa(new Vector3(1.03f, 0.04f, 0.51f), new Vector3(0, 0.39f, 0), MontadorSala.Cor("#8A674C"), false, rack);
        m.Caixa(new Vector3(0.04f, 0.52f, 0.5f), new Vector3(-0.36f, 0.29f, 0), MontadorSala.Cor("#573D2E"), false, rack);
        m.Caixa(new Vector3(0.04f, 0.52f, 0.5f), new Vector3(0.36f, 0.29f, 0), MontadorSala.Cor("#573D2E"), false, rack);
        raiz.AddChild(rack);
    }

    static void TvFallback(MontadorSala m, Node3D raiz, Vector3 baseCentro)
    {
        var tv = new Node3D { Name = "Fallback_TV_CRT_Sobre_Rack", Position = baseCentro };
        m.Caixa(new Vector3(0.72f, 0.48f, 0.28f), new Vector3(0, 1.36f, 0), MontadorSala.Cor("#292A28", 0.35f), false, tv);
        m.Caixa(new Vector3(0.63f, 0.37f, 0.012f), new Vector3(0, 1.37f, 0.15f), MontadorSala.Cor("#18201F", 0.2f), false, tv);
        raiz.AddChild(tv);
    }
}
