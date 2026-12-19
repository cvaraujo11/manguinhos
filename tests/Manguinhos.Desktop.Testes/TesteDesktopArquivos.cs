using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Manguinhos.Jogo;
using Manguinhos.Motor;

public partial class TesteDesktop
{
    async Task VerificarArquivosM524()
    {
        var arquivos = Campo<Janela>("_janArquivos");
        var terminal = Campo<Janela>("_janTerminal");
        Partida.Atual.Aplicar(new Acao.Cabo(true));
        Partida.Atual.Aplicar(new Acao.Roteador(true));
        arquivos.Mostrar();
        await PrepararJanelaLivre(arquivos, new Vector2(40, 12), new Vector2(860, 440));
        await Quadros(4);

        // Garante estado inicial limpo das abas do editor
        var abasIniciais = Campo<HBoxContainer>("_barraAbasEditor");
        while (abasIniciais.GetChildCount() > 0)
        {
            Chamar("FecharAbaEditor", 0, true);
            await Quadros(1);
        }

        // 1. Navegação inicial e barra lateral de locais
        Definir("_maquinaArquivos", MaquinaId.Pc);
        Chamar("AtualizarArquivos");
        Chamar("NavegarDiretorio", "/", true);
        await Quadros(3);
        var lista = Campo<Tree>("_lista");
        var sidebar = Campo<PanelContainer>("_sidebarArquivos");
        Conferir(sidebar.Visible && sidebar.Size.X >= 200 && sidebar.Size.X <= 240,
            $"sidebar visível com largura dentro de 200-240px ({sidebar.Size.X})");
        Conferir(Campo<string>("_diretorioArquivos") == "/" && lista.GetRoot().GetChildCount() == 1,
            "listagem da raiz mostra /etc");

        // 2. Evidência preservada durante navegação, busca, troca de abas e propriedades
        _e.Aplicar(new Acao.Editar(MaquinaId.Servidor, "/etc/portal.conf", "root=/srv/portal\n"));
        _e.Aplicar(new Acao.Servico("start"));
        _e.Aplicar(new Acao.Comando(MaquinaId.Pc, "curl http://portal.lab"));
        var evAntes = _e.Mundo.UltimaEvidencia!;
        Chamar("NavegarDiretorio", "/etc", true);
        await Quadros(2);
        Conferir(Campo<string>("_diretorioArquivos") == "/etc" && _e.Mundo.Geracao == evAntes.Geracao,
            "navegar para /etc não invalida evidência");

        // 3. Histórico voltar / avançar / subir (Alt+Left, Alt+Right, Alt+Up)
        await TeclaDesktop(Key.Left, alt: true);
        await Quadros(2);
        Conferir(Campo<string>("_diretorioArquivos") == "/", "Alt+← volta no histórico para /");
        await TeclaDesktop(Key.Right, alt: true);
        await Quadros(2);
        Conferir(Campo<string>("_diretorioArquivos") == "/etc", "Alt+→ avança no histórico para /etc");
        await TeclaDesktop(Key.Up, alt: true);
        await Quadros(2);
        Conferir(Campo<string>("_diretorioArquivos") == "/", "Alt+↑ sobe para diretório superior");
        await TeclaDesktop(Key.Left, alt: true); // volta para /etc via histórico
        Chamar("NavegarDiretorio", "/etc", true);
        await Quadros(2);

        // 4. Barra de caminho editável (Ctrl+L) e Esc cancelando sem levantar
        await TeclaDesktop(Key.L, ctrl: true);
        await Quadros(2);
        var campoCaminho = Campo<LineEdit>("_campoCaminhoArquivos");
        Conferir(campoCaminho.Visible && campoCaminho.HasFocus(), "Ctrl+L abre barra de endereço editável com foco");
        campoCaminho.Text = "/caminho-que-nao-existe";
        campoCaminho.EmitSignal(LineEdit.SignalName.TextSubmitted, campoCaminho.Text);
        await Quadros(2);
        Conferir(Campo<PanelContainer>("_faixaFeedbackArquivo").Visible && Campo<Label>("_textoFeedbackArquivo").Text.Contains("não encontrado"),
            "caminho inválido mostra feedback sem alterar diretório");
        await TeclaDesktop(Key.Escape);
        await Quadros(2);
        Conferir(_e.Aberta && !campoCaminho.Visible, "Esc fecha barra de endereço sem levantar da estação");

        // 5. Pesquisa incremental (Ctrl+F), sem acento/caixa e sem resultados
        await TeclaDesktop(Key.F, ctrl: true);
        await Quadros(2);
        var campoBusca = Campo<LineEdit>("_campoBuscaArquivos");
        Conferir(campoBusca.Visible && campoBusca.HasFocus(), "Ctrl+F abre pesquisa de arquivos com foco");
        campoBusca.Text = "HOST";
        campoBusca.EmitSignal(LineEdit.SignalName.TextChanged, "HOST");
        await Quadros(2);
        Conferir(lista.Visible && lista.GetRoot().GetChildCount() >= 1, "pesquisa encontra hosts ignorando caixa");
        campoBusca.Text = "zzzz-inexistente-99";
        campoBusca.EmitSignal(LineEdit.SignalName.TextChanged, campoBusca.Text);
        await Quadros(2);
        Conferir(Campo<CenterContainer>("_estadoVazioArquivos").Visible && Campo<Label>("_textoVazioArquivos").Text.Contains("Nenhum resultado"),
            "pesquisa sem resultados exibe estado vazio claro");
        await TeclaDesktop(Key.Escape);
        await Quadros(2);
        Conferir(_e.Aberta && !campoBusca.Visible && lista.Visible, "Esc limpa e fecha busca sem levantar da estação");

        // 6. Alternância Lista <-> Grade de Ícones
        Chamar("AlternarModoVistaArquivos");
        await Quadros(2);
        Conferir(Campo<ScrollContainer>("_scrollIconesArquivos").Visible && !lista.Visible, "alterna para visualização em ícones");
        Chamar("AlternarModoVistaArquivos");
        await Quadros(2);
        Conferir(lista.Visible && !Campo<ScrollContainer>("_scrollIconesArquivos").Visible, "retorna para visualização em lista");

        // 7. Propriedades e permissões (Alt+Enter)
        Definir("_selecaoArquivos", "/etc/os-release");
        Chamar("AtualizarVistaDiretorio");
        await Quadros(2);
        await TeclaDesktop(Key.Enter, alt: true);
        await Quadros(2);
        var modal = Campo<PanelContainer>("_modalArquivo");
        var labelsModal = Descendentes<Label>(modal).Select(l => l.Text).ToList();
        Conferir(modal.IsVisibleInTree() && labelsModal.Any(t => t.Contains("0444")) && labelsModal.Any(t => t.Contains("Somente leitura"))
            && _e.Mundo.Geracao == evAntes.Geracao, "Alt+Enter exibe propriedades e permissões reais sem invalidar evidência");
        await TeclaDesktop(Key.Escape);
        await Quadros(2);
        Conferir(!modal.IsVisibleInTree(), "Esc fecha modal de propriedades");

        // 8. Copiar, colar e conflito de nome
        Definir("_selecaoArquivos", "/etc/hosts");
        Chamar("CopiarSelecaoArquivo");
        Chamar("ColarArquivo", "/etc");
        await Quadros(2);
        Conferir(modal.IsVisibleInTree() && Descendentes<Label>(modal).Any(l => l.Text.Contains("Conflito")),
            "colar no mesmo diretório abre diálogo de conflito de nome");
        Descendentes<Button>(modal).First(b => b.Text == "Manter ambos").EmitSignal(Button.SignalName.Pressed);
        await Quadros(3);
        Conferir(_e.Mundo.Ler(MaquinaId.Pc, "/etc/hosts (cópia)") is not null,
            "Manter ambos cria cópia com sufixo sem sobrescrever original");

        // 9. Renomear (F2) com validação e atualização de aba/rascunho
        Chamar("AbrirDocumentoNoEditor", MaquinaId.Pc, "/etc/hosts (cópia)", true, 0, 0, 0.0);
        await Quadros(2);
        var editorCopia = Campo<TextEdit>("_editor");
        editorCopia.InsertTextAtCaret("# rascunho antes de renomear\n");
        await Quadros(2);
        Chamar("AoEscolherOpcaoArquivos", 1L); // volta para a pasta
        await Quadros(2);
        Definir("_selecaoArquivos", "/etc/hosts (cópia)");
        await TeclaDesktop(Key.F2);
        await Quadros(2);
        var campoRen = Descendentes<LineEdit>(modal).Single(c => c.Name == "CampoRenomearArquivo");
        campoRen.Text = "a/b";
        campoRen.EmitSignal(LineEdit.SignalName.TextSubmitted, "a/b");
        await Quadros(2);
        Conferir(modal.IsVisibleInTree() && Descendentes<Label>(modal).Any(l => l.Name == "ErroRenomearArquivo" && l.Visible),
            "renomear recusa barra no nome");
        campoRen.Text = "hosts-renomeado";
        campoRen.EmitSignal(LineEdit.SignalName.TextSubmitted, "hosts-renomeado");
        await Quadros(3);
        Conferir(_e.Mundo.Ler(MaquinaId.Pc, "/etc/hosts-renomeado") is not null
            && _e.Mundo.Ler(MaquinaId.Pc, "/etc/hosts (cópia)") is null
            && Campo<System.Collections.Generic.Dictionary<string, (string Texto, string Base)>>("_edicoesDesktop").ContainsKey("Pc:/etc/hosts-renomeado"),
            "renomear atualiza arquivo no mundo e preserva rascunho aberto no Editor");

        // 10. Proteção contra excluir arquivo somente leitura
        Definir("_selecaoArquivos", "/etc/os-release");
        Chamar("AbrirModalExcluirArquivo", SistemaArquivos.Propriedades(_e.Mundo, MaquinaId.Pc, "/etc/os-release")!);
        await Quadros(2);
        Conferir(!modal.IsVisibleInTree() && _e.Mundo.Ler(MaquinaId.Pc, "/etc/os-release") is not null,
            "bloqueia exclusão de arquivo somente leitura");

        // 11. Excluir arquivo editável com confirmação e cancelamento
        Definir("_selecaoArquivos", "/etc/hosts-renomeado");
        await TeclaDesktop(Key.Delete);
        await Quadros(2);
        Conferir(modal.IsVisibleInTree() && Descendentes<Label>(modal).Any(l => l.Text.Contains("não salvas")),
            "modal de exclusão alerta sobre alterações pendentes no Editor");
        Descendentes<Button>(modal).First(b => b.Text == "Cancelar").EmitSignal(Button.SignalName.Pressed);
        await Quadros(2);
        Conferir(_e.Mundo.Ler(MaquinaId.Pc, "/etc/hosts-renomeado") is not null, "cancelar exclusão preserva arquivo");
        await TeclaDesktop(Key.Delete);
        await Quadros(2);
        Descendentes<Button>(modal).First(b => b.Text == "Excluir").EmitSignal(Button.SignalName.Pressed);
        await Quadros(3);
        Conferir(_e.Mundo.Ler(MaquinaId.Pc, "/etc/hosts-renomeado") is null
            && !Campo<System.Collections.Generic.Dictionary<string, (string Texto, string Base)>>("_edicoesDesktop").ContainsKey("Pc:/etc/hosts-renomeado"),
            "confirmar exclusão remove arquivo e rascunho associado");

        // 12. Editor: múltiplas abas, nomes iguais desambiguados, undo/redo independente
        Chamar("AbrirDocumentoNoEditor", MaquinaId.Servidor, "/srv/portal/index.html", true, 0, 0, 0.0);
        Chamar("AbrirDocumentoNoEditor", MaquinaId.Servidor, "/var/www/html/index.html", true, 0, 0, 0.0);
        await Quadros(3);
        var barraAbas = Campo<HBoxContainer>("_barraAbasEditor");
        var rotulosAbas = Descendentes<Button>(barraAbas).Select(b => b.Text).ToList();
        Conferir(rotulosAbas.Any(r => r.Contains("srv/portal")) && rotulosAbas.Any(r => r.Contains("var/www/html")),
            "abas com mesmo nome exibem caminho para desambiguação");

        // Abrir novamente o mesmo arquivo foca a aba existente sem duplicar
        var abasAntes = barraAbas.GetChildCount();
        Chamar("AbrirDocumentoNoEditor", MaquinaId.Servidor, "/srv/portal/index.html", true, 0, 0, 0.0);
        await Quadros(2);
        Conferir(barraAbas.GetChildCount() == abasAntes && Campo<string>("_caminho") == "/srv/portal/index.html",
            "reabrir arquivo já aberto foca aba existente sem duplicar");

        // Edição e Undo/Redo independentes por aba
        var ed1 = Campo<TextEdit>("_editor");
        var base1 = ed1.Text;
        ed1.InsertTextAtCaret("\n<!-- alteracao aba 1 -->");
        await Quadros(2);
        Conferir(Descendentes<Button>(barraAbas).Any(b => b.Text.StartsWith("● ")), "aba modificada exibe indicador discreto ●");
        await TeclaDesktop(Key.Pagedown, ctrl: true);
        await Quadros(2);
        var ed2 = Campo<TextEdit>("_editor");
        var base2 = ed2.Text;
        ed2.InsertTextAtCaret("\n<!-- alteracao aba 2 -->");
        await Quadros(2);
        ed2.Undo();
        await Quadros(1);
        Conferir(ed2.Text == base2 && ed1.Text.Contains("alteracao aba 1"),
            "Undo em uma aba não afeta o documento da outra aba");
        ed2.Redo();
        await Quadros(1);
        Conferir(ed2.Text.Contains("alteracao aba 2"), "Redo restaura edição da aba atual");

        // Fechar aba modificada com confirmação (Cancelar / Descartar)
        await TeclaDesktop(Key.W, ctrl: true);
        await Quadros(2);
        Conferir(modal.IsVisibleInTree() && Descendentes<Label>(modal).Any(l => l.Text.Contains("não salvas")),
            "Ctrl+W em aba modificada pede confirmação");
        Descendentes<Button>(modal).First(b => b.Text == "Cancelar").EmitSignal(Button.SignalName.Pressed);
        await Quadros(2);
        Conferir(barraAbas.GetChildCount() == 2, "cancelar mantém a aba aberta");
        await TeclaDesktop(Key.W, ctrl: true);
        await Quadros(2);
        Descendentes<Button>(modal).First(b => b.Text == "Descartar").EmitSignal(Button.SignalName.Pressed);
        await Quadros(2);
        Conferir(barraAbas.GetChildCount() == 1, "descartar fecha aba e limpa rascunho");

        // Ctrl+Tab alterna abas quando há >= 2 documentos no Editor
        Chamar("AbrirDocumentoNoEditor", MaquinaId.Servidor, "/var/www/html/index.html", true, 0, 0, 0.0);
        await Quadros(2);
        var caminhoAntesTab = Campo<string>("_caminho");
        await TeclaDesktop(Key.Tab, ctrl: true);
        await Quadros(2);
        Conferir(arquivos.Ativa && Campo<string>("_caminho") != caminhoAntesTab,
            "Ctrl+Tab alterna documentos dentro do Editor quando há múltiplas abas");

        // Salvar no Editor reflete imediatamente no Terminal (cat)
        Chamar("AbrirDocumentoNoEditor", MaquinaId.Pc, "/etc/hosts", true, 0, 0, 0.0);
        await Quadros(2);
        var edHosts = Campo<TextEdit>("_editor");
        edHosts.SetCaretLine(edHosts.GetLineCount() - 1);
        edHosts.InsertTextAtCaret("\n# sincronizado-editor");
        await Quadros(1);
        Chamar("Salvar");
        await Quadros(2);
        var saidaCat = Homelab.Aplicar(_e.Mundo, new Acao.Comando(MaquinaId.Pc, "cat /etc/hosts", MaquinaId.Pc)).Saida;
        Conferir(saidaCat.Contains("# sincronizado-editor"), "arquivo salvo no Editor reflete imediatamente no cat do Terminal");

        // Fecha abas de teste para deixar estado limpo
        while (barraAbas.GetChildCount() > 0)
        {
            Chamar("FecharAbaEditor", 0, true);
            await Quadros(1);
        }
        terminal.Mostrar();
        arquivos.Fechar();
        await Quadros(2);
    }

    async Task VerificarArquivosMatriz()
    {
        var janela = GetWindow();
        var raiz = Campo<Control>("_raiz");
        var arquivos = Campo<Janela>("_janArquivos");
        var terminal = Campo<Janela>("_janTerminal");
        var navegador = Campo<Janela>("_janNavegador");
        var painel = Campo<PanelContainer>("_painelSuperiorDesktop");
        Opcoes.Atual.ReduzirMovimento = true;
        Partida.Atual.Aplicar(new Acao.Cabo(true));
        Partida.Atual.Aplicar(new Acao.Roteador(true));

        foreach (var (largura, altura, escala) in new[] { (1024, 600, 150), (1920, 1080, 80), (1920, 1080, 100) })
        {
            janela.ContentScaleSize = janela.Size = new Vector2I(largura, altura);
            for (int i = 0; i < 40 && GetViewport().GetVisibleRect().Size != janela.Size; i++) await Quadros(1);
            Chamar("AplicarEscalaDesktop", escala, true);
            await Quadros(6);
            foreach (var escuro in new[] { false, true })
            {
                var p = $"m524-{largura}x{altura}-{escala}-{(escuro ? "escuro" : "claro")}";
                PreferenciasDesktop.Atual.Alterar(escuro: escuro);
                terminal.Fechar();
                navegador.Fechar();
                arquivos.Mostrar();
                await PrepararJanelaLivre(arquivos, new Vector2(40, 8), new Vector2(860, 420));
                Definir("_maquinaArquivos", MaquinaId.Servidor);
                Chamar("NavegarDiretorio", "/srv/portal", true);
                await Quadros(4);

                var faixa = Campo<HBoxContainer>("_faixaDocumentoArquivos");
                var barra = arquivos.Acoes.GetParent().GetParent<PanelContainer>();
                var alturaFixa = barra.Size.Y + (faixa.GetParent<Control>().Visible ? faixa.Size.Y : 0);
                var utilPct = 100.0 * (arquivos.Size.Y - 2 - alturaFixa) / (arquivos.Size.Y - 2);
                Conferir(painel.Size.Y == 32 && barra.Size.Y == 40 && alturaFixa <= 76 && utilPct >= 80.0,
                    $"{p} header={barra.Size.Y} faixa={faixa.Size.Y} total={alturaFixa}px janela={arquivos.Size.Y}px util={utilPct:0.0}%");

                // 1. Lista (máquina remota)
                Definir("_modoVistaArquivos", "lista");
                Chamar("AtualizarVistaDiretorio");
                await Quadros(3);
                Foto(p + "-lista-remota");

                // 2. Ícones
                Definir("_modoVistaArquivos", "icones");
                Chamar("AtualizarVistaDiretorio");
                await Quadros(3);
                Foto(p + "-icones");

                // 3. Múltiplas abas + modificado + realce + conflito
                Chamar("AbrirDocumentoNoEditor", MaquinaId.Servidor, "/srv/portal/index.html", true, 0, 0, 0.0);
                Chamar("AbrirDocumentoNoEditor", MaquinaId.Servidor, "/var/www/html/index.html", true, 0, 0, 0.0);
                await Quadros(3);
                var ed = Campo<TextEdit>("_editor");
                ed.InsertTextAtCaret("\n<!-- rascunho M5.2.4 -->");
                await Quadros(2);
                Foto(p + "-editor-abas");

                // Cenários extras detalhados no combo principal 1920x1080@100%
                if (largura == 1920 && altura == 1080 && escala == 100)
                {
                    // Barra de endereço editável
                    Chamar("AoEscolherOpcaoArquivos", 1L);
                    Definir("_modoVistaArquivos", "lista");
                    Chamar("AbrirEdicaoCaminhoArquivos");
                    await Quadros(3);
                    Foto(p + "-barra-caminho");
                    Chamar("FecharEdicaoCaminhoArquivos", true);

                    // Pesquisa com resultados
                    Chamar("AbrirBuscaArquivos");
                    var busca = Campo<LineEdit>("_campoBuscaArquivos");
                    busca.Text = "index";
                    busca.EmitSignal(LineEdit.SignalName.TextChanged, "index");
                    await Quadros(3);
                    Foto(p + "-busca-ok");

                    // Pesquisa sem resultados
                    busca.Text = "inexistente-m524";
                    busca.EmitSignal(LineEdit.SignalName.TextChanged, "inexistente-m524");
                    await Quadros(3);
                    Foto(p + "-busca-vazia");
                    Chamar("FecharBuscaArquivos", true);

                    // Menu contextual
                    var infoItem = SistemaArquivos.Propriedades(_e.Mundo, MaquinaId.Servidor, "/srv/portal/index.html")!;
                    Chamar("AbrirMenuContextoItemArquivo", infoItem, arquivos.GetGlobalRect().Position + new Vector2(360, 180), Campo<Tree>("_lista"));
                    await Quadros(3);
                    Foto(p + "-menu-contexto");
                    Chamar("FecharMenuContextoDesktop", true);

                    // Propriedades e permissões (com SELinux!)
                    Chamar("AbrirPropriedadesArquivo", MaquinaId.Servidor, "/srv/portal/index.html");
                    await Quadros(3);
                    Foto(p + "-propriedades");
                    Chamar("FecharModalArquivo");

                    // Renomeação
                    Chamar("AbrirModalRenomearArquivo", infoItem);
                    await Quadros(3);
                    Foto(p + "-renomear");
                    Chamar("FecharModalArquivo");

                    // Confirmação de exclusão
                    Chamar("AbrirModalExcluirArquivo", infoItem);
                    await Quadros(3);
                    Foto(p + "-excluir");
                    Chamar("FecharModalArquivo");

                    // Somente leitura
                    Chamar("AbrirDocumentoNoEditor", MaquinaId.Pc, "/etc/os-release", true, 0, 0, 0.0);
                    await Quadros(3);
                    Foto(p + "-somente-leitura");

                    // Conflito externo
                    Chamar("AbrirDocumentoNoEditor", MaquinaId.Pc, "/etc/hosts", true, 0, 0, 0.0);
                    await Quadros(2);
                    var edHostsConflito = Campo<TextEdit>("_editor");
                    edHostsConflito.SetCaretLine(edHostsConflito.GetLineCount() - 1);
                    edHostsConflito.InsertTextAtCaret($"\n# meu rascunho {(escuro ? "escuro" : "claro")}");
                    await Quadros(2);
                    _e.Aplicar(new Acao.Editar(MaquinaId.Pc, "/etc/hosts", $"# alterado externamente ({(escuro ? "escuro" : "claro")})\n"));
                    await Quadros(3);
                    Foto(p + "-conflito");

                    // Editor e Navegador lado a lado
                    navegador.Mostrar();
                    navegador.Encaixar(false);
                    arquivos.Encaixar(true);
                    arquivos.Focar();
                    await Quadros(4);
                    Foto(p + "-editor-navegador");
                    navegador.Fechar();
                }

                // Modo compacto (em todas as combinações!)
                await PrepararJanelaLivre(arquivos, new Vector2(20, 12), new Vector2(398, 236));
                var alturaCompacto = barra.Size.Y;
                var utilCompacto = 100.0 * (arquivos.Size.Y - 2 - alturaCompacto) / (arquivos.Size.Y - 2);
                Conferir(!faixa.GetParent<Control>().Visible && alturaCompacto == 40 && utilCompacto >= 80.0,
                    $"{p} compacto header={alturaCompacto}px janela={arquivos.Size.Y}px util={utilCompacto:0.0}%");
                Foto(p + "-compacto");

                // Terminal e Arquivos lado a lado
                terminal.Mostrar();
                terminal.Encaixar(false);
                arquivos.Encaixar(true);
                arquivos.Focar();
                await Quadros(4);
                Foto(p + "-terminal-arquivos");
            }
        }
        GD.Print($"M5.2.4 ARQUIVOS OK: {_checagens} verificações");
    }
}
