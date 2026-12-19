using System.Collections.Immutable;
using System.Linq;
using Godot;
using Manguinhos.Motor;

namespace Manguinhos.Jogo;

/// <summary>
/// Chamados: novos, com você e histórico, com o detalhe de cada um. "Comprovar" pede ao motor para fechar o chamado
/// com a evidência atual (<see cref="Rotina.Concluir"/>); sem evidência válida, a recusa aparece e a Cobra está a um toque.
/// No topo fica a tarefa do momento (primeiros passos ou objetivo do homelab), que antes era a aba Tarefas.
/// </summary>
public sealed class AppChamados : AppCelular
{
    enum Filtro { Novos, ComVoce, Historico }

    Filtro _filtro = Filtro.Novos;
    string? _aberto;
    ResultadoRotina? _resposta;

    public override string Id => "chamados";
    public override string Nome => "Chamados";
    public override string Icone => "wrench";
    public override Color Cor => TemaCelular.Aviso;

    public override int Selo(ContextoCelular c) => c.Dia?.Rotina.Chamados.Count(x => x.Estado == EstadoChamado.Aberto) ?? 0;

    public override bool Voltar()
    {
        if (_aberto is null) return false;
        _aberto = null;
        _resposta = null;
        return true;
    }

    public override void Focar(string? detalhe)
    {
        _aberto = detalhe;
        _resposta = null;
    }

    public override void Montar(VBoxContainer corpo, ContextoCelular c)
    {
        var chamados = c.Dia?.Rotina.Chamados ?? ImmutableList<Chamado>.Empty;
        if (_aberto is not null && chamados.FirstOrDefault(x => x.Id == _aberto) is { } aberto)
        {
            MontarDetalhe(corpo, aberto, c);
            return;
        }
        _aberto = null;
        corpo.AddChild(TemaCelular.Rotulo("Chamados", 22));
        corpo.AddChild(Tarefa(c));

        var abas = new HBoxContainer();
        abas.AddThemeConstantOverride("separation", 4);
        corpo.AddChild(abas);
        foreach (var (f, nome) in new[] { (Filtro.Novos, "Novos"), (Filtro.ComVoce, "Com você"), (Filtro.Historico, "Histórico") })
        {
            var qtd = chamados.Count(x => Em(x, f));
            var b = TemaCelular.Botao(qtd > 0 ? $"{nome} {qtd}" : nome, () => { _filtro = f; c.Redesenhar(); }, quebrar: false);
            b.Alignment = HorizontalAlignment.Center;
            b.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
            b.AddThemeFontSizeOverride("font_size", 14);
            if (f == _filtro) b.AddThemeStyleboxOverride("normal", TemaCelular.Caixa(TemaCelular.DestaqueClaro, 12, 8, TemaCelular.Destaque));
            abas.AddChild(b);
        }

        var lista = chamados.Where(x => Em(x, _filtro)).Reverse().ToList();
        if (lista.Count == 0) corpo.AddChild(TemaCelular.Rotulo(_filtro switch
        {
            Filtro.Novos => "Nenhum chamado novo.",
            Filtro.ComVoce => "Nenhum chamado com você.",
            _ => "Histórico vazio.",
        }, 15, TemaCelular.TextoSuave));
        foreach (var x in lista)
        {
            var id = x.Id;
            var marca = c.Dia?.Rotina.ChamadoFixado == id ? "Fixado · " : "";
            var b = TemaCelular.Botao($"{marca}{x.Cliente} · {x.Titulo}\n{Situacao(x)} · prazo {TemaCelular.Hora(x.Prazo)}", () => { Focar(id); c.Redesenhar(); });
            b.AddThemeColorOverride("font_color", CorDe(x.Estado));
            corpo.AddChild(b);
        }
    }

    static bool Em(Chamado x, Filtro f) => f switch
    {
        Filtro.Novos => x.Estado == EstadoChamado.Aberto,
        Filtro.ComVoce => x.Estado == EstadoChamado.EmAndamento,
        _ => !x.Pendente,
    };

    void MontarDetalhe(VBoxContainer corpo, Chamado x, ContextoCelular c)
    {
        corpo.AddChild(TemaCelular.Rotulo(x.Cliente, 14, TemaCelular.TextoSuave));
        corpo.AddChild(TemaCelular.Rotulo(x.Titulo, 21));
        corpo.AddChild(TemaCelular.Rotulo($"{Situacao(x)} · aberto {TemaCelular.Hora(x.Abertura)} · prazo {TemaCelular.Hora(x.Prazo)}" + (x.Pendente ? $" · +{x.Experiencia} XP" : ""), 14, CorDe(x.Estado)));
        corpo.AddChild(TemaCelular.EmCartao(TemaCelular.Rotulo(x.Descricao, 15)));
        var id = x.Id;
        var dia = c.Dia!;
        if (x.Estado == EstadoChamado.Aberto)
        {
            corpo.AddChild(TemaCelular.Rotulo(Dia.AvisoOferta, 14));
            corpo.AddChild(TemaCelular.BotaoPrincipal("Assumir", () => { _resposta = dia.Aceitar(id); c.Redesenhar(); }));
            corpo.AddChild(Menu.BotaoRecusar(() =>
            {
                _resposta = dia.Recusar(id);
                _filtro = Filtro.Historico;
                c.Redesenhar();
            }));
        }
        if (x.Estado == EstadoChamado.EmAndamento)
        {
            _filtro = Filtro.ComVoce;
            var fixado = dia.Rotina.ChamadoFixado == id;
            var guia = Orientacao.Criar(x, dia.Rotina, c.Mundo());
            corpo.AddChild(TemaCelular.Rotulo($"Passo {guia.Passo}/3 · {guia.Instrucao}", 15, guia.Pronto ? TemaCelular.Ok : TemaCelular.Texto));
            corpo.AddChild(TemaCelular.Botao(fixado ? "Desafixar da tela" : "Fixar na tela", () =>
            {
                dia.Fixar(fixado ? null : id);
                _resposta = null;
                c.Redesenhar();
            }));
            if (!guia.NoLocal && !guia.Pronto)
                corpo.AddChild(TemaCelular.Botao("Abrir Mapa", () => c.AbrirApp("mapa", null)));
            var requisito = x.Requisito;
            corpo.AddChild(TemaCelular.BotaoPrincipal("Comprovar", () =>
            {
                _resposta = dia.Concluir(id);
                // Falso sucesso: a Cobra comenta no Papo o que faltou neste chamado.
                if (!_resposta.Aceita) c.Aplicar(new Acao.ComentarRecusa(requisito));
                c.Redesenhar();
            }));
        }
        if (x.Estado != EstadoChamado.Expirado && _resposta is { } r)
        {
            corpo.AddChild(TemaCelular.Rotulo(r.Saida, 15, r.Aceita ? TemaCelular.Ok : TemaCelular.Aviso));
            if (!r.Aceita)
                corpo.AddChild(TemaCelular.Botao("Perguntar à Cobra", () => c.AbrirApp("papo", AppPapo.Cobra)));
        }
    }

    static Control Tarefa(ContextoCelular c)
    {
        var coluna = new VBoxContainer();
        coluna.AddThemeConstantOverride("separation", 4);
        var estado = c.Estado();
        if (!estado.Concluido)
        {
            coluna.AddChild(TemaCelular.Rotulo($"Primeiros passos · {estado.Numero}/{PrimeirosPassos.Ordem.Count}", 13, TemaCelular.TextoSuave));
            foreach (var p in PrimeirosPassos.Ordem)
            {
                var feito = estado.Cumprido(p);
                var atual = p == estado.Atual;
                coluna.AddChild(TemaCelular.Rotulo($"{(feito ? "✓" : atual ? "›" : "·")} {PrimeirosPassos.TextoDe(p).Titulo}", 15,
                    feito ? TemaCelular.TextoSuave : atual ? TemaCelular.Destaque.Darkened(0.2f) : TemaCelular.Texto));
            }
            coluna.AddChild(TemaCelular.Rotulo(Entradas.Instrucao(PrimeirosPassos.TextoDe(estado.Atual).Instrucao), 14, TemaCelular.TextoSuave));
        }
        else if (c.Dia?.Rotina.Acompanhamento(c.Mundo()) is { } guia)
        {
            coluna.AddChild(TemaCelular.Rotulo($"Fixado · {guia.Chamado.Titulo}", 15));
            coluna.AddChild(TemaCelular.Rotulo(guia.Instrucao, 14));
            coluna.AddChild(TemaCelular.Botao("Ver chamado", () => c.AbrirApp("chamados", guia.Chamado.Id)));
        }
        else
        {
            var mundo = c.Mundo();
            coluna.AddChild(TemaCelular.Rotulo("Homelab · Um serviço para chamar de seu", 13, TemaCelular.TextoSuave));
            coluna.AddChild(TemaCelular.Rotulo(Homelab.ObjetivoAtual(mundo), 15, mundo.Etapa == Etapa.Incidente ? TemaCelular.Erro : TemaCelular.Texto));
        }
        return TemaCelular.EmCartao(coluna, TemaCelular.DestaqueClaro);
    }

    static string Situacao(Chamado x) => x.Estado switch
    {
        EstadoChamado.Aberto => "novo",
        EstadoChamado.EmAndamento => "com você",
        EstadoChamado.Resolvido => "resolvido",
        EstadoChamado.Recusado => "recusado",
        _ => "vencido",
    };

    static Color CorDe(EstadoChamado e) => e switch
    {
        EstadoChamado.Resolvido => TemaCelular.Ok,
        EstadoChamado.Expirado => TemaCelular.Erro,
        EstadoChamado.EmAndamento => TemaCelular.Destaque.Darkened(0.2f),
        _ => TemaCelular.Aviso.Darkened(0.2f),
    };
}
