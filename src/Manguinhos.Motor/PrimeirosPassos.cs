namespace Manguinhos.Motor;

/// <summary>Passos do tutorial de abertura, na ordem em que aparecem para o jogador.</summary>
public enum Passo { Olhar, Andar, Celular, Computador, Diagnosticar, Cabo, Comprovar, Concluido }

/// <summary>
/// Tutorial de abertura no quarto, inspirado no início do IT Specialist Simulator: o protagonista acorda,
/// aprende a olhar, andar e usar o celular, e o primeiro problema é deixar o computador na rede.
/// Os fatos valem em qualquer ordem (nada precisa ser refeito), mas a comprovação da rede segue as
/// regras de evidência do motor: tem de partir do computador, chegar a outra máquina e ser da geração atual.
/// </summary>
public sealed record PrimeirosPassos
{
    /// <summary>Quanto o jogador precisa girar a visão, em radianos, para o passo Olhar contar.</summary>
    public const double AnguloMinimo = 1.0;
    /// <summary>Quanto o jogador precisa andar, em metros, para o passo Andar contar.</summary>
    public const double DistanciaMinima = 2.0;

    public static readonly IReadOnlyList<Passo> Ordem = new[]
    {
        Passo.Olhar, Passo.Andar, Passo.Celular, Passo.Computador, Passo.Diagnosticar, Passo.Cabo, Passo.Comprovar,
    };

    public double Olhado { get; init; }
    public double Andado { get; init; }
    /// <summary>Id da resposta escolhida para a gráfica (<see cref="Narrativa.RespostasGrafica"/>).</summary>
    public string? Resposta { get; init; }
    public bool UsouComputador { get; init; }
    /// <summary>O jogador viu no computador que a placa de rede está sem sinal.</summary>
    public bool ViuSemRede { get; init; }
    public bool CaboConectado { get; init; }
    /// <summary>Última geração do mundo observada.</summary>
    public long Geracao { get; init; }
    /// <summary>Geração em que um ping do computador a outra máquina deu certo.</summary>
    public long? GeracaoComprovada { get; init; }
    public bool Concluido { get; init; }
    public bool Pulado { get; init; }

    /// <summary>O quarto começa com o cabo do computador fora do roteador.</summary>
    public static Mundo MundoInicial() => Homelab.CriarMundo() with { CaboPcConectado = false };

    public static PrimeirosPassos Novo(Mundo m) => new() { CaboConectado = m.CaboPcConectado, Geracao = m.Geracao };

    public Passo Atual => Concluido ? Passo.Concluido : Ordem.FirstOrDefault(p => !Cumprido(p), Passo.Concluido);

    public int Numero => Concluido ? Ordem.Count : Ordem.ToList().IndexOf(Atual) + 1;

    public bool Cumprido(Passo p) => Concluido || p switch
    {
        Passo.Olhar => Olhado >= AnguloMinimo,
        Passo.Andar => Andado >= DistanciaMinima,
        Passo.Celular => Resposta is not null,
        Passo.Computador => UsouComputador,
        // Quem religou o cabo por conta própria já entendeu o problema; não precisa voltar e desligar.
        Passo.Diagnosticar => ViuSemRede || CaboConectado,
        Passo.Cabo => CaboConectado,
        Passo.Comprovar => CaboConectado && GeracaoComprovada == Geracao,
        _ => false,
    };

    public PrimeirosPassos Olhar(double radianos) => Fechar(this with { Olhado = Olhado + Math.Abs(radianos) });

    public PrimeirosPassos Andar(double metros) => Fechar(this with { Andado = Andado + Math.Abs(metros) });

    public PrimeirosPassos Responder(string id) =>
        Resposta is null && Narrativa.RespostasGrafica.Any(e => e.Id == id) ? Fechar(this with { Resposta = id }) : this;

    public PrimeirosPassos SentarAoComputador() => Fechar(this with { UsouComputador = true });

    public PrimeirosPassos Pular() => this with { Concluido = true, Pulado = true };

    /// <summary>Registra uma ação aplicada ao mundo e o resultado que ela teve.</summary>
    public PrimeirosPassos Observar(Acao acao, Resultado r)
    {
        var m = r.Mundo;
        var p = this with { CaboConectado = m.CaboPcConectado, Geracao = m.Geracao };
        if (acao is Acao.Comando { Maquina: MaquinaId.Pc } c)
        {
            var partes = c.Texto.Trim().Split(' ', StringSplitOptions.RemoveEmptyEntries);
            if (partes is ["ip", "addr" or "a"] && !m.CaboPcConectado) p = p with { ViuSemRede = true };
            if (partes is ["ping", var destino] && r.Aceita && ChegaEmOutraMaquina(m, destino))
                p = p with { GeracaoComprovada = m.Geracao };
        }
        return Fechar(p);
    }

    /// <summary>O destino precisa ser o roteador ou o servidor: pingar o próprio computador não prova o cabo.</summary>
    static bool ChegaEmOutraMaquina(Mundo m, string destino)
    {
        var ip = destino.All(ch => char.IsDigit(ch) || ch == '.') ? destino : Homelab.ResolverLocal(m, MaquinaId.Pc, destino);
        return ip == Homelab.DaMaquina(MaquinaId.Roteador).Ip || ip == Homelab.DaMaquina(MaquinaId.Servidor).Ip;
    }

    static PrimeirosPassos Fechar(PrimeirosPassos p) =>
        p.Concluido || !Ordem.All(p.Cumprido) ? p : p with { Concluido = true };

    public sealed record Texto(string Titulo, string Instrucao);

    /// <summary>Textos mostrados no topo da tela. Teclas entre colchetes.</summary>
    public static Texto TextoDe(Passo p) => p switch
    {
        Passo.Olhar => new("Acordar", "Sábado de manhã em Manguinhos. Mexa o [mouse] para olhar o quarto."),
        Passo.Andar => new("Levantar", "Ande pelo quarto com [W A S D] ou as setas."),
        Passo.Celular => new("Mensagem da gráfica", "O celular vibrou. Abra com [C] e responda a gráfica."),
        Passo.Computador => new("Ligar o computador", "Vá até a mesa, mire no computador e aperte [E]."),
        Passo.Diagnosticar => new("Sem internet?", "O MouriscoOS avisa que não há rede. No terminal, digite [ip addr] e veja a eth0."),
        Passo.Cabo => new("Conferir o cabo", "eth0 sem sinal (NO-CARRIER): o cabo está solto. Levante com [Esc] e aperte [E] no roteador da prateleira."),
        Passo.Comprovar => new("Comprovar", "Volte ao computador e mostre que a rede responde: [ping 192.168.10.1]."),
        _ => new("Tudo pronto", "Computador na rede. Agora o homelab: veja o objetivo na estação e a tarefa no celular."),
    };
}
