using System.Collections.Generic;
using Godot;

namespace Manguinhos.Jogo;

/// <summary>Agrupa instâncias da mesma malha/material em células de 16 m, preservando o culling da rua.</summary>
public sealed class LotesRua(Node3D raiz, bool agrupar)
{
    sealed class Lote(Mesh malha, Material? material, bool sombra, bool cores)
    {
        public readonly Mesh Malha = malha;
        public readonly Material? Material = material;
        public readonly bool Sombra = sombra, Cores = cores;
        public readonly List<(Transform3D transformacao, Color cor)> Instancias = [];
    }
    readonly Dictionary<string, Lote> _lotes = [];
    readonly BoxMesh _caixa = new() { Size = Vector3.One };
    readonly StandardMaterial3D _cor = new() { VertexColorUseAsAlbedo = true, VertexColorIsSrgb = true, Metallic = 0, Roughness = 0.88f };
    public int Instancias { get; private set; }
    public int Grupos { get; private set; }

    public void Caixa(Vector3 centro, Vector3 tamanho, Color cor, Basis? giro = null, bool sombra = true) =>
        Adicionar(_caixa, _cor, new Transform3D((giro ?? Basis.Identity).Scaled(tamanho), centro), sombra, cor);

    public void Adicionar(Mesh malha, Material? material, Transform3D t, bool sombra, Color? cor = null)
    {
        Instancias++;
        if (!agrupar)
        {
            raiz.AddChild(new MeshInstance3D { Mesh = malha, MaterialOverride = cor.HasValue && material == _cor ?
                new StandardMaterial3D { AlbedoColor = cor.Value, Metallic = 0, Roughness = 0.88f } : material,
                Transform = t, CastShadow = sombra ? GeometryInstance3D.ShadowCastingSetting.On : GeometryInstance3D.ShadowCastingSetting.Off });
            return;
        }
        var chave = $"{malha.GetInstanceId()}:{material?.GetInstanceId()}:{sombra}:{cor.HasValue}:{Mathf.FloorToInt(t.Origin.X / 16)}:{Mathf.FloorToInt(t.Origin.Z / 32)}";
        if (!_lotes.TryGetValue(chave, out var lote))
            _lotes[chave] = lote = new Lote(malha, material, sombra, cor.HasValue);
        lote.Instancias.Add((t, cor ?? Colors.White));
    }

    public void Concluir()
    {
        foreach (var lote in _lotes.Values)
        {
            var multi = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, UseColors = lote.Cores,
                Mesh = lote.Malha, InstanceCount = lote.Instancias.Count };
            for (var i = 0; i < lote.Instancias.Count; i++)
            {
                multi.SetInstanceTransform(i, lote.Instancias[i].transformacao);
                if (lote.Cores) multi.SetInstanceColor(i, lote.Instancias[i].cor);
            }
            raiz.AddChild(new MultiMeshInstance3D { Name = $"Lote_{Grupos++}", Multimesh = multi, MaterialOverride = lote.Material,
                CastShadow = lote.Sombra ? GeometryInstance3D.ShadowCastingSetting.On : GeometryInstance3D.ShadowCastingSetting.Off });
        }
        GD.Print($"RUA_LOTES agrupamento={agrupar} instancias={Instancias} grupos={Grupos}");
    }
}
