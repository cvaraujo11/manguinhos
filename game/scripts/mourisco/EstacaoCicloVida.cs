using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using Manguinhos.Motor;

namespace Manguinhos.Jogo;

public partial class Estacao
{
    readonly HashSet<string> _emExecucao = new(StringComparer.Ordinal);
    readonly List<Action> _atualizadoresDash = new();

    static ImmutableSortedSet<string> MigrarAplicativosEmExecucao(EstadoEstacao e)
    {
        if (e.AplicativosEmExecucao is { } aplicativos) return aplicativos;
        var visiveis = e.Janelas.Where(p => p.Value.Visivel)
            .Select(p => CatalogoAplicativos.PorNomeDeJanela(p.Key).Id);
        return visiveis.ToImmutableSortedSet(StringComparer.Ordinal);
    }

    public EstadoAplicativo EstadoDe(Janela janela)
    {
        if (!_emExecucao.Contains(janela.IdAplicativo)) return EstadoAplicativo.Fechado;
        if (!janela.Visible) return EstadoAplicativo.Minimizado;
        return janela.Ativa ? EstadoAplicativo.Ativo : EstadoAplicativo.Aberto;
    }

    static string RotuloEstado(EstadoAplicativo estado) => estado switch
    {
        EstadoAplicativo.Ativo => "Em foco",
        EstadoAplicativo.Aberto => "Aberto em segundo plano",
        EstadoAplicativo.Minimizado => "Minimizado; clique para restaurar",
        _ => "Fechado; clique para abrir",
    };

    void AbrirAplicativo(Janela janela, Action? aoAbrir = null)
    {
        _emExecucao.Add(janela.IdAplicativo);
        janela.Mostrar();
        aoAbrir?.Invoke();
        AtualizarIndicadoresDash();
        GuardarDesktop();
    }

    void AlternarAplicativoNoDash(Janela janela, Action? aoAbrir)
    {
        if (janela.Visible && janela.Ativa) janela.Minimizar();
        else AbrirAplicativo(janela, aoAbrir);
    }

    void AtualizarIndicadoresDash()
    {
        foreach (var atualizar in _atualizadoresDash) atualizar();
    }
}
