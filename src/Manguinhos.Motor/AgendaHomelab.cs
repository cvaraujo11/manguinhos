namespace Manguinhos.Motor;

/// <summary>
/// Agenda do primeiro dia, o sábado do homelab: o que chega na caixa de entrada e quais chamados abrem.
/// Os dois chamados do portal usam o mundo técnico do episódio "Um serviço para chamar de seu"; depois do tutorial,
/// chegam ao longo do dia os chamados curtos da gráfica (<see cref="GraficaBairro"/>, M2b), cada um com a sua falha.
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

        // Chamados curtos da gráfica, depois do tutorial. Todos pedem ir até lá (ou o acesso remoto, quando houver);
        // o da fila é presencial de qualquer jeito, porque papel atolado só sai com a mão.
        new(GraficaBairro.ChamadoImpressora, new Gatilho.DepoisDoTutorial(20), "Gráfica do bairro", "A impressora sumiu",
            "Bom dia! A luz piscou de madrugada e agora o PC do balcão diz que a impressora está offline. Ela está ligada, " +
            "com a luz verde acesa. Tenho um orçamento da padaria para imprimir. Dá um pulo aqui?",
            Requisito.ImpressaoPeloPc, PrazoMinutos: 3 * 60, Experiencia: 20),
        new(GraficaBairro.ChamadoFila, new Gatilho.DepoisDoTutorial(2 * 60), "Gráfica do bairro", "Nada sai e a impressora pisca laranja",
            "Socorro! Tem cliente esperando no balcão. Mandei os cartões de visita no papel couché e a multifuncional começou " +
            "a piscar laranja. Agora nada sai: nem o convite, nem o cardápio, nem a apostila. Vem aqui?",
            Requisito.FilaLiberada, PrazoMinutos: 2 * 60, Experiencia: 30),
        new(GraficaBairro.ChamadoDisco, new Gatilho.DepoisDoTutorial(4 * 60), "Gráfica do bairro", "O PC não salva o arquivo do cliente",
            "Um cliente trouxe a arte do panfleto num pendrive e o PC diz que não tem espaço para salvar. O pendrive é novinho. " +
            "Consegue ver?",
            Requisito.EspacoLivre, PrazoMinutos: 4 * 60, Experiencia: 20),
        new(GraficaBairro.ChamadoInternet, new Gatilho.DepoisDoTutorial(6 * 60), "Gráfica do bairro", "Internet caiu no balcão",
            "A internet sumiu: o PC não abre nada e os clientes dizem que o Wi-Fi conecta mas não navega. " +
            "O roteador está com as luzes acesas. Dá uma olhada?",
            Requisito.InternetNoBalcao, PrazoMinutos: 3 * 60, Experiencia: 25),
    };
}
