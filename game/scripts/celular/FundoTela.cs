using Godot;

namespace Manguinhos.Jogo;

/// <summary>
/// Fundo de tela da protagonista: o céu do fim de tarde sobre as lajes de Manguinhos, com as caixas d'água e o
/// Castelo da Fundação Manguinhos no horizonte (docs/IDENTIDADE_VISUAL.md, seção 3.2). Só primitivas 2D.
/// </summary>
public partial class FundoTela : Control
{
    static readonly Color CeuAlto = Color.FromHtml("#3D6FA8");
    static readonly Color CeuBaixo = Color.FromHtml("#F29A3A");
    static readonly Color Castelo = Color.FromHtml("#C2694A");
    static readonly Color Cupula = Color.FromHtml("#6FA58C");
    static readonly Color Tijolo = Color.FromHtml("#B5653F");
    static readonly Color Reboco = Color.FromHtml("#D9CBB0");
    static readonly Color CaixaDagua = Color.FromHtml("#3E8FCB");
    static readonly Color Fio = Color.FromHtml("#1E1E22");

    public override void _Ready()
    {
        MouseFilter = MouseFilterEnum.Ignore;
        Resized += QueueRedraw;
    }

    public override void _Draw()
    {
        var t = Size;
        // O horizonte fica no meio da tela, para o castelo aparecer entre o relógio e os ícones.
        const float Desce = -0.14f;
        Vector2 P(float x, float y) => new(x * t.X, (y + Desce) * t.Y);
        Rect2 R(float x, float y, float l, float a) => new(P(x, y), new Vector2(l * t.X, a * t.Y));
        var horizonte = 0.66f;
        DrawPolygon(new[] { P(0, -Desce), P(1, -Desce), P(1, horizonte), P(0, horizonte) }, new[] { CeuAlto, CeuAlto, CeuBaixo, CeuBaixo });
        DrawRect(R(0, horizonte, 1, 1 - horizonte - Desce), Tijolo.Darkened(0.45f));
        DrawCircle(P(0.25f, 0.56f), t.X * 0.09f, new Color("#FFE9C7", 0.85f));

        // Castelo no horizonte: corpo, duas torres e as cúpulas de cobre.
        var escuro = Castelo.Darkened(0.25f);
        DrawRect(R(0.56f, 0.585f, 0.22f, 0.08f), escuro);
        foreach (var x in new[] { 0.55f, 0.75f })
        {
            DrawRect(R(x, 0.545f, 0.04f, 0.12f), escuro);
            DrawCircle(P(x + 0.02f, 0.545f), t.X * 0.022f, Cupula.Darkened(0.2f));
        }

        // Lajes e casas em primeiro plano.
        var casas = new (float X, float L, float Topo, Color Cor)[]
        {
            (-0.02f, 0.26f, 0.70f, Tijolo), (0.22f, 0.2f, 0.74f, Reboco), (0.40f, 0.28f, 0.68f, Tijolo.Darkened(0.1f)),
            (0.66f, 0.18f, 0.76f, Reboco.Darkened(0.1f)), (0.82f, 0.22f, 0.71f, Tijolo.Lightened(0.05f)),
        };
        foreach (var (x, l, topo, cor) in casas)
        {
            DrawRect(R(x, topo, l, 1 - topo - Desce), cor);
            for (var j = topo + 0.05f; j < 0.98f - Desce; j += 0.09f)
                DrawRect(R(x + l * 0.2f, j, l * 0.22f, 0.035f), new Color(Fio, 0.55f));
        }
        foreach (var (x, topo) in new[] { (0.05f, 0.70f), (0.48f, 0.68f), (0.86f, 0.71f) })
            DrawRect(R(x, topo - 0.035f, 0.07f, 0.035f), CaixaDagua);
        // Fiação do poste.
        DrawPolyline(new[] { P(0, 0.6f), P(0.35f, 0.64f), P(0.7f, 0.62f), P(1, 0.66f) }, Fio, 1.5f, true);
        DrawPolyline(new[] { P(0, 0.62f), P(0.5f, 0.67f), P(1, 0.63f) }, Fio, 1.2f, true);
    }
}
