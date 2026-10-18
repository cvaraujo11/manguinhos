namespace Manguinhos.Motor;

/// <summary>
/// Calendário da demo (M4): o sábado do homelab e da gráfica, o domingo em família (pulado ao dormir) e a segunda do
/// colégio, com o simulado de manhã e os chamados do laboratório à tarde. Horários de abertura dos lugares do Mapa.
/// Tudo em minutos de jogo, contados desde a meia-noite do dia 1 (<see cref="Rotina.Minuto"/>).
/// </summary>
public static class Calendario
{
    public const int MinutosNoDia = 24 * 60;
    public const int Sabado = 1, Domingo = 2, Segunda = 3;
    /// <summary>Hora em que ela acorda depois de dormir.</summary>
    public const int Acordar = 6 * 60 + 30;
    /// <summary>Daqui em diante dá para dormir; antes das 5h também (madrugada).</summary>
    public const int HoraDeDormir = 18 * 60;
    public const int InicioSimulado = 8 * 60;
    /// <summary>Até 15 minutos de atraso o fiscal ainda deixa entrar.</summary>
    public const int LimiteSimulado = 8 * 60 + 15;
    public const int FimSimulado = 12 * 60;

    public static int MinutoDe(int dia, int hora, int minuto = 0) => (dia - 1) * MinutosNoDia + hora * 60 + minuto;

    public static int HoraDoDia(int minuto) => minuto % MinutosNoDia;

    /// <summary>0 é sábado, 1 domingo, 2 segunda... (o dia 1 do jogo é um sábado).</summary>
    public static int DiaDaSemana(int dia) => (dia - 1) % 7;

    static bool DiaUtil(int dia) => DiaDaSemana(dia) >= 2;

    static string Hora(int minutos) => $"{minutos / 60:00}:{minutos % 60:00}";

    /// <summary>Por que o lugar está fechado agora, ou null se dá para ir. Casa nunca fecha.</summary>
    public static string? Fechado(Local l, int minuto)
    {
        var dia = minuto / MinutosNoDia + 1;
        var hora = HoraDoDia(minuto);
        switch (l)
        {
            case Local.Colegio:
                if (!DiaUtil(dia)) return "O Colégio Imperial não abre no fim de semana.";
                if (hora < 7 * 60 || hora >= 18 * 60) return $"O colégio funciona das {Hora(7 * 60)} às {Hora(18 * 60)}.";
                return null;
            case Local.Grafica:
                if (DiaDaSemana(dia) == 1) return "A gráfica não abre no domingo.";
                if (hora < 8 * 60 || hora >= 19 * 60) return $"A gráfica funciona das {Hora(8 * 60)} às {Hora(19 * 60)}.";
                return null;
            case Local.Telecentro:
                if (DiaDaSemana(dia) == 1) return "O telecentro não abre no domingo.";
                if (hora < 8 * 60 || hora >= 18 * 60) return "O telecentro funciona das 08:00 às 18:00.";
                return null;
            default:
                return null;
        }
    }
}
