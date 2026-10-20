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
                var formas = Descendentes(no).OfType<CollisionShape3D>().Where(f => !f.Disabled && f.Shape is not null).ToArray();
                var materiais = new List<object>();
                foreach (var m in malhas)
                    for (var i = 0; i < m.Mesh!.GetSurfaceCount(); i++)
                        if (m.GetActiveMaterial(i) is BaseMaterial3D mat)
                            materiais.Add(new { nome = mat.ResourceName, transparencia = mat.Transparency.ToString(),
                                alpha_scissor = mat.AlphaScissorThreshold, culling = mat.CullMode.ToString(),
                                metallic = mat.Metallic, normal = mat.NormalEnabled });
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
                    var fracao = mundo.CastMotion(consulta);
                    var bloqueou = fracao.Length == 2 && fracao[0] < 0.999f;
                    provas.Add(new { corpo = colisao.Name.ToString(), forma = forma.Shape.GetType().Name,
                        min = V(aabb.Position), max = V(aabb.End), capsula_bloqueada = bloqueou,
                        fracao_segura = fracao.Length > 0 ? fracao[0] : -1 });
                    if (!bloqueou) falhas.Add($"{no.Name}/{colisao.Name}: cápsula não bloqueada");
                }
                var baseEsperada = no.GlobalPosition.Y;
                var diferenca = caixa.Position.Y - baseEsperada;
                if (Math.Abs(diferenca) > 0.025f) falhas.Add($"{no.Name}: base visual difere {diferenca:F4} m");
                instancias.Add(new { id = no.Name.ToString(), asset = no.GetMeta("asset_rua").AsString(),
                    posicao = V(no.GlobalPosition), rotacao = V(no.GlobalRotationDegrees),
                    min = V(caixa.Position), max = V(caixa.End), tamanho = V(caixa.Size),
                    piso_esperado_y = baseEsperada, diferenca_base_m = diferenca,
                    materiais, colisoes = provas });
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
            var resultado = new { data_utc = DateTime.UtcNow.ToString("O"), instancias,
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
