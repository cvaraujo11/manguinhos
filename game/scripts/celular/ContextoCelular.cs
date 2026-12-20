using System;
using Godot;
using Manguinhos.Motor;

namespace Manguinhos.Jogo;

/// <summary>O que os apps do celular podem ler e pedir. As regras continuam no motor; o app só mostra e repassa.</summary>
public sealed class ContextoCelular
{
    public required Func<Mundo> Mundo { get; init; }
    public required Func<PrimeirosPassos> Estado { get; init; }
    public required Action<string> ResponderGrafica { get; init; }
    /// <summary>Aplica uma ação ao mundo pela <see cref="Partida"/>, a dona do <see cref="Motor.Mundo"/>.</summary>
    public required Action<Acao> Aplicar { get; init; }
    /// <summary>Vai a outro lugar (tela de carregamento e cena nova). Falso quando não deu para ir.</summary>
    public required Func<Local, bool> IrPara { get; init; }
    public required Action Redesenhar { get; init; }
    /// <summary>Abre outro app; o segundo argumento é o detalhe passado a <see cref="AppCelular.Focar"/>.</summary>
    public required Action<string, string?> AbrirApp { get; init; }
    /// <summary>Abre outro app guardando a tela de origem para permitir retorno direto.</summary>
    public Action<string, string?>? AbrirComOrigem { get; init; }
    /// <summary>Retorna à origem registrada em <see cref="AbrirComOrigem"/>.</summary>
    public Action? VoltarOrigem { get; init; }
    public Func<bool>? TemOrigem { get; init; }
    public Func<string?>? RotuloOrigem { get; init; }
    /// <summary>Indica se o celular está realmente aberto e visível (evita consumir leituras fora da tela).</summary>
    public Func<bool>? CelularVisivel { get; init; }
    /// <summary>Equipamento atualmente em uso (no desktop), usado pela mentoria da Cobra.</summary>
    public Func<MaquinaId?>? MaquinaAtual { get; init; }
    public Action<ReferenciaTexto>? AbrirReferencia { get; init; }
    public Action? SolicitarPulsoAlerta { get; init; }
    public required Node Dono { get; init; }
    public Dia? Dia { get; init; }
    /// <summary>O tocador do app Som; anda com o celular entre as cenas.</summary>
    public Musica? Musica { get; init; }
}

/// <summary>Um app do celular. Cada um monta a própria tela dentro do corpo que o celular entrega.</summary>
public abstract class AppCelular
{
    public abstract string Id { get; }
    public abstract string Nome { get; }
    /// <summary>Ícone simbólico de game/icones/ (icon-development-kit do GNOME, CC0), sem a extensão.</summary>
    public abstract string Icone { get; }
    public abstract Color Cor { get; }

    /// <summary>Número no selo do ícone (não lidas, novos). Zero esconde o selo.</summary>
    public virtual int Selo(ContextoCelular c) => 0;

    /// <summary>Texto curto de acessibilidade para o selo (distingue não lidas de chamados novos).</summary>
    public virtual string DescricaoSelo(int qtd) => qtd == 1 ? "1 pendente" : $"{qtd} pendentes";

    /// <summary>Cor do selo do ícone (não lidas vs novos chamados).</summary>
    public virtual Color CorSelo => TemaCelular.Destaque;

    public abstract void Montar(VBoxContainer corpo, ContextoCelular c);

    /// <summary>Volta uma tela dentro do app. Falso quando já está na primeira tela, e o celular vai para a origem ou início.</summary>
    public virtual bool Voltar() => false;

    /// <summary>Chamado ao abrir o app por uma notificação ou destino explícito (contato, chamado, mensagem, local).</summary>
    public virtual void Focar(string? detalhe) { }

    /// <summary>Identificador do item ou tela em foco para pilha de retorno e sessão.</summary>
    public virtual string? DetalheSessao() => null;

    /// <summary>Resumo curto do estado atual do app para a tela de Recentes.</summary>
    public virtual string? ResumoSessao(ContextoCelular c) => null;

    /// <summary>Limpa o estado transitório do app ao trocar de partida/carregar save.</summary>
    public virtual void LimparSessao() { }

    /// <summary>Chamado quando o app deixa de ficar visível na tela (invalida leituras adiadas pendentes).</summary>
    public virtual void AoOcultar() { }

    /// <summary>Verdadeiro numa conversa: a tela abre rolada até a mensagem mais nova.</summary>
    public virtual bool RolarParaFim => false;

    /// <summary>Verdadeiro quando o app está em uma tela de detalhe/conversa (não na lista inicial).</summary>
    public virtual bool EmDetalhe => RolarParaFim;
}
