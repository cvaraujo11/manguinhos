using System;
using System.Linq;
using Godot;
using Manguinhos.Motor;

namespace Manguinhos.Jogo;

/// <summary>
/// Faz o relógio do jogo andar e repassa ao motor (<see cref="Rotina"/>). O motor não tem relógio real:
/// aqui o tempo do Godot vira minutos de jogo, e o resto (agenda, prazos, chamados) é regra do motor.
/// </summary>
public partial class Dia : Node
{
    public static string AvisoOferta => $"Reputação: +{Rotina.GanhoReputacao} ao resolver, −{Rotina.PerdaPorExpirar} se assumir e atrasar. Recusar é definitivo e não custa pontos.";

    Func<Mundo> _mundo = null!;
    Func<bool> _pausado = () => false;
    double _acumulado;

    public Rotina Rotina { get; private set; } = new();

    /// <summary>A rotina mudou (tempo, leitura, chamado).</summary>
    public event Action<Rotina>? Mudou;
    /// <summary>Chegou mensagem ou chamado novo na agenda.</summary>
    public event Action<string, string, bool>? Chegou;   // remetente, assunto, é chamado
    /// <summary>Um compromisso assumido venceu.</summary>
    public event Action<Chamado>? Expirou;
    public event Action<string>? Lembrete;

    public void Configurar(Func<Mundo> mundo, Func<bool> pausado)
    {
        _mundo = mundo;
        _pausado = pausado;
        Rotina = Rotina.Nova(AgendaHomelab.Itens, mundo());
    }

    public override void _Process(double delta)
    {
        if (_pausado()) return;
        _acumulado += delta * Opcoes.Atual.MinutosPorSegundo;
        if (_acumulado < 1) return;
        var minutos = (int)_acumulado;
        _acumulado -= minutos;
        Trocar(Rotina.Avancar(minutos, _mundo()));
    }

    public void Observar(Mundo mundo) => Trocar(Rotina.Observar(mundo));

    /// <summary>O tutorial terminou (concluído ou pulado): libera a agenda da gráfica. Chamar de novo não muda nada.</summary>
    public void ConcluirTutorial() => Trocar(Rotina.ConcluirTutorial(_mundo()));

    /// <summary>Troca a rotina pela de um save, sem avisar de novo o que já tinha chegado.</summary>
    public void Restaurar(Rotina rotina)
    {
        Rotina = rotina;
        _acumulado = 0;
        Mudou?.Invoke(rotina);
    }

    public void Ler(string id) => Trocar(Rotina.Ler(id));

    public void Fixar(string? id) => Trocar(Rotina.Fixar(id));

    public ResultadoRotina Recusar(string id) => Aplicar(Rotina.Recusar(id));

    public ResultadoRotina Aceitar(string id) => Aplicar(Rotina.Aceitar(id));

    public ResultadoRotina Concluir(string id) => Aplicar(Rotina.Concluir(id, _mundo()));

    public void Esperar() => Trocar(Rotina.Esperar(_mundo()));

    public ResultadoRotina Dormir() => Aplicar(Rotina.Dormir(_mundo()));

    /// <summary>O simulado da segunda, no colégio: o relógio pula para o meio-dia.</summary>
    public ResultadoRotina FazerSimulado() => Aplicar(Rotina.FazerSimulado(_mundo()));

    ResultadoRotina Aplicar(ResultadoRotina r)
    {
        Trocar(r.Rotina);
        return r;
    }

    void Trocar(Rotina nova)
    {
        if (nova == Rotina) return;
        var antes = Rotina;
        Rotina = nova;
        foreach (var texto in nova.LembretesDesde(antes)) Lembrete?.Invoke(texto);
        foreach (var m in nova.Caixa.Where(m => !antes.Caixa.Any(a => a.Id == m.Id)))
            Chegou?.Invoke(m.De, m.Assunto, false);
        foreach (var c in nova.Chamados.Where(c => c.Pendente && !antes.Chamados.Any(a => a.Id == c.Id)))
            Chegou?.Invoke(c.Cliente, c.Titulo, true);
        foreach (var c in nova.Chamados.Where(c => c.Estado == EstadoChamado.Expirado && antes.Chamados.Any(a => a.Id == c.Id && a.Estado == EstadoChamado.EmAndamento)))
            Expirou?.Invoke(c);
        Mudou?.Invoke(nova);
    }
}
