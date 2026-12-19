using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using Godot;
using Manguinhos.Motor;

namespace Manguinhos.Jogo;

public partial class Estacao
{
    sealed class DocumentoEditor
    {
        public MaquinaId Maquina { get; set; }
        public string Caminho { get; set; } = "";
        public string ConteudoBase { get; set; } = "";
        public bool SomenteLeitura { get; set; }
        public bool EmConflito { get; set; }
        public CodeEdit Editor { get; set; } = null!;
        public string Chave => $"{Maquina}:{Caminho}";
    }

    readonly Dictionary<string, (string Texto, string Base)> _edicoesDesktop = new();
    readonly List<DocumentoEditor> _abertasEditor = new();
    int _indiceAbaEditor = -1;
    string _arquivoBaseDesktop = "";
    string? _arvoreChaveDesktop;
    bool _montandoArvoreDesktop, _sincronizandoEditorDesktop;
    Label _posicaoEditor = null!;
    Control _pilhaEditores = null!;
    PanelContainer _faixaConflitoEditor = null!;
    Label _textoConflitoEditor = null!;
    HBoxContainer _barraAbasEditor = null!;
    ScrollContainer _scrollAbasEditor = null!;
    CodeEdit? _editorReserva;

    string ChaveEdicaoDesktop => $"{_maquinaArquivos}:{_caminho}";
    DocumentoEditor? DocumentoAtivo =>
        _indiceAbaEditor >= 0 && _indiceAbaEditor < _abertasEditor.Count ? _abertasEditor[_indiceAbaEditor] : null;

    bool DocumentoModificado(DocumentoEditor doc) =>
        _edicoesDesktop.ContainsKey(doc.Chave) || (!doc.SomenteLeitura && doc.Editor.Text != doc.ConteudoBase);

    CodeEdit CriarControleEditor()
    {
        var ed = new CodeEdit
        {
            Name = "EditorCodigo",
            SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
            SizeFlagsVertical = Control.SizeFlags.ExpandFill,
            Editable = false,
            GuttersDrawLineNumbers = true,
            IndentAutomatic = false,
            HighlightCurrentLine = true,
            ScrollSmooth = false,
            CaretBlink = !Opcoes.Atual.ReduzirMovimento,
            CustomMinimumSize = new Vector2(0, 80),
        };
        ed.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        var tam = _preferencias.Texto == 15 ? TemaMourisco.Corpo : _preferencias.Texto;
        ed.AddThemeFontOverride("font", TemaMourisco.Mono);
        ed.AddThemeFontSizeOverride("font_size", tam);
        ed.TextChanged += () => AoEditarDocumento(ed);
        ed.CaretChanged += () => { if (ed == _editor) AtualizarPosicaoEditor(); };
        ed.GuiInput += e => AoClicarEditor(ed, e);
        return ed;
    }

    void AoClicarEditor(CodeEdit ed, InputEvent evento)
    {
        if (evento is not InputEventMouseButton { ButtonIndex: MouseButton.Right, Pressed: true } b) return;
        if (ed != _editor) return;
        var doc = DocumentoAtivo;
        var itens = new List<ItemMenuContexto>
        {
            new("Desfazer (Ctrl+Z)", () => ed.Undo(), ed.Editable && ed.HasUndo()),
            new("Refazer (Ctrl+Y)", () => ed.Redo(), ed.Editable && ed.HasRedo()),
            new(""),
            new("Recortar (Ctrl+X)", () => { CopiarTextoCompartilhado(ed.GetSelectedText(), "Editor"); ed.Cut(); }, ed.Editable && ed.HasSelection()),
            new("Copiar (Ctrl+C)", () => { CopiarTextoCompartilhado(ed.GetSelectedText(), "Editor"); ed.Copy(); }, ed.HasSelection()),
            new("Colar (Ctrl+V)", () =>
            {
                var txt = ObterTextoClipboardCompartilhado();
                if (!string.IsNullOrEmpty(txt)) ed.InsertTextAtCaret(txt);
            }, ed.Editable && !string.IsNullOrEmpty(ObterTextoClipboardCompartilhado())),
            new("Selecionar tudo (Ctrl+A)", () => ed.SelectAll(), ed.Text.Length > 0),
            new(""),
            new("Copiar caminho", () => { CopiarCaminhoCompartilhado(doc!.Maquina, doc.Caminho, "Editor"); MostrarFeedbackArquivo($"Caminho copiado: {doc.Caminho}"); }, doc is not null),
            new("Compartilhar com a Cobra", () =>
            {
                var trecho = ed.HasSelection() ? ed.GetSelectedText() : ed.Text;
                AbrirModalCompartilharCobra(new ContextoDiagnostico(
                    "Editor", doc!.Maquina, null, $"{doc.Caminho}: {trecho}", Partida.Atual.Dia.Rotina.ChamadoFixado, ValidadeDiagnosticoAtual()), _janArquivos);
            }, doc is not null && !string.IsNullOrWhiteSpace(ed.Text)),
            new("Salvar (Ctrl+S)", Salvar, doc is not null && !doc.SomenteLeitura),
            new("Propriedades (Alt+Enter)", () => AbrirPropriedadesArquivo(doc!.Maquina, doc.Caminho), doc is not null),
        };
        AbrirMenuContextoDesktop(itens, b.GlobalPosition, ed);
        ed.AcceptEvent();
    }

    void DefinirTextoEditor(string texto, TextEdit? alvo = null)
    {
        var ed = alvo ?? _editor;
        if (ed.Text == texto) return;
        _sincronizandoEditorDesktop = true;
        var linha = ed.GetCaretLine();
        var coluna = ed.GetCaretColumn();
        var rolagem = ed.ScrollVertical;
        ed.Text = texto;
        ed.SetCaretLine(Math.Min(linha, Math.Max(0, ed.GetLineCount() - 1)));
        ed.SetCaretColumn(Math.Min(coluna, ed.GetLine(ed.GetCaretLine()).Length));
        ed.ScrollVertical = rolagem;
        _sincronizandoEditorDesktop = false;
    }

    void AoEditarDesktop() { if (_editor is CodeEdit ce) AoEditarDocumento(ce); }

    void AoEditarDocumento(CodeEdit ed)
    {
        if (_sincronizandoEditorDesktop || !ed.Editable) return;
        var doc = _abertasEditor.FirstOrDefault(d => d.Editor == ed);
        if (doc is null)
        {
            if (_caminho is null) return;
            var chaveAvulsa = ChaveEdicaoDesktop;
            if (ed.Text == _arquivoBaseDesktop) _edicoesDesktop.Remove(chaveAvulsa);
            else
            {
                var orig = _edicoesDesktop.TryGetValue(chaveAvulsa, out var ant) ? ant.Base : _arquivoBaseDesktop;
                _edicoesDesktop[chaveAvulsa] = (ed.Text, orig);
            }
            AtualizarEstadoArquivoVisual();
            GuardarDesktop();
            return;
        }
        var chave = doc.Chave;
        if (ed.Text == doc.ConteudoBase)
        {
            _edicoesDesktop.Remove(chave);
            doc.EmConflito = false;
        }
        else
        {
            var original = _edicoesDesktop.TryGetValue(chave, out var anterior) ? anterior.Base : doc.ConteudoBase;
            _edicoesDesktop[chave] = (ed.Text, original);
        }
        if (doc == DocumentoAtivo)
        {
            _arquivoBaseDesktop = doc.ConteudoBase;
            AtualizarEstadoArquivoVisual();
            AtualizarFaixaConflitoEditor();
        }
        AtualizarAbasEditor();
        GuardarDesktop();
    }

    void AtualizarPosicaoEditor()
    {
        if (_posicaoEditor is null || _editor is null) return;
        _posicaoEditor.Text = $"Ln {_editor.GetCaretLine() + 1}, Col {_editor.GetCaretColumn() + 1}";
    }

    void AtualizarEstadoArquivoVisual()
    {
        if (_estadoArquivo is null) return;
        var doc = DocumentoAtivo;
        if (doc is not null)
        {
            var modificado = _edicoesDesktop.ContainsKey(doc.Chave);
            var sufixo = doc.SomenteLeitura ? " · somente leitura"
                : doc.EmConflito ? " · conflito externo"
                : modificado ? " · alterações pendentes" : " · salvo";
            _estadoArquivo.Text = $"{Homelab.DaMaquina(doc.Maquina).Nome}:{doc.Caminho}{sufixo}";
            _estadoArquivo.TooltipText = _estadoArquivo.Text;
            var cor = doc.EmConflito ? _cores.Alerta
                : doc.SomenteLeitura ? _cores.TextoApagado
                : modificado ? _cores.TextoDestaque : _cores.Texto;
            _estadoArquivo.AddThemeColorOverride("font_color", cor);
            return;
        }
        if (_caminho is not null && Mundo.Ler(_maquinaArquivos, _caminho) is not null)
        {
            var somenteLeitura = SistemaArquivos.EhSomenteLeitura(_maquinaArquivos, _caminho);
            var mod = _edicoesDesktop.ContainsKey(ChaveEdicaoDesktop);
            _estadoArquivo.Text = $"{Homelab.DaMaquina(_maquinaArquivos).Nome}:{_caminho}" +
                (somenteLeitura ? " · somente leitura" : mod ? " · alterações pendentes" : " · salvo");
            _estadoArquivo.AddThemeColorOverride("font_color", somenteLeitura ? _cores.TextoApagado : _cores.Texto);
            return;
        }
        _estadoArquivo.Text = "Escolha um arquivo.";
        _estadoArquivo.AddThemeColorOverride("font_color", _cores.TextoApagado);
    }

    void AtualizarFaixaConflitoEditor()
    {
        if (_faixaConflitoEditor is null) return;
        var doc = DocumentoAtivo;
        if (doc is null || !doc.EmConflito)
        {
            _faixaConflitoEditor.Visible = false;
            return;
        }
        _textoConflitoEditor.Text = "Alterado em outra ferramenta.";
        _textoConflitoEditor.TooltipText = "O arquivo mudou em outra ferramenta. Copie sua edição antes de recarregar a versão atual.";
        var faixa = new StyleBoxFlat
        {
            BgColor = new Color(_cores.Alerta, _cores.Escuro ? 0.16f : 0.12f),
            BorderColor = _cores.Alerta,
            BorderWidthLeft = 3,
            BorderWidthBottom = 1,
            ContentMarginLeft = 10,
            ContentMarginRight = 8,
            ContentMarginTop = 4,
            ContentMarginBottom = 4,
            ShadowSize = 0,
        };
        _faixaConflitoEditor.AddThemeStyleboxOverride("panel", faixa);
        _faixaConflitoEditor.Visible = true;
    }

    void AbrirDocumentoNoEditor(MaquinaId maquina, string caminho, bool focar = true, int linha = 0, int coluna = 0, double rolagem = 0)
    {
        if (!Computadores.Acessivel(Mundo, Computador, maquina)) return;
        var norm = SistemaArquivos.NormalizarCaminho(caminho);
        if (Mundo.Ler(maquina, norm) is not { } conteudo) return;

        var chave = $"{maquina}:{norm}";
        var existente = _abertasEditor.FindIndex(d => d.Chave == chave);
        if (existente >= 0)
        {
            _modoEditorArquivos = true;
            SelecionarAbaEditor(existente, focar);
            AtualizarAbasEditor();
            AtualizarModoArquivos();
            return;
        }

        if (_abertasEditor.Count >= SistemaArquivos.LimiteDocumentosAbertos)
            FecharAbaEditor(0, forcar: true);

        var somenteLeitura = SistemaArquivos.EhSomenteLeitura(maquina, norm);
        var ed = CriarControleEditor();
        _pilhaEditores.AddChild(ed);
        var doc = new DocumentoEditor
        {
            Maquina = maquina,
            Caminho = norm,
            ConteudoBase = conteudo,
            SomenteLeitura = somenteLeitura,
            Editor = ed,
        };
        var temRascunho = _edicoesDesktop.TryGetValue(chave, out var rascunho);
        var textoInicial = temRascunho ? rascunho.Texto : conteudo;
        if (temRascunho && rascunho.Base != conteudo && !somenteLeitura)
            doc.EmConflito = true;

        _sincronizandoEditorDesktop = true;
        ed.Text = textoInicial;
        ed.ClearUndoHistory();
        ed.SyntaxHighlighter = RealceDesktop(norm);
        ed.Editable = !somenteLeitura;
        ed.SetCaretLine(Math.Clamp(linha, 0, Math.Max(0, ed.GetLineCount() - 1)));
        ed.SetCaretColumn(Math.Clamp(coluna, 0, ed.GetLine(ed.GetCaretLine()).Length));
        ed.ScrollVertical = Math.Max(0, rolagem);
        _sincronizandoEditorDesktop = false;

        _abertasEditor.Add(doc);
        _modoEditorArquivos = true;
        SelecionarAbaEditor(_abertasEditor.Count - 1, focar);
        AtualizarAbasEditor();
        AtualizarModoArquivos();
        GuardarDesktop();
    }

    void SelecionarAbaEditor(int indice, bool focar = false)
    {
        if (indice < 0 || indice >= _abertasEditor.Count) return;
        _indiceAbaEditor = indice;
        var doc = _abertasEditor[indice];
        _maquinaArquivos = doc.Maquina;
        _caminho = doc.Caminho;
        _arquivoBaseDesktop = doc.ConteudoBase;
        _editor = doc.Editor;
        if (_editorReserva is not null) _editorReserva.Visible = false;
        foreach (var d in _abertasEditor) d.Editor.Visible = d == doc;
        _editor.SyntaxHighlighter = RealceDesktop(doc.Caminho);
        _editor.Editable = !doc.SomenteLeitura;
        if (_salvar is not null)
        {
            _salvar.Disabled = doc.SomenteLeitura;
            _salvar.TooltipText = doc.SomenteLeitura
                ? "Arquivo somente leitura — não pode ser alterado"
                : "Salvar arquivo (Ctrl+S)";
        }
        SincronizarSeletorArquivos();
        AtualizarEstadoArquivoVisual();
        AtualizarFaixaConflitoEditor();
        AtualizarPosicaoEditor();
        AtualizarAbasEditor();
        if (focar && _janArquivos.Visible && _editor.IsVisibleInTree())
            _editor.GrabFocus();
    }

    void AlternarAbaEditor(int delta)
    {
        if (_abertasEditor.Count < 2) return;
        var proximo = ((_indiceAbaEditor + delta) % _abertasEditor.Count + _abertasEditor.Count) % _abertasEditor.Count;
        SelecionarAbaEditor(proximo, focar: true);
        GuardarDesktop();
    }

    void SolicitarFecharAbaEditor(int indice)
    {
        if (indice < 0 || indice >= _abertasEditor.Count) return;
        var doc = _abertasEditor[indice];
        if (DocumentoModificado(doc) && !doc.SomenteLeitura)
        {
            MostrarConfirmacaoFecharAba(indice, doc);
            return;
        }
        FecharAbaEditor(indice);
    }

    void FecharAbaEditor(int indice, bool forcar = false)
    {
        if (indice < 0 || indice >= _abertasEditor.Count) return;
        var doc = _abertasEditor[indice];
        if (forcar || !DocumentoModificado(doc))
            _edicoesDesktop.Remove(doc.Chave);
        _abertasEditor.RemoveAt(indice);
        if (GodotObject.IsInstanceValid(doc.Editor))
        {
            _pilhaEditores.RemoveChild(doc.Editor);
            doc.Editor.QueueFree();
        }

        if (_abertasEditor.Count == 0)
        {
            _indiceAbaEditor = -1;
            _caminho = null;
            if (_editorReserva is not null)
            {
                _editor = _editorReserva;
                _editor.Visible = true;
                DefinirTextoEditor("", _editor);
                _editor.Editable = false;
            }
            if (_salvar is not null) _salvar.Disabled = true;
            _modoEditorArquivos = false;
            AtualizarEstadoArquivoVisual();
            AtualizarFaixaConflitoEditor();
            AtualizarAbasEditor();
            AtualizarModoArquivos();
            AtualizarVistaDiretorio();
        }
        else
        {
            var proximo = Math.Clamp(indice, 0, _abertasEditor.Count - 1);
            SelecionarAbaEditor(proximo, focar: true);
        }
        GuardarDesktop();
    }

    void SincronizarDocumentosAbertosComMundo()
    {
        for (var i = _abertasEditor.Count - 1; i >= 0; i--)
        {
            var doc = _abertasEditor[i];
            if (!Computadores.Acessivel(Mundo, Computador, doc.Maquina)) continue;
            var atual = Mundo.Ler(doc.Maquina, doc.Caminho);
            if (atual is null)
            {
                if (!_edicoesDesktop.ContainsKey(doc.Chave))
                    FecharAbaEditor(i, forcar: true);
                else
                    doc.EmConflito = true;
                continue;
            }
            doc.SomenteLeitura = SistemaArquivos.EhSomenteLeitura(doc.Maquina, doc.Caminho);
            doc.Editor.Editable = !doc.SomenteLeitura;
            if (_edicoesDesktop.TryGetValue(doc.Chave, out var rasc))
            {
                doc.ConteudoBase = atual;
                doc.EmConflito = !doc.SomenteLeitura && rasc.Base != atual;
            }
            else if (doc.ConteudoBase != atual)
            {
                doc.ConteudoBase = atual;
                doc.EmConflito = false;
                DefinirTextoEditor(atual, doc.Editor);
            }
        }
        if (DocumentoAtivo is { } ativo)
        {
            _arquivoBaseDesktop = ativo.ConteudoBase;
            if (_salvar is not null) _salvar.Disabled = ativo.SomenteLeitura;
        }
        AtualizarEstadoArquivoVisual();
        AtualizarFaixaConflitoEditor();
        AtualizarAbasEditor();
    }

    string RotuloAbaEditor(DocumentoEditor doc)
    {
        var nome = SistemaArquivos.NomeDe(doc.Caminho);
        var repetidos = _abertasEditor.Where(d => SistemaArquivos.NomeDe(d.Caminho) == nome).ToList();
        string baseRotulo;
        if (repetidos.Count <= 1)
            baseRotulo = nome;
        else if (repetidos.Any(d => d.Maquina != doc.Maquina))
            baseRotulo = $"{nome} · {TerminalProdutividade.HostMaquina(doc.Maquina)}";
        else
            baseRotulo = $"{nome} · {SistemaArquivos.DiretorioPai(doc.Caminho).TrimStart('/')}";
        var mod = _edicoesDesktop.ContainsKey(doc.Chave) && !doc.SomenteLeitura ? "● " : "";
        return mod + baseRotulo;
    }

    void AtualizarAbasEditor()
    {
        if (_barraAbasEditor is null) return;
        LimparDesktop(_barraAbasEditor);
        for (var i = 0; i < _abertasEditor.Count; i++)
        {
            var idx = i;
            var doc = _abertasEditor[i];
            var ativa = i == _indiceAbaEditor;
            var box = new HBoxContainer { Name = $"AbaEditor-{i}" };
            box.AddThemeConstantOverride("separation", 2);
            var painelAba = new PanelContainer { SizeFlagsVertical = Control.SizeFlags.ShrinkCenter };
            var estAba = _cores.Aba(ativa);
            estAba.ContentMarginLeft = estAba.ContentMarginRight = 4;
            estAba.ContentMarginTop = estAba.ContentMarginBottom = 1;
            painelAba.AddThemeStyleboxOverride("panel", estAba);
            painelAba.AddChild(box);

            var botao = new Button
            {
                Text = RotuloAbaEditor(doc),
                Icon = doc.SomenteLeitura ? Paleta.Icone("lock") : null,
                TooltipText = $"{Homelab.DaMaquina(doc.Maquina).Nome}:{doc.Caminho}" +
                    (doc.SomenteLeitura ? " · somente leitura" : _edicoesDesktop.ContainsKey(doc.Chave) ? " · modificado" : ""),
                CustomMinimumSize = new Vector2(0, 24),
                ClipText = false,
            };
            botao.AddThemeFontSizeOverride("font_size", 12);
            botao.AddThemeConstantOverride("icon_max_width", 12);
            botao.AddThemeStyleboxOverride("normal", TemaMourisco.Caixa(Colors.Transparent, 4, 6, 1));
            botao.AddThemeStyleboxOverride("hover", TemaMourisco.Caixa(_cores.Botao, 4, 6, 1));
            botao.AddThemeStyleboxOverride("pressed", TemaMourisco.Caixa(_cores.BotaoApertado, 4, 6, 1));
            botao.AddThemeColorOverride("font_color", ativa ? _cores.Texto : _cores.TextoApagado);
            botao.AddThemeColorOverride("font_hover_color", _cores.Texto);
            botao.AddThemeColorOverride("font_pressed_color", _cores.Texto);
            botao.Pressed += () => { SelecionarAbaEditor(idx, focar: true); GuardarDesktop(); };
            box.AddChild(botao);

            var fechar = new Button
            {
                Text = "×",
                TooltipText = "Fechar aba (Ctrl+W)",
                CustomMinimumSize = new Vector2(20, 22),
                FocusMode = Control.FocusModeEnum.None,
            };
            fechar.AddThemeFontSizeOverride("font_size", 12);
            fechar.AddThemeStyleboxOverride("normal", TemaMourisco.Caixa(Colors.Transparent, 4, 2, 0));
            fechar.AddThemeStyleboxOverride("hover", TemaMourisco.Caixa(_cores.BotaoSobre, 4, 2, 0));
            fechar.AddThemeColorOverride("font_color", _cores.TextoApagado);
            fechar.AddThemeColorOverride("font_hover_color", _cores.Texto);
            fechar.Pressed += () => SolicitarFecharAbaEditor(idx);
            box.AddChild(fechar);

            _barraAbasEditor.AddChild(painelAba);
        }
    }

    void AtualizarCaminhoNosDocumentosAbertos(MaquinaId maquina, string origem, string destino)
    {
        var orig = SistemaArquivos.NormalizarCaminho(origem);
        var dest = SistemaArquivos.NormalizarCaminho(destino);
        var prefixo = orig + "/";

        string? Mapear(string p) => p == orig ? dest : p.StartsWith(prefixo, StringComparison.Ordinal) ? dest + p[orig.Length..] : null;

        var chavesAtualizar = _edicoesDesktop.Keys
            .Where(k => k.StartsWith($"{maquina}:", StringComparison.Ordinal))
            .Select(k => (ChaveAntiga: k, CaminhoAntigo: k[($"{maquina}:".Length)..]))
            .Where(x => Mapear(x.CaminhoAntigo) is not null)
            .ToList();
        foreach (var item in chavesAtualizar)
        {
            var novoCaminho = Mapear(item.CaminhoAntigo)!;
            var val = _edicoesDesktop[item.ChaveAntiga];
            _edicoesDesktop.Remove(item.ChaveAntiga);
            _edicoesDesktop[$"{maquina}:{novoCaminho}"] = val;
        }

        foreach (var doc in _abertasEditor)
        {
            if (doc.Maquina != maquina) continue;
            if (Mapear(doc.Caminho) is not { } novoCaminho) continue;
            doc.Caminho = novoCaminho;
            doc.SomenteLeitura = SistemaArquivos.EhSomenteLeitura(maquina, novoCaminho);
            doc.Editor.Editable = !doc.SomenteLeitura;
            doc.Editor.SyntaxHighlighter = RealceDesktop(novoCaminho);
        }

        if (_maquinaArquivos == maquina && _caminho is not null && Mapear(_caminho) is { } novoAtual)
            _caminho = novoAtual;
        if (DocumentoAtivo is { } ativo)
            _arquivoBaseDesktop = ativo.ConteudoBase;
        AtualizarEstadoArquivoVisual();
        AtualizarAbasEditor();
    }

    void FecharDocumentosExcluidos(MaquinaId maquina, string caminho)
    {
        var norm = SistemaArquivos.NormalizarCaminho(caminho);
        var prefixo = norm + "/";
        bool Atingido(string p) => p == norm || p.StartsWith(prefixo, StringComparison.Ordinal);

        foreach (var k in _edicoesDesktop.Keys.ToList())
        {
            var pref = $"{maquina}:";
            if (k.StartsWith(pref, StringComparison.Ordinal) && Atingido(k[pref.Length..]))
                _edicoesDesktop.Remove(k);
        }
        for (var i = _abertasEditor.Count - 1; i >= 0; i--)
        {
            if (_abertasEditor[i].Maquina == maquina && Atingido(_abertasEditor[i].Caminho))
                FecharAbaEditor(i, forcar: true);
        }
    }

    void RestaurarDocumentosAbertos(EstadoEstacao e)
    {
        for (var i = _abertasEditor.Count - 1; i >= 0; i--)
        {
            var d = _abertasEditor[i];
            if (GodotObject.IsInstanceValid(d.Editor))
            {
                _pilhaEditores.RemoveChild(d.Editor);
                d.Editor.QueueFree();
            }
        }
        _abertasEditor.Clear();
        _indiceAbaEditor = -1;
        if (_editorReserva is not null)
        {
            _editor = _editorReserva;
            _editor.Visible = true;
            DefinirTextoEditor("", _editor);
        }

        if (e.DocumentosAbertos is { Count: > 0 } docs)
        {
            foreach (var d in docs)
            {
                if (!Computadores.Acessivel(Mundo, Computador, d.Maquina)) continue;
                if (Mundo.Ler(d.Maquina, d.Caminho) is null) continue;
                AbrirDocumentoNoEditor(d.Maquina, d.Caminho, focar: false, d.Linha, d.Coluna, d.Rolagem);
            }
            if (e.DocumentoAtivo is { } ativo)
            {
                var idx = _abertasEditor.FindIndex(d => d.Chave == ativo);
                if (idx >= 0) SelecionarAbaEditor(idx, focar: false);
            }
        }
        else if (!string.IsNullOrEmpty(e.Caminho) && Computadores.Acessivel(Mundo, Computador, _maquinaArquivos)
            && Mundo.Ler(_maquinaArquivos, e.Caminho) is not null)
        {
            AbrirDocumentoNoEditor(_maquinaArquivos, e.Caminho, focar: false);
        }
    }

    void AplicarTemaEditor(TemaMourisco cores)
    {
        var tam = _preferencias.Texto == 15 ? TemaMourisco.Corpo : _preferencias.Texto;
        foreach (var doc in _abertasEditor)
        {
            doc.Editor.AddThemeFontSizeOverride("font_size", tam);
            doc.Editor.SyntaxHighlighter = RealceDesktop(doc.Caminho);
            doc.Editor.CaretBlink = !Opcoes.Atual.ReduzirMovimento;
        }
        if (_editorReserva is not null)
        {
            _editorReserva.AddThemeFontSizeOverride("font_size", tam);
            _editorReserva.CaretBlink = !Opcoes.Atual.ReduzirMovimento;
        }
        AtualizarFaixaConflitoEditor();
        AtualizarEstadoArquivoVisual();
        AtualizarAbasEditor();
    }

    void AtualizarArvoreDesktop()
    {
        // Compatibilidade interna: a lista principal agora é gerida por EstacaoArquivos.
        AtualizarVistaDiretorio();
    }

    CodeHighlighter RealceDesktop(string caminho)
    {
        var corNumero = Color.FromHtml(_cores.Escuro ? "#E5A93C" : "#9A5700");
        var corSimbolo = Color.FromHtml(_cores.Escuro ? "#81C6B4" : "#246B58");
        var corChave = _cores.TextoDestaque;
        var corString = _cores.Sucesso;
        var corComentario = _cores.TextoApagado;
        var realce = new CodeHighlighter
        {
            NumberColor = corNumero,
            SymbolColor = corSimbolo,
            FunctionColor = corChave,
            MemberVariableColor = _cores.Texto,
        };
        realce.AddColorRegion("\"", "\"", corString);
        realce.AddColorRegion("'", "'", corString);
        realce.AddColorRegion("#", "", corComentario, true);
        if (caminho.EndsWith(".html", StringComparison.OrdinalIgnoreCase) || caminho.EndsWith(".htm", StringComparison.OrdinalIgnoreCase))
        {
            realce.AddColorRegion("<!--", "-->", corComentario);
            realce.AddColorRegion("<", ">", corChave);
        }
        if (caminho.EndsWith(".log", StringComparison.OrdinalIgnoreCase))
        {
            realce.AddKeywordColor("denied", _cores.Erro);
            realce.AddKeywordColor("ERROR", _cores.Erro);
            realce.AddKeywordColor("AVC", _cores.Alerta);
            realce.AddKeywordColor("OK", _cores.Sucesso);
        }
        foreach (var palavra in new[] { "root", "nameserver", "search", "true", "false", "enabled", "disabled", "Listen", "DeviceURI", "SELINUX", "SELINUXTYPE", "address", "interface", "description", "hostname", "enable", "NAME", "ID", "PRETTY_NAME" })
            realce.AddKeywordColor(palavra, corChave);
        return realce;
    }
}
