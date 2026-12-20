using System.Collections.Immutable;

namespace Manguinhos.Motor;

/// <summary>Etapas do episódio “Um serviço para chamar de seu”.</summary>
public enum Etapa { Implantacao, Operacao, Incidente, Concluido }

/// <summary>Máquinas de casa (Pc, Roteador, Servidor), da gráfica do bairro (<see cref="GraficaBairro"/>) e do laboratório do colégio (<see cref="LaboratorioColegio"/>).</summary>
public enum MaquinaId { Pc, Roteador, Servidor, PcGrafica, ImpressoraGrafica, RoteadorGrafica, PcProfessorLab, Pc07Lab, Pc05Lab, SwitchLab,
    Pc01Telecentro, Pc02Telecentro, Pc03Telecentro, Pc04Telecentro, Pc05Telecentro, Pc06Telecentro, Pc07Telecentro, Pc08Telecentro, Pc09Telecentro, Pc10Telecentro,
    PcEquipe01Telecentro, PcEquipe02Telecentro, PcAtendimentoTelecentro }

/// <summary>Lugares da demo aonde o jogador vai pelo Mapa do celular. O homelab e o Wi-Fi de casa ficam no quarto.</summary>
public enum Local { Quarto, Colegio, Grafica, Telecentro }

public sealed record Maquina(MaquinaId Id, string Nome, string Ip);

/// <summary>Registro de uma consulta HTTP que pode servir de evidência.</summary>
public sealed record Evidencia(MaquinaId Origem, string Url, int Status, bool PortalIdentificado, long Geracao, bool PedidosIdentificado = false);

public sealed record Evento(MaquinaId Maquina, string Entrada, string Saida, MaquinaId? Estacao = null);

/// <summary>
/// Snapshot imutável do mundo simulado. Nada aqui toca disco, rede ou relógio real.
/// Cada alteração relevante avança <see cref="Geracao"/>; evidências de gerações antigas deixam de valer.
/// </summary>
public sealed record Mundo
{
    public EstadoSeguranca Seguranca { get; init; } = new();
    public const int LimiteHistorico = 30;
    public const string MarcadorPortal = "app=mouriscoos-homelab";

    /// <summary>Geração da rede de casa. A gráfica tem a sua (<see cref="EstadoGrafica.Geracao"/>).</summary>
    public long Geracao { get; init; } = 1;
    public Etapa Etapa { get; init; } = Etapa.Implantacao;
    /// <summary>Etapa mais avançada já alcançada. Não regride quando uma alteração reabre a recuperação.</summary>
    public Etapa EtapaAlcancada { get; init; } = Etapa.Implantacao;
    public ImmutableDictionary<string, string> Arquivos { get; init; } = ImmutableDictionary<string, string>.Empty;
    public ImmutableSortedDictionary<MaquinaId, EstadoEstacao> Estacoes { get; init; } = Computadores.Criar();
    public EstadoWeb Web { get; init; } = new();
    public bool ServicoAtivo { get; init; }
    /// <summary>Diretório lido de /etc/portal.conf no último início do serviço.</summary>
    public string? RaizAtiva { get; init; }
    public Evidencia? UltimaEvidencia { get; init; }
    public ImmutableList<Evento> Historico { get; init; } = ImmutableList<Evento>.Empty;
    public ImmutableList<string> Journal { get; init; } = ImmutableList<string>.Empty;
    public int DicasUsadas { get; init; }
    /// <summary>Cabo de rede entre o computador e o roteador. Desconectado, o computador fica sem rede.</summary>
    public bool CaboPcConectado { get; init; } = true;
    /// <summary>Roteador da prateleira. Desligado, nenhuma máquina alcança outra e o celular fica sem Wi-Fi.</summary>
    public bool RoteadorLigado { get; init; } = true;
    /// <summary>Conversa com a Cobra, a mesma no PC e no celular. Não faz parte do ambiente técnico.</summary>
    public EstadoCobra Cobra { get; init; } = new();
    /// <summary>Onde a protagonista está. Trocar de lugar não mexe no ambiente técnico nem avança a geração.</summary>
    public Local Local { get; init; } = Local.Quarto;
    /// <summary>Id da reflexão final (<see cref="Narrativa.Reflexoes"/>), escolhida uma vez após a recuperação comprovada.</summary>
    public string? Reflexao { get; init; }
    /// <summary>Estado técnico da gráfica do bairro: impressora, fila, disco, roteador e evidências de lá.</summary>
    public EstadoGrafica Grafica { get; init; } = new();
    /// <summary>Estado técnico do laboratório do Colégio Imperial: cabo do PC 07, access point, projetor, disco do PC 05 e evidências.</summary>
    public EstadoLaboratorio Laboratorio { get; init; } = new();
    /// <summary>Configuração do servidor de casa que o domingo exercita: enable, firewalld e SELinux.</summary>
    public EstadoServidor Servidor { get; init; } = new();

    public static string Chave(MaquinaId m, string caminho) => $"{m}:{caminho}";

    public string? Ler(MaquinaId m, string caminho) => Arquivos.TryGetValue(Chave(m, caminho), out var c) ? c : null;

    /// <summary>Caminhos dos arquivos de uma máquina, em ordem alfabética (para o explorador de arquivos).</summary>
    public IReadOnlyList<string> ArquivosDe(MaquinaId m)
    {
        var prefixo = $"{m}:";
        return Arquivos.Keys.Where(k => k.StartsWith(prefixo)).Select(k => k[prefixo.Length..]).Order(StringComparer.Ordinal).ToList();
    }
}
