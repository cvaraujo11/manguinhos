namespace Manguinhos.Motor;

/// <summary>Mensagens da jornada de extensão. A rotina persiste a entrega e a leitura junto ao mundo.</summary>
public static class CorreioInstitucional
{
    public const string IdDivulgacaoExtensao = "colegio-extensao-edital";
    public const string IdConfirmacaoExtensao = "colegio-extensao-confirmacao";
    public const string UrlExtensao = "http://colegio.sistemas/extensao";
    const string Remetente = "Colégio Imperial · Coordenação de Extensão";

    public static readonly ItemAgenda DivulgacaoExtensao = new(
        IdDivulgacaoExtensao,
        new Gatilho.Horario(Calendario.MinutoDe(Calendario.Segunda, 12)),
        Remetente, "Extensão no Telecentro de Manguinhos",
        "O Colégio Imperial e a Fundação Manguinhos convidam estudantes do 3º ano do Técnico em Redes de Computadores " +
        "a participar do processo seletivo do projeto Redes e Autonomia Tecnológica em Manguinhos.\n\n" +
        "A atuação prevista é de 12h semanais no telecentro, sob orientação docente: apoiar oficinas abertas ao bairro, " +
        "cuidar das estações MouriscoOS e acompanhar o diagnóstico de conectividade.\n\n" +
        "Leia o Edital CI/EXT nº 04/2026 e confira os requisitos antes de enviar sua candidatura. " +
        "A inscrição não representa seleção nem concessão de bolsa.")
        { Link = new AtalhoWeb("Ler edital", UrlExtensao) };

    internal static Rotina Sincronizar(Rotina rotina, Mundo mundo)
    {
        if (!mundo.Web.Servicos[InstituicaoWeb.Colegio].Inscricoes.TryGetValue($"{Computadores.Protagonista}:extensao", out var inscricao)
            || string.IsNullOrEmpty(inscricao.Protocolo) || rotina.Entregues.Contains(IdConfirmacaoExtensao)) return rotina;
        if (rotina.Caixa.Any(m => m.Id == IdConfirmacaoExtensao))
            return rotina with { Entregues = rotina.Entregues.Add(IdConfirmacaoExtensao) };
        var mensagem = new Mensagem(IdConfirmacaoExtensao, Remetente, "Inscrição recebida · Extensão no Telecentro",
            $"Sua inscrição no Edital CI/EXT nº 04/2026 foi registrada.\n\nProtocolo: {inscricao.Protocolo}\n" +
            $"Candidata: {inscricao.Usuario}\nEstação de registro: {Homelab.DaMaquina(inscricao.Computador).Nome}\n\n" +
            "Você pode consultar o comprovante em outra estação, entrando com sua conta vinculada ao Colégio Imperial. " +
            "A inscrição não representa seleção nem concessão de bolsa; aguarde a análise da coordenação.", rotina.Minuto)
            { Link = new AtalhoWeb("Consultar comprovante", UrlExtensao) };
        return rotina with { Caixa = rotina.Caixa.Add(mensagem), Entregues = rotina.Entregues.Add(IdConfirmacaoExtensao) };
    }
}
