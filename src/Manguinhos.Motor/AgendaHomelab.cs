namespace Manguinhos.Motor;

/// <summary>
/// Agenda do primeiro dia, o sábado do homelab: o que chega na caixa de entrada e quais chamados abrem.
/// Os dois chamados do portal usam o mundo técnico do episódio "Um serviço para chamar de seu"; depois do tutorial,
/// chegam ao longo do dia os chamados curtos da gráfica (<see cref="GraficaBairro"/>, M2b), cada um com a sua falha.
/// Os do laboratório do colégio (<see cref="LaboratorioColegio"/>, M3) chegam quando ela vai ao colégio.
/// </summary>
public static class AgendaHomelab
{
    public const string ChamadoPortal = "grafica-portal";
    public const string ChamadoIncidente = "grafica-portal-fora";

    public static readonly IReadOnlyList<ItemAgenda> Itens = new ItemAgenda[]
    {
        new("colegio-simulado", new Gatilho.Horario(Rotina.Inicio), "Colégio Imperial · Secretaria", "Simulado de segunda",
            "Lembrete: o simulado preparatório para o vestibular é segunda, às 8h, no prédio do Centro. Os portões fecham às 8h15. Traga documento com foto."),
        new(ChamadoPortal, new Gatilho.Horario(9 * 60), "Gráfica do bairro", "Mostrar um portal no ar",
            "Você falou do seu laboratório. Consegue me mostrar hoje um site funcionando pelo nome portal.lab? " +
            "Confira o SHA-256 da página e o certificado HTTPS local antes de me mostrar.",
            Requisito.PortalSeguro, PrazoMinutos: 9 * 60, Experiencia: 20, TopicoEdital: "T21/T22/T23"),
        new("mae-almoco", new Gatilho.Horario(12 * 60), "Mãe", "Almoço",
            "Almoço na mesa. Quando sair do quarto, desliga o ventilador, que a conta de luz veio alta."),
        new(ChamadoIncidente, new Gatilho.NaEtapa(Etapa.Incidente), "Gráfica do bairro", "portal.lab mostra outra página",
            "Abri portal.lab aqui e apareceu \"Roteador em manutenção\". Era para ser o seu portal, né? Dá uma olhada?",
            Requisito.PortalComprovado, PrazoMinutos: 3 * 60, Experiencia: 30, TopicoEdital: "T39/T31"),

        // Chamados curtos da gráfica, depois do tutorial. Todos pedem ir até lá (ou o acesso remoto, quando houver);
        // o da fila é presencial de qualquer jeito, porque papel atolado só sai com a mão.
        new(GraficaBairro.ChamadoImpressora, new Gatilho.DepoisDoTutorial(20), "Gráfica do bairro", "A impressora sumiu",
            "Bom dia! A luz piscou de madrugada e agora o PC do balcão diz que a impressora está offline. Ela está ligada, " +
            "com a luz verde acesa. Atualize o destino e restrinja a fila à conta balcao.",
            Requisito.ImpressaoPeloPc, PrazoMinutos: 4 * 60, Experiencia: 25, TopicoEdital: "T26/T28"),
        new(GraficaBairro.ChamadoFila, new Gatilho.DepoisDoTutorial(2 * 60), "Gráfica do bairro", "Nada sai e a impressora pisca laranja",
            "Socorro! Tem cliente esperando no balcão. Mandei um PDF suspeito de um pendrive no papel couché e a multifuncional começou " +
            "a piscar laranja. Agora nada sai: nem o convite, nem o cardápio, nem a apostila. Vem aqui?",
            Requisito.FilaLiberada, PrazoMinutos: 3 * 60, Experiencia: 35, TopicoEdital: "T38/T45"),
        new(GraficaBairro.ChamadoDisco, new Gatilho.DepoisDoTutorial(4 * 60), "Gráfica do bairro", "O PC não salva o arquivo do cliente",
            "Um cliente trouxe a arte do panfleto num pendrive e o PC diz que não tem espaço para salvar. O pendrive é novinho. " +
            "Identifique e elimine as planilhas antigas com CPFs em Downloads e na Lixeira. Preserve os pedidos.",
            Requisito.EspacoLivre, PrazoMinutos: 4 * 60, Experiencia: 20, TopicoEdital: "T13/T53"),
        new(GraficaBairro.ChamadoInternet, new Gatilho.DepoisDoTutorial(6 * 60), "Gráfica do bairro", "Internet caiu no balcão",
            "A internet sumiu: o PC não abre nada e os clientes dizem que o Wi-Fi conecta mas não navega. " +
            "Suspeito de exaustão de conexões. Confira o log antes de reiniciar e teste 8.8.8.8 pelo balcão.",
            Requisito.InternetNoBalcao, PrazoMinutos: 3 * 60, Experiencia: 25, TopicoEdital: "T39/T37/T31"),

        // Domingo, o dia do homelab (M4): a gráfica e o colégio fecham, e a dona da gráfica usa o portal para adiantar as
        // encomendas da semana. Três incidentes no servidor de casa, cada um com a sua falha (ServidorCasa).
        new(ServidorCasa.ChamadoQueda, new Gatilho.Horario(Calendario.MinutoDe(Calendario.Domingo, 8)), "Gráfica do bairro", "portal.lab não abre",
            "Bom dia! Domingo eu adianto as encomendas pelo seu portal, mas portal.lab não abre de jeito nenhum. " +
            "A luz caiu às 05:12. Precisamos voltar antes do prazo e garantir a partida automática.",
            Requisito.PortalSobeSozinho, PrazoMinutos: 3 * 60, Experiencia: 25, TopicoEdital: "T52/T53"),
        new(ServidorCasa.ChamadoFirewall, new Gatilho.Horario(Calendario.MinutoDe(Calendario.Domingo, 11)), "Gráfica do bairro", "Parou de novo",
            "Funcionou de manhã e agora o navegador diz que não foi possível conectar. Você mexeu em alguma coisa? " +
            "O computador avisou de umas atualizações.",
            Requisito.PortalPeloFirewall, PrazoMinutos: 3 * 60, Experiencia: 30, TopicoEdital: "T32"),
        new(ServidorCasa.ChamadoPedidos, new Gatilho.Horario(Calendario.MinutoDe(Calendario.Domingo, 15)), "Gráfica do bairro", "Página de pedidos",
            "Fiz a página de pedidos que você sugeriu! Te mandei por e-mail. Consegue colocar no lugar do portal, " +
            "em portal.lab, até a noite? Amanhã cedo já quero mandar o endereço para os clientes.",
            Requisito.PedidosNoAr, PrazoMinutos: 5 * 60, Experiencia: 35, TopicoEdital: "T48"),

        // O edital chega ao meio-dia da segunda, mesmo sem participação no simulado.
        CorreioInstitucional.DivulgacaoExtensao,

        // Segunda, dia do colégio (M4): o simulado de manhã e, à tarde, os chamados do laboratório (M3), da professora
        // de informática ou do técnico, se ela estiver lá. Tudo presencial; não há acesso remoto ao laboratório.
        new("mae-segunda", new Gatilho.Horario(Calendario.MinutoDe(Calendario.Segunda, 6, 30)), "Mãe", "Simulado",
            "Café na mesa. Não esquece o documento com foto, e vê o horário do trem: o simulado começa às 8h em ponto."),
        new(LaboratorioColegio.ChamadoCabo, new Gatilho.NoLocal(Local.Colegio, Calendario.MinutoDe(Calendario.Segunda, 13, 0)), "Profª Regina · Informática", "PC 07 sem internet",
            "O PC 07 não entra em nada desde a aula de ontem. Os alunos dizem que o ícone de rede está com um X. " +
            "Verifique o enlace físico antes do reparo e teste o gateway pelo PC 07.",
            Requisito.RedeNoPc07, PrazoMinutos: 3 * 60, Experiencia: 25, TopicoEdital: "T53/T31"),
        new(LaboratorioColegio.ChamadoProjetor, new Gatilho.NoLocal(Local.Colegio, Calendario.MinutoDe(Calendario.Segunda, 13, 0)), "Profª Regina · Informática", "Projetor sem sinal",
            "Liguei o projetor para a aula de redes e só aparece a tela azul escrito SEM SINAL. De manhã a outra turma usou " +
            "um notebook sem inventário. Registre o incidente e confira a imagem na tela.",
            Requisito.ProjetorComImagem, PrazoMinutos: 2 * 60, Experiencia: 25, TopicoEdital: "T02/T04"),
        new(LaboratorioColegio.ChamadoWifi, new Gatilho.NoLocal(Local.Colegio, Calendario.MinutoDe(Calendario.Segunda, 14, 30)), "Seu Valdir · Técnico do laboratório", "Wi-Fi do laboratório caiu",
            "O Wi-Fi do laboratório sumiu e a luz do aparelho no teto está apagada. Desconfio de aluno mexendo na tomada de rede. " +
            "O switch fica no rack da parede; o cabo de console está na minha bancada. Só mexe na porta do aparelho, por favor.",
            Requisito.WifiDoLab, PrazoMinutos: 3 * 60, Experiencia: 30, TopicoEdital: "T35"),
        new(LaboratorioColegio.ChamadoDisco, new Gatilho.NoLocal(Local.Colegio, Calendario.MinutoDe(Calendario.Segunda, 15, 30)), "Seu Valdir · Técnico do laboratório", "PC 05 travando",
            "O PC 05 trava a cada dez minutos e às vezes não liga. Tem um HD de reserva no armário de aço e o pendrive " +
            "com a imagem do laboratório. Após restaurar lab-2026, compare o registro do kernel e os atributos SMART do novo disco.",
            Requisito.DiscoPc05, PrazoMinutos: 4 * 60, Experiencia: 30, TopicoEdital: "T44/T47/T53"),
    };
}
