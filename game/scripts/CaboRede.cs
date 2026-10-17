using Godot;
using Manguinhos.Motor;

namespace Manguinhos.Jogo;

/// <summary>
/// Cabo de rede azul do computador ao roteador, em caixas finas provisórias. Acha os nós "Gabinete",
/// "Roteador" e "ParedeFundo" do quarto pelo nome, para continuar funcionando quando o quarto for remodelado.
/// Solto, o último trecho some e a ponta fica no chão perto da prateleira.
/// </summary>
public partial class CaboRede : Node3D
{
    const float Espessura = 0.012f;
    const float Chao = 0.01f;

    Node3D _subida = null!;
    MeshInstance3D _ponta = null!;

    public void Montar(Node3D gabinete, Node3D roteador, Node3D paredeFundo)
    {
        var material = new StandardMaterial3D { AlbedoColor = Paleta.AzulCaixaDagua, Roughness = 0.6f };
        var g = gabinete.GlobalPosition;
        var r = roteador.GlobalPosition;
        var zParede = paredeFundo.GlobalPosition.Z + 0.05f + 0.03f;   // corre rente à face da parede (0,1 m de espessura)
        var xLateral = r.X - 0.15f;

        var a = new Vector3(g.X, g.Y - 0.1f, zParede);
        var b = new Vector3(g.X, Chao, zParede);
        var c = new Vector3(xLateral, Chao, zParede);
        var d = new Vector3(xLateral, Chao, r.Z);
        var e = new Vector3(xLateral, r.Y, r.Z);

        AddChild(Segmento(a, b, material));
        AddChild(Segmento(b, c, material));
        AddChild(Segmento(c, d, material));

        _subida = new Node3D();
        _subida.AddChild(Segmento(d, e, material));
        _subida.AddChild(Segmento(e, r, material));
        AddChild(_subida);

        _ponta = new MeshInstance3D
        {
            Mesh = new BoxMesh { Size = new Vector3(0.03f, 0.02f, 0.05f) },
            MaterialOverride = material,
            Position = d + new Vector3(0.12f, 0.01f, 0.18f),
        };
        AddChild(_ponta);
    }

    public void Atualizar(Mundo mundo)
    {
        _subida.Visible = mundo.CaboPcConectado;
        _ponta.Visible = !mundo.CaboPcConectado;
    }

    /// <summary>Trecho reto entre dois pontos que diferem em um só eixo.</summary>
    static MeshInstance3D Segmento(Vector3 de, Vector3 ate, Material material)
    {
        var tamanho = (ate - de).Abs() + new Vector3(Espessura, Espessura, Espessura);
        return new MeshInstance3D { Mesh = new BoxMesh { Size = tamanho }, MaterialOverride = material, Position = (de + ate) / 2 };
    }
}
