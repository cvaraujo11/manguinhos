using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Manguinhos.Motor;

namespace Manguinhos.Jogo;

public partial class Estacao
{
    sealed record ItemClipboardArquivo(MaquinaId Maquina, string Caminho, bool Recortar);

    ItemClipboardArquivo? _clipboardArquivo;
    ColorRect _camadaModalArquivo = null!;
    PanelContainer _modalArquivo = null!;
    VBoxContainer _corpoModalArquivo = null!;
    Control? _focoAntesModalArquivo;
    Action? _confirmarModalArquivo;

    bool ModalArquivoVisivel => _camadaModalArquivo is not null && _camadaModalArquivo.Visible;

    void MontarModalArquivo(Control pai)
    {
        _camadaModalArquivo = new ColorRect
        {
            Name = "CamadaModalArquivo",
            Visible = false,
            ZIndex = 90,
            Color = new Color(0, 0, 0, 0.30f),
            MouseFilter = Control.MouseFilterEnum.Stop,
        };
        _camadaModalArquivo.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        _camadaModalArquivo.GuiInput += e =>
        {
            if (e is InputEventMouseButton { ButtonIndex: MouseButton.Left, Pressed: true } mb
                && !_modalArquivo.GetGlobalRect().HasPoint(mb.GlobalPosition))
            {
                FecharModalArquivo();
                _camadaModalArquivo.AcceptEvent();
            }
        };
        var centro = new CenterContainer
        {
            MouseFilter = Control.MouseFilterEnum.Ignore,
        };
        centro.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        _camadaModalArquivo.AddChild(centro);

        _modalArquivo = new PanelContainer
        {
            Name = "ModalArquivo",
            MouseFilter = Control.MouseFilterEnum.Stop,
            CustomMinimumSize = new Vector2(360, 0),
        };
        _corpoModalArquivo = new VBoxContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        _corpoModalArquivo.AddThemeConstantOverride("separation", 8);
        _modalArquivo.AddChild(_corpoModalArquivo);
        centro.AddChild(_modalArquivo);
        pai.AddChild(_camadaModalArquivo);
    }

    void AbrirModalArquivo(string titulo, Action<VBoxContainer> preencher, Control? focoInicial = null)
    {
        if (_modalArquivo is null || _camadaModalArquivo is null) return;
        _focoAntesModalArquivo = GetViewport().GuiGetFocusOwner();
        _confirmarModalArquivo = null;
        LimparDesktop(_corpoModalArquivo);
        _modalArquivo.AddThemeStyleboxOverride("panel", _cores.Sobreposicao());

        var cab = new HBoxContainer();
        var lbl = new Label
        {
            Text = titulo,
            ThemeTypeVariation = "RotuloTitulo",
            SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
        };
        lbl.AddThemeFontSizeOverride("font_size", TemaMourisco.Secao);
        cab.AddChild(lbl);
        var fechar = new Button
        {
            Text = "×",
            TooltipText = "Fechar (Esc)",
            CustomMinimumSize = new Vector2(24, 24),
        };
        fechar.AddThemeStyleboxOverride("normal", _cores.BotaoPlano());
        fechar.Pressed += FecharModalArquivo;
        cab.AddChild(fechar);
        _corpoModalArquivo.AddChild(cab);

        preencher(_corpoModalArquivo);

        _camadaModalArquivo.Color = new Color(0, 0, 0, _cores.Escuro ? 0.42f : 0.24f);
        _camadaModalArquivo.Visible = true;
        _camadaModalArquivo.MoveToFront();
        PosicionarModalArquivo();
        Callable.From(() =>
        {
            if (!_camadaModalArquivo.Visible) return;
            if (focoInicial is not null && GodotObject.IsInstanceValid(focoInicial)) focoInicial.GrabFocus();
            else Controles(_corpoModalArquivo).FirstOrDefault(PodeFocar)?.GrabFocus();
        }).CallDeferred();
    }

    void PosicionarModalArquivo()
    {
        if (_modalArquivo is null || _camadaModalArquivo is null || !_camadaModalArquivo.Visible) return;
        var areaPai = _camadaModalArquivo.Size;
        var largura = Mathf.Clamp(areaPai.X - 48, 280, 410);
        _modalArquivo.CustomMinimumSize = new Vector2(largura, 0);
    }

    void FecharModalArquivo()
    {
        if (_camadaModalArquivo is null) return;
        _camadaModalArquivo.Visible = false;
        _confirmarModalArquivo = null;
        var anterior = _focoAntesModalArquivo;
        _focoAntesModalArquivo = null;
        if (anterior is not null && GodotObject.IsInstanceValid(anterior) && anterior.IsVisibleInTree())
            anterior.GrabFocus();
        else if (_janArquivos.Visible)
            FocarAreaArquivos();
    }

    void CopiarSelecaoArquivo()
    {
        if (ItemSelecionadoArquivos() is not { } item) return;
        _clipboardArquivo = new ItemClipboardArquivo(item.Maquina, item.Caminho, Recortar: false);
        CopiarOperacaoArquivoCompartilhada(item.Maquina, item.Caminho, recortar: false);
        MostrarFeedbackArquivo($"Copiado: {item.Nome}");
    }

    void RecortarSelecaoArquivo()
    {
        if (ItemSelecionadoArquivos() is not { } item) return;
        if (item.SomenteLeitura)
        {
            MostrarFeedbackArquivo($"{item.Nome}: somente leitura. Use Copiar.", alerta: true);
            return;
        }
        _clipboardArquivo = new ItemClipboardArquivo(item.Maquina, item.Caminho, Recortar: true);
        CopiarOperacaoArquivoCompartilhada(item.Maquina, item.Caminho, recortar: true);
        MostrarFeedbackArquivo($"Recortado: {item.Nome}");
    }

    void ColarArquivo(string? diretorioDestino = null)
    {
        if (_clipboardArquivo is not { } clip)
        {
            MostrarFeedbackArquivo("Nada na área de transferência.", alerta: true);
            return;
        }
        if (clip.Maquina != _maquinaArquivos)
        {
            MostrarFeedbackArquivo("A operação entre máquinas diferentes não é suportada aqui.", alerta: true);
            return;
        }
        if (!Computadores.Acessivel(Mundo, Computador, _maquinaArquivos))
        {
            MostrarFeedbackArquivo("Máquina inacessível.", alerta: true);
            return;
        }
        var dirDest = SistemaArquivos.NormalizarCaminho(diretorioDestino ?? _diretorioArquivos);
        var nome = SistemaArquivos.NomeDe(clip.Caminho);
        var destino = SistemaArquivos.Combinar(dirDest, nome);
        ExecutarCopiaOuMovimento(clip.Maquina, clip.Caminho, destino, clip.Recortar, sobrescrever: false);
    }

    void ExecutarCopiaOuMovimento(MaquinaId maquina, string origem, string destino, bool mover, bool sobrescrever)
    {
        var resultado = mover
            ? SistemaArquivos.Mover(Mundo, maquina, origem, destino, sobrescrever, Computador)
            : SistemaArquivos.Copiar(Mundo, maquina, origem, destino, sobrescrever, Computador);

        if (!resultado.Aceita)
        {
            if (resultado.Conflito)
            {
                MostrarModalConflitoArquivo(maquina, origem, destino, mover);
                return;
            }
            MostrarFeedbackArquivo(resultado.Saida, alerta: true);
            return;
        }

        Acao acao = mover
            ? new Acao.MoverArquivo(maquina, origem, destino, sobrescrever, Computador)
            : new Acao.CopiarArquivo(maquina, origem, destino, sobrescrever, Computador);
        _aplicando = acao;
        var r = Partida.Atual.Aplicar(acao);
        _aplicando = null;
        if (!r.Aceita)
        {
            MostrarFeedbackArquivo(r.Saida, alerta: true);
            return;
        }
        if (mover)
        {
            AtualizarCaminhoNosDocumentosAbertos(maquina, origem, destino);
            if (_clipboardArquivo?.Caminho == origem && _clipboardArquivo?.Maquina == maquina)
                _clipboardArquivo = null;
        }
        _selecaoArquivos = destino;
        AtualizarVistaDiretorio();
        MostrarFeedbackArquivo(r.Saida);
        GuardarDesktop();
    }

    void MostrarModalConflitoArquivo(MaquinaId maquina, string origem, string destino, bool mover)
    {
        var sugestao = SistemaArquivos.SugerirNomeSemConflito(Mundo, maquina, destino);
        var destProtegido = SistemaArquivos.EhSomenteLeitura(maquina, destino);
        var btnManter = new Button { Text = "Manter ambos", ThemeTypeVariation = "BotaoSugerido" };
        AbrirModalArquivo("Conflito de nome", corpo =>
        {
            var msg = TextoDesktop($"“{SistemaArquivos.NomeDe(destino)}” já existe neste local.");
            corpo.AddChild(msg);
            if (destProtegido)
                corpo.AddChild(TextoDesktop("O arquivo existente é somente leitura e não pode ser substituído.", true));
            corpo.AddChild(TextoDesktop($"Nova cópia sugerida: {SistemaArquivos.NomeDe(sugestao)}", true));

            var botoes = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.End };
            botoes.AddThemeConstantOverride("separation", 6);
            corpo.AddChild(botoes);

            var btnCancelar = Botao(botoes, "Cancelar", FecharModalArquivo);
            var btnSubstituir = Botao(botoes, "Substituir", () =>
            {
                FecharModalArquivo();
                ExecutarCopiaOuMovimento(maquina, origem, destino, mover, sobrescrever: true);
            });
            btnSubstituir.Disabled = destProtegido;
            btnSubstituir.TooltipText = destProtegido ? "Arquivo de destino protegido (somente leitura)" : "Substitui o destino existente";

            btnManter.Pressed += () =>
            {
                FecharModalArquivo();
                ExecutarCopiaOuMovimento(maquina, origem, sugestao, mover, sobrescrever: false);
            };
            botoes.AddChild(btnManter);
            _ = btnCancelar;
        }, btnManter);
    }

    void AbrirModalRenomearArquivo(ItemArquivo? alvo = null)
    {
        var item = alvo ?? ItemSelecionadoArquivos();
        if (item is null) return;
        if (item.Caminho == "/")
        {
            MostrarFeedbackArquivo("A raiz (/) não pode ser renomeada.", alerta: true);
            return;
        }
        if (item.SomenteLeitura)
        {
            MostrarFeedbackArquivo($"{item.Nome}: somente leitura. Não pode ser renomeado.", alerta: true);
            return;
        }

        var campo = new LineEdit
        {
            Name = "CampoRenomearArquivo",
            Text = item.Nome,
            PlaceholderText = "Novo nome",
            SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
        };
        var erro = new Label { Name = "ErroRenomearArquivo", Visible = false, AutowrapMode = TextServer.AutowrapMode.WordSmart };
        erro.AddThemeFontSizeOverride("font_size", TemaMourisco.Legenda);
        erro.AddThemeColorOverride("font_color", _cores.Erro);
        var btnConfirmar = new Button { Text = "Renomear", ThemeTypeVariation = "BotaoSugerido" };

        void Confirmar()
        {
            var novoNome = campo.Text.Trim();
            if (!SistemaArquivos.NomeValido(novoNome))
            {
                erro.Text = "Nome inválido. Não use barras, vazio, . ou ..";
                erro.Visible = true;
                return;
            }
            if (novoNome == item.Nome) { FecharModalArquivo(); return; }
            var novoCaminho = SistemaArquivos.Combinar(SistemaArquivos.DiretorioPai(item.Caminho), novoNome);
            FecharModalArquivo();
            ExecutarCopiaOuMovimento(item.Maquina, item.Caminho, novoCaminho, mover: true, sobrescrever: false);
        }

        campo.TextSubmitted += _ => Confirmar();
        btnConfirmar.Pressed += Confirmar;

        AbrirModalArquivo("Renomear", corpo =>
        {
            corpo.AddChild(TextoDesktop($"Item atual: {item.Caminho}", true));
            corpo.AddChild(campo);
            corpo.AddChild(erro);
            var botoes = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.End };
            botoes.AddThemeConstantOverride("separation", 6);
            corpo.AddChild(botoes);
            Botao(botoes, "Cancelar", FecharModalArquivo);
            botoes.AddChild(btnConfirmar);
            _confirmarModalArquivo = Confirmar;
        }, campo);

        Callable.From(() =>
        {
            if (!GodotObject.IsInstanceValid(campo)) return;
            var ponto = item.Diretorio ? -1 : item.Nome.LastIndexOf('.');
            campo.Select(0, ponto > 0 ? ponto : item.Nome.Length);
        }).CallDeferred();
    }

    void AbrirModalExcluirArquivo(ItemArquivo? alvo = null)
    {
        var item = alvo ?? ItemSelecionadoArquivos();
        if (item is null) return;
        if (item.Caminho == "/")
        {
            MostrarFeedbackArquivo("A raiz (/) não pode ser excluída.", alerta: true);
            return;
        }
        if (item.SomenteLeitura)
        {
            MostrarFeedbackArquivo($"{item.Nome}: somente leitura. Exclusão bloqueada.", alerta: true);
            return;
        }

        var temRascunho = _edicoesDesktop.Keys.Any(k =>
            k == $"{item.Maquina}:{item.Caminho}" || k.StartsWith($"{item.Maquina}:{item.Caminho}/", StringComparison.Ordinal));
        var btnCancelar = new Button { Text = "Cancelar" };

        AbrirModalArquivo("Excluir arquivo simulado?", corpo =>
        {
            corpo.AddChild(TextoDesktop($"“{item.Nome}” será removido de {Homelab.DaMaquina(item.Maquina).Nome}."));
            corpo.AddChild(TextoDesktop(item.Caminho, true));
            if (item.Diretorio)
                corpo.AddChild(TextoDesktop($"Esta pasta contém {item.QuantidadeItens} item(ns).", true));
            if (temRascunho)
            {
                var aviso = TextoDesktop("Há alterações não salvas abertas no Editor que serão descartadas.");
                aviso.AddThemeColorOverride("font_color", _cores.Alerta);
                corpo.AddChild(aviso);
            }
            var botoes = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.End };
            botoes.AddThemeConstantOverride("separation", 6);
            corpo.AddChild(botoes);
            btnCancelar.Pressed += FecharModalArquivo;
            botoes.AddChild(btnCancelar);
            var btnExcluir = Botao(botoes, "Excluir", () =>
            {
                FecharModalArquivo();
                var acao = new Acao.ExcluirArquivo(item.Maquina, item.Caminho, Computador);
                _aplicando = acao;
                var r = Partida.Atual.Aplicar(acao);
                _aplicando = null;
                if (!r.Aceita)
                {
                    MostrarFeedbackArquivo(r.Saida, alerta: true);
                    return;
                }
                FecharDocumentosExcluidos(item.Maquina, item.Caminho);
                if (_selecaoArquivos == item.Caminho) _selecaoArquivos = null;
                AtualizarVistaDiretorio();
                MostrarFeedbackArquivo(r.Saida);
                GuardarDesktop();
            });
            btnExcluir.AddThemeColorOverride("font_color", _cores.Erro);
        }, btnCancelar);
    }

    void MostrarConfirmacaoFecharAba(int indice, DocumentoEditor doc)
    {
        var btnSalvar = new Button { Text = "Salvar", ThemeTypeVariation = "BotaoSugerido" };
        AbrirModalArquivo("Salvar alterações?", corpo =>
        {
            corpo.AddChild(TextoDesktop($"“{SistemaArquivos.NomeDe(doc.Caminho)}” tem alterações não salvas."));
            corpo.AddChild(TextoDesktop($"{Homelab.DaMaquina(doc.Maquina).Nome}:{doc.Caminho}", true));
            var botoes = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.End };
            botoes.AddThemeConstantOverride("separation", 6);
            corpo.AddChild(botoes);
            Botao(botoes, "Cancelar", FecharModalArquivo);
            var btnDescartar = Botao(botoes, "Descartar", () =>
            {
                FecharModalArquivo();
                FecharAbaEditor(indice, forcar: true);
            });
            btnDescartar.AddThemeColorOverride("font_color", _cores.Erro);
            btnSalvar.Pressed += () =>
            {
                FecharModalArquivo();
                SelecionarAbaEditor(indice, focar: false);
                Salvar();
                if (!_edicoesDesktop.ContainsKey(doc.Chave))
                    FecharAbaEditor(indice, forcar: true);
            };
            botoes.AddChild(btnSalvar);
        }, btnSalvar);
    }

    void AbrirPropriedadesArquivo(MaquinaId maquina, string caminho)
    {
        if (!Computadores.Acessivel(Mundo, Computador, maquina))
        {
            MostrarFeedbackArquivo("Máquina inacessível para consultar propriedades.", alerta: true);
            return;
        }
        var info = SistemaArquivos.Propriedades(Mundo, maquina, caminho);
        if (info is null)
        {
            MostrarFeedbackArquivo("Item não encontrado.", alerta: true);
            return;
        }
        var m = Homelab.DaMaquina(maquina);
        var btnFechar = new Button { Text = "Fechar", ThemeTypeVariation = "BotaoSugerido" };

        AbrirModalArquivo("Propriedades", corpo =>
        {
            void Linha(string rotulo, string valor, bool mono = false)
            {
                var h = new HBoxContainer();
                h.AddThemeConstantOverride("separation", 10);
                var k = new Label { Text = rotulo, CustomMinimumSize = new Vector2(118, 0), ThemeTypeVariation = "RotuloApagado" };
                k.AddThemeFontSizeOverride("font_size", TemaMourisco.Legenda);
                var v = new Label
                {
                    Text = valor,
                    SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
                    AutowrapMode = TextServer.AutowrapMode.WordSmart,
                };
                if (mono) v.AddThemeFontOverride("font", TemaMourisco.Mono);
                v.AddThemeFontSizeOverride("font_size", TemaMourisco.Corpo);
                h.AddChild(k);
                h.AddChild(v);
                corpo.AddChild(h);
            }

            Linha("Nome", info.Nome);
            Linha("Caminho", info.Caminho, mono: true);
            Linha("Tipo", info.Tipo);
            Linha("Tamanho", info.Diretorio
                ? $"{SistemaArquivos.FormatarTamanho(info.TamanhoBytes)} ({info.QuantidadeItens} item(ns))"
                : $"{SistemaArquivos.FormatarTamanho(info.TamanhoBytes)} ({info.TamanhoBytes} bytes · {info.QuantidadeLinhas} linha(s))");
            Linha("Máquina", $"{m.Nome} · {m.Ip}");
            Linha("Proprietário", $"{info.Proprietario}:{info.Grupo}", mono: true);
            Linha("Permissões", $"{info.PermissoesOctal} · {info.PermissoesTexto}", mono: true);
            Linha("Acesso", info.SomenteLeitura ? "Somente leitura (protegido)" : "Leitura e escrita");
            if (info.ContextoSelinux is not null)
                Linha("SELinux", $"system_u:object_r:{info.ContextoSelinux}:s0", mono: true);

            var botoes = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.End };
            corpo.AddChild(botoes);
            btnFechar.Pressed += FecharModalArquivo;
            botoes.AddChild(btnFechar);
        }, btnFechar);
    }

    void AbrirMenuContextoItemArquivo(ItemArquivo item, Vector2 globalPos, Control? origem = null)
    {
        var itens = new List<ItemMenuContexto>();
        if (item.Diretorio)
        {
            itens.Add(new("Abrir pasta", () => NavegarDiretorio(item.Caminho)));
            itens.Add(new("Abrir terminal aqui", () => AbrirTerminalNoDiretorio(item.Maquina, item.Caminho, _janArquivos)));
            itens.Add(new("Copiar caminho", () => { CopiarCaminhoCompartilhado(item.Maquina, item.Caminho, "Arquivos"); MostrarFeedbackArquivo($"Caminho copiado: {item.Caminho}"); }));
            itens.Add(new(""));
            itens.Add(new("Copiar (Ctrl+C)", () => { _selecaoArquivos = item.Caminho; CopiarSelecaoArquivo(); }));
            itens.Add(new("Recortar (Ctrl+X)", () => { _selecaoArquivos = item.Caminho; RecortarSelecaoArquivo(); }, !item.SomenteLeitura));
            itens.Add(new("Colar aqui (Ctrl+V)", () => ColarArquivo(item.Caminho), _clipboardArquivo is not null && _clipboardArquivo.Maquina == item.Maquina));
            itens.Add(new(""));
            itens.Add(new("Renomear (F2)", () => AbrirModalRenomearArquivo(item), !item.SomenteLeitura && item.Caminho != "/"));
            itens.Add(new("Excluir (Delete)", () => AbrirModalExcluirArquivo(item), !item.SomenteLeitura && item.Caminho != "/"));
            itens.Add(new(""));
            itens.Add(new("Propriedades (Alt+Enter)", () => AbrirPropriedadesArquivo(item.Maquina, item.Caminho)));
        }
        else
        {
            var assoc = IntegracaoApps.AssociarArquivo(item.Caminho, false, item.SomenteLeitura);
            itens.Add(new("Verificar integridade", () => AbrirIntegridade(item)));
            itens.Add(new("Abrir no editor", () => AbrirArquivoAssociado(item.Maquina, item.Caminho, IntegracaoApps.AppEditor, _janArquivos)));
            if (assoc.Alternativas.Contains(IntegracaoApps.AppTerminal))
                itens.Add(new("Abrir com Terminal (na pasta)", () => AbrirArquivoAssociado(item.Maquina, item.Caminho, IntegracaoApps.AppTerminal, _janArquivos)));
            itens.Add(new("Copiar caminho", () => { CopiarCaminhoCompartilhado(item.Maquina, item.Caminho, "Arquivos"); MostrarFeedbackArquivo($"Caminho copiado: {item.Caminho}"); }));
            itens.Add(new(""));
            itens.Add(new("Copiar (Ctrl+C)", () => { _selecaoArquivos = item.Caminho; CopiarSelecaoArquivo(); }));
            itens.Add(new("Recortar (Ctrl+X)", () => { _selecaoArquivos = item.Caminho; RecortarSelecaoArquivo(); }, !item.SomenteLeitura));
            itens.Add(new(""));
            itens.Add(new("Renomear (F2)", () => AbrirModalRenomearArquivo(item), !item.SomenteLeitura));
            itens.Add(new("Excluir (Delete)", () => AbrirModalExcluirArquivo(item), !item.SomenteLeitura));
            itens.Add(new(""));
            itens.Add(new("Propriedades (Alt+Enter)", () => AbrirPropriedadesArquivo(item.Maquina, item.Caminho)));
        }
        AbrirMenuContextoDesktop(itens, globalPos, origem);
    }

    void AbrirMenuContextoAreaVaziaArquivos(Vector2 globalPos, Control? origem = null)
    {
        var itens = new List<ItemMenuContexto>
        {
            new("Abrir terminal aqui", () => AbrirTerminalNoDiretorio(_maquinaArquivos, _diretorioArquivos, _janArquivos)),
            new("Copiar caminho desta pasta", () => { CopiarCaminhoCompartilhado(_maquinaArquivos, _diretorioArquivos, "Arquivos"); MostrarFeedbackArquivo($"Caminho copiado: {_diretorioArquivos}"); }),
            new(""),
            new("Colar (Ctrl+V)", () => ColarArquivo(_diretorioArquivos), _clipboardArquivo is not null && _clipboardArquivo.Maquina == _maquinaArquivos),
            new("Atualizar (F5)", () => AtualizarVistaDiretorio()),
            new(_modoVistaArquivos == "icones" ? "Exibir como lista" : "Exibir como ícones", AlternarModoVistaArquivos),
            new(""),
            new("Propriedades desta pasta (Alt+Enter)", () => AbrirPropriedadesArquivo(_maquinaArquivos, _diretorioArquivos)),
        };
        AbrirMenuContextoDesktop(itens, globalPos, origem);
    }
}
