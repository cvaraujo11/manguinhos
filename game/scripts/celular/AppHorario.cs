using System.Linq;
using Godot;
using Manguinhos.Motor;

namespace Manguinhos.Jogo;

/// <summary>
/// Horário: aulas do Colégio Imperial na semana e os prazos do dia (chamados pendentes da <see cref="Rotina"/>).
/// A grade de aulas é conteúdo provisório (proposta) até a campanha do colégio (M3) definir as aulas.
/// </summary>
public sealed class AppHorario : AppCelular
{
    // Mesma ordem dos dias da Rotina: o dia 1 do jogo é sábado.
    static readonly string[] Dias = { "Sábado", "Domingo", "Segunda", "Terça", "Quarta", "Quinta", "Sexta" };
    static readonly string[] Horas = { "07:00", "08:40", "10:20", "11:40" };
    static readonly string[][] Aulas =
    {
        System.Array.Empty<string>(),
        System.Array.Empty<string>(),
        new[] { "Matemática", "Português", "Física", "Laboratório de informática" },
        new[] { "História", "Química", "Biologia", "Inglês" },
        new[] { "Matemática", "Geografia", "Laboratório de informática", "Educação física" },
        new[] { "Português", "Física", "Sociologia", "Filosofia" },
        new[] { "Química", "Matemática", "Artes", "Redação" },
    };

    public override string Id => "horario";
    public override string Nome => "Horário";
    public override string Icone => "calendar";
    public override Color Cor => TemaCelular.Tijolo;

    public override void Montar(VBoxContainer corpo, ContextoCelular c)
    {
        var minuto = c.Dia?.Rotina.Minuto ?? Rotina.Inicio;
        var hoje = minuto / (24 * 60) % 7;
        corpo.AddChild(TemaCelular.Rotulo("Horário", 22));
        corpo.AddChild(TemaCelular.Rotulo($"Hoje é {Dias[hoje].ToLowerInvariant()}, {TemaCelular.Hora(minuto)}", 14, TemaCelular.TextoSuave));

        if (c.Dia is { } relogio && JornadaDemo.Atual(relogio.Rotina, c.Mundo(), c.Estado()) is { } historia)
            corpo.AddChild(TemaCelular.EmCartao(TemaCelular.Rotulo($"{historia.Titulo}\n{Entradas.Instrucao(historia.Instrucao)}", 15)));
        corpo.AddChild(TemaCelular.Rotulo("Prazos de hoje", 17));
        var fimDoDia = (minuto / (24 * 60) + 1) * 24 * 60;
        var prazos = c.Dia?.Rotina.Chamados.Where(x => x.Pendente && x.Prazo < fimDoDia).OrderBy(x => x.Prazo).ToList() ?? new();
        if (prazos.Count == 0) corpo.AddChild(TemaCelular.Rotulo("Nenhum prazo hoje.", 15, TemaCelular.TextoSuave));
        foreach (var x in prazos)
            corpo.AddChild(Linha(TemaCelular.Hora(x.Prazo), $"{x.Cliente} · {x.Titulo}", x.Prazo - minuto < 60 ? TemaCelular.Erro : TemaCelular.Texto));

        corpo.AddChild(TemaCelular.Rotulo("Colégio Imperial", 17));
        // Hoje (se tiver aula) e o próximo dia de aula.
        var mostrados = 0;
        for (var d = 0; d < 7 && mostrados < 2; d++)
        {
            var dia = (hoje + d) % 7;
            if (Aulas[dia].Length == 0) continue;
            mostrados++;
            var titulo = d == 0 ? "Hoje" : d == 1 ? "Amanhã" : Dias[dia];
            var coluna = new VBoxContainer();
            coluna.AddThemeConstantOverride("separation", 4);
            coluna.AddChild(TemaCelular.Rotulo(titulo, 14, TemaCelular.TextoSuave));
            if (minuto / Calendario.MinutosNoDia + 1 + d == Calendario.Segunda)
                coluna.AddChild(Linha("08:00", "Simulado · sala 204", TemaCelular.Texto));
            else for (var i = 0; i < Aulas[dia].Length; i++)
                coluna.AddChild(Linha(Horas[i], Aulas[dia][i], Aulas[dia][i].StartsWith("Laboratório") ? TemaCelular.Destaque.Darkened(0.2f) : TemaCelular.Texto));
            corpo.AddChild(TemaCelular.EmCartao(coluna));
        }
        if (hoje <= 1) corpo.AddChild(TemaCelular.Rotulo("Fim de semana: sem aula.", 14, TemaCelular.TextoSuave));
    }

    static Control Linha(string hora, string texto, Color cor)
    {
        var linha = new HBoxContainer();
        linha.AddThemeConstantOverride("separation", 10);
        var h = TemaCelular.Rotulo(hora, 15, TemaCelular.TextoSuave, quebrar: false);
        h.CustomMinimumSize = new Vector2(48, 0);
        linha.AddChild(h);
        var t = TemaCelular.Rotulo(texto, 15, cor);
        t.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        linha.AddChild(t);
        return linha;
    }
}
