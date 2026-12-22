using Godot;
using Manguinhos.Motor;

namespace Manguinhos.Jogo;

/// <summary>O cabo acompanha o conector entre a prateleira e a sobra enrolada no piso.</summary>
public partial class CaboRede : Node3D
{
    const int Partes = 28;
    readonly MeshInstance3D[] _curva = new MeshInstance3D[Partes];
    Node3D _plugue = null!, _trava = null!;
    Vector3 _base, _porta;
    bool? _ligado;
    float _curso, _destino;

    public void Montar(Node3D gabinete, Node3D roteador, Node3D paredeFundo)
    {
        var azul = new StandardMaterial3D { AlbedoColor = Paleta.AzulCaixaDagua, Roughness = .6f };
        var g = gabinete.GlobalPosition;
        var r = roteador.GlobalPosition;
        var z = paredeFundo.GlobalPosition.Z + .08f;
        _base = new(r.X - .2f, .012f, r.Z + .22f);
        _porta = r + new Vector3(-.093f, 0, .095f);
        var a = new Vector3(g.X, g.Y - .1f, z);
        var b = new Vector3(g.X, _base.Y, z);
        var c = new Vector3(_base.X, _base.Y, z);
        var tubo = new CylinderMesh { Height = 1, TopRadius = .006f, BottomRadius = .006f, RadialSegments = 6, Rings = 1 };
        MeshInstance3D Trecho()
        {
            var no = new MeshInstance3D { Mesh = tubo, MaterialOverride = azul };
            AddChild(no);
            return no;
        }
        Esticar(Trecho(), a, b);
        Esticar(Trecho(), b, c);
        Esticar(Trecho(), c, _base);
        for (int i = 0; i < Partes; i++) _curva[i] = Trecho();

        _plugue = new Node3D { Name = "Conector" };
        AddChild(_plugue);
        _plugue.AddChild(new MeshInstance3D { Mesh = new BoxMesh { Size = new(.029f,.019f,.045f) }, MaterialOverride = azul });
        _trava = new MeshInstance3D
        {
            Name = "TravaSolta", Mesh = new BoxMesh { Size = new(.015f,.005f,.028f) },
            MaterialOverride = new StandardMaterial3D { AlbedoColor = Paleta.PlasticoBranco }
        };
        AddChild(_trava);
    }

    public void Atualizar(Mundo mundo)
    {
        if (_ligado == mundo.CaboPcConectado) return;
        var imediato = _ligado is null || Opcoes.Atual.ReduzirMovimento;
        _ligado = mundo.CaboPcConectado;
        _trava.Visible = !_ligado.Value;
        _destino = _ligado.Value ? 1 : 0;
        if (imediato) Posicionar(_destino);
        SetProcess(!imediato);
    }

    public void Restaurar()
    {
        Posicionar(_destino);
        SetProcess(false);
    }

    public override void _Process(double delta)
    {
        Posicionar(Opcoes.Atual.ReduzirMovimento ? _destino : Mathf.MoveToward(_curso, _destino, (float)delta / .55f));
        if (_curso == _destino) SetProcess(false);
    }

    void Posicionar(float curso)
    {
        _curso = curso;
        var t = Mathf.SmoothStep(0, 1, curso);
        var anterior = _base;
        for (int i = 1; i <= Partes; i++)
        {
            var u = (float)i / Partes;
            var angulo = 2.45f * Mathf.Pi * u;
            var solto = _base + new Vector3(.175f * Mathf.Sin(angulo), .005f * u, .175f * (1 - Mathf.Cos(angulo)) + .06f*u);
            var ligado = _base.Lerp(_porta, u) + new Vector3(-.055f, 0, .14f) * Mathf.Sin(Mathf.Pi * u);
            var ponto = solto.Lerp(ligado, t) + Vector3.Back * (.15f * Mathf.Sin(Mathf.Pi*t) * u);
            Esticar(_curva[i-1], anterior, ponto);
            anterior = ponto;
        }
        _plugue.Position = anterior;
        _trava.Position = anterior + Vector3.Up * .012f;
    }

    static void Esticar(Node3D parte, Vector3 a, Vector3 b)
    {
        var eixo = b - a;
        var giro = new Basis(new Quaternion(Vector3.Up, eixo.Normalized()));
        parte.Transform = new Transform3D(giro * Basis.FromScale(new Vector3(1, eixo.Length()+.003f, 1)), (a+b)/2);
    }
}
