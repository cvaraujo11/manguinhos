using Godot;

namespace Manguinhos.Jogo;

/// <summary>
/// Junta muitas caixas coloridas numa malha só, com a cor no vértice: uma chamada de desenho para um casario inteiro.
/// Serve para o que fica longe ou não precisa de colisão (fachadas, juntas do piso). Medidas em metros.
/// </summary>
public sealed class MalhaColorida
{
    readonly SurfaceTool _malha = new();
    int _caixas;

    public MalhaColorida() => _malha.Begin(Mesh.PrimitiveType.Triangles);

    /// <summary>Caixa com centro, tamanho e cor; <paramref name="giro"/> gira a caixa em torno do centro dela.</summary>
    public void Caixa(Vector3 centro, Vector3 tamanho, Color cor, Basis? giro = null)
    {
        var b = giro ?? Basis.Identity;
        var meio = tamanho / 2;
        foreach (var n in new[] { Vector3.Right, Vector3.Left, Vector3.Up, Vector3.Down, Vector3.Back, Vector3.Forward })
        {
            // u × v = n; vistos de frente, os triângulos vão no sentido horário (frente no Godot).
            var v = Mathf.Abs(n.Y) > 0.5f ? Vector3.Forward : Vector3.Up;
            var u = v.Cross(n);
            var c = n * meio.Abs().Dot(n.Abs());
            var du = u * meio.Abs().Dot(u.Abs());
            var dv = v * meio.Abs().Dot(v.Abs());
            Vector3 P(float a, float d) => centro + b * (c + du * a + dv * d);
            _malha.SetColor(cor);
            _malha.SetNormal((b * n).Normalized());
            foreach (var p in new[] { P(-1, -1), P(1, -1), P(1, 1), P(-1, -1), P(1, 1), P(-1, 1) })
                _malha.AddVertex(p);
        }
        _caixas++;
    }

    /// <summary>Nó com a malha pronta; vazio quando nenhuma caixa foi posta.</summary>
    public MeshInstance3D Criar(float aspereza = 0.9f)
    {
        var no = new MeshInstance3D();
        if (_caixas == 0)
            return no;
        no.Mesh = _malha.Commit();
        no.MaterialOverride = new StandardMaterial3D { VertexColorUseAsAlbedo = true, VertexColorIsSrgb = true, Roughness = aspereza };
        return no;
    }
}
