using Godot;

namespace Manguinhos.Jogo;

/// <summary>O feixe e a poeira usam o mesmo vão e a mesma direção da luz que projeta a grade.</summary>
public sealed class LuzJanela
{
    readonly MeshInstance3D _feixe;
    readonly MultiMeshInstance3D _poeira;
    readonly ShaderMaterial _ar = new() { Shader = GD.Load<Shader>("res://shaders/feixe.gdshader") };
    readonly ShaderMaterial _pontos = new() { Shader = GD.Load<Shader>("res://shaders/poeira.gdshader") };
    float _forca;

    public LuzJanela(Node3D quarto)
    {
        _feixe = new MeshInstance3D
        {
            Name = "FeixeJanela", Mesh = new BoxMesh { Size = new Vector3(4, 2.6f, 3.4f) },
            Position = new Vector3(0, 1.3f, 0), MaterialOverride = _ar,
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
        };
        quarto.AddChild(_feixe);
        var pontos = new MultiMesh
        {
            TransformFormat = MultiMesh.TransformFormatEnum.Transform3D,
            Mesh = new QuadMesh { Size = new Vector2(.005f, .005f), Material = _pontos },
            InstanceCount = 64,
            CustomAabb = new Aabb(new Vector3(-2, 0, -1.7f), new Vector3(4, 2.6f, 3.4f)),
        };
        var rng = new RandomNumberGenerator { Seed = 517 };
        for (var i = 0; i < pontos.InstanceCount; i++)
        {
            var origem = new Vector3(rng.RandfRange(-1.9f, .65f), rng.RandfRange(1.12f, 2f), rng.RandfRange(-.79f, .19f));
            pontos.SetInstanceTransform(i, new Transform3D(Basis.Identity, origem));
        }
        _poeira = new MultiMeshInstance3D
        {
            Name = "PoeiraJanela", Multimesh = pontos,
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
        };
        quarto.AddChild(_poeira);
    }

    public void Projetar(Vector3 direcao, Color cor, float energia)
    {
        // Deslocamento vertical e lateral por metro desde a parede esquerda.
        var declive = new Vector2(direcao.Y, direcao.Z) / Mathf.Max(0.1f, direcao.X);
        _forca = energia * Mathf.SmoothStep(.12f, .48f, energia);
        _ar.SetShaderParameter("declive", declive);
        _pontos.SetShaderParameter("declive", declive);
        _ar.SetShaderParameter("sol", cor * _forca);
        _pontos.SetShaderParameter("sol", cor * _forca);
        AtualizarPerfil();
    }

    public void AtualizarPerfil()
    {
        _feixe.Visible = Iluminacao.Forward && !Opcoes.Atual.Leve && _forca > .01f;
        _poeira.Visible = _feixe.Visible && !Opcoes.Atual.ReduzirMovimento;
    }
}
