using Godot;
using Manguinhos.Motor;

namespace Manguinhos.Jogo;

/// <summary>
/// Mapa: os destinos da demo. "Ir" leva ao lugar com uma tela de carregamento, sem vinheta de trajeto
/// (<see cref="Partida.IrPara"/>, marco M2a do roadmap.md). O lugar atual vem do motor (<see cref="Mundo.Local"/>).
/// </summary>
public sealed class AppMapa : AppCelular
{
    public sealed record Destino(string Nome, string Lugar, Vector2 Posicao, Local Local);

    /// <summary>Posições relativas (0 a 1) no desenho do <see cref="MapaBairro"/>.</summary>
    public static readonly Destino[] Destinos =
    {
        new("Casa", "Manguinhos", new Vector2(0.32f, 0.62f), Local.Quarto),
        new("Gráfica do bairro", "Manguinhos", new Vector2(0.52f, 0.44f), Local.Grafica),
        new("Colégio Imperial", "Centro", new Vector2(0.82f, 0.18f), Local.Colegio),
        new("Telecentro", "Fundação Manguinhos", new Vector2(0.28f, 0.20f), Local.Telecentro),
    };

    public override string Id => "mapa";
    public override string Nome => "Mapa";
    public override string Icone => "map";
    public override Color Cor => Color.FromHtml("#6FA58C");

    public override void Montar(VBoxContainer corpo, ContextoCelular c)
    {
        var mundo = c.Mundo();
        var aqui = mundo.Local;
        var guia = c.Dia?.Rotina.Acompanhamento(mundo);
        Local? alvo = null;
        if (Opcoes.Atual.Orientacoes && c.Dia is { } dia)
        {
            if (guia is { NoLocal: false, Pronto: false }) alvo = guia.Destino;
            else if (guia is null) alvo = JornadaDemo.Atual(dia.Rotina, mundo, c.Estado())?.Destino;
            if (alvo == aqui) alvo = null;
        }
        corpo.AddChild(TemaCelular.Rotulo("Mapa", 22));
        var mapa = new MapaBairro { CustomMinimumSize = new Vector2(0, 200), Aqui = aqui, Alvo = alvo };
        corpo.AddChild(mapa);
        foreach (var d in Destinos)
        {
            var linha = new HBoxContainer();
            linha.AddThemeConstantOverride("separation", 8);
            var texto = TemaCelular.Rotulo($"{d.Nome}\n{d.Lugar}", 15);
            texto.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
            linha.AddChild(texto);
            if (d.Local == aqui) linha.AddChild(TemaCelular.Rotulo("Você está aqui", 13, TemaCelular.Destaque.Darkened(0.2f), quebrar: false));
            else if (c.Dia?.Rotina.MotivoFechado(d.Local) is { } fechado)
            {
                texto.Text += $"\n{fechado}";
                linha.AddChild(TemaCelular.Rotulo("Fechado", 13, TemaCelular.TextoSuave, quebrar: false));
            }
            else
            {
                var destino = d.Local;
                linha.AddChild(TemaCelular.BotaoPrincipal("Ir", () => c.IrPara(destino)));
            }
            if (d.Local == alvo)
            {
                texto.Text += guia is null ? "\nDestino da jornada" : "\nDestino do chamado fixado";
                corpo.AddChild(TemaCelular.EmCartao(linha, TemaCelular.DestaqueClaro));
            }
            else corpo.AddChild(TemaCelular.EmCartao(linha));
        }
        if (aqui != Local.Quarto)
            corpo.AddChild(TemaCelular.Rotulo("Longe de casa, o celular fica sem o Wi-Fi do roteador.", 13, TemaCelular.TextoSuave));
    }
}
