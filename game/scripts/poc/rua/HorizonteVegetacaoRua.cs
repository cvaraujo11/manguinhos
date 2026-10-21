using System;
using Godot;

namespace Manguinhos.Jogo;

/// <summary>Colina contínua e folhagem compartilhada com a árvore, sem sombras distantes.</summary>
public static class HorizonteVegetacaoRua
{
    public static void RetirarPlataforma(MeshInstance3D castelo)
    {
        var st = new SurfaceTool(); st.Begin(Mesh.PrimitiveType.Triangles);
        var verdes = new[] { new Color("#365935"), new Color("#284528"), new Color("#486E43") };
        var mesh = castelo.Mesh;
        for (var s = 0; s < mesh.GetSurfaceCount(); s++)
        {
            var a = mesh.SurfaceGetArrays(s);
            var vertices = a[(int)Mesh.ArrayType.Vertex].AsVector3Array();
            var normais = a[(int)Mesh.ArrayType.Normal].AsVector3Array();
            var cores = a[(int)Mesh.ArrayType.Color].AsColorArray();
            var indices = a[(int)Mesh.ArrayType.Index].AsInt32Array();
            var n = indices.Length > 0 ? indices.Length : vertices.Length;
            for (var i = 0; i < n; i += 3)
            {
                var primeiro = indices.Length > 0 ? indices[i] : i;
                var verde = false;
                foreach (var cor in verdes) if (cores[primeiro].IsEqualApprox(cor)) verde = true;
                if (verde && vertices[primeiro].Y < 6) continue;
                for (var j = 0; j < 3; j++)
                {
                    var v = indices.Length > 0 ? indices[i + j] : i + j;
                    st.SetNormal(normais[v]); st.SetColor(cores[v]); st.AddVertex(vertices[v]);
                }
            }
        }
        castelo.Mesh = st.Commit();
    }

    public static void Colina(Node3D raiz, Transform3D t, Vector3 tamanho)
    {
        var rng = new Random(20102671);
        float Altura(float x, float z)
        {
            var r = new Vector2(x / (tamanho.X / 2), z / (tamanho.Z / 2)).Length();
            var ondulacao = Mathf.Sin(x * .13f + z * .08f) * 1.1f + Mathf.Cos(z * .16f - x * .04f) * .8f;
            return tamanho.Y * Mathf.Max(0, 1 - r * r) + ondulacao * Mathf.Min(1, r * 3) - .2f;
        }
        Vector3 P(int anel, int setor)
        {
            var r = anel / 16f; var a = setor * Mathf.Tau / 80;
            var ondulacao = 1 + .085f * Mathf.Sin(a * 3 + .4f) + .045f * Mathf.Sin(a * 7);
            var x = Mathf.Cos(a) * r * tamanho.X / 2 * ondulacao;
            var z = Mathf.Sin(a) * r * tamanho.Z / 2 * ondulacao;
            return new Vector3(x, Altura(x, z), z);
        }
        var st = new SurfaceTool(); st.Begin(Mesh.PrimitiveType.Triangles);
        for (var a = 0; a < 16; a++) for (var s = 0; s < 80; s++)
            foreach (var v in new[] { P(a, s), P(a + 1, s + 1), P(a + 1, s), P(a, s), P(a, s + 1), P(a + 1, s + 1) }) st.AddVertex(v);
        st.GenerateNormals();
        raiz.AddChild(new MeshInstance3D { Name = "Colina", Mesh = st.Commit(), Transform = t,
            MaterialOverride = MontadorSala.Cor("#4C5A43"), CastShadow = GeometryInstance3D.ShadowCastingSetting.Off });
        // O mesmo ramo alfa das árvores próximas, em cartões cruzados agrupados; nenhuma esfera.
        var cena = GD.Load<PackedScene>("res://assets/modelos/ia/rua_manguinhos/rua_arvore_calcada.glb");
        if (cena is null) return;
        var arvore = cena.Instantiate<Node3D>();
        BaseMaterial3D? Encontrar(Node no)
        {
            if (no is MeshInstance3D m && m.Mesh is not null)
                for (var i = 0; i < m.Mesh.GetSurfaceCount(); i++)
                    if (m.GetActiveMaterial(i) is BaseMaterial3D mat && mat.Transparency == BaseMaterial3D.TransparencyEnum.AlphaScissor) return mat;
            foreach (var filho in no.GetChildren()) if (Encontrar(filho) is { } mat) return mat;
            return null;
        }
        var original = Encontrar(arvore);
        if (original is null) { arvore.Free(); return; }
        var material = (BaseMaterial3D)original.Duplicate();
        material.VertexColorUseAsAlbedo = true; material.VertexColorIsSrgb = true;
        material.CullMode = BaseMaterial3D.CullModeEnum.Disabled;
        material.NormalEnabled = false; material.AOEnabled = false; material.Roughness = 1;
        var folhas = new SurfaceTool(); folhas.Begin(Mesh.PrimitiveType.Triangles);
        for (var i = 0; i < 96; i++)
        {
            var angulo = (float)rng.NextDouble() * Mathf.Tau;
            var centro = new Vector3((float)(rng.NextDouble() - .5) * 4.5f, (float)rng.NextDouble() * 3.0f, (float)(rng.NextDouble() - .5) * 4.5f);
            var direita = new Vector3(Mathf.Cos(angulo), .12f, Mathf.Sin(angulo)) * (.35f + (float)rng.NextDouble() * .15f);
            var cima = new Vector3(0, .7f + (float)rng.NextDouble() * .3f, 0);
            var v = new[] { centro - direita, centro - direita + cima, centro + direita + cima, centro + direita };
            var uv = new[] { new Vector2(0, 1), new Vector2(0, 0), new Vector2(1, 0), new Vector2(1, 1) };
            var recorte = new Vector2(i % 2 * .5f, i / 2 % 2 * .5f);
            foreach (var k in new[] { 0, 1, 2, 0, 2, 3 })
            { folhas.SetUV(uv[k] * .498f + recorte + Vector2.One * .001f); folhas.SetColor(Colors.White); folhas.SetNormal((Vector3.Up + (v[k] - centro).Normalized() * .3f).Normalized()); folhas.AddVertex(v[k]); }
        }
        var multi = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, UseColors = true, Mesh = folhas.Commit(), InstanceCount = 340 };
        for (var i = 0; i < multi.InstanceCount; i++)
        {
            var a = (float)rng.NextDouble() * Mathf.Tau; var r = Mathf.Sqrt((float)rng.NextDouble()) * .98f;
            var x = Mathf.Cos(a) * r * tamanho.X / 2; var z = Mathf.Sin(a) * r * tamanho.Z / 2;
            // A clareira fica sob a arquitetura; a mata abraça as laterais e a encosta frontal.
            if (Mathf.Abs(x) < 10 && Mathf.Abs(z) < 21) x += Mathf.Sign(x + .001f) * 17;
            var escala = 1.2f + (float)rng.NextDouble() * 1.1f;
            multi.SetInstanceTransform(i, new Transform3D(new Basis(Vector3.Up, (float)rng.NextDouble() * Mathf.Tau).Scaled(Vector3.One * escala), new Vector3(x, Altura(x, z) - .4f, z)));
            multi.SetInstanceColor(i, new Color(.68f + (float)rng.NextDouble() * .2f, .75f + (float)rng.NextDouble() * .15f, .64f, 1));
        }
        raiz.AddChild(new MultiMeshInstance3D { Name = "VegetacaoDistante", Multimesh = multi, Transform = t, MaterialOverride = material,
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, VisibilityRangeEnd = 1400 });
        arvore.Free();
    }
}
