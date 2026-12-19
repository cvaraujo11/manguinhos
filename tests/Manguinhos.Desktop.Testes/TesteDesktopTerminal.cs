using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Manguinhos.Jogo;
using Manguinhos.Motor;

public partial class TesteDesktop
{
    async Task TeclaTexto(string texto)
    {
        foreach (var ch in texto)
        {
            var e = new InputEventKey
            {
                Pressed = true,
                Echo = false,
                Keycode = Key.None,
                Unicode = ch,
            };
            GetViewport().PushInput(e);
            await Quadros();
        }
    }

    async Task VerificarTerminal()
    {
        var terminal = Campo<Janela>("_janTerminal");
        var arquivos = Campo<Janela>("_janArquivos");
        var entrada = Campo<LineEdit>("_entrada");
        var saida = Campo<RichTextLabel>("_saida");
        var prefs = PreferenciasDesktop.Atual;
        var promptLabel = Campo<Label>("_rotuloPrompt");
        var barraSug = Campo<PanelContainer>("_barraSugestoes");
        var barraBusca = Campo<PanelContainer>("_barraBuscaReversa");
        var btnVoltar = Campo<Button>("_botaoVoltarFinal");
        bool Remota() => Campo<OptionButton>("_seletorMaquinaTerminal").Text.StartsWith("Remoto");

        _e.Aplicar(new Acao.Cabo(true));
        _e.Aplicar(new Acao.Roteador(true));
        Chamar("SelecionarAbaTerminal", 0);
        terminal.Mostrar();
        terminal.Focar();
        entrada.GrabFocus();
        await Quadros(4);

        // 1) Tema claro + distinção visual (prompt, comando, saída, sucesso, aviso, erro)
        prefs.Alterar(escuro: false);
        await Quadros(4);
        Chamar("LimparTelaTerminal");
        await Quadros(2);
        entrada.Text = "ip addr";
        entrada.EmitSignal(LineEdit.SignalName.TextSubmitted, entrada.Text);
        await Quadros(2);
        entrada.Text = "ping 127.0.0.1";
        entrada.EmitSignal(LineEdit.SignalName.TextSubmitted, entrada.Text);
        await Quadros(2);
        entrada.Text = "cat /nao-existe";
        entrada.EmitSignal(LineEdit.SignalName.TextSubmitted, entrada.Text);
        await Quadros(2);
        entrada.Text = "ls /etc";
        entrada.EmitSignal(LineEdit.SignalName.TextSubmitted, entrada.Text);
        await Quadros(4);
        var textoSaida = saida.GetParsedText();
        Conferir(textoSaida.Contains("[OK]") && textoSaida.Contains("[ERRO]"),
            "terminal distingue sucesso e erro com prefixos textuais além de cor :: " + textoSaida.Replace("\n", " | "));
        Foto("terminal-tema-claro");

        // 2) Tema escuro com o mesmo conjunto de blocos
        prefs.Alterar(escuro: true);
        await Quadros(4);
        Foto("terminal-tema-escuro");

        // 3) Histórico navegável (Cima/Baixo), preservação de rascunho e deduplicação
        entrada.Text = "ls /etc";
        entrada.EmitSignal(LineEdit.SignalName.TextSubmitted, entrada.Text);
        await Quadros(2);
        var histSalvo = Computadores.Estado(_e.Mundo, MaquinaId.Pc).HistoricoTerminal;
        Conferir(histSalvo is not null && histSalvo.Count >= 4 && histSalvo[^1] == "ls /etc" && histSalvo[^2] != "ls /etc",
            "histórico salvo no computador sem duplicatas consecutivas");

        entrada.Text = "meu-rascunho";
        entrada.CaretColumn = entrada.Text.Length;
        entrada.GrabFocus();
        await Quadros(2);
        await TeclaDesktop(Key.Up);
        Conferir(entrada.Text == "ls /etc", "seta Cima navega para o último comando");
        await TeclaDesktop(Key.Up);
        Conferir(entrada.Text == "cat /nao-existe", "seta Cima continua recuando no histórico");
        await TeclaDesktop(Key.Down);
        await TeclaDesktop(Key.Down);
        Conferir(entrada.Text == "meu-rascunho", "seta Baixo restaura o rascunho original");

        // 4) Isolamento do histórico entre computadores
        Conferir(Computadores.Estado(_e.Mundo, MaquinaId.Servidor).HistoricoTerminal is null,
            "histórico do terminal permanece isolado por computador");

        // 5) Autocompletar com Tab (sem perder foco)
        entrada.Text = "c";
        entrada.CaretColumn = 1;
        await TeclaDesktop(Key.Tab);
        await Quadros(3);
        Conferir(entrada.HasFocus() && barraSug.Visible,
            "Tab exibe sugestões sem perder o foco do campo de entrada");
        Foto("terminal-autocomplete");

        entrada.Text = "di";
        entrada.CaretColumn = 2;
        await TeclaDesktop(Key.Tab);
        await Quadros(2);
        Conferir(entrada.Text == "dig " && entrada.HasFocus(),
            $"Tab completa correspondência única mantendo foco (text=<{entrada.Text}>, focus={entrada.HasFocus()}, cursor={entrada.CaretColumn})");

        // 6) Pesquisa reversa com Ctrl+R (incremental, ocorrências, cancelar com Esc sem sair)
        entrada.Text = "linha-preservada";
        await TeclaDesktop(Key.R, ctrl: true);
        await Quadros(2);
        Conferir(barraBusca.Visible, "Ctrl+R abre barra de pesquisa reversa");
        await TeclaTexto("ping");
        await Quadros(3);
        var txtBusca = Campo<Label>("_rotuloBuscaReversa").Text;
        Conferir(txtBusca.Contains("ping 127.0.0.1"), "busca reversa encontra comando correspondente em tempo real");
        Foto("terminal-busca-reversa");
        await TeclaDesktop(Key.Escape);
        await Quadros(2);
        Conferir(_e.Aberta && !barraBusca.Visible && entrada.Text == "linha-preservada",
            "Esc cancela busca reversa e restaura linha sem levantar da estação");

        // Confirmar com Enter na busca reversa
        entrada.Text = "";
        await TeclaDesktop(Key.R, ctrl: true);
        await TeclaTexto("ip");
        await Quadros(2);
        await TeclaDesktop(Key.Enter);
        await Quadros(2);
        Conferir(!barraBusca.Visible && saida.GetParsedText().Contains("127.0.0.1"),
            "Enter na busca reversa executa o comando selecionado");

        // 7) Atalhos tradicionais (Ctrl+A, Ctrl+E, Ctrl+U, Ctrl+K, Ctrl+W, Ctrl+C, Ctrl+L)
        entrada.Text = "ping 192.168.10.20";
        entrada.CaretColumn = entrada.Text.Length;
        await TeclaDesktop(Key.A, ctrl: true);
        Conferir(entrada.CaretColumn == 0, "Ctrl+A move cursor para o início da linha");
        await TeclaDesktop(Key.E, ctrl: true);
        Conferir(entrada.CaretColumn == entrada.Text.Length, "Ctrl+E move cursor para o fim da linha");
        await TeclaDesktop(Key.W, ctrl: true);
        Conferir(entrada.Text == "ping ", "Ctrl+W apaga palavra anterior sem fechar a janela");
        entrada.Text = "echo teste-fim";
        entrada.CaretColumn = 5;
        await TeclaDesktop(Key.K, ctrl: true);
        Conferir(entrada.Text == "echo ", "Ctrl+K apaga até o fim da linha no terminal sem abrir menu de apps");
        await TeclaDesktop(Key.U, ctrl: true);
        Conferir(entrada.Text == "", "Ctrl+U apaga até o início da linha");
        entrada.Text = "comando-cancelado";
        await TeclaDesktop(Key.C, ctrl: true);
        Conferir(entrada.Text == "" && saida.GetParsedText().Contains("^C"), "Ctrl+C cancela a linha atual");
        await TeclaDesktop(Key.L, ctrl: true);
        Conferir(saida.GetParsedText().Trim().Length == 0 && entrada.HasFocus(), "Ctrl+L limpa a tela mantendo o prompt ativo");

        // 8) Copiar/Colar e menu de contexto
        DisplayServer.ClipboardSet("pwd\n");
        await TeclaDesktop(Key.V, ctrl: true, shift: true);
        await Quadros(2);
        Conferir(entrada.Text.Trim() == "pwd", "Ctrl+Shift+V cola texto sanitizando quebras de linha");
        entrada.Text = "";
        entrada.Text = "echo ok";
        entrada.EmitSignal(LineEdit.SignalName.TextSubmitted, entrada.Text);
        await Quadros(2);
        Chamar("AbrirMenuContextoTerminal", terminal.GetGlobalRect().Position + new Vector2(180, 180));
        await Quadros(3);
        Conferir(Campo<PanelContainer>("_menuContextoDesktop").Visible, "menu de contexto do terminal abre dentro da viewport");
        Foto("terminal-menu-contexto");
        await TeclaDesktop(Key.Escape);
        await Quadros(2);
        Conferir(_e.Aberta && !Campo<PanelContainer>("_menuContextoDesktop").Visible, "Esc fecha menu de contexto do terminal");

        // 9) Múltiplas abas, estado independente, identificação remota e minimização
        var selMaq = Campo<OptionButton>("_seletorMaquinaTerminal");
        selMaq.Select(selMaq.GetItemIndex((int)MaquinaId.Pc));
        selMaq.EmitSignal(OptionButton.SignalName.ItemSelected, selMaq.GetItemIndex((int)MaquinaId.Pc));
        await Quadros(2);
        _e.NovaAbaTerminal(MaquinaId.Servidor);
        await Quadros(3);
        Conferir(Remota() && promptLabel.Text.Contains("@servidor"),
            "aba remota identifica usuário, host remoto e exibe alvo remoto no cabeçalho");
        entrada.Text = "rascunho-aba-2";
        await TeclaDesktop(Key.Pageup, ctrl: true);
        await Quadros(2);
        Conferir(!Remota() && promptLabel.Text.Contains("@pc-casa"),
            "Ctrl+PageUp alterna de volta para a aba local preservando identidade");
        await TeclaDesktop(Key.Pagedown, ctrl: true);
        await Quadros(2);
        Conferir(entrada.Text == "rascunho-aba-2", "alternar abas preserva rascunho independente");
        Foto("terminal-multiplas-abas");

        // Minimizar preserva todas as abas
        terminal.Minimizar();
        await Quadros(2);
        terminal.Mostrar();
        await Quadros(2);
        Conferir(entrada.Text == "rascunho-aba-2" && Remota(), "minimizar e restaurar preserva abas e rascunhos");

        // Ctrl+Shift+W fecha somente a aba ativa
        await TeclaDesktop(Key.W, ctrl: true, shift: true);
        await Quadros(2);
        Conferir(terminal.Visible && !Remota(), "Ctrl+Shift+W fecha a aba ativa mantendo o terminal aberto");

        // 10) Saída extensa, preservação da rolagem e botão voltar ao final
        terminal.RestaurarModo(ModoJanela.Livre);
        terminal.Size = new Vector2(760, 440);
        Chamar("LimparTelaTerminal");
        for (var i = 1; i <= 45; i++)
        {
            entrada.Text = $"echo linha-log-{i:D2}";
            entrada.EmitSignal(LineEdit.SignalName.TextSubmitted, entrada.Text);
        }
        await Quadros(6);
        var vb = saida.GetVScrollBar();
        Input.ParseInputEvent(new InputEventKey { Keycode = Key.Ctrl, Pressed = false });
        await Quadros();
        await TeclaDesktop(Key.Pageup);
        await Quadros(2);
        await TeclaDesktop(Key.Pageup);
        await Quadros(3);
        Conferir(btnVoltar.Visible && vb.Value < Math.Max(0, vb.MaxValue - vb.Page) - 8,
            $"rolar para cima preserva posição e exibe indicador de retorno ao final (val={vb.Value}, max={vb.MaxValue}, page={vb.Page}, btn={btnVoltar.Visible}, follow={saida.ScrollFollowing}, lines={saida.GetLineCount()})");
        Foto("terminal-rolagem-longa");
        btnVoltar.EmitSignal(Button.SignalName.Pressed);
        await Quadros(2);
        Conferir(!btnVoltar.Visible && vb.Value >= Math.Max(0, vb.MaxValue - vb.Page) - 10,
            "clicar no indicador retorna ao final da saída");

        // 11) Lado a lado com outro app
        arquivos.Mostrar();
        terminal.Focar();
        Chamar("OrganizarLadoALado", terminal);
        await Quadros(4);
        Foto("terminal-lado-a-lado");

        // 12) Escala independente aumentada
        arquivos.Fechar();
        terminal.RestaurarModo(ModoJanela.Livre);
        terminal.Position = new Vector2(40, 40);
        terminal.Size = new Vector2(760, 440);
        Chamar("AplicarEscalaDesktop", 125, false);
        await Quadros(4);
        Foto("terminal-escala-alta");
        Chamar("AplicarEscalaDesktop", 100, false);
        await Quadros(2);

        // 13) Resolução reduzida 1024x600
        var janelaRaiz = GetWindow();
        var tamAnterior = janelaRaiz.Size;
        janelaRaiz.Size = new Vector2I(1024, 600);
        await Quadros(6);
        terminal.AjustarNaArea();
        await Quadros(4);
        Foto("terminal-1024x600");
        janelaRaiz.Size = tamAnterior;
        await Quadros(4);
        prefs.Alterar(escuro: false);
        _e.Aplicar(new Acao.Roteador(false));
        await Quadros(2);
    }
}
