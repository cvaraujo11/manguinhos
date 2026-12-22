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
    public event Action<Aviso, int>? Notificar;

    public void Registrar(TipoAviso tipo, string texto)
    {
        var aviso = new Aviso(Rotina.Minuto, tipo, texto);
        Rotina = Rotina with { Diario = Rotina.Diario.Adicionar(aviso) };
        Notificar?.Invoke(aviso, 1);
    }

    public void MarcarLidas() => Rotina = Rotina with { Diario = Rotina.Diario with { Novos = 0 } };

    public void Configurar(Func<Mundo> mundo, Func<bool> pausado)
    {
        _mundo = mundo;
        _pausado = pausado;
        Trocar(Rotina.Nova(AgendaHomelab.Itens, mundo()));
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

    public ResultadoRotina Concluir(string id)
    {
        var r = Aplicar(Rotina.Concluir(id, _mundo()),
            Rotina.Chamados.Any(c => c.Id == id && c.Estado == EstadoChamado.EmAndamento)
                ? TipoAviso.Incompleto : TipoAviso.Indisponivel);
        Sons.Atual?.ResultadoOperacao(r.Aceita);
        return r;
    }

    public void Esperar() => Trocar(Rotina.Esperar(_mundo()));

    public ResultadoRotina Dormir() => Aplicar(Rotina.Dormir(_mundo()));

    /// <summary>O simulado da segunda, no colégio: o relógio pula para o meio-dia.</summary>
    public ResultadoRotina FazerSimulado() => Aplicar(Rotina.FazerSimulado(_mundo()));

    ResultadoRotina Aplicar(ResultadoRotina r, TipoAviso falha = TipoAviso.Indisponivel)
    {
        if (!r.Aceita)
        {
            Registrar(falha, r.Saida);
            r = r with { Saida = Aviso.Rotulo(falha) + " · " + r.Saida };
        }
        Trocar(r.Aceita ? r.Rotina : Rotina);
        return r with { Rotina = Rotina };
    }

    void Trocar(Rotina nova)
    {
        if (nova == Rotina) return;
        var antes = Rotina;
        var lote = Diario.Mudancas(antes, nova);
        var diario = antes.Diario;
        foreach (var a in lote) diario = diario.Adicionar(a);
        Rotina = nova = nova with { Diario = diario };
        if (lote.Count > 0)
        {
            var destaque = lote.MaxBy(a => a.Prioridade())!;
            Notificar?.Invoke(destaque, lote.Count);
            // Apenas uma chegada isolada abre o atalho para o app correspondente.
            if (lote.Count == 1 && destaque.Tipo == TipoAviso.Mensagem)
                Chegou?.Invoke(nova.Caixa[^1].De, nova.Caixa[^1].Assunto, false);
            if (lote.Count == 1 && destaque.Tipo == TipoAviso.Oferta)
                Chegou?.Invoke(nova.Chamados[^1].Cliente, nova.Chamados[^1].Titulo, true);
        }
        Mudou?.Invoke(nova);
    }
}
