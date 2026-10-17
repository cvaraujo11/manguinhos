using Godot;

namespace Manguinhos.Jogo;

/// <summary>Movimento em primeira pessoa e interação com objetos marcados com a meta "interacao".</summary>
public partial class Jogador : CharacterBody3D
{
    const float Velocidade = 2.5f;
    const float Sensibilidade = 0.0025f;

    Camera3D _camera = null!;
    RayCast3D _raio = null!;
    Label _aviso = null!;
    Estacao _estacao = null!;
    float _gravidade;

    public void Configurar(Label aviso, Estacao estacao)
    {
        _aviso = aviso;
        _estacao = estacao;
    }

    public override void _Ready()
    {
        _gravidade = (float)ProjectSettings.GetSetting("physics/3d/default_gravity");
        var forma = new CollisionShape3D { Shape = new CapsuleShape3D { Radius = 0.3f, Height = 1.7f }, Position = new Vector3(0, 0.85f, 0) };
        AddChild(forma);
        _camera = new Camera3D { Position = new Vector3(0, 1.6f, 0), Current = true, Fov = 70 };
        AddChild(_camera);
        _raio = new RayCast3D { TargetPosition = new Vector3(0, 0, -1.8f) };
        _raio.AddException(this);
        _camera.AddChild(_raio);
        Input.MouseMode = Input.MouseModeEnum.Captured;
    }

    string? Alvo() =>
        _raio.IsColliding() && _raio.GetCollider() is Node n && n.HasMeta("interacao") ? n.GetMeta("interacao").AsString() : null;

    public override void _UnhandledInput(InputEvent evento)
    {
        if (_estacao.Aberta) return;

        if (evento is InputEventMouseButton { Pressed: true } && Input.MouseMode != Input.MouseModeEnum.Captured)
            Input.MouseMode = Input.MouseModeEnum.Captured;

        if (evento is InputEventMouseMotion movimento && Input.MouseMode == Input.MouseModeEnum.Captured)
        {
            RotateY(-movimento.Relative.X * Sensibilidade);
            _camera.RotateX(-movimento.Relative.Y * Sensibilidade);
            var r = _camera.Rotation;
            r.X = Mathf.Clamp(r.X, -1.4f, 1.4f);
            _camera.Rotation = r;
        }

        if (evento.IsActionPressed("interagir") && Alvo() == "computador")
        {
            GetViewport().SetInputAsHandled();
            _estacao.Abrir();
        }
    }

    public override void _PhysicsProcess(double delta)
    {
        var v = Velocity;
        if (!IsOnFloor()) v.Y -= _gravidade * (float)delta;

        var entrada = _estacao.Aberta ? Vector2.Zero : Input.GetVector("esquerda", "direita", "frente", "tras");
        var direcao = (Transform.Basis * new Vector3(entrada.X, 0, entrada.Y)).Normalized();
        v.X = direcao.X * Velocidade;
        v.Z = direcao.Z * Velocidade;
        Velocity = v;
        MoveAndSlide();
    }

    public override void _Process(double delta)
    {
        _aviso.Text = !_estacao.Aberta && Alvo() is { } alvo
            ? alvo == "computador" ? "[E] Usar o computador" : alvo
            : "";
    }
}
