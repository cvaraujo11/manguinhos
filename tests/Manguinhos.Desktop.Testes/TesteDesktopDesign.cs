using System.Linq;
using System.Threading.Tasks;
using Godot;
using Manguinhos.Jogo;
using Manguinhos.Motor;

public partial class TesteDesktop
{
    async Task VerificarDesign()
    {
        var janela = GetWindow();
        var raiz = Campo<Control>("_raiz");
        var rolagem = (ScrollContainer)raiz.GetParent().GetParent();
        var terminal = Campo<Janela>("_janTerminal");
        var arquivos = Campo<Janela>("_janArquivos");
        var painel = Campo<PanelContainer>("_painelSuperiorDesktop");
        var barra = terminal.Acoes.GetParent().GetParent<PanelContainer>();
        var abas = Campo<PanelContainer>("_barraAbasTerminal");
        var sessoes = Campo<MenuButton>("_sessoes");
        var estado = Campo<PanelContainer>("_painelEstado");
        var hud = Campo<PanelContainer>("_faixaObjetivo");
        var lista = CatalogoAplicativos.Todos;
        Conferir(lista.Select(a => a.Icone).Distinct().Count() == lista.Count, "glifos exclusivos por aplicativo");
        Conferir(!raiz.IsAncestorOf(hud) && hud.IsAncestorOf(Campo<Button>("_botaoLevantar"))
            && hud.IsAncestorOf(Campo<Label>("_objetivo")), "objetivo e saída pertencem ao HUD externo");
        Conferir(estado.IsAncestorOf(Campo<Label>("_contextoEstacao")) && estado.IsAncestorOf(Campo<Button>("_botaoConta")),
            "popover reúne identificação da estação e sessão");
        Conferir(!abas.Visible && !sessoes.Visible && barra.IsAncestorOf(Campo<Button>("_botaoNovaAba")),
            "sessão única dispensa faixa de abas");
        Conferir(Campo<HBoxContainer>("_dash").GetChildren().OfType<Control>().Count(c => c.Visible) == 6,
            "seis aplicativos fixados por padrão");
        var icones = Descendentes<AtalhoDesktop>(raiz).ToList();
        Conferir(icones.Count > 0 && icones.All(i => i.Size == new Vector2(88, 88)
            && ((StyleBoxFlat)i.GetThemeStylebox("normal")).BgColor.A == 0), "atalhos transparentes em células de 88px");
        Opcoes.Atual.ReduzirMovimento = true;
        _e.NovaAbaTerminal(MaquinaId.Servidor);
        Campo<LineEdit>("_entrada").Text = "rascunho";
        foreach (var (largura, altura, escala) in new[] { (1024, 600, 150), (1920, 1080, 80), (1920, 1080, 100) })
        {
            janela.ContentScaleSize = janela.Size = new Vector2I(largura, altura);
            for (int i = 0; i < 40 && GetViewport().GetVisibleRect().Size != janela.Size; i++) await Quadros(1);
            Chamar("AplicarEscalaDesktop", escala, true);
            await Quadros(6);
            foreach (var escuro in new[] { false, true })
            {
                var nome = $"fundacao-{largura}x{altura}-{escala}-{(escuro ? "escuro" : "claro")}";
                PreferenciasDesktop.Atual.Alterar(escuro: escuro);
                arquivos.Fechar();
                await PrepararJanelaLivre(terminal, new Vector2(100, 4), new Vector2(760, 390));
                rolagem.ScrollHorizontal = rolagem.ScrollVertical = 0;
                await Quadros(5);
                var tema = PreferenciasDesktop.Atual.Tema;
                var fundo = (StyleBoxFlat)Campo<PanelContainer>("_telaTerminal").GetThemeStylebox("panel");
                Conferir(GetViewport().GetTexture().GetWidth() == largura && GetViewport().GetTexture().GetHeight() == altura
                    && Mathf.IsEqualApprox(raiz.Scale.X, escala / 100f), nome + " resolução física e escala");
                Conferir(painel.Size.Y == 32 && barra.Size.Y == 40 && abas.Visible && abas.Size.Y == 30
                    && barra.Size.Y + abas.Size.Y <= (terminal.Size.Y - 2) / 5,
                    $"{nome} painel {painel.Size.Y}, cabeçalho {barra.Size.Y}, abas {abas.Size.Y}, janela {terminal.Size.Y}");
                Conferir(Descendentes<Button>(barra).Where(b => b.Name.ToString().StartsWith("Botao") && b.Visible)
                    .All(b => b.Size == new Vector2(26, 26)), nome + " controles circulares de 26px");
                Conferir(fundo.BgColor == tema.CoresTerminal.Fundo && fundo.BgColor.V < .15f
                    && Campo<LineEdit>("_entrada").Text == "rascunho", nome + " terminal escuro e rascunho preservado");
                var alvo = Campo<OptionButton>("_seletorMaquinaTerminal");
                Conferir(alvo.Text.StartsWith("Remoto") && alvo.TooltipText.Contains(Homelab.DaMaquina(MaquinaId.Servidor).Ip)
                    && barra.IsAncestorOf(alvo), nome + " pílula mantém a identificação remota");
                Foto(nome);
                await PrepararJanelaLivre(terminal, new Vector2(0, 0), new Vector2(398, 236));
                Conferir(sessoes.Visible && !abas.Visible && barra.Size.Y <= (terminal.Size.Y - 2) / 5,
                    $"{nome} compacto {barra.Size.Y}/{terminal.Size.Y} com seletor");
                sessoes.GetPopup().EmitSignal(PopupMenu.SignalName.IdPressed, 0L);
                await Quadros();
                Conferir(Campo<MaquinaId>("_maquina") == MaquinaId.Pc, nome + " seletor compacto retoma sessão local");
                Partida.Atual.Dia.Registrar(TipoAviso.Tecnico, "Confira a conexão da estação.");
                await Quadros(5);
                var avisos = Campo<VBoxContainer>("_avisosEstacao");
                var margemDireita = largura - (rolagem.GetVScrollBar().Visible ? rolagem.GetVScrollBar().Size.X : 0) - 12 * raiz.Scale.X;
                Conferir(avisos.GetChildCount() > 0 && Mathf.Abs(avisos.GetGlobalRect().End.X - margemDireita) < 1 && avisos.GetGlobalRect().Position.Y >= painel.GetGlobalRect().End.Y && Dentro(GetViewport().GetVisibleRect(), avisos.GetGlobalRect()),
                    $"{nome} avisos à direita abaixo do painel {avisos.GetGlobalRect()}");
                var cartao = avisos.GetChild<PanelContainer>(0);
                var estilo = (StyleBoxFlat)cartao.GetThemeStylebox("panel");
                Conferir(estilo.BorderWidthLeft == 3 && estilo.BorderColor == tema.Erro && estilo.BgColor == tema.FundoVista,
                    nome + " alerta com faixa semântica e superfície do tema");
                Foto(nome + "-compacto");
                Chamar("AlternarEstadoDesktop");
                await Quadros(5);
                Conferir(estado.Visible && Mathf.Abs(estado.GetGlobalRect().End.X - margemDireita) < 1 && Dentro(GetViewport().GetVisibleRect(), estado.GetGlobalRect())
                    && !painel.GetGlobalRect().Intersects(estado.GetGlobalRect()), nome + " popover acessível");
                Foto(nome + "-sistema");
                await TeclaDesktop(Key.Escape);
                sessoes.GetPopup().EmitSignal(PopupMenu.SignalName.IdPressed, 1L);
                arquivos.Mostrar();
                arquivos.Encaixar(true);
                terminal.Encaixar(false);
                terminal.Focar();
                await Quadros(5);
                Conferir(((StyleBoxFlat)terminal.GetThemeStylebox("panel")).ShadowSize == 18
                    && ((StyleBoxFlat)arquivos.GetThemeStylebox("panel")).ShadowSize == 6, nome + " elevação ativa e inativa");
                var documento = Descendentes<HBoxContainer>(arquivos).Single(c => c.Name == "Documento");
                var alturaFixa = 40 + (documento.Visible ? documento.Size.Y : 0);
                Conferir(alturaFixa <= 76 && alturaFixa <= (arquivos.Size.Y - 2) / 5
                    && arquivos.Acoes.IsAncestorOf(Campo<Button>("_salvar")),
                    $"{nome} Arquivos com {alturaFixa}px fixos em {arquivos.Size.Y}px");
                Foto(nome + "-encaixe");
                rolagem.ScrollHorizontal = rolagem.ScrollVertical = 500;
                await Quadros();
                Chamar("AbrirMenuContextoTerminal", new Vector2(largura - 4, altura - 4));
                await Quadros(5);
                var menu = Campo<PanelContainer>("_menuContextoDesktop");
                Conferir(Dentro(rolagem.GetGlobalRect(), menu.GetGlobalRect()) && !menu.GetGlobalRect().Intersects(painel.GetGlobalRect()),
                    nome + " menu contextual após rolagem");
                Foto(nome + "-menu");
                await TeclaDesktop(Key.Escape);
                terminal.Minimizar();
                arquivos.Fechar();
                rolagem.ScrollHorizontal = rolagem.ScrollVertical = 0;
                Chamar("AbrirMenuAplicativos");
                await Quadros(5);
                var pesquisa = Campo<PanelContainer>("_menuAplicativos");
                Conferir(Dentro(rolagem.GetGlobalRect(), pesquisa.GetGlobalRect()) && Campo<LineEdit>("_buscaAplicativos").HasFocus(),
                    $"{nome} busca visível e focada (menu={pesquisa.GetGlobalRect()}, monitor={rolagem.GetGlobalRect()}, foco={GetViewport().GuiGetFocusOwner()?.Name})");
                Foto(nome + "-busca");
                await TeclaDesktop(Key.Escape);
                if (escala == 150)
                {
                    await PrepararJanelaLivre(terminal, new Vector2(580, 100), new Vector2(340, 236));
                    var entrada = Campo<LineEdit>("_entrada");
                    entrada.ReleaseFocus();
                    rolagem.ScrollHorizontal = rolagem.ScrollVertical = 0;
                    await Quadros();
                    Conferir(!rolagem.GetGlobalRect().Intersects(entrada.GetGlobalRect()),
                        $"{nome} entrada começa fora da área visível {entrada.GetGlobalRect()}");
                    entrada.GrabFocus();
                    await Quadros();
                    Conferir(entrada.HasFocus() && Dentro(rolagem.GetGlobalRect(), entrada.GetGlobalRect()),
                        nome + " foco revela a entrada através das rolagens da janela e do monitor");
                }
            }
        }
    }
}
