using System.Collections.Immutable;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;
using System.Text.Json.Serialization.Metadata;

namespace Manguinhos.Motor;

/// <summary>Tudo o que um save guarda: o mundo técnico (com a conversa da Cobra), a rotina do dia e o tutorial.</summary>
public sealed record EstadoJogo(Mundo Mundo, Rotina Rotina, PrimeirosPassos PrimeirosPassos)
{
    /// <summary>Começo de um jogo novo, igual ao que o quarto monta: cabo solto, sábado às 08:00, tutorial no início.</summary>
    public static EstadoJogo Novo()
    {
        var m = PrimeirosPassos.MundoInicial();
        return new EstadoJogo(m, Rotina.Nova(AgendaHomelab.Itens, m), PrimeirosPassos.Novo(m));
    }
}

/// <summary>Resultado da leitura de um save. Sem <see cref="Estado"/>, o save foi recusado e <see cref="Mensagem"/> diz por quê.</summary>
public sealed record LeituraSave(EstadoJogo? Estado, string Mensagem)
{
    public bool Aceito => Estado is not null;
}

/// <summary>
/// Save do jogo em texto JSON, com <c>versaoFormato</c> e <c>versaoConteudo</c> como no envelope do Game NODO.
/// O motor só gera e lê a string; quem grava no disco é o jogo. Um save de versão desconhecida, corrompido ou
/// inconsistente é recusado com mensagem, sem exceção. Restaurar não muda nada: <see cref="Mundo.Geracao"/> e a
/// última evidência voltam como estavam, então uma evidência antiga continua antiga e uma atual continua valendo.
/// </summary>
public static class Save
{
    /// <summary>Formato do envelope. Muda quando o jeito de gravar muda.</summary>
    public const int VersaoFormato = 1;
    /// <summary>Conteúdo do jogo que o save pressupõe (episódio, agenda, textos). Muda quando o conteúdo deixa de ser compatível.</summary>
    public const string VersaoConteudo = "seguranca-1";
    /// <summary>Conteúdos anteriores, ainda lidos: ganham a agenda e os arquivos que faltam (<see cref="Migrar"/>).</summary>
    public static readonly IReadOnlyList<string> VersoesConteudoAnteriores = new[] { "correio-extensao-1", "inscricoes-1", "telecentro-1", "estacoes-1", "colegio-1", "grafica-1", "homelab-1" };
    /// <summary>Um save do primeiro dia tem poucos KB; acima disso é outra coisa.</summary>
    public const int TamanhoMaximo = 1 << 20;

    static readonly JsonSerializerOptions Opcoes = CriarOpcoes();

    public static string Serializar(EstadoJogo e)
    {
        var raiz = new JsonObject
        {
            ["versaoFormato"] = VersaoFormato,
            ["versaoConteudo"] = VersaoConteudo,
            ["mundo"] = JsonSerializer.SerializeToNode(e.Mundo, Opcoes),
            ["rotina"] = JsonSerializer.SerializeToNode(e.Rotina, Opcoes),
            ["primeirosPassos"] = JsonSerializer.SerializeToNode(e.PrimeirosPassos, Opcoes),
        };
        return raiz.ToJsonString(Opcoes);
    }

    public static LeituraSave Restaurar(string? texto)
    {
        try { return LerEnvelope(texto); }
        catch (Exception e) when (e is JsonException or NotSupportedException or InvalidOperationException or ArgumentException or OverflowException)
        {
            return Recusado("o arquivo está corrompido (dados fora do formato).");
        }
    }

    static LeituraSave LerEnvelope(string? texto)
    {
        if (string.IsNullOrWhiteSpace(texto)) return Recusado("o arquivo está vazio.");
        if (texto.Length > TamanhoMaximo) return Recusado("o arquivo é grande demais para um save.");
        JsonObject raiz;
        try
        {
            if (JsonNode.Parse(texto) is not JsonObject obj) return Recusado("o arquivo não é um save do Manguinhos.");
            raiz = obj;
        }
        catch (JsonException)
        {
            return Recusado("o arquivo está corrompido (JSON inválido).");
        }

        if (raiz["versaoFormato"] is not JsonValue vf || !vf.TryGetValue(out int formato))
            return Recusado("o arquivo não informa versaoFormato.");
        if (formato != VersaoFormato)
            return Recusado(formato > VersaoFormato
                ? $"ele está no formato {formato}, mais novo que o deste jogo ({VersaoFormato}). Atualize o jogo."
                : $"ele está no formato {formato}, que este jogo não lê mais.");
        if (raiz["versaoConteudo"] is not JsonValue vc || !vc.TryGetValue(out string? conteudo))
            return Recusado("o arquivo não informa versaoConteudo.");
        if (conteudo != VersaoConteudo && !VersoesConteudoAnteriores.Contains(conteudo))
            return Recusado($"ele é do conteúdo \"{conteudo}\", e este jogo tem \"{VersaoConteudo}\".");

        var mundo = raiz["mundo"].Deserialize<Mundo>(Opcoes);
        var rotina = raiz["rotina"].Deserialize<Rotina>(Opcoes);
        var passos = raiz["primeirosPassos"].Deserialize<PrimeirosPassos>(Opcoes);
        if (mundo is null || rotina is null || passos is null) return Recusado("falta uma parte do jogo (mundo, rotina ou primeiros passos).");
        if (mundo.Estacoes is null || mundo.Web is null || mundo.Arquivos is null || mundo.Grafica?.Fila is null ||
            mundo.Grafica.Ocorridas is null || mundo.Grafica.Impressos is null || mundo.Grafica.Fila.Any(t => t is null) ||
            mundo.Laboratorio?.Ocorridas is null || mundo.Servidor?.Ocorridas is null || mundo.Servidor.Contextos is null ||
            mundo.Servidor.FirewallPermanente is null || mundo.Servidor.FirewallRuntime is null || mundo.Cobra?.Historico is null ||
            mundo.Cobra.Historico.Any(m => m is null) || !Enum.IsDefined(mundo.Local) || !Enum.IsDefined(mundo.Etapa))
            return Recusado("o estado do mundo está incompleto.");
        if (rotina.Agenda is null || rotina.Agenda.Any(a => a?.Gatilho is null || a.Requisito is { } req && !Enum.IsDefined(req)) || rotina.Entregues is null ||
            rotina.Caixa is null || rotina.Caixa.Any(m => m is null) || rotina.Chamados is null ||
            rotina.Chamados.Any(c => c is null || !Enum.IsDefined(c.Estado) || !Enum.IsDefined(c.Requisito)) ||
            rotina.Reputacao is < 0 or > 100 || rotina.Experiencia < 0 || rotina.Minuto > int.MaxValue - 2880)
            return Recusado("a rotina está incompleta ou inválida.");
        var estado = new EstadoJogo(mundo, rotina, passos);
        if (conteudo != VersaoConteudo) estado = Migrar(estado, conteudo!);

        return Inconsistencia(estado) is { } problema ? Recusado(problema) : new LeituraSave(estado, "Save carregado.");
    }

    /// <summary>
    /// Um marco do jogo mudou entre os dois estados: etapa do episódio, passo do tutorial, chamado novo ou mudado,
    /// mensagem nova, cabo, roteador, troca de lugar ou mudança marcante na gráfica (falha nova, papel, roteador, acesso remoto). São os pontos seguros em que o jogo grava sem esperar o fechamento.
    /// </summary>
    public static bool PontoSeguro(EstadoJogo antes, EstadoJogo depois)
    {
        if (antes.Mundo.Seguranca != depois.Mundo.Seguranca) return true;
        if (!ReferenceEquals(antes.Mundo.Estacoes, depois.Mundo.Estacoes)) return true;
        if (!ReferenceEquals(antes.Mundo.Web, depois.Mundo.Web)) return true;
        if (antes.Mundo.Etapa != depois.Mundo.Etapa || antes.Mundo.Local != depois.Mundo.Local) return true;
        if (antes.Mundo.CaboPcConectado != depois.Mundo.CaboPcConectado || antes.Mundo.RoteadorLigado != depois.Mundo.RoteadorLigado) return true;
        if (antes.PrimeirosPassos.Atual != depois.PrimeirosPassos.Atual || antes.PrimeirosPassos.Resposta != depois.PrimeirosPassos.Resposta) return true;
        if (antes.Rotina.Dia != depois.Rotina.Dia || antes.Rotina.FimDaDemo != depois.Rotina.FimDaDemo ||
            antes.Rotina.SimuladoFeito != depois.Rotina.SimuladoFeito) return true;
        if (antes.Rotina.Diario != depois.Rotina.Diario) return true;
        if (antes.Rotina.ChamadoFixado != depois.Rotina.ChamadoFixado) return true;
        if (antes.Rotina.Caixa.Count != depois.Rotina.Caixa.Count || antes.Rotina.NaoLidas != depois.Rotina.NaoLidas) return true;
        if (antes.Rotina.Chamados.Count != depois.Rotina.Chamados.Count) return true;
        var (ga, gd) = (antes.Mundo.Grafica, depois.Mundo.Grafica);
        if (ga.Ocorridas.Count != gd.Ocorridas.Count || ga.PapelAtolado != gd.PapelAtolado || ga.RoteadorTravado != gd.RoteadorTravado || ga.AcessoRemoto != gd.AcessoRemoto) return true;
        var (la, ld) = (antes.Mundo.Laboratorio, depois.Mundo.Laboratorio);
        if (antes.Mundo.Servidor.Ocorridas.Count != depois.Mundo.Servidor.Ocorridas.Count || antes.Mundo.Servidor.Habilitado != depois.Mundo.Servidor.Habilitado) return true;
        if (la.Ocorridas.Count != ld.Ocorridas.Count || la.PontaPc07Ruim != ld.PontaPc07Ruim || la.DiscoPc05Novo != ld.DiscoPc05Novo || la.ImagemPc05 != ld.ImagemPc05) return true;
        return antes.Rotina.Chamados.Zip(depois.Rotina.Chamados).Any(p => p.First.Estado != p.Second.Estado);
    }

    /// <summary>
    /// Save de conteúdo anterior (homelab ou gráfica): acrescenta os itens novos da agenda e os arquivos da gráfica e do
    /// laboratório que faltam, e marca o fim do tutorial se ele já tinha terminado. O que já estava no save fica como estava.
    /// </summary>
    static EstadoJogo Migrar(EstadoJogo e, string conteudoAnterior)
    {
        var rotina = e.Rotina;
        var faltam = AgendaHomelab.Itens.Where(i => rotina.Agenda.All(a => a.Id != i.Id)).ToList();
        rotina = rotina with { Agenda = rotina.Agenda.AddRange(faltam) };
        var atuais = AgendaHomelab.Itens.Where(i => i.TopicoEdital != null).ToDictionary(i => i.Id);
        rotina = rotina with
        {
            Agenda = rotina.Agenda.ConvertAll(a => atuais.TryGetValue(a.Id, out var item) ?
                a with { Corpo = item.Corpo, Requisito = item.Requisito, TopicoEdital = item.TopicoEdital } : a),
            Chamados = rotina.Chamados.ConvertAll(c => c.Pendente && atuais.TryGetValue(c.Id, out var item) ?
                c with { Descricao = item.Corpo, Requisito = item.Requisito!.Value } : c),
        };
        // Um reparo anterior já consumiu o estado de falha. Preserve a jogabilidade sem criar um teste final.
        var g = e.Mundo.Grafica;
        var l = e.Mundo.Laboratorio;
        e = e with { Mundo = e.Mundo with { Seguranca = new EstadoSeguranca
        {
            EnlaceInspecionado = l.Ocorridas.Contains(LaboratorioColegio.ChamadoCabo) && !l.PontaPc07Ruim,
            LogAntesDoReinicio = g.Ocorridas.Contains(GraficaBairro.ChamadoInternet) && !g.RoteadorTravado,
            DadosIdentificados = g.Ocorridas.Contains(GraficaBairro.ChamadoDisco) && g.GbDownloads == 0 && g.GbLixeira == 0,
            FilaLegada = g.Ocorridas.Contains(GraficaBairro.ChamadoFila) && !g.Fila.Any(t => t.Travado),
        } } };
        if (conteudoAnterior == "correio-extensao-1") return e with { Rotina = rotina };
        if (conteudoAnterior is "inscricoes-1" or "telecentro-1")
            return e with { Mundo = e.Mundo with { Web = WebSimulada.MigrarProtocolos(e.Mundo.Web) }, Rotina = rotina };
        if (e.PrimeirosPassos.Concluido && rotina.FimTutorial is null) rotina = rotina with { FimTutorial = rotina.Minuto };
        var arquivos = e.Mundo.Arquivos;
        foreach (var (k, v) in GraficaBairro.ArquivosIniciais().Concat(LaboratorioColegio.ArquivosIniciais()).Concat(ServidorCasa.ArquivosIniciais()).Concat(RedeTelecentro.ArquivosIniciais()))
            if (!arquivos.ContainsKey(k)) arquivos = arquivos.Add(k, v);
        var estacoes = e.Mundo.Estacoes;
        foreach (var perfil in Computadores.Perfis)
            if (!estacoes.ContainsKey(perfil.Id)) estacoes = estacoes.Add(perfil.Id, Computadores.Inicial(perfil.Id));
        var pessoal = Computadores.Estado(e.Mundo, MaquinaId.Pc);
        if (conteudoAnterior is not ("estacoes-1" or "telecentro-1")) estacoes = estacoes.SetItem(MaquinaId.Pc, pessoal with { ImportarPreferenciasLegadas = true });
        return e with { Mundo = e.Mundo with { Arquivos = arquivos, Estacoes = estacoes, Web = WebSimulada.MigrarProtocolos(e.Mundo.Web) }, Rotina = rotina };
    }

    static LeituraSave Recusado(string motivo) => new(null, $"Não foi possível carregar o save: {motivo}");

    /// <summary>Um save de verdade nunca tem nada de uma geração que o mundo ainda não alcançou.</summary>
    static string? Inconsistencia(EstadoJogo e)
    {
        var m = e.Mundo;
        if (m.Estacoes is null || m.Estacoes.Count != Computadores.Perfis.Length || m.Estacoes.Any(p => !Enum.IsDefined(p.Key) || p.Value is null || Computadores.Problema(p.Value) is not null)) return "o estado dos computadores é inválido.";
        if (m.Web is null || m.Web.Servicos is null || m.Web.Vinculos is null || m.Web.Vinculos.Any(id => !Enum.IsDefined(id)) || m.Web.Servicos.Count != WebSimulada.Sites.Length || m.Web.Servicos.Any(p => !Enum.IsDefined(p.Key) || p.Value is null || p.Value.Revisao < 1 || p.Value.Inscricoes is null || p.Value.Inscricoes.Any(i => !WebSimulada.InscricaoValida(p.Key, i.Key, i.Value)))) return "o estado dos serviços web é inválido.";
        if (m.Seguranca is not { } s || s.HashPortal > m.Geracao || s.TlsPortal > m.Geracao || s.CurlRecuperacao > m.Geracao || s.DmesgPc05 > m.Laboratorio.Geracao)
            return "os registros de segurança são inválidos.";
        if (m.Geracao < 1) return "a geração do mundo é inválida.";
        if (m.Arquivos.Count == 0) return "o mundo está sem arquivos.";
        if (m.UltimaEvidencia is { } ev && ev.Geracao > m.Geracao) return "há uma evidência de uma geração futura.";
        var g = m.Grafica;
        if (g.Geracao < 1) return "a geração da gráfica é inválida.";
        if (g.UltimaImpressao?.Geracao > g.Geracao || g.UltimoDisco?.Geracao > g.Geracao || g.UltimoPing?.Geracao > g.Geracao)
            return "há uma evidência da gráfica de uma geração futura.";
        var l = m.Laboratorio;
        if (l.Geracao < 1) return "a geração do laboratório é inválida.";
        if (l.UltimoPing?.Geracao > l.Geracao || l.UltimoWifi?.Geracao > l.Geracao || l.UltimaProjecao?.Geracao > l.Geracao || l.UltimoSmart?.Geracao > l.Geracao)
            return "há uma evidência do laboratório de uma geração futura.";
        if (m.Cobra.Historico.Any(x => x.Geracao > m.Geracao || x.Id >= m.Cobra.ProximoId)) return "a conversa com a Cobra está inconsistente.";
        var p = e.PrimeirosPassos;
        if (p.Geracao > m.Geracao || p.GeracaoComprovada > m.Geracao) return "os primeiros passos são de uma geração futura.";
        if (e.Rotina.Diario?.Valido(e.Rotina.Minuto) != true) return "o histórico de atividades é inválido.";
        if (e.Rotina.Minuto < Rotina.Inicio) return "o relógio está antes do início do jogo.";
        return null;
    }

    static JsonSerializerOptions CriarOpcoes()
    {
        var o = new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            IgnoreReadOnlyProperties = true,
            Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
            TypeInfoResolver = new DefaultJsonTypeInfoResolver { Modifiers = { Gatilhos } },
        };
        o.Converters.Add(new JsonStringEnumConverter());
        o.Converters.Add(new DicionarioOrdenado());
        o.Converters.Add(new ConjuntoOrdenado());
        return o;
    }

    /// <summary>O gatilho da agenda é abstrato: o save grava o tipo em "tipo".</summary>
    static void Gatilhos(JsonTypeInfo t)
    {
        if (t.Type != typeof(Gatilho)) return;
        t.PolymorphismOptions = new JsonPolymorphismOptions
        {
            TypeDiscriminatorPropertyName = "tipo",
            UnknownDerivedTypeHandling = JsonUnknownDerivedTypeHandling.FailSerialization,
            DerivedTypes =
            {
                new JsonDerivedType(typeof(Gatilho.Horario), "horario"),
                new JsonDerivedType(typeof(Gatilho.NaEtapa), "naEtapa"),
                new JsonDerivedType(typeof(Gatilho.DepoisDoTutorial), "depoisDoTutorial"),
                new JsonDerivedType(typeof(Gatilho.NoLocal), "noLocal"),
            },
        };
    }

    // Dicionários e conjuntos saem em ordem alfabética: o mesmo estado gera sempre o mesmo texto.

    sealed class DicionarioOrdenado : JsonConverter<ImmutableDictionary<string, string>>
    {
        public override ImmutableDictionary<string, string> Read(ref Utf8JsonReader r, Type t, JsonSerializerOptions o) =>
            (JsonSerializer.Deserialize<Dictionary<string, string>>(ref r) ?? new()).ToImmutableDictionary();

        public override void Write(Utf8JsonWriter w, ImmutableDictionary<string, string> valor, JsonSerializerOptions o)
        {
            w.WriteStartObject();
            foreach (var (k, v) in valor.OrderBy(p => p.Key, StringComparer.Ordinal)) w.WriteString(k, v);
            w.WriteEndObject();
        }
    }

    sealed class ConjuntoOrdenado : JsonConverter<ImmutableHashSet<string>>
    {
        public override ImmutableHashSet<string> Read(ref Utf8JsonReader r, Type t, JsonSerializerOptions o) =>
            (JsonSerializer.Deserialize<List<string>>(ref r) ?? new()).ToImmutableHashSet();

        public override void Write(Utf8JsonWriter w, ImmutableHashSet<string> valor, JsonSerializerOptions o)
        {
            w.WriteStartArray();
            foreach (var v in valor.Order(StringComparer.Ordinal)) w.WriteStringValue(v);
            w.WriteEndArray();
        }
    }
}
