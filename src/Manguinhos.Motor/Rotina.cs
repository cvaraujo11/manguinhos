using System.Collections.Immutable;

namespace Manguinhos.Motor;

public enum EstadoChamado { Aberto, EmAndamento, Resolvido, Expirado, Recusado }

/// <summary>O que precisa estar comprovado no mundo técnico para o chamado ser resolvido.</summary>
public enum Requisito
{
    /// <summary>Evidência atual de que http://portal.lab leva ao portal, a partir do computador.</summary>
    PortalComprovado,
    /// <summary>Página de teste impressa pela fila do PC do balcão da gráfica, na geração atual da gráfica.</summary>
    ImpressaoPeloPc,
    /// <summary>Fila da gráfica andando: sem papel atolado nem trabalho travado, pedidos impressos e página de teste pelo PC.</summary>
    FilaLiberada,
    /// <summary>df -h do PC do balcão com o / folgado, na geração atual da gráfica.</summary>
    EspacoLivre,
    /// <summary>Ping do PC do balcão a um endereço fora da gráfica respondendo, na geração atual da gráfica.</summary>
    InternetNoBalcao,
    /// <summary>Ping do PC 07 do laboratório ao gateway respondendo, na geração atual do laboratório.</summary>
    RedeNoPc07,
    /// <summary>O celular navegou pelo Wi-Fi do laboratório, na geração atual do laboratório.</summary>
    WifiDoLab,
    /// <summary>A tela de projeção mostra a imagem do PC do professor, na geração atual do laboratório.</summary>
    ProjetorComImagem,
    /// <summary>smartctl -A do disco novo do PC 05, são e com a imagem do laboratório, na geração atual.</summary>
    DiscoPc05,
    /// <summary>portal.lab no ar pelo computador, na geração atual, com o serviço habilitado no boot.</summary>
    PortalSobeSozinho,
    /// <summary>portal.lab no ar pelo computador, na geração atual, com a porta 80 liberada de forma permanente.</summary>
    PortalPeloFirewall,
    /// <summary>A página de pedidos da gráfica em portal.lab, pelo computador, com o SELinux em enforcing.</summary>
    PedidosNoAr,
    PortalSeguro,
}

/// <summary>Quando um item da agenda chega: num horário do jogo ou quando o mundo técnico entra numa etapa.</summary>
public abstract record Gatilho
{
    public sealed record Horario(int Minuto) : Gatilho;
    public sealed record NaEtapa(Etapa Etapa) : Gatilho;
    /// <summary>Tantos minutos depois do fim do tutorial (<see cref="Rotina.ConcluirTutorial"/>), concluído ou pulado.</summary>
    public sealed record DepoisDoTutorial(int Minutos) : Gatilho;
    /// <summary>
    /// Quando a protagonista está no lugar, a partir de um minuto do jogo (os chamados do laboratório chegam com ela no
    /// colégio, na tarde da segunda).
    /// </summary>
    public sealed record NoLocal(Local Local, int APartirDe = 0) : Gatilho;
}

public sealed record Mensagem(string Id, string De, string Assunto, string Corpo, int Minuto, bool Lida = false)
{
    public AtalhoWeb? Link { get; init; }
}

public sealed record Chamado(
    string Id, string Cliente, string Titulo, string Descricao, Requisito Requisito,
    int Abertura, int Prazo, int Experiencia, EstadoChamado Estado = EstadoChamado.Aberto)
{
    /// <summary>Nos saves antigos o histórico de vencimento não distinguia ofertas de compromissos.</summary>
    public bool? AssumidoAoVencer { get; init; }
    public bool Pendente => Estado is EstadoChamado.Aberto or EstadoChamado.EmAndamento;
}

/// <summary>Item de conteúdo: uma mensagem ou um chamado que chega pela agenda. <c>PrazoMinutos</c> conta da chegada.</summary>
public sealed record ItemAgenda(string Id, Gatilho Gatilho, string De, string Assunto, string Corpo,
    Requisito? Requisito = null, int PrazoMinutos = 0, int Experiencia = 0, string? TopicoEdital = null)
{
    public AtalhoWeb? Link { get; init; }
}

public sealed record ResultadoRotina(Rotina Rotina, string Saida, bool Aceita = true);

/// <summary>
/// O dia da protagonista, como no IT Specialist Simulator: relógio, caixa de entrada, chamados com prazo,
/// experiência e reputação. Imutável e sem relógio real: o tempo só anda quando o jogo pede (<see cref="Avancar"/>).
/// Chamados são resolvidos contra o <see cref="Mundo"/> técnico, com as mesmas regras de evidência do motor:
/// dizer que resolveu não basta, é preciso comprovar na geração atual.
/// </summary>
public sealed record Rotina
{
    /// <summary>O jogo começa no sábado, dia 1, às 08:00. <see cref="Minuto"/> conta desde a meia-noite do dia 1.</summary>
    public const int Inicio = 8 * 60;
    public const int ReputacaoInicial = 50;
    public const int GanhoReputacao = 5;
    public const int PerdaPorExpirar = 5;
    public const int ExperienciaPorNivel = 50;

    static readonly string[] DiasDaSemana = { "Sáb", "Dom", "Seg", "Ter", "Qua", "Qui", "Sex" };

    public int Minuto { get; init; } = Inicio;
    public Diario Diario { get; init; } = new();
    public ImmutableList<Mensagem> Caixa { get; init; } = ImmutableList<Mensagem>.Empty;
    public ImmutableList<Chamado> Chamados { get; init; } = ImmutableList<Chamado>.Empty;
    public int Experiencia { get; init; }
    public int Reputacao { get; init; } = ReputacaoInicial;
    /// <summary>Ids de itens da agenda e confirmações institucionais já entregues; cada mensagem chega uma vez só.</summary>
    public ImmutableHashSet<string> Entregues { get; init; } = ImmutableHashSet<string>.Empty;
    public ImmutableList<ItemAgenda> Agenda { get; init; } = ImmutableList<ItemAgenda>.Empty;
    /// <summary>Minuto em que o tutorial terminou (concluído ou pulado). Antes disso, nada da agenda da gráfica chega.</summary>
    public int? FimTutorial { get; init; }
    /// <summary>Ela fez o simulado da segunda (<see cref="FazerSimulado"/>).</summary>
    public bool SimuladoFeito { get; init; }
    /// <summary>Passou do horário do simulado sem fazer: a secretaria avisa uma vez.</summary>
    public bool SimuladoPerdido { get; init; }
    /// <summary>Ela dormiu na noite da segunda: a demo termina aqui.</summary>
    public bool FimDaDemo { get; init; }

    public const string IdSimuladoPerdido = "colegio-simulado-perdido";

    public static Rotina Nova(IEnumerable<ItemAgenda> agenda, Mundo mundo) =>
        new Rotina { Agenda = agenda.ToImmutableList() }.Entregar(mundo);

    public int Dia => Minuto / (24 * 60) + 1;
    public int Nivel => Experiencia / ExperienciaPorNivel + 1;
    public int NaoLidas => Caixa.Count(m => !m.Lida);

    /// <summary>Data e hora como no canto da tela: "Sáb, dia 1 · 08:00".</summary>
    public string Relogio => $"{DiasDaSemana[(Dia - 1) % 7]}, dia {Dia} · {Minuto % (24 * 60) / 60:00}:{Minuto % 60:00}";

    /// <summary>Faz o tempo andar: chegam os itens agendados e vencem os chamados fora do prazo. O tempo nunca volta.</summary>
    public Rotina Avancar(int minutos, Mundo mundo)
    {
        if (minutos <= 0) return this;
        var r = this with { Minuto = Minuto + minutos };
        if (!r.SimuladoFeito && !r.SimuladoPerdido && r.Minuto > Calendario.MinutoDe(Calendario.Segunda, 0) + Calendario.LimiteSimulado)
            r = r with
            {
                SimuladoPerdido = true,
                Caixa = r.Caixa.Add(new Mensagem(IdSimuladoPerdido, "Colégio Imperial · Secretaria", "Falta no simulado",
                    "Você não compareceu ao simulado preparatório de hoje. A próxima chance é no mês que vem; procure a coordenação.", r.Minuto)),
            };
        var vencidos = r.Chamados.Where(c => c.Pendente && r.Minuto > c.Prazo).ToList();
        foreach (var c in vencidos)
            r = r with
            {
                Chamados = r.Chamados.Replace(c, c with { Estado = EstadoChamado.Expirado, AssumidoAoVencer = c.Estado == EstadoChamado.EmAndamento }),
                ChamadoFixado = r.ChamadoFixado == c.Id ? null : r.ChamadoFixado,
                Reputacao = c.Estado == EstadoChamado.EmAndamento ? Math.Max(0, r.Reputacao - PerdaPorExpirar) : r.Reputacao,
            };
        return r.Entregar(mundo);
    }

    // A pausa oferece a abertura do colégio ou a hora de dormir. Nunca pula a prova.
    public bool PodeEncerrar() => Minuto >= Calendario.MinutoDe(Calendario.Segunda, 0) + Calendario.HoraDeDormir;

    public int? DestinoEspera()
    {
        var hora = Calendario.HoraDoDia(Minuto);
        if (FimDaDemo || PodeEncerrar() || hora < 5 * 60 || hora >= Calendario.HoraDeDormir) return null;
        if (Dia == Calendario.Segunda && !SimuladoFeito && hora <= Calendario.LimiteSimulado)
            return hora < 7 * 60 ? Calendario.MinutoDe(Dia, 7) : null;
        return Calendario.MinutoDe(Dia, 0) + Calendario.HoraDeDormir;
    }

    public Rotina Esperar(Mundo mundo)
    {
        if (DestinoEspera() is not int destino) return this;
        return AvancarAte(destino, mundo);
    }

    Rotina AvancarAte(int destino, Mundo mundo)
    {
        // Entregue cada chamado no minuto correto, inclusive se vencer durante a espera.
        var r = this;
        while (r.Minuto < destino) r = r.Avancar(1, mundo);
        return r;
    }

    /// <summary>Por que não dá para ir ao lugar agora (fechado pelo horário), ou null.</summary>
    public string? MotivoFechado(Local l) => Calendario.Fechado(l, Minuto);

    /// <summary>
    /// Dormir, em casa, depois das 18h ou de madrugada: acorda às 6h30 do dia seguinte. Dormir na noite da segunda
    /// encerra a demo. O tempo passa como no
    /// <see cref="Avancar"/>: o que vence no meio da noite vence.
    /// </summary>
    public ResultadoRotina Dormir(Mundo mundo)
    {
        if (FimDaDemo) return new(this, "A demo já terminou.", false);
        if (mundo.Local != Local.Quarto) return new(this, "Dormir é em casa. Volte pelo Mapa.", false);
        var hora = Calendario.HoraDoDia(Minuto);
        if (!PodeEncerrar() && hora >= 5 * 60 && hora < Calendario.HoraDeDormir) return new(this, "Ainda é cedo para dormir. Dá para deitar depois das 18h.", false);
        // Depois da meia-noite, "o dia seguinte" é o próprio dia.
        var amanha = Dia + (hora < 5 * 60 ? 0 : 1);
        var fim = PodeEncerrar();
        var r = AvancarAte(Calendario.MinutoDe(amanha, 0) + Calendario.Acordar, mundo);
        if (fim) return new(r with { FimDaDemo = true }, "Você dorme cansada e satisfeita. Fim da demo.");
        return new(r, r.Dia switch
        {
            Calendario.Domingo => "Domingo, 6h30. A gráfica e o colégio estão fechados: hoje o dia é do homelab.",
            Calendario.Segunda => "Segunda, 6h30. Hoje tem simulado no colégio às 8h.",
            _ => $"Você dorme. {r.Relogio}.",
        });
    }

    /// <summary>O simulado da segunda, no colégio, das 8h até 8h15 de tolerância: ela faz a prova e sai ao meio-dia.</summary>
    public ResultadoRotina FazerSimulado(Mundo mundo)
    {
        if (SimuladoFeito) return new(this, "Você já fez o simulado.", false);
        if (Dia != Calendario.Segunda) return new(this, "O simulado é na segunda, às 8h.", false);
        if (mundo.Local != Local.Colegio) return new(this, "O simulado é no Colégio Imperial.", false);
        var hora = Calendario.HoraDoDia(Minuto);
        if (hora > Calendario.LimiteSimulado) return new(this, "Os portões do simulado fecharam às 8h15.", false);
        var inicio = Math.Max(hora, Calendario.InicioSimulado);
        var r = (this with { SimuladoFeito = true }).AvancarAte(Calendario.MinutoDe(Calendario.Segunda, 0) + Calendario.FimSimulado, mundo);
        return new(r, inicio > hora
            ? "Você espera o fiscal, entra às 8h e faz o simulado até o meio-dia. Saiu cansada, mas foi bem em matemática."
            : "Você faz o simulado até o meio-dia. Saiu cansada, mas foi bem em matemática.");
    }

    /// <summary>O tutorial terminou: marca o minuto, uma vez só, e entrega o que já estiver na hora.</summary>
    public Rotina ConcluirTutorial(Mundo mundo) => FimTutorial is not null ? this : (this with { FimTutorial = Minuto }).Entregar(mundo);

    /// <summary>O mundo mudou: pode destravar itens da agenda e confirmar inscrições institucionais.</summary>
    public Rotina Observar(Mundo mundo) => Entregar(mundo);

    public Rotina Ler(string id) =>
        Caixa.FirstOrDefault(m => m.Id == id) is { Lida: false } m ? this with { Caixa = Caixa.Replace(m, m with { Lida = true }) } : this;

    public string? ChamadoFixado { get; init; }

    public Orientacao? Acompanhamento(Mundo mundo) =>
        !FimDaDemo && ChamadoFixado is not null &&
        Chamados.FirstOrDefault(c => c.Id == ChamadoFixado && c.Estado == EstadoChamado.EmAndamento) is { } chamado
            ? Orientacao.Criar(chamado, this, mundo) : null;

    public Rotina Fixar(string? id) =>
        id is null || Chamados.Any(c => c.Id == id && c.Estado == EstadoChamado.EmAndamento)
            ? this with { ChamadoFixado = id } : this;

    public ResultadoRotina Recusar(string id)
    {
        var c = Chamados.FirstOrDefault(x => x.Id == id);
        if (c is not { Estado: EstadoChamado.Aberto })
            return new(this, "Só é possível recusar uma oferta em aberto.", false);
        return new(this with { Chamados = Chamados.Replace(c, c with { Estado = EstadoChamado.Recusado }) },
            "Oferta recusada. Sua reputação continua igual.");
    }

    /// <summary>Retorna lembretes ao cruzar cada limite, inclusive ao assumir perto do prazo.</summary>
    public IEnumerable<string> LembretesDesde(Rotina antes)
    {
        if (FimDaDemo) yield break;
        var prova = Calendario.MinutoDe(Calendario.Segunda, 8);
        if (!SimuladoFeito && !SimuladoPerdido && Minuto <= prova)
        {
            if (antes.Minuto < prova - 15 && Minuto >= prova - 15)
                yield return "Simulado às 8h · entrada até 8h15 na sala 204.";
            else if (antes.Minuto < prova - 60 && Minuto >= prova - 60)
                yield return "O colégio abriu. Simulado às 8h na sala 204.";
        }
        foreach (var c in Chamados.Where(x => x.Estado == EstadoChamado.EmAndamento))
        {
            var falta = c.Prazo - Minuto;
            if (falta > 30) continue;
            var limite = falta <= 5 ? 5 : 30;
            if (c.Prazo - antes.Minuto > limite ||
                !antes.Chamados.Any(a => a.Id == c.Id && a.Estado == EstadoChamado.EmAndamento))
                yield return $"{c.Titulo} · " + (falta == 0 ? "último minuto" : $"prazo em {falta} min");
        }
    }

    public ResultadoRotina Aceitar(string id)
    {
        if (Chamados.FirstOrDefault(c => c.Id == id) is not { } c) return new(this, "Chamado não encontrado.", false);
        if (c.Estado != EstadoChamado.Aberto) return new(this, $"O chamado já está {Descrever(c.Estado)}.", false);
        return new(this with { ChamadoFixado = ChamadoFixado ?? id, Chamados = Chamados.Replace(c, c with { Estado = EstadoChamado.EmAndamento }) }, $"Você assumiu: {c.Titulo}.");
    }

    /// <summary>Tenta fechar o chamado. Sem evidência atual no mundo técnico, a resposta é recusada e nada muda.</summary>
    public ResultadoRotina Concluir(string id, Mundo mundo)
    {
        if (Chamados.FirstOrDefault(c => c.Id == id) is not { } c) return new(this, "Chamado não encontrado.", false);
        if (c.Estado != EstadoChamado.EmAndamento)
            return new(this, c.Estado == EstadoChamado.Aberto ? "Assuma o chamado antes de concluir." : $"O chamado já está {Descrever(c.Estado)}.", false);
        if (!Atende(c.Requisito, mundo)) return new(this, "Não deu para fechar o chamado. " + MotivoRecusa(c.Requisito, mundo), false);
        var r = this with
        {
            Chamados = Chamados.Replace(c, c with { Estado = EstadoChamado.Resolvido }),
            ChamadoFixado = ChamadoFixado == c.Id ? null : ChamadoFixado,
            Experiencia = Experiencia + c.Experiencia,
            Reputacao = Math.Min(100, Reputacao + GanhoReputacao),
        };
        var nivel = r.Nivel > Nivel ? $" Você chegou ao nível {r.Nivel}!" : "";
        return new(r, $"Chamado resolvido: {c.Titulo}. +{c.Experiencia} de experiência · reputação {r.Reputacao}%.{nivel}");
    }

    public static bool Atende(Requisito requisito, Mundo m) => requisito switch
    {
        Requisito.PortalSeguro => Seguranca.Pendencia(requisito, m) is null,
        Requisito.PortalComprovado => Homelab.EvidenciaAtual(m),
        _ when EhDoLaboratorio(requisito) => LaboratorioColegio.Atende(requisito, m),
        _ when EhDoServidor(requisito) => ServidorCasa.Atende(requisito, m),
        _ => GraficaBairro.Atende(requisito, m),
    };

    public static string MotivoRecusa(Requisito requisito, Mundo m) =>
        Seguranca.Pendencia(requisito, m) ?? (requisito == Requisito.PortalSeguro ? "Integridade e certificado conferidos."
        : requisito == Requisito.PortalComprovado ? Homelab.MotivoRecusa(m)
        : EhDoLaboratorio(requisito) ? LaboratorioColegio.MotivoRecusa(requisito, m)
        : EhDoServidor(requisito) ? ServidorCasa.MotivoRecusa(requisito, m) : GraficaBairro.MotivoRecusa(requisito, m));

    public static bool EhDoLaboratorio(Requisito r) => r is Requisito.RedeNoPc07 or Requisito.WifiDoLab or Requisito.ProjetorComImagem or Requisito.DiscoPc05;

    public static bool EhDoServidor(Requisito r) => r is Requisito.PortalSobeSozinho or Requisito.PortalPeloFirewall or Requisito.PedidosNoAr;

    static string Descrever(EstadoChamado e) => e switch
    {
        EstadoChamado.Aberto => "aberto",
        EstadoChamado.EmAndamento => "em andamento",
        EstadoChamado.Resolvido => "resolvido",
        EstadoChamado.Recusado => "recusado",
        _ => "expirado",
    };

    Rotina Entregar(Mundo mundo)
    {
        var r = this;
        foreach (var item in Agenda.Where(i => !Entregues.Contains(i.Id) && Chegou(i.Gatilho, mundo)))
        {
            r = r with { Entregues = r.Entregues.Add(item.Id) };
            r = item.Requisito is { } req
                ? r with { Chamados = r.Chamados.Add(new Chamado(item.Id, item.De, item.Assunto, item.Corpo, req, r.Minuto, r.Minuto + item.PrazoMinutos, item.Experiencia)) }
                : r with { Caixa = r.Caixa.Add(new Mensagem(item.Id, item.De, item.Assunto, item.Corpo, r.Minuto) { Link = item.Link }) };
        }
        return CorreioInstitucional.Sincronizar(r, mundo);
    }

    bool Chegou(Gatilho g, Mundo m) => g switch
    {
        Gatilho.Horario h => Minuto >= h.Minuto,
        Gatilho.NaEtapa e => m.Etapa == e.Etapa,
        Gatilho.DepoisDoTutorial d => FimTutorial is { } fim && Minuto >= fim + d.Minutos,
        Gatilho.NoLocal l => m.Local == l.Local && Minuto >= l.APartirDe,
        _ => false,
    };
}
