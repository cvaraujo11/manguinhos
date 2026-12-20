using System.Collections.Immutable;
using System.Linq;
using Godot;
using Manguinhos.Motor;

namespace Manguinhos.Jogo;

/// <summary>
/// Chamados: novos, com você e histórico, com o detalhe de cada um. "Comprovar" pede ao motor para fechar o chamado
/// com a evidência atual (<see cref="Rotina.Concluir"/>); sem evidência válida, a recusa aparece e a Cobra está a um toque.
/// No topo fica a tarefa do momento (primeiros passos ou objetivo do homelab).
/// </summary>
public sealed class AppChamados : AppCelular
{
    enum Filtro { Novos, ComVoce, Historico }

    Filtro _filtro = Filtro.Novos;
    string? _aberto;
    string? _abertoInvalido;
    ResultadoRotina? _resposta;

    public override string Id => "chamados";
    public override string Nome => "Chamados";
    public override string Icone => "wrench";
    public override Color Cor => TemaCelular.Aviso;
    public override Color CorSelo => TemaCelular.Aviso;
    public override string DescricaoSelo(int qtd) => qtd == 1 ? "1 novo" : $"{qtd} novos";

    public override int Selo(ContextoCelular c) => c.Dia?.Rotina.Chamados.Count(x => x.Estado == EstadoChamado.Aberto) ?? 0;

    public override bool EmDetalhe => _aberto is not null;

    public override string? DetalheSessao() => _aberto;

    public override string? ResumoSessao(ContextoCelular c)
    {
        if (_aberto is not null && c.Dia?.Rotina.Chamados.FirstOrDefault(x => x.Id == _aberto) is { } x)
            return $"{Situacao(x)} · {x.Titulo}";
        return _filtro switch
        {
            Filtro.Novos => "Novos",
            Filtro.ComVoce => "Com você",
            _ => "Histórico",
        };
    }

    public override void LimparSessao()
    {
        _filtro = Filtro.Novos;
        _aberto = null;
        _abertoInvalido = null;
        _resposta = null;
    }

    public override bool Voltar()
    {
        if (_aberto is null && _abertoInvalido is null) return false;
        _aberto = null;
        _abertoInvalido = null;
        _resposta = null;
        return true;
    }

    public override void Focar(string? detalhe)
    {
        _aberto = string.IsNullOrEmpty(detalhe) ? null : detalhe;
        _abertoInvalido = null;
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
        if (_aberto is not null)
        {
            _abertoInvalido = _aberto;
            _aberto = null;
        }
        corpo.AddChild(TemaCelular.Rotulo("Chamados", 22));
        if (_abertoInvalido is not null)
        {
            var aviso = new VBoxContainer();
            aviso.AddThemeConstantOverride("separation", 4);
            aviso.AddChild(TemaCelular.Rotulo("Chamado indisponível.", 14, TemaCelular.Texto));
            aviso.AddChild(TemaCelular.Rotulo("O atendimento solicitado não foi encontrado nesta partida.", 13, TemaCelular.TextoSuave));
            aviso.AddChild(TemaCelular.Botao("Voltar à lista", () => { _abertoInvalido = null; c.Redesenhar(); }, quebrar: false));
            corpo.AddChild(TemaCelular.EmCartao(aviso, TemaCelular.AvisoClaro));
        }
        corpo.AddChild(Tarefa(c));

        var abas = new HBoxContainer();
        abas.AddThemeConstantOverride("separation", 4);
        corpo.AddChild(abas);
        foreach (var (f, nome) in new[] { (Filtro.Novos, "Novos"), (Filtro.ComVoce, "Com você"), (Filtro.Historico, "Histórico") })
        {
            var qtd = chamados.Count(x => Em(x, f));
            var b = TemaCelular.Botao(qtd > 0 ? $"{nome} {qtd}" : nome, () => { _filtro = f; c.Redesenhar(); }, quebrar: false);
            b.Name = "Filtro_" + f;
            b.Alignment = HorizontalAlignment.Center;
            b.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
            b.AddThemeFontSizeOverride("font_size", 13);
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
            var fixado = c.Dia?.Rotina.ChamadoFixado == id;
            var b = TemaCelular.Botao($"{(fixado ? "Fixado · " : "")}{x.Cliente} · {x.Titulo}\n{Situacao(x)} · prazo {TemaCelular.Hora(x.Prazo)}", () => { Focar(id); c.Redesenhar(); });
            b.Name = "Chamado_" + id;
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
        if (c.TemOrigem?.Invoke() == true)
            corpo.AddChild(TemaCelular.Botao($"‹ Voltar para {c.RotuloOrigem?.Invoke() ?? "anterior"}", () => c.VoltarOrigem?.Invoke(), quebrar: false));

        var dia = c.Dia!;
        var topoMeta = new HFlowContainer();
        topoMeta.AddThemeConstantOverride("h_separation", 6);
        topoMeta.AddThemeConstantOverride("v_separation", 4);
        topoMeta.AddChild(TemaCelular.Rotulo(x.Cliente, 14, TemaCelular.TextoSuave, quebrar: false));
        if (AgendaHomelab.Itens.FirstOrDefault(i => i.Id == x.Id)?.TopicoEdital is { } topico)
            topoMeta.AddChild(TemaCelular.Pilula(topico, TemaCelular.DestaqueClaro, TemaCelular.Destaque, 11));
        corpo.AddChild(topoMeta);

        corpo.AddChild(TemaCelular.Rotulo(x.Titulo, 21));
        corpo.AddChild(TemaCelular.Rotulo($"{Situacao(x)} · aberto {TemaCelular.Hora(x.Abertura)} · prazo {TemaCelular.Hora(x.Prazo)}" + (x.Pendente ? $" · +{x.Experiencia} XP" : ""), 14, CorDe(x.Estado)));
        corpo.AddChild(TemaCelular.EmCartao(TemaCelular.Rotulo(x.Descricao, 15)));

        var id = x.Id;
        var guia = Orientacao.Criar(x, dia.Rotina, c.Mundo());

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
            corpo.AddChild(TemaCelular.Rotulo($"Passo {guia.Passo}/3 · {guia.Instrucao}", 15, guia.Pronto ? TemaCelular.Ok : TemaCelular.Texto));
            corpo.AddChild(TemaCelular.Botao(fixado ? "Desafixar da tela" : "Fixar na tela", () =>
            {
                dia.Fixar(fixado ? null : id);
                _resposta = null;
                c.Redesenhar();
            }));
            var requisito = x.Requisito;
            corpo.AddChild(TemaCelular.BotaoPrincipal("Comprovar", () =>
            {
                _resposta = dia.Concluir(id);
                // Falso sucesso: a Cobra comenta no Papo o que faltou neste chamado.
                if (!_resposta.Aceita) c.Aplicar(new Acao.ComentarRecusa(requisito));
                c.Redesenhar();
            }));
        }
        if (x.Estado == EstadoChamado.Expirado)
            corpo.AddChild(TemaCelular.EmCartao(TemaCelular.Rotulo("Prazo encerrado. Este atendimento não aceita mais comprovação.", 13, TemaCelular.Erro), TemaCelular.AvisoClaro));
        if (x.Estado == EstadoChamado.Resolvido)
            corpo.AddChild(TemaCelular.EmCartao(TemaCelular.Rotulo("Atendimento concluído e comprovado.", 13, TemaCelular.Ok), TemaCelular.OkClaro));

        // Ações rápidas contextuais (revalidam o chamado ao acionar).
        var rapidas = new HFlowContainer { Name = "AcoesRapidasChamado" };
        rapidas.AddThemeConstantOverride("h_separation", 6);
        rapidas.AddThemeConstantOverride("v_separation", 6);
        void IrAoMapa()
        {
            if (dia.Rotina.Chamados.FirstOrDefault(ch => ch.Id == id) is not { } atual) { c.Redesenhar(); return; }
            var g = Orientacao.Criar(atual, dia.Rotina, c.Mundo());
            var alvo = g.Destino.ToString().ToLowerInvariant();
            if (c.AbrirComOrigem is not null) c.AbrirComOrigem("mapa", alvo);
            else c.AbrirApp("mapa", alvo);
        }
        void IrAoHorario()
        {
            if (dia.Rotina.Chamados.FirstOrDefault(ch => ch.Id == id) is null) { c.Redesenhar(); return; }
            if (c.AbrirComOrigem is not null) c.AbrirComOrigem("horario", id);
            else c.AbrirApp("horario", id);
        }
        void IrACobra()
        {
            if (c.AbrirComOrigem is not null) c.AbrirComOrigem("papo", AppPapo.Cobra);
            else c.AbrirApp("papo", AppPapo.Cobra);
        }
        rapidas.AddChild(TemaCelular.Botao("Ver no Mapa", IrAoMapa, quebrar: false));
        rapidas.AddChild(TemaCelular.Botao("Ver no Horário", IrAoHorario, quebrar: false));
        rapidas.AddChild(TemaCelular.Botao("Cobra", IrACobra, quebrar: false));
        corpo.AddChild(rapidas);

        if (x.Estado != EstadoChamado.Expirado && _resposta is { } r)
        {
            corpo.AddChild(TemaCelular.Rotulo(r.Saida, 15, r.Aceita ? TemaCelular.Ok : TemaCelular.Aviso));
            if (!r.Aceita)
                corpo.AddChild(TemaCelular.Botao("Perguntar à Cobra", IrACobra));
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
        else if (Celular.ResolverChamadoAtivo(c.Dia?.Rotina, out var fixado) is { } ativo)
        {
            var guia = Orientacao.Criar(ativo, c.Dia!.Rotina, c.Mundo());
            coluna.AddChild(TemaCelular.Rotulo($"{(fixado ? "Fixado" : "Em andamento")} · {ativo.Titulo}", 15));
            coluna.AddChild(TemaCelular.Rotulo(guia.Instrucao, 14));
            var idAtivo = ativo.Id;
            coluna.AddChild(TemaCelular.Botao("Ver chamado", () => c.AbrirApp("chamados", idAtivo), quebrar: false));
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
