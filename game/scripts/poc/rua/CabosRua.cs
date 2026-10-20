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
        void Cabo(Vector3 inicio, Vector3 fim, float flecha, float raio, float abertura = 0)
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
                // A cruzeta B acompanha X. Abrir o feixe no vão evita três tubos coincidentes.
                var transversal = new Vector3(-(fim.Z - inicio.Z), 0, fim.X - inicio.X).Normalized();
                p += transversal * (abertura * Mathf.Sin(Mathf.Pi * t));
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
        var quantidadeCabos = 0;
        foreach (var c in planta.Lista("cabos"))
        {
            var de = PlantaRua.Transformacao(pecas[PlantaRua.Texto(c, "de")]);
            var para = PlantaRua.Transformacao(pecas[PlantaRua.Texto(c, "para")]);
            // Coordenadas locais da cruzeta, manifesto B; o giro do poste também transforma as âncoras.
            var pontos = c["pontos_locais_m"].AsGodotArray();
            for (var i = 0; i < pontos.Count; i++)
            {
                var ponto = pontos[i];
                var v = ponto.AsGodotArray();
                var local = new Vector3((float)v[0].AsDouble(), (float)v[1].AsDouble(), (float)v[2].AsDouble());
                Cabo(de * local, para * local, PlantaRua.Numero(c, "flecha_m", 0.45f), 0.012f, (i - 1) * 0.32f);
                quantidadeCabos++;
                GD.Print($"RUA_CABO de={de * local} para={para * local} tipo=energia");
            }
        }
        // Três ramais: isolador superior telecom do poste até o pé de galinha das fachadas A/B.
        var postes = pecas.Values.Where(p => PlantaRua.Texto(p, "asset") == "rua_poste").ToArray();
        foreach (var id in new[] { "N2_casa", "S6_casa", "N11_casa" })
        {
            var casa = pecas[id]; var pos = PlantaRua.Vetor(casa, "posicao");
            var poste = postes.OrderBy(p => Math.Abs(PlantaRua.Vetor(p, "posicao").X - pos.X)).First();
            var origem = PlantaRua.Transformacao(poste) * new Vector3(0.18f, 6.18f, -0.855f);
            var sobrado = PlantaRua.Texto(casa, "asset") == "rua_casa_a";
            // Gerador B: entrada(w, frente=-3,04, h); centro de base exportado deslocado 0,05 em profundidade.
            var destino = PlantaRua.Transformacao(casa) * new Vector3((sobrado ? 5.9f : 4.9f) / 2 - 0.38f,
                (sobrado ? 2.9f : 2.77f) - 0.08f, 3.18f);
            Cabo(origem, destino, 0.22f, 0.009f);
            quantidadeCabos++;
            GD.Print($"RUA_CABO de={origem} para={destino} tipo=ramal casa={id}");
        }
        GD.Print($"RUA_CABOS total={quantidadeCabos} energia=6 ramais=3");
        raiz.AddChild(new MeshInstance3D { Name = "CabosAereos", Mesh = st.Commit(),
            MaterialOverride = new StandardMaterial3D { AlbedoColor = new Color("#28292B"), Metallic = 0, Roughness = 0.92f },
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off });
    }
}
