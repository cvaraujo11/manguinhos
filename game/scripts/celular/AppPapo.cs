using System.Linq;
using Godot;
using Manguinhos.Motor;

namespace Manguinhos.Jogo;

/// <summary>
/// Papo: conversas em balões com a Cobra, a gráfica, a professora do laboratório e a mãe.
/// A conversa com a Cobra é o mesmo histórico da janela da Cobra no MouriscoOS (<c>Mundo.Cobra.Historico</c>).
/// </summary>
public sealed class AppPapo : AppCelular
{
    public const string Cobra = "cobra", Grafica = "grafica", Professora = "professora", Mae = "mae";
    /// <summary>Remetente das mensagens da mãe na agenda do motor (<see cref="AgendaHomelab"/>).</summary>
    public const string RemetenteMae = "Mãe";
    const double SegundosDigitando = 0.9;

    static readonly (string Id, string Nome, Color Cor)[] Contatos =
    {
        (Cobra, "Cobra", TemaCelular.Ok),
        (Grafica, "Gráfica do bairro", TemaCelular.Aviso),
        (Professora, "Professora do laboratório", TemaCelular.Destaque),
        (Mae, "Mãe", TemaCelular.Tijolo),
    };

    string? _contato;
    int _vistoCobra;
    /// <summary>Quantas falas da gráfica já foram vistas na conversa.</summary>
    int _vistoGrafica;
    bool _esperandoCobra;
    bool _digitando;
    bool _focarEntrada;

    public override string Id => "papo";
    public override string Nome => "Papo";
    public override string Icone => "chat-bubble";
    public override Color Cor => TemaCelular.Ok;

    public override int Selo(ContextoCelular c) => Contatos.Sum(k => NaoLidas(k.Id, c));

    public override bool Voltar()
    {
        if (_contato is null) return false;
        _contato = null;
        return true;
    }

    public override void Focar(string? detalhe) => _contato = string.IsNullOrEmpty(detalhe) ? null : detalhe;

    public override bool RolarParaFim => _contato is not null;

    int NaoLidas(string contato, ContextoCelular c) => contato switch
    {
        Cobra => c.Mundo().Cobra.Historico.Count(m => m.Autor == AutorCobra.Cobra && m.Id > _vistoCobra),
        Grafica => System.Math.Max(0, FalasDaGrafica(c) - _vistoGrafica),
        Mae => c.Dia?.Rotina.Caixa.Count(m => m.De == RemetenteMae && !m.Lida) ?? 0,
        _ => 0,
    };

    public override void Montar(VBoxContainer corpo, ContextoCelular c)
    {
        // Contato vazio ou desconhecido (por exemplo, de um aviso) cai na lista de conversas.
        var contato = Contatos.FirstOrDefault(k => k.Id == _contato);
        if (contato.Id is null)
        {
            _contato = null;
            MontarLista(corpo, c);
            return;
        }
        var (_, nome, cor) = contato;
        corpo.AddChild(TemaCelular.Rotulo(nome, 20, cor.Darkened(0.2f)));
        switch (_contato)
        {
            case Cobra: MontarCobra(corpo, c); break;
            case Grafica: MontarGrafica(corpo, c); break;
            case Mae: MontarMae(corpo, c); break;
            default: corpo.AddChild(TemaCelular.Rotulo("Nenhuma mensagem ainda.", 15, TemaCelular.TextoSuave)); break;
        }
    }

    void MontarLista(VBoxContainer corpo, ContextoCelular c)
    {
        corpo.AddChild(TemaCelular.Rotulo("Conversas", 22));
        foreach (var (id, nome, cor) in Contatos)
        {
            var naoLidas = NaoLidas(id, c);
            var b = TemaCelular.Botao($"{(naoLidas > 0 ? "● " : "")}{nome}\n{Previa(id, c)}", () => { _contato = id; c.Redesenhar(); });
            b.AddThemeColorOverride("font_color", naoLidas > 0 ? cor.Darkened(0.25f) : TemaCelular.Texto);
            corpo.AddChild(b);
        }
    }

    static string Previa(string contato, ContextoCelular c)
    {
        string texto = contato switch
        {
            Cobra => c.Mundo().Cobra.Historico.LastOrDefault()?.Texto ?? "Pergunte o que quiser sobre o homelab.",
            Grafica => ConversaGrafica(c)[^1].Texto,
            Mae => c.Dia?.Rotina.Caixa.LastOrDefault(m => m.De == RemetenteMae)?.Corpo ?? "",
            _ => "",
        };
        texto = texto.ReplaceLineEndings(" ");
        return texto.Length > 42 ? texto[..41] + "…" : texto;
    }

    void MontarCobra(VBoxContainer corpo, ContextoCelular c)
    {
        var historico = c.Mundo().Cobra.Historico;
        var ultimo = historico.LastOrDefault();
        // "digitando…": a resposta pedida no celular aparece depois de uma pausa curta.
        if (_esperandoCobra && ultimo is { Autor: AutorCobra.Cobra } && ultimo.Id > _vistoCobra && !_digitando)
        {
            _digitando = true;
            c.Dono.GetTree().CreateTimer(SegundosDigitando).Timeout += () =>
            {
                _digitando = _esperandoCobra = false;
                c.Redesenhar();
            };
        }
        if (historico.Count == 0)
            corpo.AddChild(Balao("Oi! Eu sou a Cobra. Aqui no celular eu comento e dou dicas; no PC eu confiro a evidência.", false, null));
        foreach (var m in historico)
        {
            if (_digitando && m == ultimo) break;
            corpo.AddChild(Balao(m.Texto, m.Autor == AutorCobra.Jogador, m.Canal == CanalCobra.Pc ? "no PC" : null));
        }
        if (_digitando) corpo.AddChild(TemaCelular.Rotulo("Cobra está digitando…", 14, TemaCelular.TextoSuave));
        else if (ultimo is not null) _vistoCobra = ultimo.Id;

        var rapidas = new HFlowContainer();
        rapidas.AddThemeConstantOverride("h_separation", 6);
        rapidas.AddThemeConstantOverride("v_separation", 6);
        corpo.AddChild(rapidas);
        rapidas.AddChild(Rapida("Me dá uma dica", () => c.Aplicar(new Acao.PedirDicaCobra(CanalCobra.Celular, PassoAtual(c))), c));
        rapidas.AddChild(Rapida("O que eu faço agora?", () => Falar("O que eu faço agora?", c), c));
        rapidas.AddChild(Rapida("Valeu!", () => Falar("Valeu!", c), c));

        var linha = new HBoxContainer();
        linha.AddThemeConstantOverride("separation", 6);
        corpo.AddChild(linha);
        var entrada = new LineEdit { PlaceholderText = "Escreva para a Cobra", SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        linha.AddChild(entrada);
        void Enviar()
        {
            var texto = entrada.Text.Trim();
            if (texto.Length == 0) return;
            _focarEntrada = _esperandoCobra = true;
            Falar(texto, c);
        }
        entrada.TextSubmitted += _ => Enviar();
        var enviar = TemaCelular.BotaoPrincipal("Enviar", Enviar);
        linha.AddChild(enviar);
        if (_focarEntrada)
        {
            _focarEntrada = false;
            entrada.CallDeferred(Control.MethodName.GrabFocus);
        }
    }

    void Falar(string texto, ContextoCelular c) => c.Aplicar(new Acao.FalarComCobra(texto, CanalCobra.Celular, PassoAtual(c)));

    /// <summary>Com o tutorial em andamento, a Cobra dá a dica do passo atual.</summary>
    static Passo? PassoAtual(ContextoCelular c) => c.Estado() is { Concluido: false } e ? e.Atual : null;

    Button Rapida(string texto, System.Action acao, ContextoCelular c)
    {
        var b = TemaCelular.Botao(texto, () =>
        {
            _esperandoCobra = true;
            acao();
            c.Redesenhar();
        }, quebrar: false);
        b.AddThemeStyleboxOverride("normal", TemaCelular.Caixa(TemaCelular.DestaqueClaro, 16, 8));
        b.AddThemeFontSizeOverride("font_size", 14);
        b.Disabled = _digitando;
        return b;
    }

    /// <summary>
    /// Conversa com a gráfica derivada do motor: abertura, resposta, recados do episódio e reflexão final; depois que a
    /// fila voltou sem perder pedido, a dona pede o acesso remoto (<see cref="FalasAcessoRemoto"/>).
    /// </summary>
    static System.Collections.Generic.IReadOnlyList<Fala> ConversaGrafica(ContextoCelular c) =>
        Narrativa.ConversaGrafica(c.Mundo(), c.Estado().Resposta).Concat(FalasAcessoRemoto(c.Mundo())).ToList();

    /// <summary>
    /// A dona autoriza o acesso remoto pelo Papo quando o motor deixa instalar (<see cref="GraficaBairro.PodeInstalarRemoto"/>);
    /// a instalação mesmo é presencial, pela estação do PC do balcão. Instalado, ela confirma; revogado, o pedido volta.
    /// </summary>
    static System.Collections.Generic.IEnumerable<Fala> FalasAcessoRemoto(Mundo m)
    {
        if (!m.Grafica.AcessoRemoto && !GraficaBairro.PodeInstalarRemoto(m)) yield break;
        yield return new Fala(AutorFala.Grafica,
            "A fila voltou e nenhum pedido se perdeu. Pode deixar um acesso remoto no PC do balcão, pra você me ajudar de casa. " +
            "Instala na próxima vez que vier aqui, comigo do lado.");
        if (!m.Grafica.AcessoRemoto) yield break;
        yield return new Fala(AutorFala.Jogador, "Instalei no PC do balcão. Fica tudo registrado no log de acesso.");
        yield return new Fala(AutorFala.Grafica, "Combinado. Se eu precisar, peço pra você tirar.");
    }

    static int FalasDaGrafica(ContextoCelular c) => ConversaGrafica(c).Count(f => f.Autor == AutorFala.Grafica);

    void MontarGrafica(VBoxContainer corpo, ContextoCelular c)
    {
        var estado = c.Estado();
        var mundo = c.Mundo();
        foreach (var f in ConversaGrafica(c))
            corpo.AddChild(Balao(f.Texto, f.Autor == AutorFala.Jogador, null));
        _vistoGrafica = FalasDaGrafica(c);

        var resposta = Narrativa.RespostasGrafica.FirstOrDefault(e => e.Id == estado.Resposta);
        if (resposta is null) Escolhas(corpo, "Responder:", Narrativa.RespostasGrafica, id => c.ResponderGrafica(id), c);
        else if (mundo.EtapaAlcancada < Etapa.Operacao)
            corpo.AddChild(TemaCelular.Rotulo(resposta.Intencao, 14, TemaCelular.TextoSuave));

        // Reflexão final: só depois da primeira resposta à gráfica e da recuperação comprovada por evidência atual, e uma vez só.
        if (Narrativa.OfereceReflexao(mundo, estado.Resposta))
            Escolhas(corpo, "Contar o que aconteceu:", Narrativa.Reflexoes, id => c.Aplicar(new Acao.Refletir(id)), c);
        else if (Narrativa.Reflexoes.FirstOrDefault(e => e.Id == mundo.Reflexao) is { } reflexao)
            corpo.AddChild(TemaCelular.Rotulo(reflexao.Intencao, 14, TemaCelular.TextoSuave));

        if (!mundo.Grafica.AcessoRemoto && GraficaBairro.PodeInstalarRemoto(mundo))
            corpo.AddChild(TemaCelular.Rotulo("Instale pela estação do PC do balcão, na gráfica (Objetivos).", 14, TemaCelular.TextoSuave));
    }

    static void Escolhas(VBoxContainer corpo, string titulo, System.Collections.Generic.IEnumerable<Narrativa.Escolha> escolhas,
        System.Action<string> escolher, ContextoCelular c)
    {
        corpo.AddChild(TemaCelular.Rotulo(titulo, 14, TemaCelular.TextoSuave));
        foreach (var e in escolhas)
        {
            var id = e.Id;
            var b = TemaCelular.Botao(e.Titulo, () => { escolher(id); c.Redesenhar(); });
            b.TooltipText = e.Texto;
            corpo.AddChild(b);
        }
    }

    static void MontarMae(VBoxContainer corpo, ContextoCelular c)
    {
        var mensagens = c.Dia?.Rotina.Caixa.Where(m => m.De == RemetenteMae).ToList() ?? new();
        if (mensagens.Count == 0) corpo.AddChild(TemaCelular.Rotulo("Nenhuma mensagem ainda.", 15, TemaCelular.TextoSuave));
        foreach (var m in mensagens) corpo.AddChild(Balao(m.Corpo, false, TemaCelular.Hora(m.Minuto)));
        // Marca como lida depois de montar: ler muda a rotina, e a rotina nova redesenha o celular.
        var naoLidas = mensagens.Where(m => !m.Lida).Select(m => m.Id).ToList();
        if (naoLidas.Count > 0 && c.Dia is { } dia) Callable.From(() => naoLidas.ForEach(dia.Ler)).CallDeferred();
    }

    static Control Balao(string texto, bool meu, string? rodape)
    {
        var caixa = new PanelContainer
        {
            SizeFlagsHorizontal = meu ? Control.SizeFlags.ShrinkEnd : Control.SizeFlags.ShrinkBegin,
            CustomMinimumSize = new Vector2(220, 0),
        };
        var estilo = TemaCelular.Caixa(meu ? TemaCelular.DestaqueClaro : TemaCelular.Cartao, 16, 10, meu ? null : TemaCelular.Linha);
        if (meu) estilo.CornerRadiusBottomRight = 4; else estilo.CornerRadiusBottomLeft = 4;
        caixa.AddThemeStyleboxOverride("panel", estilo);
        var coluna = new VBoxContainer();
        coluna.AddThemeConstantOverride("separation", 2);
        caixa.AddChild(coluna);
        var l = TemaCelular.Rotulo(texto, 15);
        l.CustomMinimumSize = new Vector2(200, 0);
        coluna.AddChild(l);
        if (rodape is not null) coluna.AddChild(TemaCelular.Rotulo(rodape, 12, TemaCelular.TextoSuave));
        return caixa;
    }
}
