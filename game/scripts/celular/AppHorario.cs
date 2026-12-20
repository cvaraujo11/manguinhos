using System.Linq;
using Godot;
using Manguinhos.Motor;

namespace Manguinhos.Jogo;

/// <summary>
/// Horário: objetivo atual, prazos de chamados (clicáveis para abrir o chamado exato), funcionamento dos locais
/// e aulas do Colégio Imperial na semana.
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

    string? _chamadoDestacado;

    public override string Id => "horario";
    public override string Nome => "Horário";
    public override string Icone => "calendar";
    public override Color Cor => TemaCelular.Tijolo;

    public override string? DetalheSessao() => _chamadoDestacado;

    public override string? ResumoSessao(ContextoCelular c)
    {
        var minuto = c.Dia?.Rotina.Minuto ?? Rotina.Inicio;
        var dia = minuto / Calendario.MinutosNoDia + 1;
        return $"Dia {dia} · {Dias[Calendario.DiaDaSemana(dia)]}";
    }

    public override void LimparSessao() => _chamadoDestacado = null;

    public override void Focar(string? detalhe) => _chamadoDestacado = string.IsNullOrEmpty(detalhe) ? null : detalhe;

    public override void Montar(VBoxContainer corpo, ContextoCelular c)
    {
        var minuto = c.Dia?.Rotina.Minuto ?? Rotina.Inicio;
        var hoje = minuto / Calendario.MinutosNoDia % 7;

        if (c.TemOrigem?.Invoke() == true)
            corpo.AddChild(TemaCelular.Botao($"‹ Voltar para {c.RotuloOrigem?.Invoke() ?? "anterior"}", () => c.VoltarOrigem?.Invoke(), quebrar: false));

        corpo.AddChild(TemaCelular.Rotulo("Horário", 22));
        corpo.AddChild(TemaCelular.Rotulo($"Hoje é {Dias[hoje].ToLowerInvariant()}, {TemaCelular.Hora(minuto)}", 14, TemaCelular.TextoSuave));

        if (c.Dia is { } relogio)
        {
            if (Opcoes.Atual.Orientacoes && JornadaDemo.Atual(relogio.Rotina, c.Mundo(), c.Estado()) is { } historia)
            {
                var boxObj = new VBoxContainer();
                boxObj.AddThemeConstantOverride("separation", 4);
                boxObj.AddChild(TemaCelular.Rotulo("Objetivo atual", 12, TemaCelular.TextoSuave));
                boxObj.AddChild(TemaCelular.Rotulo(historia.Titulo, 15));
                boxObj.AddChild(TemaCelular.Rotulo(Entradas.Instrucao(historia.Instrucao), 13, TemaCelular.TextoSuave));
                if (historia.Destino is { } destObj)
                {
                    var alvo = destObj.ToString().ToLowerInvariant();
                    boxObj.AddChild(TemaCelular.Botao($"Ver {Homelab.NomeDe(destObj)} no Mapa", () =>
                    {
                        if (c.AbrirComOrigem is not null) c.AbrirComOrigem("mapa", alvo);
                        else c.AbrirApp("mapa", alvo);
                    }, quebrar: false));
                }
                corpo.AddChild(TemaCelular.EmCartao(boxObj, TemaCelular.DestaqueClaro));
            }
            else if (Opcoes.Atual.Orientacoes)
            {
                corpo.AddChild(TemaCelular.Rotulo("Nenhum objetivo ativo no momento.", 13, TemaCelular.TextoSuave));
            }
        }

        // Prazos de hoje (clicáveis para abrir o chamado exato).
        corpo.AddChild(TemaCelular.Rotulo("Prazos de hoje", 17));
        var fimDoDia = (minuto / Calendario.MinutosNoDia + 1) * Calendario.MinutosNoDia;
        var todosPendentes = c.Dia?.Rotina.Chamados.Where(x => x.Pendente).OrderBy(x => x.Prazo).ToList() ?? new();
        var prazosHoje = todosPendentes.Where(x => x.Prazo < fimDoDia).ToList();
        var prazosFuturos = todosPendentes.Where(x => x.Prazo >= fimDoDia).ToList();

        if (prazosHoje.Count == 0)
            corpo.AddChild(TemaCelular.Rotulo("Nenhum prazo hoje.", 15, TemaCelular.TextoSuave));
        foreach (var x in prazosHoje)
            corpo.AddChild(CartaoPrazo(x, minuto, c));

        if (prazosFuturos.Count > 0)
        {
            corpo.AddChild(TemaCelular.Rotulo("Próximos dias", 17));
            foreach (var x in prazosFuturos)
                corpo.AddChild(CartaoPrazo(x, minuto, c, incluirDia: true));
        }

        // Horários de funcionamento dos locais.
        corpo.AddChild(TemaCelular.Rotulo("Funcionamento dos locais", 17));
        var boxLocais = new VBoxContainer();
        boxLocais.AddThemeConstantOverride("separation", 6);
        foreach (var d in AppMapa.Destinos)
        {
            var fechado = c.Dia?.Rotina.MotivoFechado(d.Local);
            var linha = new HBoxContainer();
            linha.AddThemeConstantOverride("separation", 8);
            var txt = TemaCelular.Rotulo($"{d.Nome}\n{d.Horario}", 13, TemaCelular.Texto);
            txt.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
            linha.AddChild(txt);
            linha.AddChild(TemaCelular.Pilula(
                fechado is null ? "Aberto" : "Fechado",
                fechado is null ? TemaCelular.OkClaro : TemaCelular.Linha,
                fechado is null ? TemaCelular.Ok : TemaCelular.TextoSuave, 11));
            boxLocais.AddChild(linha);
        }
        corpo.AddChild(TemaCelular.EmCartao(boxLocais));

        corpo.AddChild(TemaCelular.Rotulo("Colégio Imperial", 17));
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

    Control CartaoPrazo(Chamado x, int minuto, ContextoCelular c, bool incluirDia = false)
    {
        var destaque = _chamadoDestacado == x.Id;
        var urgente = x.Prazo - minuto < 60;
        var diaPrazo = x.Prazo / Calendario.MinutosNoDia + 1;
        var horaTxt = incluirDia ? $"Dia {diaPrazo} · {TemaCelular.Hora(x.Prazo)}" : TemaCelular.Hora(x.Prazo);
        var status = x.Estado == EstadoChamado.EmAndamento ? "com você" : "novo";
        var id = x.Id;
        var b = TemaCelular.Botao($"{horaTxt} · {status}\n{x.Cliente} · {x.Titulo}", () =>
        {
            _chamadoDestacado = id;
            if (c.AbrirComOrigem is not null) c.AbrirComOrigem("chamados", id);
            else c.AbrirApp("chamados", id);
        });
        b.Name = "Prazo_" + id;
        b.AddThemeColorOverride("font_color", urgente ? TemaCelular.Erro : TemaCelular.Texto);
        if (destaque)
            b.AddThemeStyleboxOverride("normal", TemaCelular.Caixa(TemaCelular.DestaqueClaro, 12, 10, TemaCelular.Destaque));
        return b;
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
