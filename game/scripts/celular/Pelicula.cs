using Godot;

namespace Manguinhos.Jogo;

/// <summary>Película trincada no canto superior direito da tela do celular, desenhada por cima de tudo.</summary>
public partial class Pelicula : Control
{
    const int Semente = 1907;

    public override void _Ready()
    {
        MouseFilter = MouseFilterEnum.Ignore;
        Resized += QueueRedraw;
    }

    public override void _Draw()
    {
        var origem = new Vector2(Size.X * 0.9f, Size.Y * 0.06f);
        var rng = new RandomNumberGenerator { Seed = Semente };
        var claro = new Color(1, 1, 1, 0.5f);
        var sombra = new Color(0, 0, 0, 0.18f);
        for (var i = 0; i < 7; i++)
        {
            var angulo = Mathf.DegToRad(100 + i * 22 + rng.RandfRange(-8, 8));
            var pontos = new Vector2[5];
            pontos[0] = origem;
            var p = origem;
            for (var k = 1; k < pontos.Length; k++)
            {
                angulo += rng.RandfRange(-0.25f, 0.25f);
                p += Vector2.FromAngle(angulo) * rng.RandfRange(14, 34);
                pontos[k] = p;
            }
            DrawPolyline(OffsetDe(pontos, new Vector2(1, 1)), sombra, 1.5f, true);
            DrawPolyline(pontos, claro, 1.1f, true);
        }
        // Anel em volta do ponto da batida.
        DrawArc(origem, 12, Mathf.DegToRad(90), Mathf.DegToRad(250), 12, claro, 1, true);
        DrawArc(origem, 26, Mathf.DegToRad(110), Mathf.DegToRad(220), 12, new Color(claro, 0.3f), 1, true);
    }

    static Vector2[] OffsetDe(Vector2[] pontos, Vector2 d)
    {
        var r = new Vector2[pontos.Length];
        for (var i = 0; i < pontos.Length; i++) r[i] = pontos[i] + d;
        return r;
    }
}
