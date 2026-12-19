using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Manguinhos.Jogo;
using Manguinhos.Motor;

public partial class TesteDesktop
{
    static IEnumerable<T> Descendentes<T>(Node n) where T : Node => n.GetChildren()
        .SelectMany(f => (f is T t ? new[] { t } : Enumerable.Empty<T>()).Concat(Descendentes<T>(f)));

    async Task TeclaDesktop(Key tecla, bool alt = false, bool ctrl = false, bool shift = false)
    {
        Input.ParseInputEvent(new InputEventKey { Keycode = tecla, Pressed = true, AltPressed = alt, CtrlPressed = ctrl, ShiftPressed = shift });
        await Quadros();
        Input.ParseInputEvent(new InputEventKey { Keycode = tecla, Pressed = false });
        await Quadros();
    }

    async Task VerificarUsabilidade()
    {
        var janelas = Campo<List<Janela>>("_janelas");
        foreach (var j in janelas) j.Visible = false;
        var terminal = Campo<Janela>("_janTerminal");
        var navegador = Campo<Janela>("_janNavegador");
        var arquivos = Campo<Janela>("_janArquivos");
        var seletores = Campo<List<OptionButton>>("_seletores");
        var entrada = Campo<LineEdit>("_entrada");
        var endereco = Campo<LineEdit>("_enderecoWeb");
        var contexto = Campo<Label>("_contextoEstacao");

        terminal.Mostrar(); await Quadros();
        var indice = seletores[0].GetItemIndex((int)MaquinaId.Servidor);
        seletores[0].Select(indice);
        seletores[0].EmitSignal(OptionButton.SignalName.ItemSelected, indice);
        await Quadros();
        Conferir(contexto.Text.Contains(Homelab.DaMaquina(MaquinaId.Pc).Nome) && contexto.Text.Contains("Homelab de casa")
            && Campo<OptionButton>("_seletorMaquinaTerminal").TooltipText.Contains("Alvo remoto") && Campo<OptionButton>("_seletorMaquinaTerminal").TooltipText.Contains("sem acesso"),
            "contexto distingue origem física de alvo remoto indisponível");
        Conferir(seletores[1].TooltipText.Contains("Alvo local") && _e.Computador == MaquinaId.Pc,
            "seleção remota do Terminal não muda origem nem alvo dos Arquivos");
        Foto("terminal-alvo-remoto");
        _e.Aplicar(new Acao.Roteador(true)); await Quadros();

        navegador.Mostrar(); await Quadros();
        Conferir(endereco.HasFocus() && !entrada.HasFocus(), "abrir navegador transfere o foco do Terminal ao endereço");
        _e.Fechar(); _e.Abrir(); await Quadros();
        Conferir(navegador.Ativa && endereco.HasFocus() && terminal.Visible,
            "reabrir desktop retoma janela ativa sem enviar digitação ao Terminal visível");
        await TeclaDesktop(Key.Tab);
        Conferir(navegador.IsAncestorOf(GetViewport().GuiGetFocusOwner()) && !endereco.HasFocus(),
            "Tab percorre controles somente da janela ativa");
        await TeclaDesktop(Key.L, ctrl: true);
        Conferir(endereco.HasFocus(), "Ctrl+L retorna ao campo de endereço");
        endereco.Text = "http://colegio.sistemas";
        await TeclaDesktop(Key.Tab);
        Conferir(GetViewport().GuiGetFocusOwner() is Button { Text: "Ir" }, "botão Ir acessível pelo teclado");
        await TeclaDesktop(Key.Enter);
        Conferir(Computadores.Estado(_e.Mundo, MaquinaId.Pc).Navegacao.Last() == "http://colegio.sistemas",
            "Enter no botão Ir navega sem usar o mouse");
        await TeclaDesktop(Key.Tab, ctrl: true);
        Conferir(terminal.Ativa && entrada.HasFocus(), "Ctrl+Tab alterna janela e restaura foco de entrada");
        await TeclaDesktop(Key.F9, alt: true);
        Conferir(!terminal.Visible && navegador.Ativa && navegador.IsAncestorOf(GetViewport().GuiGetFocusOwner()),
            "minimizar transfere foco para a próxima janela visível");

        Chamar("AlternarEstadoDesktop"); await Quadros();
        await TeclaDesktop(Key.Escape);
        Conferir(_e.Aberta && !Campo<PanelContainer>("_painelEstado").Visible, "Esc fecha detalhes de rede antes de levantar da estação");

        navegador.AlternarMaximizada(); await Quadros();
        foreach (var site in WebSimulada.Sites)
        {
            Chamar("NavegarWeb", "http://" + site.Host); await Quadros(10);
            Conferir(Campo<HBoxContainer>("_assinaturaInstitucionalWeb").Visible
                && Campo<TextureRect>("_simboloInstitucionalWeb").Texture is not null,
                "portal apresenta assinatura e símbolo próprios: " + site.Nome);
            Foto("portal-" + site.Id.ToString().ToLowerInvariant());
        }
        navegador.AlternarMaximizada(); await Quadros();
        Chamar("NavegarWeb", "http://colegio.sistemas"); await Quadros();

        Chamar("NavegarWeb", "http://colegio.sistemas/extensao"); await Quadros();
        Campo<Button>("_acaoWeb").GrabFocus();
        await TeclaDesktop(Key.Enter);
        Conferir(Campo<LineEdit>("_enderecoWeb").Text.EndsWith("/extensao/revisao")
            && _e.Mundo.Web.Servicos[InstituicaoWeb.Colegio].Inscricoes.Count == 0,
            "Enter em Preparar inscrição abre revisão sem enviar");
        Conferir(Campo<Label>("_subtituloWeb").HasFocus(), "revisão começa no cabeçalho sem foco no botão Confirmar");
        Foto("extensao-revisao");
        Campo<Button>("_acaoWeb").GrabFocus(); await Quadros();
        Foto("extensao-confirmacao");
        Descendentes<Button>(Campo<HFlowContainer>("_rotasWeb")).Single(b => b.Text == "Voltar ao edital").GrabFocus();
        await TeclaDesktop(Key.Enter);
        Conferir(Campo<LineEdit>("_enderecoWeb").Text.EndsWith("/extensao")
            && _e.Mundo.Web.Servicos[InstituicaoWeb.Colegio].Inscricoes.Count == 0,
            "Voltar ao edital pelo teclado preserva candidatura não enviada");

        Campo<Button>("_acaoWeb").GrabFocus(); await TeclaDesktop(Key.Enter);
        Campo<Button>("_acaoWeb").GrabFocus(); await TeclaDesktop(Key.Enter);
        var inscricao = _e.Mundo.Web.Servicos[InstituicaoWeb.Colegio].Inscricoes.Values.Single();
        Conferir(Campo<Label>("_statusWeb").Text.Contains(inscricao.Protocolo)
            && Descendentes<Label>(Campo<GridContainer>("_secoesWeb")).Any(l => l.Text.Contains(inscricao.Protocolo)),
            "confirmar pelo teclado exibe o protocolo no estado e no comprovante");
        var textoProtocolo = Descendentes<Label>(Campo<GridContainer>("_secoesWeb")).Single(l => l.Text.Contains(inscricao.Protocolo));
        textoProtocolo.FocusMode = Control.FocusModeEnum.All;
        textoProtocolo.GrabFocus(); await Quadros();
        Foto("extensao-comprovante");

        Chamar("MostrarCorreio");
        Campo<TabBar>("_abasCorreio").CurrentTab = 0;
        Definir("_emailSelecionado", CorreioInstitucional.IdConfirmacaoExtensao);
        Chamar("AtualizarCorreioDesktop", true); await Quadros();
        var consultar = Descendentes<Button>(Campo<VBoxContainer>("_detalheCorreio")).Single(b => b.Text == "Consultar comprovante");
        consultar.GrabFocus(); await Quadros();
        Foto("correio-extensao-confirmacao");
        await TeclaDesktop(Key.Enter);
        Conferir(navegador.Ativa && endereco.Text == CorreioInstitucional.UrlExtensao
            && Partida.Atual.Dia.Rotina.Caixa.Single(x => x.Id == CorreioInstitucional.IdConfirmacaoExtensao).Lida,
            "link do correio abre o comprovante pelo teclado e compartilha a leitura");

        var prefs = PreferenciasDesktop.Atual;
        prefs.Alterar(texto: 19); await Quadros();
        foreach (var j in janelas) j.Visible = false;
        navegador.Mostrar(); navegador.Encaixar(false); await Quadros(8);
        var rotas = Campo<HFlowContainer>("_rotasWeb");
        Conferir(rotas.GetChildCount() >= 4 && rotas.GetChildren().OfType<Button>().All(b => b.GetRect().End.X <= rotas.Size.X + 1),
            "rotas do navegador quebram em linhas na meia janela com texto grande");
        Foto("navegador-texto-grande");
        var rolagemPagina = (ScrollContainer)Campo<PanelContainer>("_cabecalhoWeb").GetParent().GetParent();
        rolagemPagina.ScrollVertical = (int)rolagemPagina.GetVScrollBar().MaxValue; await Quadros();
        Conferir(rolagemPagina.ScrollVertical > 0 && Campo<GridContainer>("_secoesWeb").GetGlobalRect().Intersects(rolagemPagina.GetGlobalRect()),
            "rolagem alcança o conteúdo da página abaixo do cabeçalho com texto grande");
        Foto("navegador-conteudo-texto-grande");
        arquivos.Mostrar(); arquivos.Encaixar(true); await Quadros(8);
        Conferir(navegador.GetRect().End.X <= arquivos.Position.X + 1, "Navegador e Arquivos cabem lado a lado com texto grande");
        Definir("_caminho", "/etc/hosts"); Chamar("MostrarArquivo");
        Campo<TextEdit>("_editor").GrabFocus();
        await TeclaDesktop(Key.F6);
        Conferir(Campo<PanelContainer>("_painelSuperiorDesktop").IsAncestorOf(GetViewport().GuiGetFocusOwner()),
            "F6 sai do editor e alcança o painel superior pelo teclado");
        for (var i = 0; i < 10 && !Campo<Button>("_botaoRede").HasFocus(); i++) await TeclaDesktop(Key.Tab);
        await TeclaDesktop(Key.Enter);
        Conferir(Campo<Button>("_botaoConta").HasFocus(), "conta da estação acessível pelo teclado sem fechar a janela");
        await TeclaDesktop(Key.Escape);
        await TeclaDesktop(Key.F6);
        await TeclaDesktop(Key.F6);
        Conferir(Campo<HBoxContainer>("_dash").IsAncestorOf(GetViewport().GuiGetFocusOwner()), "F6 alcança os aplicativos no dash");
        await TeclaDesktop(Key.F6);
        Conferir(Campo<TextEdit>("_editor").HasFocus(), "F6 retoma o editor após percorrer as regiões do desktop");
        Foto("arquivos-texto-grande");
        var evidencia = _e.Mundo.UltimaEvidencia;
        Chamar("AbrirConfiguracoes", "Sobre");
        var configuracoes = Campo<Janela>("_janConfiguracoes");
        configuracoes.RestaurarModo(ModoJanela.Livre);
        configuracoes.Size = new Vector2(440, 260);
        configuracoes.AjustarNaArea(); await Quadros(8);
        Conferir(Campo<BoxContainer>("_layoutConfiguracoes").Vertical && !Campo<VBoxContainer>("_marcaConfiguracoes").Visible,
            "Configurações coloca categorias no topo ao estreitar a janela");
        var pagina = Campo<VBoxContainer>("_paginaConfiguracoes");
        var sobre = Descendentes<Label>(pagina).Last();
        var scroll = (ScrollContainer)pagina.GetParent();
        scroll.EnsureControlVisible(sobre); await Quadros();
        Conferir(scroll.ScrollVertical > 0 && configuracoes.Size.X <= Campo<Control>("_area").Size.X,
            "conteúdo de Configurações permanece alcançável por rolagem em janela pequena");
        Conferir(_e.Mundo.UltimaEvidencia == evidencia, "foco, janelas e aparência não produzem evidência técnica");
        Foto("configuracoes-janela-pequena");
        await TeclaDesktop(Key.W, ctrl: true);
        Conferir(!configuracoes.Visible && arquivos.Ativa, "Ctrl+W fecha a janela simulada e retoma a anterior");
        _e.Aplicar(new Acao.Roteador(false));
        prefs.Alterar(texto: 15); await Quadros();
    }
}
