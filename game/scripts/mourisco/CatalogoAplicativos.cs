using System;
using System.Collections.Generic;
using System.Linq;

namespace Manguinhos.Jogo;

public enum EstadoAplicativo { Fechado, Ativo, Aberto, Minimizado }

public sealed record AplicativoDesktop(string Id, string Nome, string Descricao, string Categoria, string Icone);

public static class CatalogoAplicativos
{
    public static readonly IReadOnlyList<AplicativoDesktop> Todos = new[]
    {
        new AplicativoDesktop("terminal", "Terminal", "Comandos e diagnósticos da estação", "Ferramentas", "terminal"),
        new AplicativoDesktop("arquivos", "Arquivos", "Pastas, arquivos e edição de textos", "Ferramentas", "folder"),
        new AplicativoDesktop("navegador", "Navegador", "Serviços e portais da rede simulada", "Ferramentas", "globo"),
        new AplicativoDesktop("rede", "Rede do laboratório", "Equipamentos e conectividade observáveis", "Ferramentas", "lan"),
        new AplicativoDesktop("papo", "Papo", "Conversas com contatos e com a Cobra", "Comunicação", "chat-bubble"),
        new AplicativoDesktop("correio", "Correio e chamados", "Mensagens e acompanhamento de atendimentos", "Comunicação", "mail-unread"),
        new AplicativoDesktop("objetivos", "Objetivos", "Tarefa atual e ações do episódio", "Acompanhamento", "circle-check"),
        new AplicativoDesktop("registros", "Registros", "Histórico de comandos e evidências", "Acompanhamento", "calendar"),
        new AplicativoDesktop("integridade", "Integridade", "Conferir arquivos e hashes SHA-256", "Segurança", "escudo"),
        new AplicativoDesktop("incidentes", "Incidentes", "Analisar evidências e falhas por equipamento", "Segurança", "pulso"),
        new AplicativoDesktop("configuracoes", "Configurações", "Aparência, rede, som e acessibilidade", "Sistema", "wrench"),
    };

    static readonly Dictionary<string, AplicativoDesktop> PorId = Todos.ToDictionary(a => a.Id, StringComparer.Ordinal);
    static readonly Dictionary<string, AplicativoDesktop> PorTitulo = Todos.ToDictionary(a => a.Nome, StringComparer.Ordinal);
    public static AplicativoDesktop Obter(string id) => PorId[id];
    public static AplicativoDesktop PorNomeDeJanela(string titulo) => PorTitulo[titulo];
}
