using System.Collections.Immutable;

namespace Manguinhos.Motor;

public enum AutorCobra { Jogador, Cobra }

/// <summary>Onde a mensagem foi trocada: na janela da Cobra no MouriscoOS ou no Papo do celular.</summary>
public enum CanalCobra { Pc, Celular }

/// <summary>Uma fala da conversa com a Cobra. <c>Geracao</c> é a do mundo no momento da fala.</summary>
public sealed record MensagemCobra(int Id, AutorCobra Autor, string Texto, CanalCobra Canal, long Geracao);

/// <summary>
/// Estado da Cobra dentro do <see cref="Mundo"/>: um histórico só, compartilhado pelo PC e pelo celular,
/// e quantas dicas do tópico atual já foram dadas.
/// </summary>
public sealed record EstadoCobra
{
    public ImmutableList<MensagemCobra> Historico { get; init; } = ImmutableList<MensagemCobra>.Empty;
    public int ProximoId { get; init; } = 1;
    /// <summary>Tópico das últimas dicas (passo do tutorial ou etapa do homelab). Mudou o tópico, as dicas recomeçam.</summary>
    public string? TopicoDica { get; init; }
    public int DicasNoTopico { get; init; }
}

/// <summary>
/// A assistente do jogo. Conversa com o jogador, dá dicas graduais (observe, interprete, aja) e comenta
/// quando a verificação recusa um falso sucesso. Falar com a Cobra não muda o ambiente técnico:
/// nada aqui avança <see cref="Mundo.Geracao"/>, então evidências continuam valendo.
/// </summary>
public static class Cobra
{
    public const int LimiteHistorico = 100;
    public const int LimiteTexto = 500;
    public const string PedidoDeDica = "Cobra, me dá uma dica?";

    static readonly string[] PalavrasDeAjuda = { "dica", "ajuda", "socorro", "travei", "travado", "empaquei", "não sei", "nao sei" };

    static readonly ImmutableDictionary<Passo, ImmutableArray<string>> DicasTutorial = new Dictionary<Passo, ImmutableArray<string>>
    {
        [Passo.Olhar] = ImmutableArray.Create("Bom dia! Mexe o mouse para olhar o quarto em volta."),
        [Passo.Andar] = ImmutableArray.Create("Levanta da cama: anda com W A S D ou com as setas."),
        [Passo.Celular] = ImmutableArray.Create(
            "O celular vibrou: é a gráfica.",
            "Aperta [C] para abrir o celular e escolhe uma resposta no Papo."),
        [Passo.Computador] = ImmutableArray.Create(
            "O computador fica na mesa.",
            "Chega perto da mesa, mira no computador e aperta [E]."),
        [Passo.Diagnosticar] = ImmutableArray.Create(
            "Observe: o MouriscoOS diz que não tem rede. Antes de mexer em qualquer coisa, pergunta à placa de rede.",
            "Interprete: ip addr lista as interfaces. A eth0 é a placa onde entra o cabo.",
            "Aja: digita ip addr no terminal e procura NO-CARRIER na linha da eth0."),
        [Passo.Cabo] = ImmutableArray.Create(
            "Observe: NO-CARRIER quer dizer que nenhum sinal chega pelo cabo.",
            "Interprete: o cabo vai do computador até o roteador da prateleira; um dos lados pode estar solto.",
            "Aja: levanta com [Esc], vai até o roteador e aperta [E] para encaixar o cabo."),
        [Passo.Comprovar] = ImmutableArray.Create(
            "Observe: encaixar o cabo não prova nada sozinho. Tem que ver a rede responder.",
            "Interprete: pingar o próprio computador não vale; o teste precisa chegar a outra máquina.",
            "Aja: no terminal do computador, ping 192.168.10.1 (o roteador)."),
    }.ToImmutableDictionary();

    static readonly ImmutableArray<string> DicasSemCabo = ImmutableArray.Create(
        "Observe: o computador está sem rede. No terminal, ip addr mostra a eth0.",
        "Interprete: NO-CARRIER na eth0 é cabo sem sinal. Confere o cabo até o roteador.",
        "Aja: encaixa o cabo no roteador da prateleira e comprova com ping 192.168.10.1.");

    static readonly ImmutableArray<string> DicasRoteadorDesligado = ImmutableArray.Create(
        "Observe: nenhuma máquina responde e o celular ficou sem Wi-Fi.",
        "Interprete: quando tudo cai junto, o problema costuma estar no meio do caminho: o roteador.",
        "Aja: religa o roteador da prateleira e teste de novo.");

    static readonly ImmutableArray<string> DicasOperacao = ImmutableArray.Create(
        "O portal está no ar e comprovado. Lê o e-mail da gráfica e inicia o incidente quando quiser.");

    static readonly ImmutableArray<string> DicasConcluido = ImmutableArray.Create(
        "Episódio concluído. Se mexer no ambiente, comprova de novo.");

    /// <summary>
    /// Próxima dica gradual para o momento atual, sem consumir. Com o tutorial em andamento, informe o
    /// <paramref name="passo"/>; sem ele, a Cobra olha só o mundo técnico (roteador, cabo e etapa do homelab).
    /// </summary>
    public static string DicaAtual(Mundo m, Passo? passo = null)
    {
        var (topico, lista) = Topico(m, passo);
        var dadas = m.Cobra.TopicoDica == topico ? m.Cobra.DicasNoTopico : 0;
        return lista[Math.Min(dadas, lista.Length - 1)];
    }

    static (string Topico, ImmutableArray<string> Dicas) Topico(Mundo m, Passo? passo)
    {
        if (passo is { } p && DicasTutorial.TryGetValue(p, out var tutorial)) return ($"passo:{p}", tutorial);
        // Na gráfica e no laboratório, a Cobra olha primeiro para o que está quebrado lá.
        if (m.Local == Local.Grafica && GraficaBairro.Problemas(m) is [var problema, ..]) return ($"grafica:{problema}", GraficaBairro.Dicas[problema]);
        if (m.Local == Local.Colegio && LaboratorioColegio.Problemas(m) is [var noLab, ..]) return ($"lab:{noLab}", LaboratorioColegio.Dicas[noLab]);
        if (!m.RoteadorLigado) return ("roteador", DicasRoteadorDesligado);
        if (!m.CaboPcConectado) return ("cabo", DicasSemCabo);
        if (m.Local == Local.Quarto && ServidorCasa.Problemas(m) is [var noServidor, ..]) return ($"servidor:{noServidor}", ServidorCasa.Dicas[noServidor]);
        return ($"etapa:{m.Etapa}", m.Etapa switch
        {
            Etapa.Implantacao => Homelab.DicasImplantacao,
            Etapa.Operacao => DicasOperacao,
            Etapa.Incidente => Homelab.DicasIncidente,
            _ => DicasConcluido,
        });
    }

    internal static Resultado PedirDica(Mundo m, CanalCobra canal, Passo? passo)
    {
        var comPedido = Acrescentar(m, AutorCobra.Jogador, PedidoDeDica, canal);
        return Responder(comPedido, canal, passo);
    }

    internal static Resultado Falar(Mundo m, string texto, CanalCobra canal, Passo? passo)
    {
        var t = texto.Trim();
        if (t.Length == 0) return new Resultado(m, "Escreva alguma coisa para a Cobra.", false);
        if (t.Length > LimiteTexto) t = t[..LimiteTexto];
        var comFala = Acrescentar(m, AutorCobra.Jogador, t, canal);
        if (PalavrasDeAjuda.Any(p => t.Contains(p, StringComparison.OrdinalIgnoreCase)))
            return Responder(comFala, canal, passo);
        var resposta = $"Agora o foco é este: {Objetivo(m, passo)} Se travar, pede uma dica.";
        return new Resultado(Acrescentar(comFala, AutorCobra.Cobra, resposta, canal), resposta);
    }

    /// <summary>A Cobra responde com a próxima dica do tópico e conta que ela foi dada.</summary>
    static Resultado Responder(Mundo m, CanalCobra canal, Passo? passo)
    {
        var (topico, _) = Topico(m, passo);
        var dica = DicaAtual(m, passo);
        var dadas = m.Cobra.TopicoDica == topico ? m.Cobra.DicasNoTopico : 0;
        var novo = Acrescentar(m, AutorCobra.Cobra, dica, canal);
        return new Resultado(novo with { Cobra = novo.Cobra with { TopicoDica = topico, DicasNoTopico = dadas + 1 } }, dica);
    }

    static string Objetivo(Mundo m, Passo? passo)
    {
        if (passo is { } p && p != Passo.Concluido) return PrimeirosPassos.TextoDe(p).Instrucao;
        if (m.Local == Local.Grafica && GraficaBairro.Problemas(m).Count > 0) return GraficaBairro.ObjetivoAtual(m);
        if (m.Local == Local.Colegio && LaboratorioColegio.Problemas(m).Count > 0) return LaboratorioColegio.ObjetivoAtual(m);
        if (!m.RoteadorLigado) return "o roteador caiu; sem ele nenhuma máquina conversa com outra.";
        if (!m.CaboPcConectado) return "deixar o computador na rede.";
        if (m.Local == Local.Quarto && ServidorCasa.Problemas(m).Count > 0) return ServidorCasa.ObjetivoAtual(m);
        return Homelab.ObjetivoAtual(m);
    }

    /// <summary>Comentário quando a verificação recusa um falso sucesso. Não repete o mesmo comentário seguido.</summary>
    internal static Mundo ComentarRecusa(Mundo m)
    {
        var texto = Homelab.Recusar(m) switch
        {
            Recusa.SemTeste => "Ainda não vi teste nenhum. Abre http://portal.lab pelo computador antes de dar como pronto.",
            Recusa.Antiga => "Esse teste é de antes da última mudança. O que vale é o que responde agora: testa de novo.",
            Recusa.OutraMaquina => "Funcionar no servidor não quer dizer que funciona para quem acessa. Testa a partir do computador.",
            Recusa.PeloIp => "Pelo IP você pulou a resolução do nome. A gráfica vai digitar portal.lab, então testa pelo nome.",
            Recusa.Falhou => "O último teste nem deu certo. Lê a mensagem de erro antes de comprovar.",
            _ => "HTTP 200 só quer dizer que alguém respondeu. Confere se a página é mesmo o portal do homelab.",
        };
        var ultima = m.Cobra.Historico.LastOrDefault();
        if (ultima is { Autor: AutorCobra.Cobra } && ultima.Texto == texto && ultima.Geracao == m.Geracao) return m;
        return Acrescentar(m, AutorCobra.Cobra, texto, CanalCobra.Pc);
    }

    /// <summary>
    /// A comprovação de um chamado foi recusada: a Cobra comenta o falso sucesso daquele requisito. Chamado do portal usa o
    /// comentário do homelab. Com o requisito atendido, não há o que comentar. Não repete o mesmo comentário seguido.
    /// </summary>
    internal static Resultado ComentarChamado(Mundo m, Requisito r)
    {
        if (Rotina.Atende(r, m)) return new Resultado(m, "O chamado tem evidência atual; não há recusa para comentar.", false);
        if (r == Requisito.PortalComprovado)
        {
            var comentado = ComentarRecusa(m);
            return new Resultado(comentado, comentado.Cobra.Historico.LastOrDefault()?.Texto ?? "");
        }
        var texto = Rotina.EhDoLaboratorio(r) ? LaboratorioColegio.ComentarioCobra(r, m)
            : Rotina.EhDoServidor(r) ? ServidorCasa.ComentarioCobra(r, m) : GraficaBairro.ComentarioCobra(r, m);
        var ultima = m.Cobra.Historico.LastOrDefault();
        if (ultima is { Autor: AutorCobra.Cobra } && ultima.Texto == texto && ultima.Geracao == m.Geracao) return new Resultado(m, texto);
        return new Resultado(Acrescentar(m, AutorCobra.Cobra, texto, CanalCobra.Celular), texto);
    }

    static Mundo Acrescentar(Mundo m, AutorCobra autor, string texto, CanalCobra canal)
    {
        var c = m.Cobra;
        var hist = c.Historico.Add(new MensagemCobra(c.ProximoId, autor, texto, canal, m.Geracao));
        if (hist.Count > LimiteHistorico) hist = hist.RemoveRange(0, hist.Count - LimiteHistorico);
        return m with { Cobra = c with { Historico = hist, ProximoId = c.ProximoId + 1 } };
    }
}
