using System.Linq;
using Godot;
using Manguinhos.Motor;

namespace Manguinhos.Jogo;

/// <summary>
/// Papo: conversas em balões com a Cobra, a gráfica, a professora do laboratório e a mãe.
/// O celular e o MouriscoOS usam esta mesma apresentação, os mesmos dados de conversa e marcadores de leitura.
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
    readonly CanalCobra _canal;
    readonly VisualPapo _visual;
    readonly System.Action<string>? _guardarRascunho;
    string _rascunho = "";
    LineEdit? _entradaAtual;
    public EstadoLeituraPapo Leituras { get; }

    public AppPapo(CanalCobra canal = CanalCobra.Celular, EstadoLeituraPapo? leituras = null, System.Func<TemaMourisco>? tema = null, System.Func<int>? tamanhoTexto = null, System.Action<string>? guardarRascunho = null)
    {
        _canal = canal;
        Leituras = leituras ?? new EstadoLeituraPapo();
        _visual = new VisualPapo(tema, tamanhoTexto);
        _guardarRascunho = guardarRascunho;
    }
    bool _esperandoCobra;
    bool _digitando;
    bool _focarEntrada;

    public override string Id => "papo";
    public override string Nome => "Papo";
    public override string Icone => "chat-bubble";
    public override Color Cor => _visual.Ok;

    public override int Selo(ContextoCelular c) => Contatos.Sum(k => NaoLidas(k.Id, c));

    public override bool Voltar()
    {
        if (_contato is null) return false;
        _contato = null;
        return true;
    }

    public override void Focar(string? detalhe) => _contato = string.IsNullOrEmpty(detalhe) ? null : detalhe;

    public override bool RolarParaFim => _contato is not null;

    public void GuardarFoco()
    {
        if (_entradaAtual is not null && GodotObject.IsInstanceValid(_entradaAtual) && _entradaAtual.IsInsideTree() && _entradaAtual.HasFocus()) _focarEntrada = true;
    }

    public void RestaurarRascunho(string texto)
    {
        _rascunho = texto;
        _entradaAtual = null;
        _focarEntrada = false;
    }

    int NaoLidas(string contato, ContextoCelular c) => contato switch
    {
        Cobra => c.Mundo().Cobra.Historico.Count(m => m.Autor == AutorCobra.Cobra && m.Id > Leituras.UltimaCobra),
        Grafica => System.Math.Max(0, FalasDaGrafica(c) - Leituras.FalasGrafica),
        Mae => c.Dia?.Rotina.Caixa.Count(m => m.De == RemetenteMae && !m.Lida) ?? 0,
        _ => 0,
    };

    public override void Montar(VBoxContainer corpo, ContextoCelular c)
    {
        GuardarFoco();
        _visual.LarguraBalao = _canal == CanalCobra.Pc ? Mathf.Clamp(corpo.Size.X - 24, 220, 480) : 220;
        // Contato vazio ou desconhecido (por exemplo, de um aviso) cai na lista de conversas.
        var contato = Contatos.FirstOrDefault(k => k.Id == _contato);
        if (contato.Id is null)
        {
            _contato = null;
            MontarLista(corpo, c);
            return;
        }
        var (_, nome, cor) = contato;
        corpo.AddChild(_visual.Rotulo(nome, 20, _visual.CorContato(cor)));
        switch (_contato)
        {
            case Cobra: MontarCobra(corpo, c); break;
            case Grafica: MontarGrafica(corpo, c); break;
            case Mae: MontarMae(corpo, c); break;
            default: corpo.AddChild(_visual.Rotulo("Nenhuma mensagem ainda.", 15, _visual.TextoSuave)); break;
        }
    }

    void MontarLista(VBoxContainer corpo, ContextoCelular c)
    {
        corpo.AddChild(_visual.Rotulo("Conversas", 22));
        foreach (var (id, nome, cor) in Contatos)
        {
            var naoLidas = NaoLidas(id, c);
            var b = _visual.Botao($"{(naoLidas > 0 ? "● " : "")}{nome}\n{Previa(id, c)}", () => { _contato = id; c.Redesenhar(); });
            b.AddThemeColorOverride("font_color", naoLidas > 0 ? _visual.CorContato(cor) : _visual.Texto);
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
        if (_esperandoCobra && ultimo is { Autor: AutorCobra.Cobra } && ultimo.Id > Leituras.UltimaCobra && !_digitando)
        {
            _digitando = true;
            c.Dono.GetTree().CreateTimer(SegundosDigitando).Timeout += () =>
            {
                _digitando = _esperandoCobra = false;
                if (!GodotObject.IsInstanceValid(c.Dono) || !c.Dono.IsInsideTree()) return;
                c.Redesenhar();
            };
        }
        if (historico.Count == 0)
            corpo.AddChild(Balao("Oi! Eu sou a Cobra. Acompanho seu trabalho no celular e no PC. Pergunte ou peça uma dica quando precisar.", false, null));
        foreach (var m in historico)
        {
            if (_digitando && m == ultimo) break;
            corpo.AddChild(Balao(m.Autor == AutorCobra.Cobra ? Entradas.Instrucao(m.Texto) : m.Texto, m.Autor == AutorCobra.Jogador, m.Canal != _canal ? (m.Canal == CanalCobra.Pc ? "no PC" : "pelo celular") : null, c));
        }
        if (_digitando) corpo.AddChild(_visual.Rotulo("Cobra está digitando…", 14, _visual.TextoSuave));
        else if (ultimo is not null) Leituras.MarcarCobra(ultimo.Id);

        var rapidas = new HFlowContainer();
        rapidas.AddThemeConstantOverride("h_separation", 6);
        rapidas.AddThemeConstantOverride("v_separation", 6);
        corpo.AddChild(rapidas);
        rapidas.AddChild(Rapida("Me dá uma dica", () => c.Aplicar(new Acao.PedirDicaCobra(_canal, PassoAtual(c))), c));
        rapidas.AddChild(Rapida("O que eu faço agora?", () => Falar("O que eu faço agora?", c), c));
        rapidas.AddChild(Rapida("Valeu!", () => Falar("Valeu!", c), c));

        var linha = new HBoxContainer();
        linha.AddThemeConstantOverride("separation", 6);
        corpo.AddChild(linha);
        var entrada = new LineEdit { PlaceholderText = "Escreva para a Cobra", SizeFlagsHorizontal = Control.SizeFlags.ExpandFill, Text = _rascunho, MaxLength = Manguinhos.Motor.Cobra.LimiteTexto };
        _entradaAtual = entrada;
        entrada.TextChanged += texto => { _rascunho = texto; _guardarRascunho?.Invoke(texto); };
        linha.AddChild(entrada);
        void Enviar()
        {
            var texto = entrada.Text.Trim();
            if (texto.Length == 0) return;
            _rascunho = "";
            _guardarRascunho?.Invoke("");
            _focarEntrada = _esperandoCobra = true;
            Falar(texto, c);
        }
        entrada.TextSubmitted += _ => Enviar();
        var enviar = _visual.BotaoPrincipal("Enviar", Enviar);
        linha.AddChild(enviar);
        if (_focarEntrada)
        {
            Callable.From(() =>
            {
                if (!GodotObject.IsInstanceValid(entrada) || !entrada.IsInsideTree() || !entrada.IsVisibleInTree()) return;
                entrada.GrabFocus();
                _focarEntrada = false;
            }).CallDeferred();
        }
    }

    void Falar(string texto, ContextoCelular c) => c.Aplicar(new Acao.FalarComCobra(texto, _canal, PassoAtual(c)));

    /// <summary>Com o tutorial em andamento, a Cobra dá a dica do passo atual.</summary>
    static Passo? PassoAtual(ContextoCelular c) => c.Estado() is { Concluido: false } e ? e.Atual : null;

    Button Rapida(string texto, System.Action acao, ContextoCelular c)
    {
        var b = _visual.Botao(texto, () =>
        {
            _esperandoCobra = true;
            acao();
            c.Redesenhar();
        }, quebrar: false);
        b.AddThemeStyleboxOverride("normal", _visual.Caixa(_visual.DestaqueClaro, 16, 8));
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
            corpo.AddChild(Balao(f.Texto, f.Autor == AutorFala.Jogador, null, c));
        Leituras.MarcarGrafica(FalasDaGrafica(c));

        var resposta = Narrativa.RespostasGrafica.FirstOrDefault(e => e.Id == estado.Resposta);
        if (resposta is null) Escolhas(corpo, "Responder:", Narrativa.RespostasGrafica, id => c.ResponderGrafica(id), c);
        else if (mundo.EtapaAlcancada < Etapa.Operacao)
            corpo.AddChild(_visual.Rotulo(resposta.Intencao, 14, _visual.TextoSuave));

        // Reflexão final: só depois da primeira resposta à gráfica e da recuperação comprovada por evidência atual, e uma vez só.
        if (Narrativa.OfereceReflexao(mundo, estado.Resposta))
            Escolhas(corpo, "Contar o que aconteceu:", Narrativa.Reflexoes, id => c.Aplicar(new Acao.Refletir(id)), c);
        else if (Narrativa.Reflexoes.FirstOrDefault(e => e.Id == mundo.Reflexao) is { } reflexao)
            corpo.AddChild(_visual.Rotulo(reflexao.Intencao, 14, _visual.TextoSuave));

        if (!mundo.Grafica.AcessoRemoto && GraficaBairro.PodeInstalarRemoto(mundo))
            corpo.AddChild(_visual.Rotulo("Instale pela estação do PC do balcão, na gráfica (Objetivos).", 14, _visual.TextoSuave));
    }

    void Escolhas(VBoxContainer corpo, string titulo, System.Collections.Generic.IEnumerable<Narrativa.Escolha> escolhas,
        System.Action<string> escolher, ContextoCelular c)
    {
        corpo.AddChild(_visual.Rotulo(titulo, 14, _visual.TextoSuave));
        foreach (var e in escolhas)
        {
            var id = e.Id;
            var b = _visual.Botao(e.Titulo, () => { escolher(id); c.Redesenhar(); });
            b.TooltipText = e.Texto;
            corpo.AddChild(b);
        }
    }

    void MontarMae(VBoxContainer corpo, ContextoCelular c)
    {
        var mensagens = c.Dia?.Rotina.Caixa.Where(m => m.De == RemetenteMae).ToList() ?? new();
        if (mensagens.Count == 0) corpo.AddChild(_visual.Rotulo("Nenhuma mensagem ainda.", 15, _visual.TextoSuave));
        foreach (var m in mensagens) corpo.AddChild(Balao(m.Corpo, false, _visual.Hora(m.Minuto), c));
        // Marca como lida depois de montar: ler muda a rotina, e a rotina nova redesenha o celular.
        var naoLidas = mensagens.Where(m => !m.Lida).Select(m => m.Id).ToList();
        if (naoLidas.Count > 0 && c.Dia is { } dia) Callable.From(() => naoLidas.ForEach(dia.Ler)).CallDeferred();
    }

    Control Balao(string texto, bool meu, string? rodape, ContextoCelular? ctx = null)
    {
        var caixa = new PanelContainer
        {
            SizeFlagsHorizontal = meu ? Control.SizeFlags.ShrinkEnd : Control.SizeFlags.ShrinkBegin,
            CustomMinimumSize = new Vector2(_visual.LarguraBalao, 0),
        };
        var estilo = _visual.Caixa(meu ? _visual.DestaqueClaro : _visual.Cartao, 16, 10, meu ? null : _visual.Linha);
        if (meu) estilo.CornerRadiusBottomRight = 4; else estilo.CornerRadiusBottomLeft = 4;
        caixa.AddThemeStyleboxOverride("panel", estilo);
        var coluna = new VBoxContainer();
        coluna.AddThemeConstantOverride("separation", 2);
        caixa.AddChild(coluna);
        var l = _visual.Rotulo(texto, 15);
        l.CustomMinimumSize = new Vector2(_visual.LarguraBalao - 20, 0);
        coluna.AddChild(l);
        if (ctx?.AbrirReferencia is { } abrirRef)
        {
            var refs = IntegracaoApps.ExtrairReferencias(texto);
            if (refs.Count > 0)
            {
                var fluxo = new HFlowContainer();
                fluxo.AddThemeConstantOverride("h_separation", 4);
                fluxo.AddThemeConstantOverride("v_separation", 4);
                foreach (var r in refs)
                {
                    var refLocal = r;
                    var link = _visual.Botao(r.Rotulo, () => abrirRef(refLocal), quebrar: false);
                    link.AddThemeFontSizeOverride("font_size", 11);
                    link.TooltipText = r.Tipo == TipoReferencia.UrlWeb ? $"Abrir no Navegador: {r.Valor}" : $"Abrir no MouriscoOS: {r.Valor}";
                    fluxo.AddChild(link);
                }
                coluna.AddChild(fluxo);
            }
        }
        if (rodape is not null) coluna.AddChild(_visual.Rotulo(rodape, 12, _visual.TextoSuave));
        return caixa;
    }
}
