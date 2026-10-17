namespace Manguinhos.Motor;

public enum AutorFala { Grafica, Jogador }

/// <summary>Uma fala da conversa com a gráfica, como aparece no Papo.</summary>
public sealed record Fala(AutorFala Autor, string Texto);

/// <summary>Textos do episódio do homelab, portados de narrativa.ts e de LORE_NO_HOMELAB.md do Game NODO.</summary>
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

    public const string GraficaViuPortal =
        "Vi o seu portal.lab abrindo! Então é assim que ficaria uma página de pedidos? Depois me explica com calma.";

    public const string GraficaIncidente =
        "Abri portal.lab aqui e apareceu \"Roteador em manutenção\". Era para ser o seu portal, né? Dá uma olhada?";

    public const string GraficaRecuperado =
        "Voltou! Agora abre o seu portal de novo. Mas me conta: o que tinha acontecido?";

    /// <summary>
    /// Reflexão final, escolhida após a recuperação comprovada. <c>Texto</c> é o que o jogador conta à gráfica no Papo,
    /// <c>Retorno</c> é a resposta dela e <c>Intencao</c> é a anotação pessoal que fica com o jogador.
    /// </summary>
    public static readonly IReadOnlyList<Escolha> Reflexoes = new[]
    {
        new Escolha("caminho", "Entender o caminho do acesso",
            "O portal nunca saiu do ar. O que mudou foi o caminho: o computador procurava portal.lab no /etc/hosts antes de perguntar ao roteador, e a linha errada mandava para a página de manutenção.",
            "Então o site estava lá o tempo todo e o problema era o endereço? Agora entendi por que você testa pelo nome.",
            "Um HTTP 200 não diz quem respondeu. Antes de dar como resolvido, sigo o caminho do nome até o serviço, a partir de onde a pessoa acessa."),
        new Escolha("registrar", "Registrar para explicar depois",
            "Anotei cada teste: HTTP 200 com a página do roteador, getent diferente do host, a linha a mais no /etc/hosts. Corrigi e testei de novo pelo nome.",
            "Gostei de ver tudo anotado. Quando você vier aqui, me mostra essas anotações que eu quero entender também.",
            "Com os testes anotados, consigo explicar o que aconteceu sem achismo e repetir a verificação quando precisar."),
    };

    /// <summary>
    /// A reflexão final aparece no Papo só depois de a gráfica ter recebido a primeira resposta (<paramref name="resposta"/>,
    /// de <see cref="PrimeirosPassos.Resposta"/>): sem ela, a conversa ainda nem começou. Vale também para quem pulou o tutorial.
    /// </summary>
    public static bool OfereceReflexao(Mundo m, string? resposta) =>
        RespostasGrafica.Any(e => e.Id == resposta) && Homelab.PodeRefletir(m);

    /// <summary>
    /// Conversa com a gráfica no Papo, derivada do estado: a abertura, a resposta do tutorial (<see cref="PrimeirosPassos.Resposta"/>),
    /// um recado a cada etapa alcançada do episódio e a reflexão final. Usa <see cref="Mundo.EtapaAlcancada"/>, então nada
    /// some da conversa quando uma alteração reabre a recuperação.
    /// </summary>
    public static IReadOnlyList<Fala> ConversaGrafica(Mundo m, string? resposta)
    {
        var falas = new List<Fala> { new(AutorFala.Grafica, MensagemGrafica) };
        if (RespostasGrafica.FirstOrDefault(e => e.Id == resposta) is { } r)
        {
            falas.Add(new(AutorFala.Jogador, r.Texto));
            falas.Add(new(AutorFala.Grafica, r.Retorno));
        }
        if (m.EtapaAlcancada >= Etapa.Operacao) falas.Add(new(AutorFala.Grafica, GraficaViuPortal));
        if (m.EtapaAlcancada >= Etapa.Incidente) falas.Add(new(AutorFala.Grafica, GraficaIncidente));
        if (m.EtapaAlcancada >= Etapa.Concluido) falas.Add(new(AutorFala.Grafica, GraficaRecuperado));
        if (Reflexoes.FirstOrDefault(e => e.Id == m.Reflexao) is { } f)
        {
            falas.Add(new(AutorFala.Jogador, f.Texto));
            falas.Add(new(AutorFala.Grafica, f.Retorno));
        }
        return falas;
    }
}
