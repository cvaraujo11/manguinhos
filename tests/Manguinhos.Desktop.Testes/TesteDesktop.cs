using System;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using Godot;
using Manguinhos.Jogo;
using Manguinhos.Motor;

public partial class TesteDesktop : Node
{
    Estacao _e = null!;
    int _checagens;
    T Campo<T>(string nome) => (T)typeof(Estacao).GetField(nome, BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(_e)!;
    void Definir(string nome, object? valor) => typeof(Estacao).GetField(nome, BindingFlags.Instance | BindingFlags.NonPublic)!.SetValue(_e, valor);
    object? Chamar(string nome, params object[] args) => typeof(Estacao).GetMethod(nome, BindingFlags.Instance | BindingFlags.NonPublic)!.Invoke(_e, args);
    void Conferir(bool certo, string mensagem) { if (!certo) throw new Exception(mensagem); _checagens++; GD.Print("PASS: " + mensagem); }
    async Task Quadros(int n = 3) { for (var i = 0; i < n; i++) await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame); }
    void Foto(string nome)
    {
        var destino = OS.GetEnvironment("MOURISCO_TEST_OUTPUT");
        if (!string.IsNullOrEmpty(destino)) GetViewport().GetTexture().GetImage().SavePng(destino + "/" + nome + ".png");
        foreach (var j in Campo<System.Collections.Generic.List<Janela>>("_janelas").Where(j => j.Visible))
            Conferir(j.GetRect().End.Y <= Campo<Control>("_area").Size.Y + 1 && j.GetRect().End.X <= Campo<Control>("_area").Size.X + 1, nome + ": " + j.Titulo + " cabe na área útil");
    }

    public override async void _Ready()
    {
        try
        {
            if (OS.GetCmdlineUserArgs().Contains("restaurar"))
            {
                var leitura = SaveJogo.Ler();
                if (leitura?.Estado is not { } estado) throw new Exception("Save do desktop ausente");
                typeof(Partida).GetProperty(nameof(Partida.Mundo))!.SetValue(Partida.Atual, estado.Mundo);
            }
            if (OS.GetCmdlineUserArgs().Contains("invalidas"))
            {
                var m = Partida.Atual.Mundo;
                m = m with { Estacoes = m.Estacoes.SetItem(MaquinaId.Pc, m.Estacoes[MaquinaId.Pc] with { ImportarPreferenciasLegadas = true }) };
                typeof(Partida).GetProperty(nameof(Partida.Mundo))!.SetValue(Partida.Atual, m);
            }
            _e = new Estacao(); AddChild(_e); _e.Abrir(); await Quadros();
            var prefs = PreferenciasDesktop.Atual;
            if (OS.GetCmdlineUserArgs().Contains("restaurar"))
            {
                Conferir(prefs.Escuro && prefs.Fundo == "cabos" && prefs.Acento == "violeta" && prefs.Texto == 17, "preferências restauradas em outro processo");
                var terminal = Campo<Janela>("_janTerminal");
                Conferir(terminal.Modo == ModoJanela.Direita, "encaixe da janela restaurado em outro processo");
                var emExecucao = Computadores.Estado(_e.Mundo, MaquinaId.Pc).AplicativosEmExecucao;
                Conferir(emExecucao is not null && emExecucao.Contains("terminal") && emExecucao.Contains("arquivos"), "aplicativos em execução restaurados em outro processo");
                Conferir(terminal.Visible && !Campo<Janela>("_janArquivos").Visible, "estados ativo e minimizado restaurados em outro processo");
                Conferir(Opcoes.Atual.VolumeMaster == 65 && Opcoes.Atual.VolumeMusica == 45 && Opcoes.Atual.VolumeEfeitos == 75 && Opcoes.Atual.Sensibilidade == 140 && !Opcoes.Atual.Ssao, "opções de user://opcoes.cfg restauradas em outro processo");
                await EncerramentoTeste.Concluir(this); return;
            }
            if (OS.GetCmdlineUserArgs().Contains("invalidas"))
            {
                Conferir(!prefs.Escuro && prefs.Fundo == "castelo" && prefs.Acento == "terracota" && prefs.Texto == 15, "preferências inválidas usam valores seguros");
                var terminal = Campo<Janela>("_janTerminal");
                Conferir(terminal.Modo == ModoJanela.Livre && terminal.Position.X >= 0 && terminal.Position.Y >= 0, "geometria inválida permanece dentro da área útil");
                Conferir(Opcoes.Atual.VolumeMaster == 100 && Opcoes.Atual.VolumeMusica == 0 && Opcoes.Atual.Sensibilidade == 250 && Opcoes.Atual.Ssao && !Opcoes.Atual.TelaCheia, "opções inválidas em user://opcoes.cfg usam valores seguros");
                await EncerramentoTeste.Concluir(this); return;
            }
            if (OS.GetCmdlineUserArgs().Contains("design"))
            {
                await VerificarDesign();
                GD.Print($"DESKTOP OK: {_checagens} verificações do Design System");
                await EncerramentoTeste.Concluir(this);
                return;
            }
            if (OS.GetCmdlineUserArgs().Contains("arquivos"))
            {
                await VerificarArquivosMatriz();
                GD.Print($"DESKTOP OK: {_checagens} verificações da matriz M5.2.4");
                await EncerramentoTeste.Concluir(this);
                return;
            }
            if (OS.GetCmdlineUserArgs().Contains("integracao"))
            {
                await VerificarIntegracaoMatriz();
                GD.Print($"DESKTOP OK: {_checagens} verificações da matriz M5.2.5");
                await EncerramentoTeste.Concluir(this);
                return;
            }
            if (OS.GetCmdlineUserArgs().Contains("celular"))
            {
                _e.Fechar();
                await VerificarCelularM526();
                await VerificarCelularMatriz();
                GD.Print($"DESKTOP OK: {_checagens} verificações da suíte M5.2.6");
                await EncerramentoTeste.Concluir(this);
                return;
            }
            if (OS.GetCmdlineUserArgs().Contains("mentoria"))
            {
                await VerificarMentoriaM527();
                GD.Print($"DESKTOP OK: {_checagens} verificações da suíte M5.2.7");
                await EncerramentoTeste.Concluir(this);
                return;
            }
            Conferir(prefs.Fundo == "castelo", "Castelo é o fundo padrão");
            await VerificarAplicativos();
            await VerificarAreaTrabalho();
            Chamar("AbrirConfiguracoes", "Aparência"); await Quadros(); Foto("aparencia-clara");
            prefs.Alterar(escuro: true, fundo: "bairro", acento: "cobre", texto: 19); await Quadros(); Foto("aparencia-escura");
            Conferir(Campo<Control>("_raiz").Theme.DefaultFontSize == 19, "texto maior aplicado ao desktop");
            Conferir(Save.Restaurar(Save.Serializar(Partida.Atual.Estado)).Estado!.Mundo.Estacoes[MaquinaId.Pc].Fundo == "bairro", "preferência local faz parte do save");
            foreach (var pagina in new[] { "Rede", "Som", "Sobre", "Aparência" }) { Chamar("AbrirConfiguracoes", pagina); await Quadros(); }
            var janela = Campo<Janela>("_janTerminal");
            foreach (var j in Campo<System.Collections.Generic.List<Janela>>("_janelas")) j.Visible = false;
            janela.Position = new Vector2(40, 10); janela.Size = new Vector2(600, 300); janela.Mostrar(); await Quadros();
            var inicio = janela.GetGlobalRect().Position + new Vector2(78, 20);
            Input.WarpMouse(inicio); await Quadros();
            Input.ParseInputEvent(new InputEventMouseButton { Position = inicio, GlobalPosition = inicio, ButtonIndex = MouseButton.Left, Pressed = true }); await Quadros(1);
            var destino = inicio + new Vector2(70, 30);
            Input.ParseInputEvent(new InputEventMouseMotion { Position = destino, GlobalPosition = destino, Relative = new Vector2(70, 30), ButtonMask = MouseButtonMask.Left }); await Quadros(1);
            Input.ParseInputEvent(new InputEventMouseButton { Position = destino, GlobalPosition = destino, ButtonIndex = MouseButton.Left, Pressed = false }); await Quadros();
            Conferir(janela.Position.X > 40 && janela.Position.Y > 10, $"arraste pela barra funciona com eventos de mouse (posição={janela.Position}, escala={Campo<Control>("_raiz").Scale})");
            var tamanhoAntes = janela.Size;
            inicio = janela.GetGlobalRect().End - new Vector2(7, 7);
            Input.WarpMouse(inicio); await Quadros();
            Input.ParseInputEvent(new InputEventMouseButton { Position = inicio, GlobalPosition = inicio, ButtonIndex = MouseButton.Left, Pressed = true }); await Quadros(1);
            destino = inicio + new Vector2(60, 20);
            Input.ParseInputEvent(new InputEventMouseMotion { Position = destino, GlobalPosition = destino, Relative = new Vector2(60, 20), ButtonMask = MouseButtonMask.Left }); await Quadros(1);
            Input.ParseInputEvent(new InputEventMouseButton { Position = destino, GlobalPosition = destino, ButtonIndex = MouseButton.Left, Pressed = false }); await Quadros();
            Conferir(janela.Size.X > tamanhoAntes.X && janela.Size.Y > tamanhoAntes.Y, "alça redimensiona com eventos de mouse");
            janela.Mostrar(); janela.AlternarMaximizada(); await Quadros();
            var area = Campo<Control>("_area");
            Conferir(janela.Modo == ModoJanela.Maximizada && janela.Size.IsEqualApprox(area.Size), "maximizar ocupa a área útil");
            janela.AlternarMaximizada(); await Quadros(); Conferir(janela.Modo == ModoJanela.Livre, "restaurar sai da maximização");
            prefs.Alterar(texto: 15); await Quadros();
            janela.Encaixar(false);
            var arquivos = Campo<Janela>("_janArquivos"); arquivos.Mostrar(); arquivos.Encaixar(true); await Quadros();
            Conferir(janela.GetRect().End.X <= arquivos.Position.X + 1, "Terminal e Arquivos encaixam lado a lado em 1280x720");
            Conferir(arquivos.Ativa && !janela.Ativa, "somente a janela focada fica ativa");
            Partida.Atual.Aplicar(new Acao.Cabo(true));
            Chamar("AtualizarArquivos");
            Definir("_caminho", "/etc/hosts"); Chamar("MostrarArquivo");
            var editor = Campo<TextEdit>("_editor");
            Conferir(editor is CodeEdit { GuttersDrawLineNumbers: true } && editor.SyntaxHighlighter is CodeHighlighter, "editor tem números de linha e realce");
            Conferir(Campo<Tree>("_lista").GetRoot().GetChildCount() > 0, "árvore de pastas montada com arquivos do mundo");
            var antes = _e.Mundo.Ler(MaquinaId.Pc, "/etc/hosts");
            editor.SetCaretLine(editor.GetLineCount() - 1); editor.InsertTextAtCaret("\n# edição do desktop"); await Quadros();
            var editado = editor.Text;
            Conferir(_e.Mundo.Ler(MaquinaId.Pc, "/etc/hosts") == antes && Campo<Label>("_estadoArquivo").Text.Contains("pendentes"), "edição permanece local até Salvar");
            _e.Aplicar(new Acao.Comando(MaquinaId.Pc, "ip addr")); await Quadros();
            Conferir(editor.Text == editado, "comando no Terminal preserva o rascunho do editor");
            prefs.Alterar(escuro: false); await Quadros(); Conferir(editor.Text == editado, "troca de tema preserva o rascunho");
            Foto("editor"); editor.GrabFocus();
            Input.ParseInputEvent(new InputEventKey { Keycode = Key.S, CtrlPressed = true, Pressed = true }); await Quadros();
            Input.ParseInputEvent(new InputEventKey { Keycode = Key.S, CtrlPressed = true, Pressed = false });
            Conferir(_e.Mundo.Ler(MaquinaId.Pc, "/etc/hosts")!.Contains("edição do desktop"), "Salvar altera o mesmo arquivo consultado pelo motor");
            editor.InsertTextAtCaret("\n# outro rascunho"); await Quadros();
            _e.Aplicar(new Acao.Editar(MaquinaId.Pc, "/etc/hosts", "# alteração externa\n")); await Quadros(); Chamar("Salvar");
            Conferir(_e.Mundo.Ler(MaquinaId.Pc, "/etc/hosts") == "# alteração externa\n", "conflito com outra ferramenta não sobrescreve o arquivo");
            Conferir(Campo<Label>("_estadoArquivo").Text.Contains("outra ferramenta"), "conflito orienta a preservar a edição");
            var dia = Partida.Atual.Dia;
            dia.Restaurar(dia.Rotina.ConcluirTutorial(_e.Mundo).Avancar(65, _e.Mundo));
            Chamar("MostrarCorreio"); await Quadros();
            var mensagem = dia.Rotina.Caixa.First(m => m.De != "Mãe");
            Definir("_emailSelecionado", mensagem.Id); Chamar("AtualizarCorreioDesktop", true); await Quadros();
            Conferir(dia.Rotina.Caixa.First(m => m.Id == mensagem.Id).Lida, "leitura no Correio atualiza a mesma rotina do celular");
            Campo<TabBar>("_abasCorreio").CurrentTab = 1;
            var chamado = dia.Rotina.Chamados.First(c => c.Estado == EstadoChamado.Aberto);
            Definir("_chamadoSelecionado", chamado.Id); Chamar("AtualizarCorreioDesktop", true); await Quadros();
            var detalhe = Campo<VBoxContainer>("_detalheCorreio");
            detalhe.GetChildren().OfType<Button>().First(b => b.Text == "Assumir chamado").EmitSignal(Button.SignalName.Pressed); await Quadros();
            Conferir(dia.Rotina.Chamados.First(c => c.Id == chamado.Id).Estado == EstadoChamado.EmAndamento, "assumir chamado no desktop atualiza a rotina");
            detalhe.GetChildren().OfType<Button>().First(b => b.Text == "Comprovar solução").EmitSignal(Button.SignalName.Pressed); await Quadros();
            Conferir(dia.Rotina.Chamados.First(c => c.Id == chamado.Id).Estado == EstadoChamado.EmAndamento, "comprovação sem evidência continua recusada");
            Foto("chamados");
            _e.Aplicar(new Acao.Cabo(false)); await Quadros();
            Conferir(Campo<Button>("_botaoRede").TooltipText.Contains("Sem sinal"), "status reflete cabo desconectado");
            _e.Aplicar(new Acao.Cabo(true)); _e.Aplicar(new Acao.Roteador(false)); await Quadros();
            Conferir(Campo<Button>("_botaoRede").TooltipText.Contains("Enlace com sinal; rede indisponível"), "status distingue enlace de rede local");
            var evidencia = _e.Mundo.UltimaEvidencia;
            var registros = Campo<Janela>("_janRegistros"); registros.Mostrar(); Chamar("AtualizarRegistrosDesktop", true); await Quadros();
            Conferir(Campo<ItemList>("_listaRegistros").ItemCount > 0 && _e.Mundo.UltimaEvidencia == evidencia, "Registros mostra histórico sem produzir evidência");
            Foto("registros");
            await VerificarUsabilidade();
            await VerificarJanelas();
            await VerificarTerminal();
            await VerificarArquivosM524();
            await VerificarIntegracaoM525();
            evidencia = _e.Mundo.UltimaEvidencia;
            foreach (var j in Campo<System.Collections.Generic.List<Janela>>("_janelas")) j.Visible = false;
            Chamar("AbrirConfiguracoes", "Aparência"); prefs.Alterar(escuro: true, fundo: "castelo", acento: "terracota", texto: 15); await Quadros(); Foto("aparencia-final");
            prefs.Alterar(escuro: true, fundo: "cabos", acento: "violeta", texto: 17); janela.Encaixar(true); await Quadros();
            Conferir(_e.Mundo.UltimaEvidencia == evidencia, "preferências visuais não alteram evidências");
            await VerificarPapo();
            janela.Mostrar(); arquivos.Mostrar(); arquivos.Minimizar(); janela.Focar(); await Quadros();
            _e.Fechar();
            var celular = Partida.Atual.Celular;
            var camposCelular = BindingFlags.Instance | BindingFlags.NonPublic;
            var apps = (System.Collections.Generic.List<AppCelular>)typeof(Celular).GetField("_apps", camposCelular)!.GetValue(celular)!;
            Conferir(string.Join(",", apps.Select(a => a.Id)) == "papo,chamados,mapa,email,horario,som", "celular mantém os seis aplicativos existentes");
            typeof(Celular).GetField("_app", camposCelular)!.SetValue(celular, null);
            typeof(Celular).GetField("_aviso", camposCelular)!.SetValue(celular, null);
            celular.Abrir(); await Quadros();
            bool TemPelicula(Node n) => n.GetType().Name == "Pelicula" || n.GetChildren().Any(TemPelicula);
            Conferir(!TemPelicula(celular), "película quebrada removida do celular");
            var aparelho = (Control)typeof(Celular).GetField("_aparelho", camposCelular)!.GetValue(celular)!;
            Conferir(aparelho.GetGlobalRect().Position.Y >= 0 && aparelho.GetGlobalRect().End.Y <= 720, "celular cabe na tela em 720p");
            var fundoCelular = (Control)typeof(Celular).GetField("_fundo", camposCelular)!.GetValue(celular)!;
            var imagemFundo = fundoCelular.GetChildren().OfType<TextureRect>().Single();
            Conferir(imagemFundo.Texture is not null && imagemFundo.Size.X > 0 && imagemFundo.Size.Y > 0, "papel de parede do celular ocupa a tela");
            Foto("celular-inicio");
            foreach (var app in apps)
            {
                typeof(Celular).GetMethod("AbrirApp", camposCelular)!.Invoke(celular, new object?[] { app.Id, null });
                await Quadros();
                var corpo = (VBoxContainer)typeof(Celular).GetField("_corpo", camposCelular)!.GetValue(celular)!;
                Conferir(corpo.GetChildCount() > 0, "celular abre o app existente: " + app.Nome);
                if (app.Id is "papo" or "chamados") Foto("celular-" + app.Id);
            }
            celular.Fechar(); await Quadros(15);
            Partida.Atual.Iniciar();
            var camposPartida = BindingFlags.Instance | BindingFlags.NonPublic;
            var menuPausa = (CanvasLayer)typeof(Partida).GetField("_menuPausa", camposPartida)!.GetValue(Partida.Atual)!;
            var janelaOpcoes = (CanvasLayer)typeof(Partida).GetField("_janelaOpcoes", camposPartida)!.GetValue(Partida.Atual)!;
            var janelaCreditos = (CanvasLayer)typeof(Partida).GetField("_janelaCreditos", camposPartida)!.GetValue(Partida.Atual)!;
            Partida.Atual._UnhandledInput(new InputEventKey { Keycode = Key.Escape, Pressed = true }); await Quadros();
            Conferir(menuPausa.Visible && Partida.Atual.OpcoesAberta, "Esc na partida abre o menu de pausa");
            Partida.Atual.AbrirOpcoes(); await Quadros();
            Conferir(janelaOpcoes.Visible && !menuPausa.Visible, "abrir Opções a partir da pausa oculta a pausa e exibe a janela modal");
            Opcoes.Atual.VolumeMaster = 65; Opcoes.Atual.VolumeMusica = 45; Opcoes.Atual.VolumeEfeitos = 75; Opcoes.Atual.Sensibilidade = 140; Opcoes.Atual.Ssao = false;
            Opcoes.Aplicar(GetTree()); Opcoes.Salvar();
            using var cfgOpcoes = new ConfigFile();
            Conferir(cfgOpcoes.Load(Opcoes.Caminho) == Error.Ok && cfgOpcoes.GetValue("audio", "master").AsInt32() == 65 && cfgOpcoes.GetValue("controles", "sensibilidade").AsInt32() == 140, "opções gravadas em user://opcoes.cfg");
            Partida.Atual._UnhandledInput(new InputEventKey { Keycode = Key.Escape, Pressed = true }); await Quadros();
            Conferir(!janelaOpcoes.Visible && menuPausa.Visible, "fechar Opções com Esc devolve ao menu de pausa");
            Partida.Atual.AbrirCreditos(); await Quadros();
            Conferir(janelaCreditos.Visible && !menuPausa.Visible, "abrir Créditos a partir da pausa exibe os créditos");
            Partida.Atual._UnhandledInput(new InputEventKey { Keycode = Key.Escape, Pressed = true }); await Quadros();
            Conferir(!janelaCreditos.Visible && menuPausa.Visible, "fechar Créditos com Esc devolve ao menu de pausa");
            Partida.Atual._UnhandledInput(new InputEventKey { Keycode = Key.Escape, Pressed = true }); await Quadros();
            Conferir(!menuPausa.Visible && !Partida.Atual.OpcoesAberta, "segundo Esc fecha o menu de pausa e retoma a partida");
            Partida.Atual.GetNode<SaveJogo>("SaveJogo").Gravar(Partida.Atual.Estado);
            GD.Print($"DESKTOP OK: {_checagens} verificações"); await EncerramentoTeste.Concluir(this);
        }
        catch (Exception e) { GD.PushError(e.ToString()); await EncerramentoTeste.Concluir(this, 1); }
    }
}
