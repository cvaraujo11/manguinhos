using System;
using System.Linq;
using Godot;

namespace Manguinhos.Jogo;

/// <summary>Catenárias reais, reunidas em uma malha de tubos de seis lados, sem colisão.</summary>
public static class CabosRua
{
    public static void Montar(Node3D raiz, PlantaRua planta)
    {
        var st = new SurfaceTool(); st.Begin(Mesh.PrimitiveType.Triangles);
        var pecas = planta.Lista("pecas").ToDictionary(p => PlantaRua.Texto(p, "id"));
        void Cabo(Vector3 inicio, Vector3 fim, float flecha, float raio)
        {
            var distancia = new Vector2(fim.X - inicio.X, fim.Z - inicio.Z).Length();
            // Resolve a(cosh(L/2a)-1)=flecha por bisseção.
            double baixo = distancia / 30, alto = 100000;
            for (var i = 0; i < 70; i++)
            {
                var a = (baixo + alto) / 2;
                if (a * (Math.Cosh(distancia / (2 * a)) - 1) > flecha) baixo = a; else alto = a;
            }
            var parametro = (baixo + alto) / 2;
            Vector3 P(int i)
            {
                var t = i / 48f;
                var p = inicio.Lerp(fim, t);
                p.Y += (float)(parametro * (Math.Cosh((t - 0.5) * distancia / parametro) - Math.Cosh(distancia / (2 * parametro))));
                return p;
            }
            for (var i = 0; i < 48; i++)
            {
                var p = P(i); var q = P(i + 1); var eixo = (q - p).Normalized();
                var u = eixo.Cross(Vector3.Up).Normalized(); var v = eixo.Cross(u).Normalized();
                for (var j = 0; j < 6; j++)
                {
                    var n = u * Mathf.Cos(j * Mathf.Tau / 6) + v * Mathf.Sin(j * Mathf.Tau / 6);
                    var nn = u * Mathf.Cos((j + 1) * Mathf.Tau / 6) + v * Mathf.Sin((j + 1) * Mathf.Tau / 6);
                    foreach (var par in new[] { (p, n), (p, nn), (q, nn), (p, n), (q, nn), (q, n) })
                    { st.SetNormal(par.Item2); st.AddVertex(par.Item1 + par.Item2 * raio); }
                }
            }
        }
        foreach (var c in planta.Lista("cabos"))
        {
            var de = PlantaRua.Vetor(pecas[PlantaRua.Texto(c, "de")], "posicao");
            var para = PlantaRua.Vetor(pecas[PlantaRua.Texto(c, "para")], "posicao");
            de.Y = para.Y = PlantaRua.Numero(c, "altura_m", 7.35f);
            var quantidade = (int)PlantaRua.Numero(c, "quantidade", 3);
            for (var i = 0; i < quantidade; i++)
                Cabo(de + Vector3.Back * ((i - 1) * 0.18f), para + Vector3.Back * ((i - 1) * 0.18f), PlantaRua.Numero(c, "flecha_m", 0.45f), 0.016f);
        }
        // Ramais ficcionais: cada par de lotes recebe um ramal do poste mais próximo a 6,20 m locais.
        var postes = pecas.Values.Where(p => PlantaRua.Texto(p, "asset") == "rua_poste").ToArray();
        foreach (var casa in pecas.Values.Where(p => PlantaRua.Texto(p, "asset").StartsWith("rua_casa_")).Where((_, i) => i % 2 == 0))
        {
            var pos = PlantaRua.Vetor(casa, "posicao");
            var poste = postes.OrderBy(p => Math.Abs(PlantaRua.Vetor(p, "posicao").X - pos.X)).First();
            var origem = PlantaRua.Vetor(poste, "posicao") + Vector3.Up * 6.2f;
            var altura = PlantaRua.Vetor(casa["bloqueio"].AsGodotDictionary(), "tamanho").Y;
            var destino = new Vector3(pos.X, pos.Y + Math.Min(altura - 0.25f, 5.8f), Math.Sign(pos.Z) * 6.88f);
            Cabo(origem, destino, 0.24f, 0.011f);
        }
        raiz.AddChild(new MeshInstance3D { Name = "CabosAereos", Mesh = st.Commit(),
            MaterialOverride = new StandardMaterial3D { AlbedoColor = new Color("#28292B"), Metallic = 0, Roughness = 0.92f },
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off });
    }
}
