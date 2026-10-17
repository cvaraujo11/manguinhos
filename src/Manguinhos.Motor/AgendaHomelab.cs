namespace Manguinhos.Motor;

/// <summary>
/// Agenda do primeiro dia, o sábado do homelab: o que chega na caixa de entrada e quais chamados abrem.
/// Os chamados da gráfica usam o mesmo mundo técnico do episódio "Um serviço para chamar de seu".
/// </summary>
public static class AgendaHomelab
{
    public const string ChamadoPortal = "grafica-portal";
    public const string ChamadoIncidente = "grafica-portal-fora";

    public static readonly IReadOnlyList<ItemAgenda> Itens = new ItemAgenda[]
    {
        new("colegio-simulado", new Gatilho.Horario(Rotina.Inicio), "Colégio Imperial · Secretaria", "Simulado de segunda",
            "Lembrete: o simulado preparatório para o vestibular é segunda, às 8h, no prédio do Centro. Traga documento com foto."),
        new(ChamadoPortal, new Gatilho.Horario(9 * 60), "Gráfica do bairro", "Mostrar um portal no ar",
            "Você falou do seu laboratório. Consegue me mostrar hoje um site funcionando pelo nome portal.lab? " +
            "Quero entender como seria uma página de pedidos para a gráfica.",
            Requisito.PortalComprovado, PrazoMinutos: 9 * 60, Experiencia: 20),
        new("mae-almoco", new Gatilho.Horario(12 * 60), "Mãe", "Almoço",
            "Almoço na mesa. Quando sair do quarto, desliga o ventilador, que a conta de luz veio alta."),
        new(ChamadoIncidente, new Gatilho.NaEtapa(Etapa.Incidente), "Gráfica do bairro", "portal.lab mostra outra página",
            "Abri portal.lab aqui e apareceu \"Roteador em manutenção\". Era para ser o seu portal, né? Dá uma olhada?",
            Requisito.PortalComprovado, PrazoMinutos: 3 * 60, Experiencia: 30),
    };
}
