using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Manguinhos.Jogo;
using Manguinhos.Motor;

public partial class TesteDesktop
{
    static bool Dentro(Rect2 externo, Rect2 interno) =>
        interno.Position.X >= externo.Position.X - 0.5f && interno.Position.Y >= externo.Position.Y - 0.5f
        && interno.End.X <= externo.End.X + 0.5f && interno.End.Y <= externo.End.Y + 0.5f;

    async Task ArrastarComMouse(Vector2 inicio, Vector2 delta)
    {
        Input.WarpMouse(inicio); await Quadros();
        Input.ParseInputEvent(new InputEventMouseButton { Position = inicio, GlobalPosition = inicio, ButtonIndex = MouseButton.Left, Pressed = true }); await Quadros(1);
        var destino = inicio + delta;
        Input.ParseInputEvent(new InputEventMouseMotion { Position = destino, GlobalPosition = destino, Relative = delta, ButtonMask = MouseButtonMask.Left }); await Quadros(1);
        Input.ParseInputEvent(new InputEventMouseButton { Position = destino, GlobalPosition = destino, ButtonIndex = MouseButton.Left, Pressed = false }); await Quadros();
    }

    async Task PrepararJanelaLivre(Janela j, Vector2 posicao, Vector2 tamanho)
    {
        j.RestaurarModo(ModoJanela.Livre);
        j.Position = posicao;
        j.Size = tamanho;
        j.Mostrar();
        await Quadros();
        j.Position = posicao;
        j.Size = tamanho;
        j.AjustarNaArea();
        await Quadros();
    }

    void ConferirControlesJanela(Janela j)
    {
        var mini = Descendentes<Button>(j).Single(b => b.Name.ToString() == "BotaoMinimizar");
        var max = Descendentes<Button>(j).Single(b => b.Name.ToString() == "BotaoMaximizar");
        var fechar = Descendentes<Button>(j).Single(b => b.Name.ToString() == "BotaoFechar");
        Conferir(mini.GetIndex() < max.GetIndex() && max.GetIndex() < fechar.GetIndex()
            && mini.ThemeTypeVariation == "BotaoFechar" && max.ThemeTypeVariation == "BotaoFechar" && fechar.ThemeTypeVariation == "BotaoFechar"
            && mini.TooltipText.Contains("Alt+F9") && max.TooltipText.Contains("Alt+F10") && fechar.TooltipText.Contains("Ctrl+W"),
            j.Titulo + ": controles padronizados na barra de título");
        var rect = j.GetGlobalRect();
        foreach (var b in new[] { mini, max, fechar })
            Conferir(Dentro(rect, b.GetGlobalRect()), j.Titulo + ": " + b.Name + " dentro dos limites da janela");
    }

    async Task ClicarBarra(Vector2 ponto, bool duplo = false)
    {
        Input.WarpMouse(ponto);
        await Quadros();
        foreach (bool pressionado in new[] { true, false })
        {
            Input.ParseInputEvent(new InputEventMouseButton
            {
                Position = ponto, GlobalPosition = ponto, ButtonIndex = MouseButton.Left,
                Pressed = pressionado, DoubleClick = duplo && pressionado,
            });
            await Quadros();
        }
    }

    async Task VerificarGestosBarra(Janela j, Button maximizar)
    {
        var alcas = Descendentes<Control>(j).Single(c => c.Name == "Alcas");
        foreach (var modo in new[] { ModoJanela.Livre, ModoJanela.Maximizada, ModoJanela.Esquerda, ModoJanela.Direita })
        {
            await PrepararJanelaLivre(j, new Vector2(200, 40), new Vector2(500, 310));
            j.RestaurarModo(modo);
            await Quadros();
            var antes = j.GetGlobalRect();
            var ponto = antes.Position + new Vector2(78, 20);
            var livre = j.RetanguloLivre;
            await ClicarBarra(ponto);
            Conferir(j.Modo == modo && j.GetGlobalRect() == antes && !Campo<PanelContainer>("_previaEncaixe").Visible,
                modo + " mantém geometria e modo com clique simples");
            await ArrastarComMouse(ponto, new Vector2(3, 4));
            Conferir(j.Modo == modo && j.GetGlobalRect() == antes, modo + " ignora movimento de cinco pixels");
            Conferir(alcas.IsVisibleInTree() == (modo == ModoJanela.Livre)
                && maximizar.TooltipText.StartsWith(modo == ModoJanela.Maximizada ? "Restaurar" : "Maximizar"),
                modo + " apresenta alças e dica coerentes com a ação disponível");
            await ClicarBarra(ponto);
            await ClicarBarra(ponto, duplo: true);
            Conferir(j.Modo == (modo == ModoJanela.Maximizada ? ModoJanela.Livre : ModoJanela.Maximizada)
                && j.RetanguloLivre == livre, modo + " alterna uma única vez com duplo clique");
            await PrepararJanelaLivre(j, livre.Position, livre.Size);
            j.RestaurarModo(modo);
            await Quadros();
            var movimento = new Vector2(modo == ModoJanela.Direita ? -40 : 40, 60);
            await ArrastarComMouse(ponto, movimento);
            var relativo = ponto + movimento - j.GetGlobalRect().Position;
            Conferir(j.Modo == ModoJanela.Livre && j.Size.IsEqualApprox(livre.Size)
                && Mathf.Abs(relativo.X - 78 * j.Size.X / antes.Size.X) <= 1 && Mathf.Abs(relativo.Y - 20) <= 1,
                modo + " mantém o cursor no ponto proporcional da barra durante o arraste");
        }
    }

    async Task VerificarJanelas()
    {
        var janelas = Campo<List<Janela>>("_janelas");
        var area = Campo<Control>("_area");
        var previa = Campo<PanelContainer>("_previaEncaixe");
        var terminal = Campo<Janela>("_janTerminal");
        var arquivos = Campo<Janela>("_janArquivos");
        var navegador = Campo<Janela>("_janNavegador");
        foreach (var j in janelas) j.Visible = false;
        await Quadros();

        foreach (var j in janelas)
        {
            j.Visible = true;
            j.AjustarNaArea();
            await Quadros();
            ConferirControlesJanela(j);
            j.Visible = false;
        }
        await Quadros();
        await PrepararJanelaLivre(terminal, new Vector2(60, 30), new Vector2(620, 340));
        var mini = Descendentes<Button>(terminal).Single(b => b.Name.ToString() == "BotaoMinimizar");
        var max = Descendentes<Button>(terminal).Single(b => b.Name.ToString() == "BotaoMaximizar");
        var fechar = Descendentes<Button>(terminal).Single(b => b.Name.ToString() == "BotaoFechar");
        var livre = new Rect2(terminal.Position, terminal.Size);
        mini.EmitSignal(Button.SignalName.Pressed); await Quadros();
        Conferir(terminal.Minimizada && !terminal.Visible, "botão minimizar oculta a janela");
        var dashTerminal = Descendentes<Button>(Campo<HBoxContainer>("_dash")).Single(b => b.Name == "Dash-terminal");
        dashTerminal.EmitSignal(Button.SignalName.Pressed); await Quadros();
        Conferir(terminal.Visible && terminal.Ativa, "ícone do dash restaura a janela minimizada");
        max.EmitSignal(Button.SignalName.Pressed); await Quadros();
        Conferir(terminal.Modo == ModoJanela.Maximizada && terminal.Size.IsEqualApprox(area.Size) && max.Text == "▣",
            "botão maximizar ocupa a área útil");
        max.EmitSignal(Button.SignalName.Pressed); await Quadros();
        Conferir(terminal.Modo == ModoJanela.Livre && terminal.Position.IsEqualApprox(livre.Position) && terminal.Size.IsEqualApprox(livre.Size),
            "botão restaurar devolve posição e dimensões livres");

        var pontoInicial = terminal.GetGlobalRect().Position + new Vector2(78, 20);
        await ArrastarComMouse(pontoInicial, new Vector2(6, 0));
        Conferir(terminal.Position.IsEqualApprox(livre.Position + new Vector2(6, 0)),
            "seis pixels iniciam o arraste sem perder o deslocamento inicial");
        await ArrastarComMouse(pontoInicial + new Vector2(6, 0), new Vector2(0, area.Size.Y - 100));
        Conferir(Mathf.Abs(terminal.GetRect().End.Y - area.Size.Y) <= 1,
            "arraste longo respeita o limite inferior da área útil");
        await VerificarGestosBarra(terminal, max);
        await PrepararJanelaLivre(terminal, livre.Position, livre.Size);
        var r = terminal.GetGlobalRect();
        var posLocal = terminal.Position;
        var tamLocal = terminal.Size;
        var bordaDireita = r.End.X;
        await ArrastarComMouse(new Vector2(r.Position.X + 2, r.Position.Y + r.Size.Y / 2), new Vector2(-40, 0));
        Conferir(terminal.Position.X < posLocal.X - 30 && terminal.Size.X > tamLocal.X + 30
            && Mathf.Abs(terminal.GetGlobalRect().End.X - bordaDireita) <= 2,
            "redimensionar pela borda esquerda preserva a borda oposta");
        r = terminal.GetGlobalRect(); posLocal = terminal.Position; tamLocal = terminal.Size;
        await ArrastarComMouse(new Vector2(r.End.X - 2, r.Position.Y + r.Size.Y / 2), new Vector2(30, 0));
        Conferir(terminal.Size.X > tamLocal.X + 20 && Mathf.IsEqualApprox(terminal.Position.X, posLocal.X),
            "redimensionar pela borda direita altera só a largura");
        r = terminal.GetGlobalRect(); posLocal = terminal.Position; tamLocal = terminal.Size;
        await ArrastarComMouse(new Vector2(r.Position.X + r.Size.X / 2, r.Position.Y + 2), new Vector2(0, -30));
        Conferir(terminal.Position.Y < posLocal.Y - 20 && terminal.Size.Y > tamLocal.Y + 20,
            "redimensionar pela borda superior preserva a borda inferior");
        r = terminal.GetGlobalRect(); posLocal = terminal.Position; tamLocal = terminal.Size;
        await ArrastarComMouse(new Vector2(r.Position.X + r.Size.X / 2, r.End.Y - 2), new Vector2(0, 30));
        Conferir(terminal.Size.Y > tamLocal.Y + 20 && Mathf.IsEqualApprox(terminal.Position.Y, posLocal.Y),
            "redimensionar pela borda inferior altera só a altura");
        terminal.Position = new Vector2(160, 120);
        terminal.Size = new Vector2(420, 240);
        terminal.AjustarNaArea(); await Quadros();
        r = terminal.GetGlobalRect(); posLocal = terminal.Position; tamLocal = terminal.Size;
        await ArrastarComMouse(r.Position + new Vector2(2, 2), new Vector2(-20, -15));
        Conferir(terminal.Position.X < posLocal.X - 10 && terminal.Position.Y < posLocal.Y - 10
            && terminal.Size.X > tamLocal.X + 10 && terminal.Size.Y > tamLocal.Y + 10,
            "redimensionar pelo canto superior esquerdo altera as duas dimensões");

        await PrepararJanelaLivre(terminal, new Vector2(180, 120), new Vector2(520, 320));
        var areaRect = area.GetGlobalRect();
        var inicioBarra = terminal.GetGlobalRect().Position + new Vector2(78, 20);
        var alvo = new Vector2(areaRect.Position.X + 1, areaRect.Position.Y + 140);
        Input.WarpMouse(inicioBarra); await Quadros();
        Input.ParseInputEvent(new InputEventMouseButton { Position = inicioBarra, GlobalPosition = inicioBarra, ButtonIndex = MouseButton.Left, Pressed = true }); await Quadros(1);
        var meio = inicioBarra + (alvo - inicioBarra) / 2;
        Input.ParseInputEvent(new InputEventMouseMotion { Position = meio, GlobalPosition = meio, Relative = meio - inicioBarra, ButtonMask = MouseButtonMask.Left }); await Quadros(1);
        Conferir(!previa.Visible, "prévia de encaixe fica oculta longe das bordas");
        Input.ParseInputEvent(new InputEventMouseMotion { Position = alvo, GlobalPosition = alvo, Relative = alvo - meio, ButtonMask = MouseButtonMask.Left }); await Quadros(1);
        Conferir(previa.Visible && Mathf.Abs(previa.Size.X - (area.Size.X - 8) / 2) <= 1 && Mathf.Abs(previa.Position.Y) <= 1,
            "prévia mostra a metade esquerda durante o arraste");
        Input.ParseInputEvent(new InputEventMouseButton { Position = alvo, GlobalPosition = alvo, ButtonIndex = MouseButton.Left, Pressed = false }); await Quadros();
        Conferir(!previa.Visible && terminal.Modo == ModoJanela.Esquerda && Mathf.Abs(terminal.Size.X - (area.Size.X - 8) / 2) <= 1,
            "soltar na lateral esquerda encaixa a janela");

        await PrepararJanelaLivre(terminal, new Vector2(140, 110), new Vector2(500, 310));
        inicioBarra = terminal.GetGlobalRect().Position + new Vector2(100, 23);
        alvo = new Vector2(areaRect.Position.X + areaRect.Size.X - 1, areaRect.Position.Y + 140);
        await ArrastarComMouse(inicioBarra, alvo - inicioBarra);
        Conferir(terminal.Modo == ModoJanela.Direita && Mathf.Abs(terminal.GetGlobalRect().End.X - areaRect.End.X) <= 1,
            "soltar na lateral direita encaixa à direita");
        await PrepararJanelaLivre(terminal, new Vector2(200, 140), new Vector2(500, 310));
        inicioBarra = terminal.GetGlobalRect().Position + new Vector2(100, 23);
        alvo = new Vector2(areaRect.Position.X + 300, areaRect.Position.Y + 2);
        Input.WarpMouse(inicioBarra); await Quadros();
        Input.ParseInputEvent(new InputEventMouseButton { Position = inicioBarra, GlobalPosition = inicioBarra, ButtonIndex = MouseButton.Left, Pressed = true }); await Quadros(1);
        Input.ParseInputEvent(new InputEventMouseMotion { Position = alvo, GlobalPosition = alvo, Relative = alvo - inicioBarra, ButtonMask = MouseButtonMask.Left }); await Quadros(1);
        Conferir(previa.Visible && previa.Size.IsEqualApprox(area.Size), "prévia mostra a área inteira no topo");
        Input.ParseInputEvent(new InputEventMouseButton { Position = alvo, GlobalPosition = alvo, ButtonIndex = MouseButton.Left, Pressed = false }); await Quadros();
        Conferir(terminal.Modo == ModoJanela.Maximizada && terminal.Size.IsEqualApprox(area.Size),
            "soltar no topo maximiza a janela");
        var livreAntes = terminal.RetanguloLivre;
        inicioBarra = terminal.GetGlobalRect().Position + new Vector2(78, 20);
        await ArrastarComMouse(inicioBarra, new Vector2(30, 40));
        Conferir(terminal.Modo == ModoJanela.Livre && terminal.Size.IsEqualApprox(livreAntes.Size),
            "arrastar uma janela maximizada devolve o tamanho livre anterior");

        foreach (var j in janelas) j.Visible = false;
        terminal.Mostrar(); arquivos.Mostrar(); await Quadros();
        terminal.Focar(); await Quadros();
        await TeclaDesktop(Key.L, ctrl: true, shift: true);
        Conferir(terminal.Modo == ModoJanela.Esquerda && arquivos.Modo == ModoJanela.Direita
            && terminal.Ativa && terminal.GetRect().End.X <= arquivos.Position.X + 1,
            "Ctrl+Shift+L organiza as duas janelas lado a lado");
        var tamanhoArea = area.Size;
        area.Size = new Vector2(640, 540);
        await TeclaDesktop(Key.L, ctrl: true, shift: true);
        Conferir(terminal.GetRect().End.Y + 8 <= arquivos.Position.Y && arquivos.GetRect().End.Y <= area.Size.Y
            && terminal.Size.X == area.Size.X, "área estreita organiza duas janelas na vertical");
        area.Size = new Vector2(640, 420);
        await PrepararJanelaLivre(terminal, new Vector2(10, 15), new Vector2(380, 250));
        var posAntes = terminal.GetRect();
        var modoOutra = arquivos.Modo;
        await TeclaDesktop(Key.L, ctrl: true, shift: true);
        Conferir(terminal.Modo == ModoJanela.Livre && terminal.GetRect() == posAntes && arquivos.Modo == modoOutra,
            "sem espaço nas duas direções, organizar preserva a disposição atual");
        area.Size = tamanhoArea;
        await TeclaDesktop(Key.L, ctrl: true, shift: true);
        Conferir(terminal.GetRect().End.X + 8 <= arquivos.Position.X, "volta ao encaixe horizontal com espaço suficiente");
        Foto("janelas-lado-a-lado");
        var areaLivreBarra = Mathf.Max(arquivos.Acoes.GetRect().End.X + 24, 152);
        var inicioMenu = arquivos.GetGlobalRect().Position + new Vector2(areaLivreBarra, 20);
        Input.WarpMouse(inicioMenu); await Quadros();
        Input.ParseInputEvent(new InputEventMouseButton { Position = inicioMenu, GlobalPosition = inicioMenu, ButtonIndex = MouseButton.Right, Pressed = true }); await Quadros();
        var menu = Descendentes<PopupMenu>(arquivos).FirstOrDefault(m => m.Name.ToString() == "MenuJanela");
        Conferir(menu is not null && Enumerable.Range(0, menu.ItemCount).Any(i => menu.GetItemText(i) == "Organizar duas janelas lado a lado")
            && Enumerable.Range(0, menu.ItemCount).Any(i => menu.GetItemText(i) == "Encaixar à esquerda"),
            "clique direito na barra abre o menu com encaixe e organização lado a lado");
        if (menu is not null)
        {
            var item = Enumerable.Range(0, menu.ItemCount).Single(i => menu.GetItemText(i) == "Organizar duas janelas lado a lado");
            menu.EmitSignal(PopupMenu.SignalName.IdPressed, menu.GetItemId(item)); await Quadros();
            menu.Hide(); await Quadros();
            Conferir(arquivos.Modo == ModoJanela.Esquerda && terminal.Modo == ModoJanela.Direita && arquivos.Ativa,
                "menu da barra organiza duas janelas lado a lado");
        }

        foreach (var j in janelas) j.Visible = false;
        terminal.Mostrar(); arquivos.Mostrar(); navegador.Mostrar(); await Quadros();
        navegador.Focar(); await Quadros();
        arquivos.Focar(); await Quadros();
        terminal.Focar(); await Quadros();
        await TeclaDesktop(Key.Tab, ctrl: true);
        Conferir(arquivos.Ativa && arquivos.IsAncestorOf(GetViewport().GuiGetFocusOwner()),
            "Ctrl+Tab segue a ordem de uso recente");
        await TeclaDesktop(Key.Tab, ctrl: true);
        Conferir(navegador.Ativa && navegador.IsAncestorOf(GetViewport().GuiGetFocusOwner()),
            "Ctrl+Tab percorre todas as janelas visíveis");
        await TeclaDesktop(Key.Tab, ctrl: true, shift: true);
        Conferir(arquivos.Ativa, "Ctrl+Shift+Tab inverte o sentido da alternância");
        terminal.Focar(); await Quadros();
        await TeclaDesktop(Key.F9, alt: true);
        Conferir(!terminal.Visible && arquivos.Ativa && arquivos.IsAncestorOf(GetViewport().GuiGetFocusOwner()),
            "minimizar devolve o foco à janela usada antes");
        await TeclaDesktop(Key.F4, alt: true);
        Conferir(!arquivos.Visible && navegador.Ativa && navegador.IsAncestorOf(GetViewport().GuiGetFocusOwner()),
            "fechar devolve o foco à próxima janela recente");
        terminal.Mostrar(); await Quadros();
        navegador.Focar(); await Quadros();
        arquivos.Mostrar(); await Quadros();
        terminal.Visible = false; await Quadros();
        Conferir(arquivos.Ativa && arquivos.Visible, "ocultar janela não ativa preserva o foco atual");

        foreach (var j in janelas) j.Visible = false;
        terminal.Mostrar(); arquivos.Mostrar(); await Quadros();
        terminal.Encaixar(false); arquivos.Encaixar(true); await Quadros();
        var janelaOs = GetWindow();
        var tamanhoOriginal = janelaOs.Size;
        var escalaOriginal = janelaOs.ContentScaleSize;
        janelaOs.ContentScaleSize = new Vector2I(1024, 600);
        janelaOs.Size = new Vector2I(1024, 600);
        for (var i = 0; i < 40 && !GetViewport().GetVisibleRect().Size.IsEqualApprox(new Vector2(1024, 600)); i++) await Quadros(1);
        Conferir(GetViewport().GetVisibleRect().Size.IsEqualApprox(new Vector2(1024, 600)), "janela de teste reduzida para 1024x600");
        await Quadros(4);
        var visivel = GetViewport().GetVisibleRect();
        foreach (var j in new[] { terminal, arquivos })
        {
            Conferir(j.GetRect().End.X <= area.Size.X + 1 && j.GetRect().End.Y <= area.Size.Y + 1,
                j.Titulo + " permanece dentro da área em 1024x600");
            var controles = new[] { "BotaoMinimizar", "BotaoMaximizar", "BotaoFechar" }
                .Select(nome => Descendentes<Button>(j).Single(b => b.Name.ToString() == nome));
            foreach (var b in controles)
                Conferir(Dentro(visivel, b.GetGlobalRect()), b.Name + " acessível em 1024x600");
        }
        terminal.AlternarMaximizada(); await Quadros();
        Conferir(terminal.Size.IsEqualApprox(area.Size), "maximizar acompanha a resolução reduzida");
        terminal.AlternarMaximizada(); await Quadros();
        Foto("janelas-1024x600");
        janelaOs.Size = tamanhoOriginal;
        janelaOs.ContentScaleSize = escalaOriginal;
        for (var i = 0; i < 40 && !GetViewport().GetVisibleRect().Size.IsEqualApprox(new Vector2(escalaOriginal.X, escalaOriginal.Y)); i++) await Quadros(1);
        await Quadros(4);
        Conferir(terminal.GetRect().End.X <= area.Size.X + 1 && arquivos.GetRect().End.X <= area.Size.X + 1,
            "encaixe reajusta ao voltar à resolução original");
        foreach (var j in janelas) j.Visible = false;
        previa.Visible = false;
    }
}
