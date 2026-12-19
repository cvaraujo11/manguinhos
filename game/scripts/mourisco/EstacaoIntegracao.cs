using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Manguinhos.Motor;

namespace Manguinhos.Jogo;

public enum TipoClipboardMourisco { Vazio, Texto, Caminho, OperacaoArquivo }

public sealed record ItemClipboardMourisco(
    TipoClipboardMourisco Tipo,
    string Conteudo,
    MaquinaId? Maquina = null,
    string? Origem = null,
    bool Recortar = false);

public partial class Estacao
{
    ItemClipboardMourisco _clipboardMourisco = new(TipoClipboardMourisco.Vazio, "");
    readonly Stack<(Janela Origem, Control? Controle)> _pilhaRetornoIntegracao = new();

    ColorRect _camadaModalIntegracao = null!;
    PanelContainer _modalIntegracao = null!;
    VBoxContainer _corpoModalIntegracao = null!;
    Control? _focoAntesModalIntegracao;

    bool ModalIntegracaoVisivel => _camadaModalIntegracao is not null && _camadaModalIntegracao.Visible;

    void MontarIntegracaoDesktop()
    {
        _camadaModalIntegracao = new ColorRect
        {
            Name = "CamadaModalIntegracao",
            Visible = false,
            ZIndex = 130,
            Color = new Color(0, 0, 0, 0.36f),
            MouseFilter = Control.MouseFilterEnum.Stop,
        };
        _camadaModalIntegracao.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        _camadaModalIntegracao.GuiInput += e =>
        {
            if (e is InputEventMouseButton { ButtonIndex: MouseButton.Left, Pressed: true } mb
                && !_modalIntegracao.GetGlobalRect().HasPoint(mb.GlobalPosition))
            {
                FecharModalIntegracao();
                _camadaModalIntegracao.AcceptEvent();
            }
        };
        var centro = new CenterContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
        centro.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        _camadaModalIntegracao.AddChild(centro);

        _modalIntegracao = new PanelContainer
        {
            Name = "ModalIntegracao",
            MouseFilter = Control.MouseFilterEnum.Stop,
            CustomMinimumSize = new Vector2(420, 0),
        };
        _corpoModalIntegracao = new VBoxContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        _corpoModalIntegracao.AddThemeConstantOverride("separation", 8);
        _modalIntegracao.AddChild(_corpoModalIntegracao);
        centro.AddChild(_modalIntegracao);
        _raiz.AddChild(_camadaModalIntegracao);
    }

    void AbrirModalIntegracao(string titulo, Action<VBoxContainer> preencher, Control? focoInicial = null)
    {
        if (_camadaModalIntegracao is null || _modalIntegracao is null) return;
        _focoAntesModalIntegracao = GetViewport().GuiGetFocusOwner();
        LimparDesktop(_corpoModalIntegracao);
        _modalIntegracao.AddThemeStyleboxOverride("panel", _cores.Sobreposicao());

        var cab = new HBoxContainer();
        var lbl = new Label
        {
            Text = titulo,
            ThemeTypeVariation = "RotuloTitulo",
            SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
        };
        lbl.AddThemeFontSizeOverride("font_size", TemaMourisco.Secao);
        cab.AddChild(lbl);
        var btnFechar = new Button
        {
            Text = "×",
            TooltipText = "Fechar (Esc)",
            CustomMinimumSize = new Vector2(24, 24),
        };
        btnFechar.AddThemeStyleboxOverride("normal", _cores.BotaoPlano());
        btnFechar.Pressed += FecharModalIntegracao;
        cab.AddChild(btnFechar);
        _corpoModalIntegracao.AddChild(cab);

        preencher(_corpoModalIntegracao);

        var limites = LimitesVisiveis();
        _modalIntegracao.CustomMinimumSize = new Vector2(Mathf.Clamp(limites.Size.X - 48, 300, 440), 0);
        _camadaModalIntegracao.Color = new Color(0, 0, 0, _cores.Escuro ? 0.45f : 0.25f);
        _camadaModalIntegracao.Visible = true;
        _camadaModalIntegracao.MoveToFront();
        Callable.From(() =>
        {
            if (!_camadaModalIntegracao.Visible) return;
            if (focoInicial is not null && GodotObject.IsInstanceValid(focoInicial)) focoInicial.GrabFocus();
            else Controles(_corpoModalIntegracao).FirstOrDefault(PodeFocar)?.GrabFocus();
        }).CallDeferred();
    }

    void FecharModalIntegracao()
    {
        if (_camadaModalIntegracao is null) return;
        _camadaModalIntegracao.Visible = false;
        var anterior = _focoAntesModalIntegracao;
        _focoAntesModalIntegracao = null;
        if (anterior is not null && GodotObject.IsInstanceValid(anterior) && anterior.IsVisibleInTree())
            anterior.GrabFocus();
    }

    // ---------- Área de transferência compartilhada ----------

    void CopiarTextoCompartilhado(string texto, string origem)
    {
        if (string.IsNullOrEmpty(texto)) return;
        _clipboardMourisco = new ItemClipboardMourisco(TipoClipboardMourisco.Texto, texto, Computador, origem);
        DisplayServer.ClipboardSet(texto);
    }

    void CopiarCaminhoCompartilhado(MaquinaId maquina, string caminho, string origem)
    {
        var norm = SistemaArquivos.NormalizarCaminho(caminho);
        _clipboardMourisco = new ItemClipboardMourisco(TipoClipboardMourisco.Caminho, norm, maquina, origem);
        DisplayServer.ClipboardSet(norm);
    }

    void CopiarOperacaoArquivoCompartilhada(MaquinaId maquina, string caminho, bool recortar)
    {
        var norm = SistemaArquivos.NormalizarCaminho(caminho);
        _clipboardMourisco = new ItemClipboardMourisco(TipoClipboardMourisco.OperacaoArquivo, norm, maquina, "Arquivos", recortar);
    }

    string ObterTextoClipboardCompartilhado()
    {
        var real = DisplayServer.ClipboardGet();
        if (!string.IsNullOrEmpty(real)) return real;
        return _clipboardMourisco.Tipo is TipoClipboardMourisco.Texto or TipoClipboardMourisco.Caminho
            ? _clipboardMourisco.Conteudo
            : "";
    }

    void RegistrarOrigemIntegracao(Janela? origem, Control? controleOrigem = null)
    {
        if (origem is null || !origem.Visible) return;
        var foco = controleOrigem ?? GetViewport().GuiGetFocusOwner();
        if (foco is not null && !origem.IsAncestorOf(foco)) foco = null;
        _pilhaRetornoIntegracao.Push((origem, foco));
        while (_pilhaRetornoIntegracao.Count > 8)
        {
            var itens = _pilhaRetornoIntegracao.ToList();
            itens.RemoveAt(itens.Count - 1);
            _pilhaRetornoIntegracao.Clear();
            foreach (var it in itens.AsEnumerable().Reverse()) _pilhaRetornoIntegracao.Push(it);
        }
    }

    Janela? ConsumirRetornoIntegracao(Janela fechada)
    {
        while (_pilhaRetornoIntegracao.Count > 0)
        {
            var (origem, controle) = _pilhaRetornoIntegracao.Pop();
            if (origem == fechada || !GodotObject.IsInstanceValid(origem) || !origem.Visible) continue;
            if (controle is not null && GodotObject.IsInstanceValid(controle) && controle.IsVisibleInTree() && PodeFocar(controle))
                _focosJanelas[origem] = controle;
            return origem;
        }
        return null;
    }

    // ---------- Associação de arquivos e "Abrir com..." ----------

    public bool AbrirArquivoAssociado(MaquinaId maquina, string caminho, string? appPreferido = null, Janela? origem = null)
    {
        if (!Computadores.Acessivel(Mundo, Computador, maquina))
        {
            Partida.Atual.Dia.Registrar(TipoAviso.Indisponivel,
                $"Sem acesso a {Homelab.DaMaquina(maquina).Nome}. Verifique a conexão de rede.");
            return false;
        }
        var norm = SistemaArquivos.NormalizarCaminho(caminho);
        var info = SistemaArquivos.Propriedades(Mundo, maquina, norm);
        if (info is null)
        {
            Partida.Atual.Dia.Registrar(TipoAviso.Indisponivel, $"Arquivo ou pasta não encontrado: {norm}");
            return false;
        }

        if (origem is not null) RegistrarOrigemIntegracao(origem);
        var assoc = IntegracaoApps.AssociarArquivo(norm, info.Diretorio, info.SomenteLeitura);
        var destino = appPreferido ?? assoc.AplicativoPadrao;

        if (destino == IntegracaoApps.AppTerminal)
        {
            var dir = info.Diretorio ? norm : SistemaArquivos.DiretorioPai(norm);
            return AbrirTerminalNoDiretorio(maquina, dir, origem: null);
        }
        if (destino == IntegracaoApps.AppArquivos || info.Diretorio)
        {
            _maquinaArquivos = maquina;
            AbrirAplicativo(_janArquivos, AtualizarArquivos);
            NavegarDiretorio(info.Diretorio ? norm : SistemaArquivos.DiretorioPai(norm));
            if (!info.Diretorio)
            {
                _selecaoArquivos = norm;
                AtualizarVistaDiretorio();
            }
            return true;
        }

        // Editor de texto (padrão seguro — scripts nunca executam automaticamente).
        AbrirAplicativo(_janArquivos, null);
        AbrirDocumentoNoEditor(maquina, norm, focar: true);
        return true;
    }

    // ---------- Integração bidirecional Terminal ↔ Arquivos ----------

    public bool AbrirTerminalNoDiretorio(MaquinaId maquina, string diretorio, Janela? origem = null)
    {
        if (!Computadores.Acessivel(Mundo, Computador, maquina))
        {
            Partida.Atual.Dia.Registrar(TipoAviso.Indisponivel,
                $"Sem acesso a {Homelab.DaMaquina(maquina).Nome} para abrir o Terminal.");
            return false;
        }
        if (origem is not null) RegistrarOrigemIntegracao(origem);
        var norm = SistemaArquivos.NormalizarCaminho(diretorio);
        if (!SistemaArquivos.DiretorioExiste(Mundo, maquina, norm))
            norm = TerminalProdutividade.DiretorioInicial(maquina);

        AbrirAplicativo(_janTerminal, null);
        var existente = _abasTerminal.FindIndex(a => a.Maquina == maquina && a.Diretorio == norm);
        var anunciarDiretorio = true;
        if (existente >= 0)
        {
            SelecionarAbaTerminal(existente);
            anunciarDiretorio = false;
        }
        else if (_abasTerminal.Count < LimiteAbasTerminal)
        {
            NovaAbaTerminal(maquina);
            if (AbaAtual is { } aba) aba.Diretorio = norm;
        }
        else if (AbaAtual is { } atual)
        {
            anunciarDiretorio = atual.Maquina != maquina || atual.Diretorio != norm;
            atual.Maquina = maquina;
            atual.Diretorio = norm;
        }
        _maquina = maquina;
        AtualizarIdentificacaoTerminal();
        AtualizarContextoEstacao();
        if (anunciarDiretorio)
            EscreverBloco(TipoLinhaTerminal.Sistema, $"Diretório ativo: {norm}");
        _entrada.GrabFocus();
        GuardarDesktop();
        return true;
    }

    public bool AbrirArquivosDoTerminal(string? caminhoExplicito = null)
    {
        var aba = AbaAtual;
        var maq = aba?.Maquina ?? _maquina;
        var dirBase = aba?.Diretorio ?? TerminalProdutividade.DiretorioInicial(maq);
        var alvo = string.IsNullOrWhiteSpace(caminhoExplicito)
            ? dirBase
            : SistemaArquivos.NormalizarCaminho(caminhoExplicito, dirBase, TerminalProdutividade.DiretorioInicial(maq));
        return AbrirArquivoAssociado(maq, alvo,
            SistemaArquivos.DiretorioExiste(Mundo, maq, alvo) ? IntegracaoApps.AppArquivos : null,
            origem: _janTerminal);
    }

    // ---------- Links interativos ----------

    public bool AbrirReferencia(ReferenciaTexto referencia, Janela? origem = null)
    {
        if (origem is not null) RegistrarOrigemIntegracao(origem);
        if (referencia.Tipo == TipoReferencia.UrlWeb)
        {
            if (!IntegracaoApps.UrlSimuladaValida(referencia.Valor))
            {
                Partida.Atual.Dia.Registrar(TipoAviso.Indisponivel, $"Endereço não suportado no navegador simulado: {referencia.Valor}");
                return false;
            }
            AbrirAplicativo(_janNavegador, null);
            NavegarWeb(referencia.Valor);
            return true;
        }

        // Caminho de arquivo: tenta na máquina ativa de Arquivos e depois na estação local.
        var maq = SistemaArquivos.ArquivoExiste(Mundo, _maquinaArquivos, referencia.Valor) || SistemaArquivos.DiretorioExiste(Mundo, _maquinaArquivos, referencia.Valor)
            ? _maquinaArquivos
            : Computador;
        return AbrirArquivoAssociado(maq, referencia.Valor, origem: null);
    }

    void AdicionarReferenciasInterativas(VBoxContainer pai, string texto, Janela? origem)
    {
        var refs = IntegracaoApps.ExtrairReferencias(texto);
        if (refs.Count == 0) return;
        var fluxo = new HFlowContainer();
        fluxo.AddThemeConstantOverride("h_separation", 6);
        fluxo.AddThemeConstantOverride("v_separation", 4);
        foreach (var r in refs)
        {
            var refLocal = r;
            var icone = r.Tipo == TipoReferencia.UrlWeb ? "globo" : "file-code";
            var b = new Button
            {
                Text = r.Rotulo,
                Icon = Paleta.Icone(icone),
                TooltipText = r.Tipo == TipoReferencia.UrlWeb
                    ? $"Abrir no Navegador: {r.Valor}"
                    : $"Abrir no MouriscoOS: {r.Valor}",
                CustomMinimumSize = new Vector2(0, 24),
            };
            b.AddThemeFontSizeOverride("font_size", 11);
            b.AddThemeConstantOverride("icon_max_width", 12);
            b.AddThemeStyleboxOverride("normal", _cores.BotaoPlano(true));
            b.AddThemeColorOverride("font_color", _cores.TextoDestaque);
            b.Pressed += () => AbrirReferencia(refLocal, origem);
            fluxo.AddChild(b);
        }
        pai.AddChild(fluxo);
    }

    // ---------- Compartilhar diagnóstico com a Cobra ----------

    void AbrirModalCompartilharCobra(ContextoDiagnostico ctx, Janela? origem = null)
    {
        if (!ContaConectada)
        {
            Partida.Atual.Dia.Registrar(TipoAviso.Indisponivel,
                "Entre com sua conta no painel superior para compartilhar diagnósticos com a Cobra.");
            return;
        }
        var formatado = IntegracaoApps.FormatarDiagnostico(ctx);
        var editorPreview = new TextEdit
        {
            Name = "PreviewDiagnosticoCobra",
            Text = formatado,
            WrapMode = TextEdit.LineWrappingMode.Boundary,
            CustomMinimumSize = new Vector2(0, 108),
            SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
        };
        editorPreview.AddThemeFontOverride("font", TemaMourisco.Mono);
        editorPreview.AddThemeFontSizeOverride("font_size", 12);
        var btnEnviar = new Button { Text = "Enviar para a Cobra", ThemeTypeVariation = "BotaoSugerido" };

        AbrirModalIntegracao("Compartilhar diagnóstico com a Cobra", corpo =>
        {
            var meta = TextoDesktop(
                $"Origem: {ctx.Origem} · Máquina: {Homelab.DaMaquina(ctx.Maquina).Nome}" +
                (string.IsNullOrEmpty(ctx.Comando) ? "" : $" · Comando: {ctx.Comando}"), true);
            corpo.AddChild(meta);

            var aviso = TextoDesktop("O texto enviado ajuda na conversa, mas não substitui uma evidência verificada.");
            aviso.AddThemeFontSizeOverride("font_size", TemaMourisco.Legenda);
            aviso.AddThemeColorOverride("font_color", _cores.Alerta);
            corpo.AddChild(aviso);

            corpo.AddChild(editorPreview);

            var botoes = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.End };
            botoes.AddThemeConstantOverride("separation", 6);
            corpo.AddChild(botoes);
            Botao(botoes, "Cancelar", FecharModalIntegracao);
            btnEnviar.Pressed += () =>
            {
                var textoFinal = editorPreview.Text.Trim();
                FecharModalIntegracao();
                if (textoFinal.Length == 0) return;
                if (origem is not null) RegistrarOrigemIntegracao(origem);
                Aplicar(new Acao.FalarComCobra(textoFinal, CanalCobra.Pc, PassoTutorial?.Invoke()));
                AbrirPapo(AppPapo.Cobra);
            };
            botoes.AddChild(btnEnviar);
        }, btnEnviar);
    }

    // ---------- Integração com a Central de Notificações ----------

    public bool AbrirDestinoAviso(Aviso aviso)
    {
        var dest = IntegracaoApps.DestinoAviso(aviso);
        if (dest is null) return false;
        if (!IntegracaoApps.DestinoDisponivel(aviso, Partida.Atual.Dia.Rotina))
        {
            Partida.Atual.Dia.Registrar(TipoAviso.Indisponivel, "O item desta notificação não está mais disponível.");
            return false;
        }
        var (app, detalhe) = dest.Value;
        switch (app)
        {
            case IntegracaoApps.AppCorreio:
                if (detalhe == "caixa")
                {
                    _abasCorreio.CurrentTab = 0;
                }
                else if (detalhe == "chamados")
                {
                    _abasCorreio.CurrentTab = 1;
                }
                else if (detalhe is not null)
                {
                    var rotina = Partida.Atual.Dia.Rotina;
                    if (rotina.Chamados.Any(c => c.Id == detalhe))
                    {
                        _abasCorreio.CurrentTab = 1;
                        _chamadoSelecionado = detalhe;
                    }
                    else if (rotina.Caixa.Any(m => m.Id == detalhe))
                    {
                        _abasCorreio.CurrentTab = 0;
                        _emailSelecionado = detalhe;
                    }
                }
                AbrirAplicativo(_janCorreio, () => AtualizarCorreioDesktop(forcar: true));
                return true;
            case IntegracaoApps.AppPapo:
                AbrirPapo(detalhe);
                return true;
            case IntegracaoApps.AppRegistros:
                AbrirAplicativo(_janRegistros, () => AtualizarRegistrosDesktop(forcar: true));
                return true;
            case IntegracaoApps.AppNavegador when detalhe is not null:
                AbrirAplicativo(_janNavegador, null);
                NavegarWeb(detalhe);
                return true;
            case IntegracaoApps.AppArquivos when detalhe is not null:
                return AbrirArquivoAssociado(_maquinaArquivos, detalhe);
            case IntegracaoApps.AppTerminal:
                AbrirAplicativo(_janTerminal, () => _entrada.GrabFocus());
                return true;
            default:
                return false;
        }
    }

    string ValidadeDiagnosticoAtual()
    {
        if (Mundo.UltimaEvidencia is not { } ev) return "sem evidência verificada";
        return ev.Geracao == Mundo.Geracao ? "evidência atual no ambiente" : "evidência anterior (desatualizada)";
    }
}
