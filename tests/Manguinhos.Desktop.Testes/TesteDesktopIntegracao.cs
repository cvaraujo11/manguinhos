using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Manguinhos.Jogo;
using Manguinhos.Motor;

public partial class TesteDesktop
{
    async Task VerificarIntegracaoM525()
    {
        var terminal = Campo<Janela>("_janTerminal");
        var arquivos = Campo<Janela>("_janArquivos");
        var navegador = Campo<Janela>("_janNavegador");
        var correio = Campo<Janela>("_janCorreio");
        var papo = Campo<Janela>("_janPapo");
        var registros = Campo<Janela>("_janRegistros");
        var modalInt = Campo<PanelContainer>("_modalIntegracao");

        Partida.Atual.Aplicar(new Acao.Cabo(true));
        Partida.Atual.Aplicar(new Acao.Roteador(true));
        var dia = Partida.Atual.Dia;
        var rotinaAntes = dia.Rotina;
        var rotinaComChamado = rotinaAntes.ConcluirTutorial(_e.Mundo).Avancar(65, _e.Mundo);
        dia.Restaurar(rotinaComChamado);
        await Quadros(3);

        // Cenário A — Chamado no celular <-> computador, diagnóstico para a Cobra, sincronização
        var chamado = dia.Rotina.Chamados.First(c => c.Estado == EstadoChamado.Aberto);
        var celular = Partida.Atual.Celular;
        celular.AbrirAppExterna("chamados", chamado.Id);
        await Quadros(2);
        var corpoCel = (VBoxContainer)typeof(Celular).GetField("_corpo", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!.GetValue(celular)!;
        Conferir(Descendentes<Label>(corpoCel).Any(l => l.Text.Contains(chamado.Titulo)), "celular abre o chamado recebido");
        celular.Fechar();
        await Quadros(2);

        // Consulta o mesmo chamado no computador e assume pelo desktop
        _e.AbrirDestinoAviso(new Aviso(dia.Rotina.Minuto, TipoAviso.Oferta, chamado.Titulo, DestinoApp: "correio", DestinoId: chamado.Id));
        await Quadros(3);
        Conferir(correio.Visible && Campo<TabBar>("_abasCorreio").CurrentTab == 1 && Campo<string>("_chamadoSelecionado") == chamado.Id,
            "notificação abre o chamado correto no Correio do computador");
        var detalheCorreio = Campo<VBoxContainer>("_detalheCorreio");
        Descendentes<Button>(detalheCorreio).First(b => b.Text == "Assumir chamado").EmitSignal(Button.SignalName.Pressed);
        await Quadros(2);
        Conferir(dia.Rotina.Chamados.First(c => c.Id == chamado.Id).Estado == EstadoChamado.EmAndamento,
            "assumir chamado no desktop atualiza a fonte única de verdade");

        // Conferir sincronia no celular (sem reiniciar)
        celular.AbrirAppExterna("chamados", chamado.Id);
        await Quadros(2);
        Conferir(Descendentes<Label>(corpoCel).Any(l => l.Text.Contains("com você")),
            "celular reflete imediatamente o chamado assumido no desktop");
        celular.Fechar();
        await Quadros(2);

        // Compartilhar diagnóstico com a Cobra (cancelar preserva foco, enviar registra no Papo sem virar evidência)
        var gerAntesDiag = _e.Mundo.Geracao;
        var evAntesDiag = _e.Mundo.UltimaEvidencia;
        Descendentes<Button>(detalheCorreio).First(b => b.Text == "Compartilhar com a Cobra").EmitSignal(Button.SignalName.Pressed);
        await Quadros(2);
        Conferir(modalInt.IsVisibleInTree() && Descendentes<TextEdit>(modalInt).Any(t => t.Name == "PreviewDiagnosticoCobra"),
            "Compartilhar com a Cobra abre prévia editável antes do envio");
        await TeclaDesktop(Key.Escape);
        await Quadros(2);
        Conferir(!modalInt.IsVisibleInTree() && _e.Aberta, "Esc cancela compartilhamento sem levantar da estação");

        Descendentes<Button>(detalheCorreio).First(b => b.Text == "Compartilhar com a Cobra").EmitSignal(Button.SignalName.Pressed);
        await Quadros(2);
        Descendentes<Button>(modalInt).First(b => b.Text == "Enviar para a Cobra").EmitSignal(Button.SignalName.Pressed);
        await Quadros(3);
        Conferir(papo.Visible && _e.Mundo.Cobra.Historico.Any(m => m.Texto.Contains("não verificado automaticamente"))
            && _e.Mundo.Geracao == gerAntesDiag && _e.Mundo.UltimaEvidencia == evAntesDiag,
            "diagnóstico compartilhado chega à Cobra sem alterar geração nem virar evidência");
        papo.Fechar();
        await Quadros(2);
        Conferir(correio.Ativa, "fechar Papo aberto por integração devolve foco ao Correio de origem");

        // Cenário B — Arquivos <-> Terminal <-> Editor + Área de transferência compartilhada
        arquivos.Mostrar();
        Definir("_maquinaArquivos", MaquinaId.Servidor);
        Chamar("NavegarDiretorio", "/srv/portal", true);
        await Quadros(2);
        _e.AbrirTerminalNoDiretorio(MaquinaId.Servidor, "/srv/portal", arquivos);
        await Quadros(3);
        Conferir(terminal.Visible && terminal.Ativa && Campo<MaquinaId>("_maquina") == MaquinaId.Servidor,
            "Abrir terminal aqui abre sessão no alvo e diretório corretos");

        // Executar comando, copiar para área compartilhada e colar no Editor
        Chamar("CopiarTextoCompartilhado", "diagnostico-terminal-m525", "Terminal");
        var colado = (string)Chamar("ObterTextoClipboardCompartilhado")!;
        Conferir(colado == "diagnostico-terminal-m525", "área de transferência compartilhada preserva texto do Terminal");

        // Colar no Terminal sanitiza quebras de linha e não executa automaticamente
        var histAntesCola = _e.Mundo.Historico.Count;
        Chamar("CopiarTextoCompartilhado", "ip addr\nping 192.168.10.1", "Editor");
        _e.ColarNoTerminal();
        await Quadros(2);
        Conferir(_e.Mundo.Historico.Count == histAntesCola && !Campo<LineEdit>("_entrada").Text.Contains('\n'),
            "colar no Terminal sanitiza quebras e não executa comando automaticamente");
        Campo<LineEdit>("_entrada").Clear();

        // Abrir arquivo associado a partir do Terminal
        _e.AbrirArquivosDoTerminal("/srv/portal/index.html");
        await Quadros(3);
        Conferir(arquivos.Visible && arquivos.Ativa && Campo<string>("_caminho") == "/srv/portal/index.html",
            "Abrir arquivo do Terminal abre no Editor na aba correta");

        // Associação segura: script abre no Editor, nunca executa automaticamente
        var assocSh = IntegracaoApps.AssociarArquivo("/root/script.sh", false);
        Conferir(assocSh.AplicativoPadrao == IntegracaoApps.AppEditor && !assocSh.Alternativas.Contains(IntegracaoApps.AppTerminal),
            "scripts abrem para inspeção sem execução implícita");

        // Preservação de rascunho/cursor/seleção ao alternar para outro app e retornar
        var ed = Campo<TextEdit>("_editor");
        ed.SetCaretLine(ed.GetLineCount() - 1);
        ed.InsertTextAtCaret("\n<!-- nota-m525 -->");
        var linhaSalva = ed.GetCaretLine();
        var colSalva = ed.GetCaretColumn();
        terminal.Focar();
        await Quadros(2);
        arquivos.Focar();
        await Quadros(2);
        Conferir(ed.Text.Contains("nota-m525") && ed.GetCaretLine() == linhaSalva && ed.GetCaretColumn() == colSalva,
            "alternar aplicativos preserva rascunho e cursor no Editor");

        // Menu de contexto do Terminal e Registros expõem integração
        registros.Mostrar();
        Chamar("AtualizarRegistrosDesktop", true);
        await Quadros(2);
        Conferir(Descendentes<Button>(registros).Any(b => b.Text == "Compartilhar com a Cobra"),
            "Registros expõe ação explícita Compartilhar com a Cobra");
        registros.Fechar();

        // Cenário C — Link em e-mail abre Navegador e fechar devolve foco ao Correio
        correio.Mostrar();
        Campo<TabBar>("_abasCorreio").CurrentTab = 0;
        var emailComLink = dia.Rotina.Caixa.FirstOrDefault(m => m.Link is not null);
        if (emailComLink is not null)
        {
            Definir("_emailSelecionado", emailComLink.Id);
            Chamar("AtualizarCorreioDesktop", true);
            await Quadros(2);
            Descendentes<Button>(detalheCorreio).First(b => b.Text == emailComLink.Link!.Rotulo).EmitSignal(Button.SignalName.Pressed);
            await Quadros(3);
            Conferir(navegador.Visible && navegador.Ativa && Campo<LineEdit>("_enderecoWeb").Text.Contains(emailComLink.Link!.Url),
                "link de e-mail abre destino correto no Navegador simulado");
            navegador.Fechar();
            await Quadros(2);
            Conferir(correio.Ativa, "fechar Navegador aberto por link devolve foco ao Correio");
        }

        // URL externa / inválida é recusada com segurança
        var abriuExterna = _e.AbrirReferencia(new ReferenciaTexto(TipoReferencia.UrlWeb, "https://site-externo.exemplo", "externo"), correio);
        Conferir(!abriuExterna, "URL externa fora do ambiente simulado é recusada");

        // Cenário D & E — Central de notificações e perda de acesso
        var central = Partida.Atual.CentralAvisos;
        Conferir(central is not null, "usa a mesma CentralAvisos existente");
        _e.Aplicar(new Acao.Roteador(false));
        await Quadros(2);
        var abriuRemotoSemRede = _e.AbrirArquivoAssociado(MaquinaId.Servidor, "/srv/portal/index.html", IntegracaoApps.AppEditor, terminal);
        Conferir(!abriuRemotoSemRede, "referência remota sem rede é recusada com feedback adequado");
        _e.Aplicar(new Acao.Roteador(true));
        await Quadros(2);

        // Limpa rascunho de teste da M5.2.5
        var edicoes = Campo<Dictionary<string, (string Texto, string Base)>>("_edicoesDesktop");
        edicoes.Remove("Servidor:/srv/portal/index.html");
        var abasEd = Campo<HBoxContainer>("_barraAbasEditor");
        while (abasEd.GetChildCount() > 0)
        {
            Chamar("FecharAbaEditor", 0, true);
            await Quadros(1);
        }
        arquivos.Fechar();
        correio.Fechar();
        papo.Fechar();
        terminal.Mostrar();
        await Quadros(2);
    }

    async Task VerificarIntegracaoMatriz()
    {
        var janela = GetWindow();
        var rolagem = (ScrollContainer)Campo<Control>("_raiz").GetParent().GetParent();
        async Task ConferirJanelaSI(Janela j)
        {
            rolagem.ScrollHorizontal = rolagem.ScrollVertical = 0;
            await Quadros(4);
            var barra = j.Acoes.GetParent().GetParent<PanelContainer>();
            var util = (j.Size.Y - 2 - barra.Size.Y) / (j.Size.Y - 2);
            Conferir(barra.Size.Y == 40 && util >= .8f, $"{j.Titulo} · barra={barra.Size.Y} altura={j.Size.Y} útil={util:P1}");
        }
        var terminal = Campo<Janela>("_janTerminal");
        var arquivos = Campo<Janela>("_janArquivos");
        var correio = Campo<Janela>("_janCorreio");
        var papo = Campo<Janela>("_janPapo");
        var navegador = Campo<Janela>("_janNavegador");
        var registros = Campo<Janela>("_janRegistros");
        var painel = Campo<PanelContainer>("_painelSuperiorDesktop");
        Opcoes.Atual.ReduzirMovimento = true;
        Partida.Atual.Aplicar(new Acao.Cabo(true));
        Partida.Atual.Aplicar(new Acao.Roteador(true));

        var dia = Partida.Atual.Dia;
        var rotina = dia.Rotina.ConcluirTutorial(_e.Mundo).Avancar(65, _e.Mundo);
        dia.Restaurar(rotina);
        var chamado = dia.Rotina.Chamados.First(c => c.Estado == EstadoChamado.Aberto);
        dia.Aceitar(chamado.Id);
        _e.Aplicar(new Acao.Editar(MaquinaId.Servidor, "/etc/portal.conf", "root=/srv/portal\n"));
        _e.Aplicar(new Acao.Servico("restart"));
        await ToSignal(GetTree().CreateTimer(6.5), SceneTreeTimer.SignalName.Timeout);

        foreach (var (largura, altura, escala) in new[] { (1024, 600, 150), (1920, 1080, 80), (1920, 1080, 100) })
        {
            janela.ContentScaleSize = janela.Size = new Vector2I(largura, altura);
            for (int i = 0; i < 40 && GetViewport().GetVisibleRect().Size != janela.Size; i++) await Quadros(1);
            Chamar("AplicarEscalaDesktop", escala, true);
            await Quadros(6);
            foreach (var escuro in new[] { false, true })
            {
                var p = $"m525-{largura}x{altura}-{escala}-{(escuro ? "escuro" : "claro")}";
                PreferenciasDesktop.Atual.Alterar(escuro: escuro);
                foreach (var j in Campo<List<Janela>>("_janelas")) j.Fechar();
                await Quadros(2);

                var integridade = Campo<List<Janela>>("_janelas").Single(j => j.IdAplicativo == "integridade");
                var incidentes = Campo<List<Janela>>("_janelas").Single(j => j.IdAplicativo == "incidentes");
                var pagina = SistemaArquivos.Propriedades(_e.Mundo, MaquinaId.Servidor, Seguranca.Portal)!;
                var geracao = _e.Mundo.Geracao;
                Chamar("AbrirIntegridade", pagina);
                await PrepararJanelaLivre(integridade, new Vector2(12, 4), new Vector2(580, 310));
                Conferir(Descendentes<RichTextLabel>(integridade).Single().Text.Contains("Referência do portal"), p + " hash e referência");
                await ConferirJanelaSI(integridade);
                Foto(p.Replace("m525-", "m5251-") + "-integridade");
                if (_e.Mundo.Seguranca.HashPortal != geracao)
                    Descendentes<Button>(integridade).Single(b => b.Text == "Registrar verificação").EmitSignal(Button.SignalName.Pressed);
                Conferir(_e.Mundo.Seguranca.HashPortal == geracao && _e.Mundo.Geracao == geracao, p + " coleta explícita");
                integridade.Fechar();
                _e.Aplicar(new Acao.Comando(MaquinaId.Pc, "curl http://portal.lab"));
                Chamar("AbrirResultadoAplicativo", "incidentes");
                await PrepararJanelaLivre(incidentes, new Vector2(12, 4), new Vector2(398, 236));
                Conferir(Descendentes<RichTextLabel>(incidentes).Single().Text.Contains("Atual"), p + " consulta atual");
                await ConferirJanelaSI(incidentes);
                Foto(p.Replace("m525-", "m5251-") + "-incidentes");
                var compartilhar = Descendentes<Button>(incidentes).Single(b => b.Text == "Compartilhar com a Cobra");
                compartilhar.GrabFocus();
                compartilhar.EmitSignal(Button.SignalName.Pressed);
                await Quadros(2);
                var modal = Campo<PanelContainer>("_modalIntegracao");
                Conferir(modal.IsVisibleInTree() && Descendentes<TextEdit>(modal).Any(t => t.Text.Contains("Consulta HTTP")),
                    p + " prévia do diagnóstico de Incidentes");
                await TeclaDesktop(Key.Escape);
                await Quadros(2);
                Conferir(!modal.IsVisibleInTree() && compartilhar.HasFocus() && _e.Mundo.Geracao == geracao,
                    p + " cancelar devolve foco sem alterar geração");
                incidentes.Fechar();

                // 1. Terminal e Arquivos integrados lado a lado
                Definir("_maquinaArquivos", MaquinaId.Servidor);
                arquivos.Mostrar();
                Chamar("NavegarDiretorio", "/srv/portal", true);
                _e.AbrirTerminalNoDiretorio(MaquinaId.Servidor, "/srv/portal", arquivos);
                terminal.Encaixar(false);
                arquivos.Encaixar(true);
                terminal.Focar();
                await Quadros(4);
                var barraT = terminal.Acoes.GetParent().GetParent<PanelContainer>();
                var barraA = arquivos.Acoes.GetParent().GetParent<PanelContainer>();
                Conferir(painel.Size.Y == 32 && barraT.Size.Y == 40 && barraA.Size.Y == 40,
                    $"{p} barras fixas painel={painel.Size.Y} term={barraT.Size.Y} arq={barraA.Size.Y}");
                Foto(p + "-terminal-arquivos");

                // 2. Correio (chamado) + Papo (Cobra) lado a lado
                terminal.Fechar();
                arquivos.Fechar();
                correio.Mostrar();
                Campo<TabBar>("_abasCorreio").CurrentTab = 1;
                Definir("_chamadoSelecionado", chamado.Id);
                Chamar("AtualizarCorreioDesktop", true);
                Chamar("AbrirPapo", AppPapo.Cobra);
                correio.Encaixar(false);
                papo.Encaixar(true);
                correio.Focar();
                await Quadros(4);
                Foto(p + "-correio-cobra");

                if (largura == 1920 && altura == 1080 && escala == 100)
                {
                    // Modal de compartilhamento de diagnóstico com a Cobra
                    Chamar("AbrirModalCompartilharCobra", new ContextoDiagnostico(
                        "Terminal", MaquinaId.Servidor, "curl http://portal.lab",
                        "HTTP 200\n<h1>Portal do homelab</h1>", chamado.Id, "evidência atual no ambiente"), correio);
                    await Quadros(3);
                    Foto(p + "-compartilhar-cobra");
                    Chamar("FecharModalIntegracao");

                    // Menu de contexto do Terminal com ações de integração
                    correio.Fechar();
                    papo.Fechar();
                    terminal.Mostrar();
                    await PrepararJanelaLivre(terminal, new Vector2(40, 12), new Vector2(760, 400));
                    Chamar("AbrirMenuContextoTerminal", terminal.GetGlobalRect().Position + new Vector2(220, 160));
                    await Quadros(3);
                    Foto(p + "-menu-terminal");
                    Chamar("FecharMenuContextoDesktop", true);

                    // Menu de contexto de Arquivos com Abrir terminal aqui / Abrir com
                    terminal.Fechar();
                    arquivos.Mostrar();
                    await PrepararJanelaLivre(arquivos, new Vector2(40, 12), new Vector2(860, 420));
                    var infoItem = SistemaArquivos.Propriedades(_e.Mundo, MaquinaId.Servidor, "/srv/portal/index.html")!;
                    Chamar("AbrirMenuContextoItemArquivo", infoItem, arquivos.GetGlobalRect().Position + new Vector2(360, 180), Campo<Tree>("_lista"));
                    await Quadros(3);
                    Foto(p + "-menu-arquivos");
                    Chamar("FecharMenuContextoDesktop", true);

                    // Registros com botão Compartilhar com a Cobra
                    arquivos.Fechar();
                    registros.Mostrar();
                    await PrepararJanelaLivre(registros, new Vector2(60, 12), new Vector2(800, 440));
                    Chamar("AtualizarRegistrosDesktop", true);
                    await Quadros(3);
                    Foto(p + "-registros");
                    registros.Fechar();

                    // Navegador aberto por link institucional
                    navegador.Mostrar();
                    await PrepararJanelaLivre(navegador, new Vector2(40, 10), new Vector2(880, 470));
                    Chamar("NavegarWeb", CorreioInstitucional.UrlExtensao);
                    await Quadros(4);
                    Foto(p + "-navegador-link");
                    navegador.Fechar();
                }

                // Modo compacto em todas as combinações
                foreach (var j in Campo<List<Janela>>("_janelas")) j.Fechar();
                correio.Mostrar();
                await PrepararJanelaLivre(correio, new Vector2(20, 12), new Vector2(398, 236));
                var barraC = correio.Acoes.GetParent().GetParent<PanelContainer>();
                var utilC = 100.0 * (correio.Size.Y - 2 - barraC.Size.Y) / (correio.Size.Y - 2);
                Conferir(barraC.Size.Y == 40 && utilC >= 80.0, $"{p} compacto correio util={utilC:0.0}%");
                Foto(p + "-compacto");
            }
        }
        GD.Print($"M5.2.5 INTEGRACAO OK: {_checagens} verificações");
    }
}
