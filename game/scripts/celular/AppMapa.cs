using Godot;

namespace Manguinhos.Jogo;

/// <summary>
/// Mapa: os destinos da demo. Por enquanto só a tela; a troca de cena (com tela de carregamento, sem vinheta de trajeto)
/// é do marco M2a (roadmap.md, seção 2).
/// </summary>
public sealed class AppMapa : AppCelular
{
    public sealed record Destino(string Nome, string Lugar, Vector2 Posicao, bool Aqui);

    /// <summary>Posições relativas (0 a 1) no desenho do <see cref="MapaBairro"/>.</summary>
    public static readonly Destino[] Destinos =
    {
        new("Casa", "Manguinhos", new Vector2(0.32f, 0.62f), true),
        new("Gráfica do bairro", "Manguinhos", new Vector2(0.52f, 0.44f), false),
        new("Colégio Imperial", "Centro", new Vector2(0.82f, 0.18f), false),
    };

    public override string Id => "mapa";
    public override string Nome => "Mapa";
    public override string Icone => "map";
    public override Color Cor => Color.FromHtml("#6FA58C");

    public override void Montar(VBoxContainer corpo, ContextoCelular c)
    {
        corpo.AddChild(TemaCelular.Rotulo("Mapa", 22));
        var mapa = new MapaBairro { CustomMinimumSize = new Vector2(0, 200) };
        corpo.AddChild(mapa);
        foreach (var d in Destinos)
        {
            var linha = new HBoxContainer();
            linha.AddThemeConstantOverride("separation", 8);
            var texto = TemaCelular.Rotulo($"{d.Nome}\n{d.Lugar}", 15);
            texto.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
            linha.AddChild(texto);
            if (d.Aqui) linha.AddChild(TemaCelular.Rotulo("Você está aqui", 13, TemaCelular.Destaque.Darkened(0.2f), quebrar: false));
            else
            {
                var ir = TemaCelular.Botao("Ir", () => { }, habilitado: false, quebrar: false);
                ir.TooltipText = "Os trajetos chegam numa próxima versão.";
                linha.AddChild(ir);
            }
            corpo.AddChild(TemaCelular.EmCartao(linha));
        }
        corpo.AddChild(TemaCelular.Rotulo("Os trajetos chegam numa próxima versão.", 13, TemaCelular.TextoSuave));
    }
}
