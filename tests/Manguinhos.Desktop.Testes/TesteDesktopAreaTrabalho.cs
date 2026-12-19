using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Manguinhos.Jogo;
using Manguinhos.Motor;

public partial class TesteDesktop
{
    async Task CliqueMouse(Vector2 ponto, MouseButton botao = MouseButton.Left, bool duplo = false)
    {
        Input.WarpMouse(ponto); await Quadros(1);
        Input.ParseInputEvent(new InputEventMouseButton { Position = ponto, GlobalPosition = ponto, ButtonIndex = botao, Pressed = true, DoubleClick = duplo });
        await Quadros(1);
        Input.ParseInputEvent(new InputEventMouseButton { Position = ponto, GlobalPosition = ponto, ButtonIndex = botao, Pressed = false, DoubleClick = duplo });
        await Quadros();
    }

    static bool SemColisao(IEnumerable<AtalhoDesktop> icones)
    {
        var retangulos = icones.Select(i => i.GetRect()).ToList();
        return retangulos.Select((r, i) => (r, i)).All(p => retangulos.Skip(p.i + 1).All(outro => !p.r.Intersects(outro)));
    }

    async Task VerificarAreaTrabalho()
    {
        foreach (var j in Campo<List<Janela>>("_janelas")) j.Visible = false;
        await Quadros();
        var icones = Campo<Dictionary<string, AtalhoDesktop>>("_iconesAtalhos");
        var ids = Campo<List<string>>("_atalhosDesktop");
        var posicoes = Campo<Dictionary<string, PosicaoAtalho>>("_posicoesAtalhos");
        var area = Campo<Control>("_area");
        var raiz = Campo<Control>("_raiz");
        Conferir(ids.SequenceEqual(new[] { "terminal", "arquivos", "navegador" }) && icones.Count == 3,
            "área de trabalho antiga recebe os três atalhos padrão");
        Conferir(SemColisao(icones.Values) && posicoes.Values.Distinct().Count() == 3,
            "grade inicial evita sobreposição e células duplicadas");
        Conferir(Campo<Control>("_iconesDesktop").ZIndex >= 0
            && icones.Values.All(i => i.IsVisibleInTree() && i.GetGlobalRect().Intersects(area.GetGlobalRect())),
            "atalhos ficam efetivamente visíveis acima do papel de parede e dentro da área útil");
        Foto("desktop-claro-atalhos");

        var navegador = Campo<Janela>("_janNavegador");
        var ponto = icones["navegador"].GetGlobalRect().GetCenter();
        await CliqueMouse(ponto);
        Conferir(!navegador.Visible && icones["navegador"].HasFocus(),
            "clique simples somente seleciona o atalho sem abrir o aplicativo");
        await CliqueMouse(ponto, duplo: true);
        Conferir(navegador.Visible && navegador.Ativa, "duplo clique abre o aplicativo do atalho");
        navegador.Fechar(); await Quadros();
        icones["navegador"].GrabFocus(); await TeclaDesktop(Key.Enter);
        Conferir(navegador.Visible, "Enter abre o atalho selecionado pelo teclado");
        navegador.Fechar(); await Quadros();

        var terminalIcone = icones["terminal"];
        var posicaoOriginal = terminalIcone.Position;
        await ArrastarComMouse(terminalIcone.GetGlobalRect().GetCenter(), new Vector2(3, 2));
        Conferir(terminalIcone.Position.IsEqualApprox(posicaoOriginal), "gesto abaixo de seis pixels não move o atalho");
        await ArrastarComMouse(terminalIcone.GetGlobalRect().GetCenter(), new Vector2(240, 112));
        Conferir(!terminalIcone.Position.IsEqualApprox(posicaoOriginal) && SemColisao(icones.Values)
            && posicoes.Values.Distinct().Count() == icones.Count,
            "arraste encaixa o atalho em célula livre sem sobrepor os demais");

        posicaoOriginal = terminalIcone.Position;
        ponto = terminalIcone.GetGlobalRect().GetCenter();
        Input.WarpMouse(ponto); await Quadros(1);
        Input.ParseInputEvent(new InputEventMouseButton { Position = ponto, GlobalPosition = ponto, ButtonIndex = MouseButton.Left, Pressed = true }); await Quadros(1);
        var destino = ponto + new Vector2(95, 50);
        Input.ParseInputEvent(new InputEventMouseMotion { Position = destino, GlobalPosition = destino, Relative = new Vector2(95, 50), ButtonMask = MouseButtonMask.Left }); await Quadros(1);
        Conferir(terminalIcone.EmInteracao && terminalIcone.Modulate.A < 1 && !terminalIcone.Position.IsEqualApprox(posicaoOriginal),
            "arraste do atalho apresenta retorno visual imediato");
        await TeclaDesktop(Key.Escape);
        Input.ParseInputEvent(new InputEventMouseButton { Position = destino, GlobalPosition = destino, ButtonIndex = MouseButton.Left, Pressed = false }); await Quadros();
        Conferir(_e.Aberta && !terminalIcone.EmInteracao && terminalIcone.Modulate == Colors.White && terminalIcone.Position.IsEqualApprox(posicaoOriginal),
            "Esc cancela arraste, restaura aparência e posição sem levantar da estação");

        posicaoOriginal = terminalIcone.Position;
        ponto = terminalIcone.GetGlobalRect().GetCenter();
        Input.WarpMouse(ponto); await Quadros(1);
        Input.ParseInputEvent(new InputEventMouseButton { Position = ponto, GlobalPosition = ponto, ButtonIndex = MouseButton.Left, Pressed = true }); await Quadros(1);
        destino = ponto + new Vector2(95, 50);
        Input.ParseInputEvent(new InputEventMouseMotion { Position = destino, GlobalPosition = destino, Relative = new Vector2(95, 50), ButtonMask = MouseButtonMask.Left }); await Quadros(1);
        icones["arquivos"].GrabFocus(); await Quadros(1);
        Input.ParseInputEvent(new InputEventMouseButton { Position = destino, GlobalPosition = destino, ButtonIndex = MouseButton.Left, Pressed = false }); await Quadros();
        Conferir(_e.Aberta && !terminalIcone.EmInteracao && terminalIcone.Modulate == Colors.White && terminalIcone.Position.IsEqualApprox(posicaoOriginal),
            "perda de foco cancela arraste e restaura o atalho");

        var menu = Campo<PanelContainer>("_menuContextoDesktop");
        var terminalDoDash = Campo<Janela>("_janTerminal");
        terminalDoDash.Mostrar(); terminalDoDash.Minimizar(); await Quadros();
        var botaoDashTerminal = Descendentes<Button>(Campo<HBoxContainer>("_dash")).Single(b => b.Name == "Dash-terminal");
        await CliqueMouse(botaoDashTerminal.GetGlobalRect().GetCenter(), MouseButton.Right);
        Conferir(menu.Visible && Dentro(GetViewport().GetVisibleRect(), menu.GetGlobalRect())
            && Descendentes<Button>(menu).Any(b => b.Text == "Restaurar" && !b.Disabled)
            && Descendentes<Button>(menu).Any(b => b.Text == "Minimizar" && b.Disabled),
            "menu do dash apresenta ações coerentes com aplicativo minimizado");
        await TeclaDesktop(Key.Enter);
        Conferir(!menu.Visible && terminalDoDash.Visible && terminalDoDash.Ativa,
            "teclado restaura aplicativo minimizado pelo menu do dash");
        terminalDoDash.Fechar(); await Quadros();
        await CliqueMouse(terminalIcone.GetGlobalRect().GetCenter(), MouseButton.Right);
        Conferir(menu.Visible && Descendentes<Button>(menu).Any(b => b.Text == "Remover atalho")
            && Dentro(GetViewport().GetVisibleRect(), menu.GetGlobalRect()),
            "menu do ícone oferece ações pertinentes e permanece na viewport");
        Foto("menu-contexto-icone");
        await TeclaDesktop(Key.Escape);
        Conferir(_e.Aberta && !menu.Visible && terminalIcone.HasFocus(), "Esc fecha somente o menu contextual e devolve foco ao ícone");
        await CliqueMouse(terminalIcone.GetGlobalRect().GetCenter(), MouseButton.Right);
        ponto = area.GetGlobalRect().Position + new Vector2(4, 4);
        await CliqueMouse(ponto);
        Conferir(!menu.Visible, "clique externo fecha o menu contextual");

        ponto = area.GetGlobalRect().End - new Vector2(3, 3);
        await CliqueMouse(ponto, MouseButton.Right);
        Conferir(menu.Visible && Dentro(GetViewport().GetVisibleRect(), menu.GetGlobalRect())
            && Descendentes<Button>(menu).Any(b => b.Text == "Organizar ícones em grade"),
            "menu da área de trabalho é restringido mesmo no canto inferior direito");
        Conferir(Descendentes<Button>(menu).Any(b => b.Disabled && b.TooltipText.Contains("indisponível")),
            "menu diferencia textualmente ação indisponível no contexto");
        await TeclaDesktop(Key.Escape);

        Chamar("AbrirConfiguracoes", "Área de trabalho"); await Quadros();
        var pagina = Campo<VBoxContainer>("_paginaConfiguracoes");
        var adicionarSeletor = Descendentes<OptionButton>(pagina).Single(o => o.Name == "NovoAtalhoDesktop");
        var indiceCorreio = Enumerable.Range(0, adicionarSeletor.ItemCount).First(i => adicionarSeletor.GetItemText(i).StartsWith("Correio"));
        adicionarSeletor.Select(indiceCorreio);
        Descendentes<Button>(pagina).Single(b => b.Text == "Adicionar atalho").EmitSignal(Button.SignalName.Pressed);
        await Quadros();
        Conferir(ids.Contains("correio") && icones.ContainsKey("correio") && SemColisao(icones.Values),
            "Configurações adiciona atalho válido à grade");
        Chamar("AdicionarAtalhoDesktop", "correio");
        Conferir(ids.Count(id => id == "correio") == 1, "atalho duplicado é recusado");
        Chamar("MoverAtalhoDesktop", "terminal", 1); await Quadros();
        Conferir(ids.IndexOf("terminal") == 1 && SemColisao(icones.Values), "reordenação troca a ordem e preserva a grade");
        Chamar("GuardarDesktop");
        var ordemSalva = ids.ToArray();
        var posicoesSalvas = posicoes.ToDictionary(p => p.Key, p => p.Value);
        Chamar("RestaurarDesktop"); await Quadros();
        Conferir(ids.SequenceEqual(ordemSalva) && posicoesSalvas.All(p => posicoes[p.Key] == p.Value),
            "atalhos, ordem e posições sobrevivem à restauração da estação");
        Chamar("AbrirConfiguracoes", "Área de trabalho"); await Quadros();
        pagina = Campo<VBoxContainer>("_paginaConfiguracoes");
        Descendentes<Button>(pagina).First(b => b.Text == "Remover" && b.GetParent().GetChildren().OfType<Label>().Any(l => l.Text.Contains("Correio")))
            .EmitSignal(Button.SignalName.Pressed); await Quadros();
        Conferir(!ids.Contains("correio") && !icones.ContainsKey("correio"), "remover atalho não fecha nem altera o aplicativo");

        var estado = Computadores.Estado(_e.Mundo, MaquinaId.Pc);
        Partida.Atual.Aplicar(new Acao.GuardarEstacao(MaquinaId.Pc, estado with { AtalhosDesktop = ImmutableList<string>.Empty, PosicoesAtalhos = ImmutableSortedDictionary<string, PosicaoAtalho>.Empty }));
        Chamar("RestaurarDesktop"); await Quadros();
        Conferir(ids.Count == 0 && icones.Count == 0, "lista vazia representa ausência explícita de atalhos");
        Chamar("AplicarEscalaDesktop", 150, true);
        Chamar("AbrirConfiguracoes", "Área de trabalho"); await Quadros();
        pagina = Campo<VBoxContainer>("_paginaConfiguracoes");
        Descendentes<Button>(pagina).Single(b => b.Text == "Restaurar padrão").EmitSignal(Button.SignalName.Pressed); await Quadros(5);
        Conferir(ids.SequenceEqual(new[] { "terminal", "arquivos", "navegador" }) && icones.Count == 3
            && Campo<int>("_escalaDesktop") == 100 && raiz.Scale.IsEqualApprox(Vector2.One) && SemColisao(icones.Values),
            "Restaurar padrão recupera atalhos, grade e escala de 100%");
        estado = Computadores.Estado(_e.Mundo, MaquinaId.Pc);
        Partida.Atual.Aplicar(new Acao.GuardarEstacao(MaquinaId.Pc, estado with { AtalhosDesktop = null, PosicoesAtalhos = null }));
        Chamar("RestaurarDesktop"); await Quadros();
        Conferir(ids.SequenceEqual(new[] { "terminal", "arquivos", "navegador" }), "configuração nula de save antigo migra para os atalhos padrão");

        var outro = Computadores.Estado(_e.Mundo, MaquinaId.Pc07Lab);
        Partida.Atual.Aplicar(new Acao.GuardarEstacao(MaquinaId.Pc07Lab, outro with { Escala = 150, AtalhosDesktop = ImmutableList.Create("correio") }));
        Conferir(Computadores.Estado(_e.Mundo, MaquinaId.Pc).Escala == 100 && ids.Count == 3,
            "escala e atalhos de outro computador não contaminam a estação atual");

        foreach (var j in Campo<List<Janela>>("_janelas")) j.Visible = false;
        var terminal = Campo<Janela>("_janTerminal");
        var arquivos = Campo<Janela>("_janArquivos");
        terminal.Mostrar(); arquivos.Mostrar(); terminal.Encaixar(false); arquivos.Encaixar(true); await Quadros();
        var janelaOs = GetWindow();
        var tamanhoOriginal = janelaOs.Size;
        var escalaOriginal = janelaOs.ContentScaleSize;
        var fatorJogo = janelaOs.ContentScaleFactor;
        var prefs = PreferenciasDesktop.Atual;
        var resolucoes = new[] { new Vector2I(1024, 600), new Vector2I(1280, 720), new Vector2I(1366, 768), new Vector2I(1600, 900), new Vector2I(1920, 1080) };
        foreach (var resolucao in resolucoes)
        {
            janelaOs.ContentScaleSize = resolucao; janelaOs.Size = resolucao;
            for (var i = 0; i < 40 && !GetViewport().GetVisibleRect().Size.IsEqualApprox(resolucao); i++) await Quadros(1);
            var escala = resolucao.X == 1024 ? 150 : resolucao.X == 1920 ? 80 : 125;
            Chamar("AplicarEscalaDesktop", escala, true);
            prefs.Alterar(texto: resolucao.X == 1366 ? 19 : 15, escuro: resolucao.X % 3 == 0); await Quadros(5);
            Conferir(Mathf.IsEqualApprox(raiz.Scale.X, escala / 100f) && janelaOs.ContentScaleFactor == fatorJogo,
                $"escala independente do jogo em {resolucao.X}x{resolucao.Y}");
            Conferir(terminal.GetRect().End.X <= area.Size.X + 1 && arquivos.GetRect().End.X <= area.Size.X + 1
                && terminal.GetRect().End.Y <= area.Size.Y + 1 && arquivos.GetRect().End.Y <= area.Size.Y + 1,
                $"janelas abertas permanecem na área lógica em {resolucao.X}x{resolucao.Y}");
            Conferir(SemColisao(icones.Values) && posicoes.Values.Distinct().Count() == icones.Count,
                $"ícones são reacomodados sem colisão em {resolucao.X}x{resolucao.Y}");
            if (resolucao.X == 1024)
            {
                var rolagem = (ScrollContainer)Campo<Control>("_envolventeDesktop").GetParent();
                Conferir(rolagem.GetHScrollBar().MaxValue > rolagem.GetHScrollBar().Page || rolagem.GetVScrollBar().MaxValue > rolagem.GetVScrollBar().Page,
                    "escala aumentada em 1024x600 oferece rolagem em vez de cortar controles");
                terminal.RestaurarModo(ModoJanela.Livre);
                terminal.Position = new Vector2(40, 20); terminal.Size = new Vector2(400, 240); terminal.AjustarNaArea(); await Quadros();
                var posicaoAntes = terminal.Position;
                await ArrastarComMouse(terminal.GetGlobalRect().Position + new Vector2(120, 23) * raiz.Scale.X, new Vector2(18, 9));
                Conferir(terminal.Position.IsEqualApprox(posicaoAntes + new Vector2(12, 6)),
                    $"arraste converte 18x9 pixels globais em 12x6 lógicos com escala de 150% (posição={terminal.Position})");
                var tamanhoAntesEscala = terminal.Size;
                await ArrastarComMouse(terminal.GetGlobalRect().End - new Vector2(3, 3) * raiz.Scale.X, new Vector2(30, 15));
                Conferir(terminal.Size.IsEqualApprox(tamanhoAntesEscala + new Vector2(20, 10)),
                    "redimensionamento converte 30x15 pixels globais em 20x10 lógicos com escala de 150%");
                terminal.Encaixar(false); arquivos.Encaixar(true); await Quadros();
                var fechar = Descendentes<Button>(terminal).Single(b => b.Name == "BotaoFechar");
                rolagem.EnsureControlVisible(fechar); await Quadros();
                Conferir(GetViewport().GetVisibleRect().Intersects(fechar.GetGlobalRect()), "rolagem alcança controle da janela com escala aumentada");
                Foto("desktop-1024x600-escala150");
            }
            if (resolucao.X == 1920) Foto("desktop-1920x1080-escala80");
        }
        janelaOs.Size = tamanhoOriginal; janelaOs.ContentScaleSize = escalaOriginal;
        for (var i = 0; i < 40 && !GetViewport().GetVisibleRect().Size.IsEqualApprox(escalaOriginal); i++) await Quadros(1);
        Chamar("AplicarEscalaDesktop", 100, true); prefs.Alterar(texto: 15, escuro: false); await Quadros(5);
        Conferir(raiz.Scale.IsEqualApprox(Vector2.One) && terminal.GetRect().End.X <= area.Size.X + 1 && arquivos.GetRect().End.X <= area.Size.X + 1,
            "retorno a 100% e à resolução original preserva as janelas");
        Chamar("RestaurarAtalhosPadrao");
        var rolagemFinal = (ScrollContainer)Campo<Control>("_envolventeDesktop").GetParent();
        rolagemFinal.ScrollHorizontal = rolagemFinal.ScrollVertical = 0;
        foreach (var j in Campo<List<Janela>>("_janelas")) j.Visible = false;
        _e.Fechar(); _e.Abrir(); await Quadros(5);
    }
}
