using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using Godot;

namespace Manguinhos.Jogo;

/// <summary>Conferência no motor dos modelos importados, apoio, materiais e passagem. Só roda sob argumento explícito.</summary>
public partial class InspecaoRua : Node
{
    static IEnumerable<Node> Descendentes(Node no)
    {
        yield return no;
        foreach (var filho in no.GetChildren()) foreach (var item in Descendentes(filho)) yield return item;
    }
    static IEnumerable<Vector3> VerticesMundiais(MeshInstance3D m)
    {
        if (m.Mesh is null) yield break;
        for (var i = 0; i < m.Mesh.GetSurfaceCount(); i++)
            foreach (var v in m.Mesh.SurfaceGetArrays(i)[(int)Mesh.ArrayType.Vertex].AsVector3Array()) yield return m.GlobalTransform * v;
    }
    static IEnumerable<Vector3[]> TriangulosMundiais(MeshInstance3D m)
    {
        if (m.Mesh is null) yield break;
        for (var i = 0; i < m.Mesh.GetSurfaceCount(); i++)
        {
            var arrays = m.Mesh.SurfaceGetArrays(i);
            var vertices = arrays[(int)Mesh.ArrayType.Vertex].AsVector3Array();
            var indices = arrays[(int)Mesh.ArrayType.Index].AsInt32Array();
            if (indices.Length == 0) indices = Enumerable.Range(0, vertices.Length).ToArray();
            for (var j = 0; j + 2 < indices.Length; j += 3)
                yield return [m.GlobalTransform * vertices[indices[j]], m.GlobalTransform * vertices[indices[j + 1]], m.GlobalTransform * vertices[indices[j + 2]]];
        }
    }
    static float[] V(Vector3 p) => [p.X, p.Y, p.Z];
    public async void Iniciar(Node3D raiz, PlantaRua planta, string caminho)
    {
        try
        {
            for (var i = 0; i < 3; i++) await ToSignal(GetTree(), SceneTree.SignalName.PhysicsFrame);
            var mundo = raiz.GetWorld3D().DirectSpaceState;
            var objetos = Descendentes(raiz).OfType<CollisionObject3D>().ToArray();
            var instancias = new List<object>(); var falhas = new List<string>();
            foreach (var no in raiz.GetChildren().OfType<Node3D>().Where(n => n.HasMeta("asset_rua")))
            {
                var malhas = Descendentes(no).OfType<MeshInstance3D>().Where(m => m.Mesh is not null).ToArray();
                var caixa = malhas.Select(m => m.GlobalTransform * m.Mesh!.GetAabb()).Aggregate((a, b) => a.Merge(b));
                var asset = no.GetMeta("asset_rua").AsString();
                var inspecaoB = asset.StartsWith("rua_casa_") || asset.StartsWith("rua_pavimento_") || asset.StartsWith("rua_muro_") || asset.StartsWith("rua_portao_") || asset == "rua_poste";
                var formas = Descendentes(no).OfType<CollisionShape3D>().Where(f => !f.Disabled && f.Shape is not null).ToArray();
                var materiais = new List<object>();
                foreach (var m in malhas)
                    for (var i = 0; i < m.Mesh!.GetSurfaceCount(); i++)
                        if (m.GetActiveMaterial(i) is BaseMaterial3D mat)
                            materiais.Add(new { nome = mat.ResourceName, transparencia = mat.Transparency.ToString(),
                                alpha_scissor = mat.AlphaScissorThreshold, culling = mat.CullMode.ToString(),
                                metallic = mat.Metallic, normal = mat.NormalEnabled });
                        else if (m.GetActiveMaterial(i) is ShaderMaterial shader)
                            materiais.Add(new { nome = shader.ResourceName, transparencia = "Opaco", normal = shader.GetShaderParameter("mapa_normal").AsGodotObject() is Texture2D,
                                orm = shader.GetShaderParameter("mapa_orm").AsGodotObject() is Texture2D,
                                albedo = shader.GetShaderParameter("mapa_albedo").AsGodotObject() is Texture2D,
                                pavimento_metrico = shader.GetShaderParameter("pavimento").AsBool() });
                var provas = new List<object>();
                foreach (var forma in formas)
                {
                    var corpo = forma.GetParent();
                    while (corpo is not CollisionObject3D && corpo.GetParent() is not null) corpo = corpo.GetParent();
                    if (corpo is not CollisionObject3D colisao) continue;
                    var exclusoes = new Godot.Collections.Array<Rid>(objetos.Where(o => o != colisao).Select(o => o.GetRid()));
                    using var malhaForma = forma.Shape!.GetDebugMesh();
                    var aabb = forma.GlobalTransform * malhaForma.GetAabb();
                    var consulta = new PhysicsShapeQueryParameters3D
                    {
                        Shape = new CapsuleShape3D { Radius = 0.3f, Height = 1.7f },
                        Transform = new Transform3D(Basis.Identity, new Vector3(aabb.GetCenter().X, no.GlobalPosition.Y + 0.88f, aabb.End.Z + 0.4f)),
                        Motion = new Vector3(0, 0, -aabb.Size.Z - 0.8f), Exclude = exclusoes, Margin = 0.001f,
                    };
                    var metodo = "capsula_frontal";
                    if (inspecaoB)
                    {
                        // A caixa física pode ser piso ou parede lateral: varrer sua menor dimensão.
                        var eixo = aabb.Size.Y <= aabb.Size.X && aabb.Size.Y <= aabb.Size.Z ? Vector3.Up :
                            aabb.Size.X <= aabb.Size.Z ? Vector3.Right : Vector3.Back;
                        var largura = Mathf.Abs(eixo.Dot(aabb.Size));
                        consulta.Shape = new SphereShape3D { Radius = 0.05f };
                        consulta.Transform = new Transform3D(Basis.Identity, aabb.GetCenter() + eixo * (largura / 2 + 0.2f));
                        consulta.Motion = -eixo * (largura + 0.4f);
                        metodo = "esfera_menor_eixo";
                    }
                    var fracao = mundo.CastMotion(consulta);
                    var bloqueou = fracao.Length == 2 && fracao[0] < 0.999f;
                    provas.Add(new { corpo = colisao.Name.ToString(), forma = forma.Shape.GetType().Name,
                        min = V(aabb.Position), max = V(aabb.End), metodo, movimento_bloqueado = bloqueou,
                        fracao_segura = fracao.Length > 0 ? fracao[0] : -1 });
                    if (!bloqueou) falhas.Add($"{no.Name}/{colisao.Name}: varredura não bloqueada");
                }
                var baseEsperada = no.GlobalPosition.Y;
                var diferenca = caixa.Position.Y - baseEsperada;
                if (Math.Abs(diferenca) > 0.025f) falhas.Add($"{no.Name}: base visual difere {diferenca:F4} m");
                instancias.Add(new { id = no.Name.ToString(), asset = no.GetMeta("asset_rua").AsString(),
                    posicao = V(no.GlobalPosition), rotacao = V(no.GlobalRotationDegrees),
                    min = V(caixa.Position), max = V(caixa.End), tamanho = V(caixa.Size),
                    piso_esperado_y = baseEsperada, diferenca_base_m = diferenca,
                    tom = new[] { no.GetMeta("tom_rua", Colors.White).AsColor().R, no.GetMeta("tom_rua", Colors.White).AsColor().G, no.GetMeta("tom_rua", Colors.White).AsColor().B }, materiais, colisoes = provas });
            }
            var invasoes = new List<object>();
            var excluirJogador = new Godot.Collections.Array<Rid>(objetos.OfType<CharacterBody3D>().Select(c => c.GetRid()));
            foreach (var lado in new[] { -1, 1 })
                for (var x = 0.5f; x <= 79.5f; x += 0.5f)
                {
                    var consulta = new PhysicsShapeQueryParameters3D { Shape = new BoxShape3D { Size = new Vector3(0.5f, 1.65f, 1.2f) },
                        Transform = new Transform3D(Basis.Identity, new Vector3(x, 0.995f, lado * 3.65f)), Exclude = excluirJogador, Margin = 0.001f };
                    var contatos = mundo.IntersectShape(consulta);
                    if (contatos.Count > 0)
                    {
                        invasoes.Add(new { x, z = lado * 3.65f, contatos = contatos.Count });
                        falhas.Add($"Passagem de 1,2 m obstruída em {x}/{lado * 3.65f}");
                    }
                }
            var apoios = new List<object>();
            foreach (var p in planta.Lista("pecas").Where(p => p.ContainsKey("apoio_laje_local_m")))
            {
                var acessorio = raiz.GetNode<Node3D>(PlantaRua.Texto(p, "id"));
                var casa = raiz.GetNode<Node3D>(PlantaRua.Texto(p, "lote") + "_casa");
                var pontos = Descendentes(acessorio).OfType<MeshInstance3D>().SelectMany(VerticesMundiais).ToArray();
                var baseY = pontos.Min(v => v.Y);
                var pes = pontos.Where(v => v.Y < baseY + 0.003f).DistinctBy(v => new Vector2(Mathf.Snapped(v.X, 0.01f), Mathf.Snapped(v.Z, 0.01f))).ToArray();
                var triangulos = Descendentes(casa).OfType<MeshInstance3D>().SelectMany(TriangulosMundiais).ToArray();
                var maxDesvio = 0f; var semApoio = 0;
                foreach (var pe in pes)
                {
                    var altura = float.NegativeInfinity;
                    foreach (var tri in triangulos)
                    {
                        var encontro = Geometry3D.SegmentIntersectsTriangle(pe + Vector3.Up * 0.025f, pe - Vector3.Up * 1.2f, tri[0], tri[1], tri[2]);
                        if (encontro.VariantType == Variant.Type.Vector3) altura = Math.Max(altura, encontro.AsVector3().Y);
                    }
                    if (float.IsNegativeInfinity(altura)) semApoio++;
                    else maxDesvio = Math.Max(maxDesvio, Math.Abs(pe.Y - altura));
                }
                if (semApoio > 0 || maxDesvio > 0.025f) falhas.Add($"{acessorio.Name}: apoio de laje ausente={semApoio}, desvio={maxDesvio:F3}");
                apoios.Add(new { id = acessorio.Name.ToString(), casa = casa.Name.ToString(), pes = pes.Length, sem_apoio = semApoio, desvio_max_m = maxDesvio, base_y = baseY });
            }
            var emendas = new List<object>();
            for (var x = 8; x < 80; x += 8)
                foreach (var dx in new[] { -0.002f, 0.002f })
                    foreach (var z in new[] { -4.5f, -3.7f, -3.2f, -2f, 0f, 2f, 3.2f, 3.7f, 4.5f })
                    {
                        var raio = PhysicsRayQueryParameters3D.Create(new Vector3(x + dx, 0.5f, z), new Vector3(x + dx, -0.2f, z));
                        raio.Exclude = excluirJogador;
                        var contato = mundo.IntersectRay(raio);
                        var esperado = Math.Abs(z) > 3 ? 0.15f : 0;
                        var y = contato.Count > 0 ? contato["position"].AsVector3().Y : -99;
                        if (Math.Abs(y - esperado) > 0.005f) falhas.Add($"Emenda de pavimento em {x + dx}/{z}: Y={y}");
                        emendas.Add(new { x = x + dx, z, y, esperado_y = esperado });
                    }
            var resultado = new { data_utc = DateTime.UtcNow.ToString("O"), instancias, apoios, emendas,
                passagem = new { largura_m = 1.2, altura_m = 1.65, x_min = 0.25, x_max = 79.75, amostras = 318, invasoes }, falhas };
            var json = JsonSerializer.Serialize(resultado, new JsonSerializerOptions { WriteIndented = true });
            var erro = DirAccess.MakeDirRecursiveAbsolute(ProjectSettings.GlobalizePath(caminho.GetBaseDir()));
            using var arquivo = FileAccess.Open(caminho, FileAccess.ModeFlags.Write)
                ?? throw new InvalidOperationException($"Não salvou inspeção: {FileAccess.GetOpenError()}; pasta {erro}");
            arquivo.StoreString(json);
            GD.Print($"RUA_INSPECAO instancias={instancias.Count} falhas={falhas.Count} passagem_amostras=318 arquivo={caminho}");
            foreach (var falha in falhas) GD.Print("RUA_INSPECAO_PENDENCIA " + falha);
        }
        catch (Exception erro) { GD.PushError($"RUA_INSPECAO_FALHOU {erro}"); }
    }
}
