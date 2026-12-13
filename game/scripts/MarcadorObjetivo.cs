using Godot;
using Manguinhos.Motor;

namespace Manguinhos.Jogo;

/// <summary>Projeta o ponto de interação no HUD. Não altera o alcance nem captura a mira.</summary>
public partial class MarcadorObjetivo : Control
{
    Node3D? _ponto;
    string _nome = "";
    Vector2 _centro;
    float _distancia;
    string _texto = "";
    float _meio;
    readonly Vector2[] _seta = new Vector2[3];
    int _lado;

    public override void _Ready()
    {
        MouseFilter = MouseFilterEnum.Ignore;
        SetAnchorsPreset(LayoutPreset.FullRect);
        Visible = false;
        SetProcess(false);
    }

    public void Apontar(AlvoGuia? alvo)
    {
        Visible = false;
        SetProcess(false);
        _ponto = null;
        _texto = "";
        if (alvo is null || GetTree().CurrentScene is not { } cena) return;
        var (id, nome) = alvo switch
        {
            AlvoGuia.Computador => ("computador", "Computador"),
            AlvoGuia.Roteador => ("roteador", "Roteador"),
            AlvoGuia.Cama => ("cama", "Cama"),
            AlvoGuia.Simulado => ("simulado", "Aviso da sala 204"),
            AlvoGuia.Impressora => ("impressora", "Impressora"),
            AlvoGuia.Pc05 => ("pc05", "PC 05"),
            AlvoGuia.Pc07 => ("pc07", "PC 07"),
            AlvoGuia.Wifi => ("wifi", "Wi-Fi"),
            AlvoGuia.Tela => ("tela", "Tela de projeção"),
            _ => ("", ""),
        };
        if (cena.GetNodeOrNull<Node3D>("PassagemParaQuarto") is { } passagem)
        {
            _ponto = passagem;
            _nome = "Quarto";
            SetProcess(true);
            return;
        }
        _nome = nome;
        foreach (var filho in cena.GetChildren())
        {
            if (filho is not Node3D corpo || !corpo.HasMeta("interacao") || corpo.GetMeta("interacao").AsString() != id) continue;
            _ponto = corpo;
            // No quarto, tanto o gabinete quanto o monitor abrem o PC.
            if (corpo.Name != "Gabinete") break;
        }
        SetProcess(_ponto is not null);
    }

    public override void _Process(double delta)
    {
        var camera = GetViewport().GetCamera3D();
        if (!IsInstanceValid(_ponto) || camera is null)
        {
            Visible = false;
            return;
        }
        var ponto = _ponto!.GlobalPosition;
        var local = camera.ToLocal(ponto);
        var distancia = Mathf.Snapped(local.Length(), 0.1f);
        if (_distancia != distancia || _texto.Length == 0)
        {
            _distancia = distancia;
            _texto = $"{_nome}  ·  {_distancia:0.0} m";
            _meio = Paleta.AdwaitaSansNegrito.GetStringSize(_texto, fontSize: 15).X / 2;
        }
        var margem = _meio + 38;
        var tela = GetViewport().GetVisibleRect().Size;
        var atras = camera.IsPositionBehind(ponto);
        var pos = atras ? tela / 2 : camera.UnprojectPosition(ponto);
        _lado = atras || pos.X < margem || pos.X > tela.X - margem ? (local.X < 0 ? -1 : 1) : 0;
        _centro = _lado != 0 ? new Vector2(_lado < 0 ? margem : tela.X - margem, tela.Y * 0.52f)
            : new Vector2(pos.X, Mathf.Clamp(pos.Y - 52, 48, tela.Y - 116));
        if (_centro.X < 430 && _centro.Y < 300) _centro.Y = 300;
        if (Mathf.Abs(_centro.X - tela.X / 2) < 110 && Mathf.Abs(_centro.Y - tela.Y / 2) < 30)
            _centro.Y = tela.Y / 2 - 48;
        Visible = true;
        QueueRedraw();
    }

    public override void _Draw()
    {
        var fonte = Paleta.AdwaitaSansNegrito;
        var meio = _meio;
        var fundo = new Color(Paleta.FioPreto, .92f);
        DrawRect(new Rect2(_centro - new Vector2(meio + 10, 15), new Vector2(2 * meio + 20, 30)), fundo);
        DrawString(fonte, _centro + new Vector2(-meio, 5), _texto, HorizontalAlignment.Left, -1, 15, Paleta.CremeCastelo);
        var eixo = _lado == 0 ? Vector2.Down : Vector2.Right * _lado;
        var baseSeta = _centro + eixo * (_lado == 0 ? 16 : meio + 12);
        var asa = eixo.Orthogonal() * 7;
        _seta[0] = baseSeta - asa;
        _seta[1] = baseSeta + asa;
        _seta[2] = baseSeta + eixo * 10;
        DrawColoredPolygon(_seta, Paleta.AmbarAlerta);
    }
}
