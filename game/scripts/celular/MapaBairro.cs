using Godot;
using Manguinhos.Motor;

namespace Manguinhos.Jogo;

/// <summary>Desenho simples do mapa: ruas, canal, linha do trem e os pinos dos destinos. Só primitivas 2D.</summary>
public partial class MapaBairro : Control
{
    static readonly Color Terreno = Color.FromHtml("#EDE6D6");
    static readonly Color Rua = Color.FromHtml("#FFFFFF");
    static readonly Color Canal = Color.FromHtml("#5E6B4F");
    static readonly Color Trem = Color.FromHtml("#8C8C88");

    /// <summary>Lugar onde a protagonista está; o pino dele fica destacado.</summary>
    public Local Aqui { get; set; }
    /// <summary>Destino sugerido pelo chamado fixado ou jornada atual.</summary>
    public Local? Alvo { get; set; }
    /// <summary>Local selecionado apenas para consulta (distinto de viajar).</summary>
    public Local? Consultado { get; set; }

    public override void _Ready() => Resized += QueueRedraw;

    public override void _Draw()
    {
        var t = Size;
        Vector2 P(float x, float y) => new(x * t.X, y * t.Y);
        DrawRect(new Rect2(Vector2.Zero, t), Terreno);
        // Ruas.
        foreach (var (a, b) in new[] { (P(0, 0.7f), P(1, 0.55f)), (P(0.2f, 1), P(0.45f, 0)), (P(0, 0.3f), P(1, 0.1f)), (P(0.6f, 1), P(0.75f, 0)) })
            DrawLine(a, b, Rua, 8, true);
        // Canal e linha do trem.
        DrawPolyline(new[] { P(0, 0.88f), P(0.3f, 0.82f), P(0.55f, 0.9f), P(1, 0.8f) }, Canal, 6, true);
        DrawLine(P(0, 0.48f), P(1, 0.32f), Trem, 4, true);
        for (var i = 0; i <= 20; i++)
        {
            var p = P(i / 20f, 0.48f - 0.16f * i / 20f);
            DrawLine(p + new Vector2(-2, -5), p + new Vector2(2, 5), Trem, 2);
        }
        var fonte = Paleta.AdwaitaSans;
        foreach (var d in AppMapa.Destinos)
        {
            var c = P(d.Posicao.X, d.Posicao.Y);
            var cor = d.Local == Aqui ? TemaCelular.Destaque : d.Local == Consultado ? TemaCelular.Ok : TemaCelular.Tijolo;
            if (d.Local == Alvo)
                DrawArc(c + new Vector2(0, -14), 15, 0, Mathf.Tau, 48, TemaCelular.Texto, 2, true);
            if (d.Local == Consultado)
                DrawArc(c + new Vector2(0, -14), 19, 0, Mathf.Tau, 48, TemaCelular.Ok, 2, true);
            DrawCircle(c + new Vector2(0, -14), 10, cor);
            DrawColoredPolygon(new[] { c, c + new Vector2(-8, -9), c + new Vector2(8, -9) }, cor);
            DrawCircle(c + new Vector2(0, -14), 4, Colors.White);
            // Perto da borda direita, o nome vai à esquerda do pino.
            var largura = fonte.GetStringSize(d.Nome, HorizontalAlignment.Left, -1, 13).X;
            var x = c.X + 14 + largura > t.X ? c.X - 14 - largura : c.X + 14;
            // Rótulos em alturas diferentes para separar o colégio do telecentro.
            var y = d.Local == Local.Telecentro ? c.Y + 7 : c.Y - 8;
            x = Mathf.Clamp(x, 6, t.X - largura - 6);
            DrawRect(new Rect2(x - 3, y - 13, largura + 6, 17), Terreno);
            DrawString(fonte, new Vector2(x, y), d.Nome, HorizontalAlignment.Left, -1, 13, TemaCelular.Texto);
        }
    }
}
