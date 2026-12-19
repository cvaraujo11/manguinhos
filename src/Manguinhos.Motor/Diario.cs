using System.Collections.Immutable;

namespace Manguinhos.Motor;

public enum TipoAviso
{
    Mensagem, Oferta, Atividade, Conclusao, Prazo, Atraso, Tecnico, Indisponivel, Incompleto, Resumo
}

public sealed record Aviso(int Minuto, TipoAviso Tipo, string Texto, int XP = 0, int Reputacao = 0, string? DestinoApp = null, string? DestinoId = null)
{
    public string Titulo() => Rotulo(Tipo);

    public static string Rotulo(TipoAviso tipo) => tipo switch
    {
        TipoAviso.Prazo => "Compromisso próximo",
        TipoAviso.Atraso => "Prazo vencido",
        TipoAviso.Tecnico => "Erro técnico",
        TipoAviso.Indisponivel => "Ação indisponível",
        TipoAviso.Incompleto => "Objetivo incompleto",
        TipoAviso.Conclusao => "Objetivo concluído",
        TipoAviso.Oferta => "Novo chamado",
        TipoAviso.Mensagem => "Nova mensagem",
        TipoAviso.Resumo => "Resumo do dia",
        _ => "Atividade",
    };

    public int Prioridade() => Tipo switch
    {
        TipoAviso.Atraso or TipoAviso.Tecnico => 4,
        TipoAviso.Prazo => 3,
        TipoAviso.Conclusao or TipoAviso.Incompleto or TipoAviso.Indisponivel or TipoAviso.Resumo => 2,
        TipoAviso.Oferta => 1,
        _ => 0,
    };

    public string Detalhe() => Texto + (XP > 0 ? $" · +{XP} XP" : "") +
        (Reputacao != 0 || XP > 0 ? $" · reputação {Reputacao:+0;-0;0} p.p." : "");

    public static TipoAviso Falha(Acao acao) => acao switch
    {
        Acao.Verificar => TipoAviso.Incompleto,
        Acao.Comando or Acao.Editar => TipoAviso.Tecnico,
        _ => TipoAviso.Indisponivel,
    };
}

public sealed record BalancoDia(int Dia, int Objetivos = 0, int Atrasos = 0, int XP = 0, int Reputacao = 0)
{
    public string Texto() => $"Dia {Dia} · Objetivos concluídos: {Objetivos} · Atrasos: {Atrasos}\n" +
        $"{XP:+0;-0;0} XP · Reputação {Reputacao:+0;-0;0} p.p.";
}

/// <summary>O histórico é limitado. Os totais sobrevivem à remoção dos avisos mais antigos.</summary>
public sealed record Diario
{
    public const int Limite = 120;
    public ImmutableList<Aviso> Itens { get; init; } = [];
    public ImmutableList<BalancoDia> Dias { get; init; } = [];
    public int Novos { get; init; }

    public bool Valido(int agora) => Itens is { Count: <= Limite } && Novos >= 0 && Novos <= Itens.Count &&
        Itens.All(a => a is not null && a.Minuto >= 0 && a.Minuto <= agora && Enum.IsDefined(a.Tipo) &&
            a.Texto is { Length: > 0 and <= 512 }) &&
        Dias is { Count: <= Limite } && Dias.All(d => d is not null && d.Dia > 0 && d.Dia <= agora / Calendario.MinutosNoDia + 1) &&
        Dias.DistinctBy(d => d.Dia).Count() == Dias.Count;

    public BalancoDia Balanco(int dia) => Dias.FirstOrDefault(d => d.Dia == dia) ?? new(dia);

    public Diario Adicionar(Aviso a)
    {
        var itens = Itens.Add(a.Texto.Length <= 512 ? a : a with { Texto = a.Texto[..510] + "…" });
        if (itens.Count > Limite) itens = itens.RemoveAt(0);
        var dias = Dias;
        if (a.Tipo is TipoAviso.Conclusao or TipoAviso.Atraso or TipoAviso.Resumo)
        {
            var d = Balanco(a.Minuto / Calendario.MinutosNoDia + 1);
            dias = dias.Remove(d).Add(d with
            {
                Objetivos = d.Objetivos + (a.Tipo == TipoAviso.Conclusao ? 1 : 0),
                Atrasos = d.Atrasos + (a.Tipo == TipoAviso.Atraso ? 1 : 0),
                XP = d.XP + a.XP, Reputacao = d.Reputacao + a.Reputacao,
            });
            if (dias.Count > Limite) dias = dias.RemoveAt(0);
        }
        return this with { Itens = itens, Dias = dias, Novos = Math.Min(Novos + 1, Limite) };
    }

    // Avaliar somente transições efetivadas, nunca prévias, carregamento ou desenho da interface.
    public static List<Aviso> Mudancas(Rotina antes, Rotina nova)
    {
        var lote = new List<Aviso>();
        var agora = nova.Minuto;
        foreach (var texto in nova.LembretesDesde(antes)) lote.Add(new(agora, TipoAviso.Prazo, texto));
        foreach (var m in nova.Caixa.Skip(antes.Caixa.Count))
            lote.Add(new(m.Minuto, m.Id == Rotina.IdSimuladoPerdido ? TipoAviso.Atraso : TipoAviso.Mensagem, $"{m.De} · {m.Assunto}",
                DestinoApp: m.De == "Mãe" ? "papo" : "correio", DestinoId: m.De == "Mãe" ? "mae" : m.Id));
        var reputacao = antes.Reputacao;
        foreach (var c in nova.Chamados)
        {
            var anterior = antes.Chamados.FirstOrDefault(x => x.Id == c.Id);
            if (anterior?.Estado == c.Estado) continue;
            if (anterior is null) lote.Add(new(c.Abertura, TipoAviso.Oferta, $"{c.Cliente} · {c.Titulo}", DestinoApp: "correio", DestinoId: c.Id));
            switch (c.Estado)
            {
                case EstadoChamado.EmAndamento: lote.Add(new(agora, TipoAviso.Atividade, $"Assumido · {c.Titulo}", DestinoApp: "correio", DestinoId: c.Id)); break;
                case EstadoChamado.Recusado: lote.Add(new(agora, TipoAviso.Atividade, $"Recusado · {c.Titulo}", DestinoApp: "correio", DestinoId: c.Id)); break;
                case EstadoChamado.Resolvido:
                    var nivel = nova.Nivel > antes.Nivel ? $" · Nível {nova.Nivel}!" : "";
                    lote.Add(new(agora, TipoAviso.Conclusao, c.Titulo + nivel, nova.Experiencia - antes.Experiencia, nova.Reputacao - antes.Reputacao, DestinoApp: "correio", DestinoId: c.Id));
                    break;
                case EstadoChamado.Expirado:
                    var perda = c.AssumidoAoVencer == true ? Math.Min(reputacao, Rotina.PerdaPorExpirar) : 0;
                    reputacao -= perda;
                    lote.Add(c.AssumidoAoVencer == true
                        ? new(c.Prazo + 1, TipoAviso.Atraso, c.Titulo, 0, -perda, DestinoApp: "correio", DestinoId: c.Id)
                        : new(c.Prazo + 1, TipoAviso.Atividade, $"Oferta expirada sem penalidade · {c.Titulo}", DestinoApp: "correio", DestinoId: c.Id));
                    break;
            }
        }
        if (nova.SimuladoFeito && !antes.SimuladoFeito) lote.Add(new(agora, TipoAviso.Conclusao, "Simulado do Colégio Imperial"));
        var diario = antes.Diario;
        for (var dia = antes.Dia; dia < nova.Dia; dia++)
        {
            foreach (var a in lote.Where(a => a.Minuto / Calendario.MinutosNoDia + 1 == dia)) diario = diario.Adicionar(a);
            lote.Add(new(dia * Calendario.MinutosNoDia - 1, TipoAviso.Resumo, diario.Balanco(dia).Texto()));
        }
        return lote.OrderBy(a => a.Minuto).ToList();
    }
}
