namespace Manguinhos.Motor;

/// <summary>Textos da abertura do homelab, portados de narrativa.ts do Game NODO.</summary>
public static class Narrativa
{
    public const string Local = "Manguinhos, Rio de Janeiro";
    public const string Momento = "Concluindo o ensino médio";
    public const string Trabalho = "Serviços informais de TI no bairro";
    public const string Computador = "Montado por você, com peças usadas";
    public const string Sistema = "MouriscoOS";

    public const string Abertura =
        "Você está concluindo o ensino médio e já pega alguns serviços de informática no bairro. " +
        "A gráfica começou a chamar você há pouco tempo. Entre um atendimento e outro, a conversa vai criando confiança.";

    public const string Motivacao =
        "Em casa, o computador que você montou juntando peças usadas já roda MouriscoOS. Você sabe resolver muita coisa, " +
        "mas ainda encontra explicações que faltam. O homelab é um lugar para testar com calma e entender o que acontece.";

    public const string MensagemGrafica =
        "Oi! Tudo certo? Quando tiver um tempinho, me chama. Queria ver contigo uma coisa dos computadores aqui da gráfica. " +
        "A gente combina um horário?";

    public sealed record Escolha(string Id, string Titulo, string Texto, string Retorno, string Intencao);

    public static readonly IReadOnlyList<Escolha> RespostasGrafica = new[]
    {
        new Escolha("organizar", "Organizar a visita",
            "Tudo certo! Vou organizar o que preciso conferir e te chamo para combinar um horário.",
            "Combinado! Me avisa e a gente separa um tempo por aqui. Até mais!",
            "Quero chegar com perguntas melhores e conseguir explicar o que conferi. Vou começar organizando um serviço no meu laboratório."),
        new Escolha("conversar", "Entender o que está acontecendo",
            "Oi! Claro. Quero entender direitinho o que está acontecendo. A gente conversa e combina um horário.",
            "Fechado! Quando você vier, a gente conversa com calma e eu te mostro por aqui.",
            "Antes de sair mudando as coisas, quero entender como elas se conectam. No meu laboratório, posso observar cada parte e testar sem pressa."),
    };
}
