using System;
using Godot;

namespace Manguinhos.Jogo;

/// <summary>Uma malha por conjunto distante, sem colisões ou sombras no horizonte.</summary>
public static class FundoRua
{
    public static void Montar(Node3D raiz, PlantaRua planta)
    {
        var rng = new Random(20102026);
        foreach (var f in planta.Lista("fundo"))
        {
            var tipo = PlantaRua.Texto(f, "tipo");
            var t = PlantaRua.Transformacao(f);
            var tam = PlantaRua.Vetor(f, "tamanho");
            if (tipo == "rua_continuacao") { EntornoRua.Continuacao(raiz, f); continue; }
            if (tipo == "entorno_residencial") { EntornoRua.Quadras(raiz, f, planta); continue; }
            if (tipo == "castelo")
            {
                var castelo = CasteloMourisco.Criar();
                HorizonteVegetacaoRua.RetirarPlataforma(castelo);
                castelo.Transform = t;
                castelo.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
                castelo.VisibilityRangeEnd = 1400;
                raiz.AddChild(castelo);
                continue;
            }
            if (tipo == "morro")
            {
                HorizonteVegetacaoRua.Colina(raiz, t, tam);
                continue;
            }
            var m = new MalhaColorida();
            if (tipo == "casario")
            {
                for (var i = 0; i < 23; i++)
                {
                    var x = (float)(rng.NextDouble() - 0.5) * (tam.X - 6);
                    var z = (float)(rng.NextDouble() - 0.5) * (tam.Z - 6);
                    var h = 3 + (float)rng.NextDouble() * (tam.Y - 3);
                    var w = 3.8f + (float)rng.NextDouble() * 2;
                    var cores = new[] { "#B3AD9A", "#BAA58F", "#9FA9A2", "#ACB2B0", "#AD8F7E" };
                    m.Caixa(new Vector3(x, h / 2, z), new Vector3(w, h, 5), new Color(cores[rng.Next(cores.Length)]));
                    m.Caixa(new Vector3(x, h + 0.12f, z), new Vector3(w + 0.18f, 0.24f, 5.15f), new Color("#858982"));
                    if (i % 4 == 0) m.Caixa(new Vector3(x, h + 0.55f, z), new Vector3(0.9f, 0.85f, 0.9f), new Color("#577B8D"));
                }
            }
            else if (tipo == "bloco_pac")
            {
                m.Caixa(new Vector3(0, tam.Y / 2, 0), tam, new Color("#C0BCAE"));
                for (var andar = 0; andar < 4; andar++)
                    for (var i = 0; i < 8; i++) foreach (var sinal in new[] { -1, 1 })
                    {
                        var x = -tam.X / 2 + 1.6f + i * (tam.X - 3.2f) / 7;
                        m.Caixa(new Vector3(x, 1.8f + andar * 3, sinal * (tam.Z / 2 + 0.025f)), new Vector3(1.1f, 1.3f, 0.06f), new Color("#52636A"));
                    }
                for (var i = 0; i < 3; i++) m.Caixa(new Vector3(-8 + i * 8, tam.Y / 2, 0), new Vector3(0.6f, tam.Y, tam.Z + 0.1f), new Color("#A99C85"));
            }
            else if (tipo == "via_ferrea")
            {
                m.Caixa(new Vector3(0, tam.Y / 2, 0), tam, new Color("#9B9D95"));
                for (var x = -tam.X / 2 + 6; x < tam.X / 2; x += 18)
                    m.Caixa(new Vector3(x, -t.Origin.Y / 2, 0), new Vector3(1.2f, t.Origin.Y, 5), new Color("#969B94"));
                foreach (var z in new[] { -2f, 2f }) m.Caixa(new Vector3(0, 1.5f, z), new Vector3(tam.X, 0.14f, 0.14f), new Color("#616C6E"));
                m.Caixa(new Vector3(0, -5.95f, 0), new Vector3(tam.X, 0.1f, 3), new Color("#B5AE9B"));
                foreach (var z in new[] { -8, 8 }) m.Caixa(new Vector3(0, -6, z), new Vector3(tam.X, 0.1f, 5), new Color("#6F845E"));
            }
            var no = m.Criar(); no.Name = PlantaRua.Texto(f, "id"); no.Transform = t;
            no.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off; no.VisibilityRangeEnd = 1200;
            raiz.AddChild(no);
        }
        // Solo cenográfico sob os lotes e o horizonte; topo abaixo da pista para evitar z-fighting.
        raiz.AddChild(new MeshInstance3D { Name = "SoloDeFundo", Mesh = new PlaneMesh { Size = new Vector2(1800, 1400) },
            Position = new Vector3(400, -0.22f, 0), MaterialOverride = EntornoRua.MaterialTerreno(),
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off });
    }
}
