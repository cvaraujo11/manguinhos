using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Dicionario = Godot.Collections.Dictionary;

namespace Manguinhos.Jogo;

/// <summary>Rua, telhados e quintais cenográficos. Nunca criam colisão nem ampliam a área jogável.</summary>
public static class EntornoRua
{
    static readonly string[] Cores = ["#BDB5A2", "#B7BCB0", "#B1BCBC", "#C3AF99", "#AC9D8E", "#C6C1AE"];
    static Vector3[] Pontos(Dicionario f) => f["pontos"].AsGodotArray().Select(v =>
    {
        var a = v.AsGodotArray();
        return new Vector3((float)a[0].AsDouble(), (float)a[1].AsDouble(), (float)a[2].AsDouble());
    }).ToArray();

    public static void Continuacao(Node3D raiz, Dicionario f)
    {
        var pontos = Pontos(f);
        var ferramentas = new[] { new SurfaceTool(), new SurfaceTool() };
        foreach (var ftool in ferramentas) ftool.Begin(Mesh.PrimitiveType.Triangles);
        var st = ferramentas[0];
        var rng = new Random(PlantaRua.Texto(f, "id").Contains("leste") ? 20102061 : 20102062);
        var casas = new MalhaColorida();
        var laterais = new Vector3[pontos.Length];
        for (var i = 0; i < pontos.Length; i++)
        {
            var anterior = pontos[Math.Max(0, i - 1)]; var proximo = pontos[Math.Min(i + 1, pontos.Length - 1)];
            laterais[i] = (proximo - anterior).Normalized().Cross(Vector3.Up).Normalized();
        }
        void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Color cor, Vector3 normal)
        {
            st.SetColor(cor); st.SetNormal(normal);
            foreach (var v in new[] { a, b, c, a, c, d }) st.AddVertex(v);
        }
        for (var i = 0; i < pontos.Length - 1; i++)
        {
            Vector3 P(int indice, float lado, float y) => pontos[indice] + laterais[indice] * lado + Vector3.Up * y;
            void Faixa(float de, float para, float y, string cor)
            {
                st = ferramentas[y == 0 ? 0 : 1];
                Quad(P(i, de, y), P(i + 1, de, y), P(i + 1, para, y), P(i, para, y), new Color(cor), Vector3.Up);
            }
            Faixa(-3, 3, 0, "#515457");
            foreach (var lado in new[] { -1, 1 })
            {
                Faixa(lado < 0 ? -4.8f : 3, lado < 0 ? -3 : 4.8f, 0.15f, "#8C8C88");
                Faixa(lado < 0 ? -3 : 2.7f, lado < 0 ? -2.7f : 3, 0.002f, "#737672");
                Quad(P(i, lado * 3, 0), P(i, lado * 3, 0.15f), P(i + 1, lado * 3, 0.15f), P(i + 1, lado * 3, 0),
                    new Color("#A4A59A"), -laterais[i] * lado);
            }
            var comprimento = pontos[i].DistanceTo(pontos[i + 1]);
            var direcao = (pontos[i + 1] - pontos[i]).Normalized();
            var giro = new Basis(Vector3.Up, Mathf.Atan2(-direcao.Z, direcao.X));
            // Começar fora do lote jogável; variar recuos, alturas e espaçamentos entre telhados.
            for (var s = 5f; s < comprimento - 3; s += 7.4f + (float)rng.NextDouble() * 2.2f)
                foreach (var lado in new[] { -1, 1 })
                {
                    var largura = 5.1f + (float)rng.NextDouble() * 1.6f;
                    var centro = pontos[i] + direcao * s + direcao.Cross(Vector3.Up) * (lado * (8.8f + (float)rng.NextDouble()));
                    Casa(casas, centro, largura, 2.8f + (float)rng.NextDouble() * 2.3f, 6.4f, giro, rng);
                }
        }
        for (var i = 0; i < 2; i++)
        {
            var malha = ferramentas[i].Commit();
            raiz.AddChild(new MeshInstance3D { Name = PlantaRua.Texto(f, "id") + (i == 0 ? "_pista" : "_passeios"), Mesh = malha,
                MaterialOverride = MateriaisRua.PisoMundial(i == 0),
                CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, VisibilityRangeEnd = 800 });
        }
        Adicionar(raiz, casas, PlantaRua.Texto(f, "id") + "_casario");
    }

    static void Casa(MalhaColorida m, Vector3 baseCasa, float largura, float altura, float profundidade, Basis giro, Random rng)
    {
        void Caixa(Vector3 local, Vector3 tamanho, string cor) => m.Caixa(baseCasa + giro * local, tamanho, new Color(cor), giro);
        Caixa(new Vector3(0, altura / 2, 0), new Vector3(largura, altura, profundidade), Cores[rng.Next(Cores.Length)]);
        Caixa(new Vector3(0, altura + 0.09f, 0), new Vector3(largura + 0.16f, 0.18f, profundidade + 0.16f), "#9B9B8F");
        foreach (var z in new[] { -1, 1 })
        {
            Caixa(new Vector3(0, altura + 0.26f, z * profundidade / 2), new Vector3(largura, 0.35f, 0.12f), "#AAA99A");
            foreach (var x in new[] { -0.25f, 0.25f })
                Caixa(new Vector3(x * largura, 1.65f, z * (profundidade / 2 + 0.025f)), new Vector3(0.85f, 1, 0.05f), "#58605D");
        }
        if (rng.Next(3) == 0) Caixa(new Vector3(largura * 0.22f, altura + 0.55f, 0.7f), new Vector3(0.9f, 0.85f, 0.9f), "#547B8D");
        // Uma família recebe telha de cerâmica; as outras mantêm laje com parapeito.
        if (rng.Next(4) == 0)
        {
            var t = new Vector3(largura + 0.35f, 0.1f, profundidade / 2 + 0.25f);
            foreach (var lado in new[] { -1, 1 })
                m.Caixa(baseCasa + giro * new Vector3(0, altura + 0.44f, lado * profundidade / 4), t,
                    new Color("#A17F64"), giro * new Basis(Vector3.Right, lado * 0.13f));
        }
    }

    public static void Quadras(Node3D raiz, Dicionario f, PlantaRua planta)
    {
        var rng = new Random(20102063); var telhados = new MalhaColorida();
        var origem = PlantaRua.Vetor(f, "posicao");
        for (var fileira = 0; fileira < 3; fileira++)
            for (var x = -12f; x < 96; x += 9 + (float)rng.NextDouble() * 3)
                foreach (var lado in new[] { -1, 1 })
                {
                    var centro = origem + new Vector3(x - 40, 0, lado * (23 + fileira * 11 + (float)rng.NextDouble() * 2));
                    Casa(telhados, centro, 6 + (float)rng.NextDouble() * 2, 2.8f + (float)rng.NextDouble() * 2.3f, 7.2f,
                        new Basis(Vector3.Up, (float)(rng.NextDouble() - 0.5) * 0.09f), rng);
                }
        Adicionar(raiz, telhados, "TelhadosAtrasDaQuadra");

        var trajetos = planta.Lista("fundo").Where(d => PlantaRua.Texto(d, "tipo") == "rua_continuacao").Select(Pontos).ToArray();
        bool PertoDaRua(Vector3 p)
        {
            if (p.X >= -1 && p.X <= 81 && Math.Abs(p.Z) < 18) return true;
            foreach (var pontos in trajetos)
                for (var i = 0; i < pontos.Length - 1; i++)
                    if (Geometry3D.GetClosestPointToSegment(p, pontos[i], pontos[i + 1]).DistanceTo(p) < 14) return true;
            return false;
        }
        var folhas = new SurfaceTool(); folhas.Begin(Mesh.PrimitiveType.Triangles);
        foreach (var giro in new[] { 0f, Mathf.Pi / 2, Mathf.Pi / 4 })
        {
            var direcao = new Vector3(Mathf.Cos(giro), 0, Mathf.Sin(giro));
            foreach (var v in new[] { -direcao * 0.3f, Vector3.Up * 0.32f, direcao * 0.3f })
            { folhas.SetNormal(Vector3.Up); folhas.AddVertex(v); }
        }
        var multi = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, UseColors = true,
            Mesh = folhas.Commit(), InstanceCount = 2600 };
        var contagem = 0;
        while (contagem < multi.InstanceCount)
        {
            var p = origem + new Vector3((float)(rng.NextDouble() - 0.5) * 420, -0.2f, (float)(rng.NextDouble() - 0.5) * 170);
            if (PertoDaRua(p)) continue;
            var escala = 0.6f + (float)rng.NextDouble() * 1.4f;
            multi.SetInstanceTransform(contagem, new Transform3D(new Basis(Vector3.Up, (float)rng.NextDouble() * Mathf.Tau).Scaled(Vector3.One * escala), p));
            multi.SetInstanceColor(contagem++, new Color("#65704B").Lightened((float)rng.NextDouble() * 0.12f));
        }
        raiz.AddChild(new MultiMeshInstance3D { Name = "MatoRasteiroDeFundo", Multimesh = multi,
            MaterialOverride = new StandardMaterial3D { VertexColorUseAsAlbedo = true, VertexColorIsSrgb = true, Metallic = 0, Roughness = 1,
                CullMode = BaseMaterial3D.CullModeEnum.Disabled }, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, VisibilityRangeEnd = 500 });
    }

    static void Adicionar(Node3D raiz, MalhaColorida m, string nome)
    {
        var no = m.Criar(); no.Name = nome;
        var material = MateriaisRua.Tileavel("reboco_pintado");
        material.VertexColorUseAsAlbedo = true; material.VertexColorIsSrgb = true;
        no.MaterialOverride = material;
        no.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off; no.VisibilityRangeEnd = 800;
        raiz.AddChild(no);
    }

    public static ShaderMaterial MaterialTerreno() => new()
    {
        Shader = new Shader { Code = """
            shader_type spatial;
            render_mode specular_disabled;
            varying vec3 posicao_mundo;
            float ruido(vec2 p) {
                vec2 i = floor(p); vec2 f = fract(p); f = f*f*(3.0-2.0*f);
                float a = fract(sin(dot(i,vec2(127.1,311.7)))*43758.5453);
                float b = fract(sin(dot(i+vec2(1,0),vec2(127.1,311.7)))*43758.5453);
                float c = fract(sin(dot(i+vec2(0,1),vec2(127.1,311.7)))*43758.5453);
                float d = fract(sin(dot(i+vec2(1,1),vec2(127.1,311.7)))*43758.5453);
                return mix(mix(a,b,f.x),mix(c,d,f.x),f.y);
            }
            void vertex() { posicao_mundo = (MODEL_MATRIX * vec4(VERTEX,1.0)).xyz; }
            void fragment() {
                float manchas = ruido(posicao_mundo.xz*0.11)*0.65 + ruido(posicao_mundo.xz*0.43)*0.35;
                ALBEDO = mix(vec3(0.21,0.245,0.14), vec3(0.35,0.34,0.24),smoothstep(0.25,0.8,manchas));
                ROUGHNESS = 1.0;
            }
            """ }
    };
}
