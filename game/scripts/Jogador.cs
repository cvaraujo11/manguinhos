using System;
using Godot;

namespace Manguinhos.Jogo;

/// <summary>Movimento em primeira pessoa e interação com objetos marcados com a meta "interacao".</summary>
public partial class Jogador : CharacterBody3D
{
    const float Velocidade = 2.5f;
    const float Alcance = 1.8f;
    static float FovNormal => Opcoes.Atual.CampoVisao;
    static float MargemMira => Mathf.Tan(Mathf.DegToRad(FovNormal / 2)) / 30;
    static readonly Vector2[] Margens =
    {
        Vector2.Left, Vector2.Right, Vector2.Up, Vector2.Down,
        new(-.707f, -.707f), new(.707f, -.707f), new(-.707f, .707f), new(.707f, .707f),
    };

    Camera3D _camera = null!;
    RayCast3D _raio = null!;
    readonly Mira _mira = new();
    CollisionShape3D? _forma;
    string? _alvo;
    bool _inspecao;
    bool _aguardaSoltar;
    float _gravidade;
    // Ao capturar o mouse (chegada numa cena, fim do carregamento, tela fechada), o sistema manda um salto de movimento
    // que viraria a câmera para o chão ou para a parede. Por um instante depois de ficar livre, o movimento é ignorado.
    const ulong JanelaSemOlhar = 200;
    ulong _ignorarOlharAte;
    bool _estavaOcupado = true;

    /// <summary>Verdadeiro quando uma tela (estação, celular, abertura) tem o foco e o jogador não anda nem olha.</summary>
    public Func<bool> Ocupado { get; set; } = () => false;
    /// <summary>Texto do aviso no centro da tela para o id de interação mirado; null esconde o aviso.</summary>
    public Func<string, string?> TextoDoAlvo { get; set; } = alvo => alvo;

    /// <summary>Quanto a visão girou, em radianos.</summary>
    public event Action<double>? Olhou;
    /// <summary>Quanto o jogador andou no plano do piso, em metros.</summary>
    public event Action<double>? Andou;
    /// <summary>Apertou [E] mirando um objeto; recebe o id da meta "interacao".</summary>
    public event Action<string>? Interagiu;

    public override void _Ready()
    {
        var hud = new CanvasLayer { Name = "Mira" };
        AddChild(hud);
        hud.AddChild(_mira);
        _gravidade = (float)ProjectSettings.GetSetting("physics/3d/default_gravity");
        var forma = new CollisionShape3D { Shape = new CapsuleShape3D { Radius = 0.3f, Height = 1.7f }, Position = new Vector3(0, 0.85f, 0) };
        AddChild(forma);
        _camera = new Camera3D { Position = new Vector3(0, 1.6f, 0), Current = true, Fov = FovNormal };
        AddChild(_camera);
        _raio = new RayCast3D { Enabled = false };
        _raio.AddException(this);
        _camera.AddChild(_raio);
        _ignorarOlharAte = Time.GetTicksMsec() + JanelaSemOlhar;
    }

    void IgnorarOlharUmInstante() => _ignorarOlharAte = Time.GetTicksMsec() + JanelaSemOlhar;

    bool Detectar(Vector3 direcao)
    {
        _raio.TargetPosition = direcao.Normalized() * Alcance;
        _raio.ForceRaycastUpdate();
        if (_raio.GetCollider() is not CollisionObject3D corpo || !corpo.HasMeta("interacao")) return false;
        var id = corpo.GetMeta("interacao").AsString();
        if (string.IsNullOrEmpty(TextoDoAlvo(id))) return false;
        _alvo = id;
        var dono = corpo.ShapeFindOwner(_raio.GetColliderShape());
        _forma = corpo.ShapeOwnerGetOwner(dono) as CollisionShape3D;
        return true;
    }

    void ProcurarAlvo()
    {
        _alvo = null;
        _forma = null;
        if (Ocupado() || Detectar(Vector3.Forward)) return;
        // Aproximadamente 12 px em 720p. Cada raio respeita colisões e o alcance original.
        var margem = MargemMira;
        foreach (var deslocamento in Margens)
            if (Detectar(new Vector3(deslocamento.X * margem, deslocamento.Y * margem, -1))) return;
    }

    public override void _UnhandledInput(InputEvent evento)
    {
        if (Ocupado()) return;

        if (evento is InputEventMouseButton { Pressed: true } && Input.MouseMode != Input.MouseModeEnum.Captured)
        {
            Input.MouseMode = Input.MouseModeEnum.Captured;
            IgnorarOlharUmInstante();
        }

        if (evento is InputEventMouseMotion movimento && Input.MouseMode == Input.MouseModeEnum.Captured
            && Time.GetTicksMsec() >= _ignorarOlharAte)
        {
            var sens = Opcoes.SensibilidadeMouse * (_camera.Fov / FovNormal);
            RotateY(-movimento.Relative.X * sens);
            _camera.RotateX(-movimento.Relative.Y * sens);
            var r = _camera.Rotation;
            r.X = Mathf.Clamp(r.X, -1.4f, 1.4f);
            _camera.Rotation = r;
            Olhou?.Invoke((Mathf.Abs(movimento.Relative.X) + Mathf.Abs(movimento.Relative.Y)) * sens);
        }

        if (evento.IsActionPressed("interagir") && _alvo is { } alvo && !_inspecao && !Input.IsActionPressed("inspecionar"))
        {
            GetViewport().SetInputAsHandled();
            Interagiu?.Invoke(alvo);
        }
    }

    public override void _PhysicsProcess(double delta)
    {
        ProcurarAlvo();
        var v = Velocity;
        if (!IsOnFloor()) v.Y -= _gravidade * (float)delta;

        var entrada = Ocupado() ? Vector2.Zero : Input.GetVector("esquerda", "direita", "frente", "tras");
        var direcao = (Transform.Basis * new Vector3(entrada.X, 0, entrada.Y)).Normalized();
        v.X = direcao.X * Velocidade;
        v.Z = direcao.Z * Velocidade;
        Velocity = v;

        var antes = GlobalPosition;
        MoveAndSlide();
        var passo = GlobalPosition - antes;
        passo.Y = 0;
        if (passo.LengthSquared() > 1e-8f) Andou?.Invoke(passo.Length());
    }

    public override void _Process(double delta)
    {
        var ocupado = Ocupado();
        if (_estavaOcupado && !ocupado) IgnorarOlharUmInstante();
        _estavaOcupado = ocupado;
        var segurando = Input.IsActionPressed("inspecionar");
        if (!segurando) _aguardaSoltar = false;
        else if (ocupado || _inspecao && _alvo is null) _aguardaSoltar = true;
        _inspecao = segurando && !_aguardaSoltar && _alvo is not null;
        var destino = _inspecao ? FovNormal * .6f : FovNormal;
        if (_camera.Fov != destino)
            _camera.Fov = ocupado || Opcoes.Atual.ReduzirMovimento || Mathf.Abs(_camera.Fov - destino) < .01f
                ? destino : Mathf.Lerp(_camera.Fov, destino, 1 - Mathf.Exp(-13 * (float)delta));
        _mira.Visible = !ocupado;
        if (!ocupado)
            _mira.Atualizar(_camera, _forma, _alvo ?? "", _alvo is null ? "" : TextoDoAlvo(_alvo) ?? "", _inspecao);
    }
}
