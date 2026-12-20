using System;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Manguinhos.Jogo;
using Manguinhos.Motor;

public partial class TesteDesktop
{
    async Task VerificarAplicativos()
    {
        Conferir(CatalogoAplicativos.Todos.Select(a => a.Id).Distinct().Count() == 11
            && CatalogoAplicativos.Todos.All(a => a.Nome.Length > 0 && a.Descricao.Length > 0 && a.Categoria.Length > 0),
            "catálogo tem onze IDs estáveis e metadados completos");
        var terminal = Campo<Janela>("_janTerminal");
        var arquivos = Campo<Janela>("_janArquivos");
        var configuracoes = Campo<Janela>("_janConfiguracoes");
        Conferir(terminal.IdAplicativo == "terminal" && arquivos.IdAplicativo == "arquivos" && configuracoes.IdAplicativo == "configuracoes",
            "janelas usam IDs do catálogo em vez de títulos como identidade nova");
        Conferir(_e.EstadoDe(terminal) == EstadoAplicativo.Ativo && _e.EstadoDe(arquivos) == EstadoAplicativo.Fechado,
            "dash diferencia aplicativo ativo de fechado");
        var indicadorTerminal = Descendentes<PanelContainer>(Campo<HBoxContainer>("_dash")).Single(l => l.Name == "Indicador-terminal");
        Conferir(indicadorTerminal.Size == new Vector2(14, 3) && indicadorTerminal.TooltipText.Contains("foco"),
            "indicador do aplicativo ativo usa símbolo e descrição, não apenas cor");

        terminal.Minimizar(); await Quadros();
        Conferir(_e.EstadoDe(terminal) == EstadoAplicativo.Minimizado && indicadorTerminal.Size == new Vector2(8, 2)
            && Computadores.Estado(_e.Mundo, MaquinaId.Pc).AplicativosEmExecucao!.Contains("terminal"),
            "minimizar mantém aplicativo no conjunto em execução");
        var dashTerminal = Descendentes<Button>(Campo<HBoxContainer>("_dash")).Single(b => b.Name == "Dash-terminal");
        dashTerminal.EmitSignal(Button.SignalName.Pressed); await Quadros();
        Conferir(terminal.Visible && terminal.Ativa && _e.EstadoDe(terminal) == EstadoAplicativo.Ativo,
            "dash restaura aplicativo minimizado e devolve foco");
        arquivos.Mostrar(); await Quadros();
        Conferir(indicadorTerminal.Size == new Vector2(4, 4) && _e.EstadoDe(terminal) == EstadoAplicativo.Aberto && _e.EstadoDe(arquivos) == EstadoAplicativo.Ativo,
            "abrir segundo aplicativo preserva o primeiro em segundo plano");
        arquivos.Fechar(); await Quadros();
        Conferir(_e.EstadoDe(arquivos) == EstadoAplicativo.Fechado
            && !Computadores.Estado(_e.Mundo, MaquinaId.Pc).AplicativosEmExecucao!.Contains("arquivos") && terminal.Ativa,
            "fechar remove somente o aplicativo e devolve foco ao mais recente");

        Definir("_caminho", "/etc/hosts"); Chamar("MostrarArquivo");
        var editor = Campo<TextEdit>("_editor");
        editor.InsertTextAtCaret("\n# rascunho preservado ao fechar"); await Quadros();
        var rascunho = editor.Text;
        arquivos.Fechar(); await Quadros();
        dashTerminal.EmitSignal(Button.SignalName.Pressed); await Quadros();
        var dashArquivos = Descendentes<Button>(Campo<HBoxContainer>("_dash")).Single(b => b.Name == "Dash-arquivos");
        dashArquivos.EmitSignal(Button.SignalName.Pressed); await Quadros();
        Conferir(arquivos.Visible && editor.Text == rascunho && Campo<Label>("_estadoArquivo").Text.Contains("pendentes"),
            "fechar e reabrir Arquivos não perde alterações pendentes");
        Campo<System.Collections.Generic.Dictionary<string, (string Texto, string Base)>>("_edicoesDesktop").Remove("Pc:/etc/hosts");
        Chamar("MostrarArquivo");

        await TeclaDesktop(Key.K, ctrl: true);
        var menu = Campo<PanelContainer>("_menuAplicativos");
        var busca = Campo<LineEdit>("_buscaAplicativos");
        Conferir(menu.Visible && busca.HasFocus() && Descendentes<Label>(menu).Any(l => l.Text == "Comunicação"),
            "Ctrl+K abre menu categorizado com foco na pesquisa");
        Foto("menu-aplicativos");
        busca.Text = "CONFIGURACOES"; busca.EmitSignal(LineEdit.SignalName.TextChanged, busca.Text); await Quadros();
        Conferir(Descendentes<Button>(menu).Any(b => b.Name == "Resultado-configuracoes"),
            "pesquisa ignora capitalização e acentos nos aplicativos");
        busca.Text = "HOSTS"; busca.EmitSignal(LineEdit.SignalName.TextChanged, busca.Text); await Quadros();
        Conferir(Descendentes<Button>(menu).Any(b => b.Name == "Resultado-arquivo" && b.Text.Contains("/etc/hosts")),
            "pesquisa unificada encontra arquivo acessível pelo contexto atual");
        Foto("pesquisa-unificada");
        await TeclaDesktop(Key.Enter); await Quadros();
        Conferir(!menu.Visible && arquivos.Ativa && Campo<string>("_caminho") == "/etc/hosts",
            "Enter abre o arquivo selecionado na pesquisa");
        await TeclaDesktop(Key.K, ctrl: true);
        busca.Text = "termo-que-nao-existe"; busca.EmitSignal(LineEdit.SignalName.TextChanged, busca.Text); await Quadros();
        Conferir(Campo<Label>("_statusPesquisa").Text.Contains("Nenhum resultado"),
            "pesquisa sem correspondências orienta o jogador");
        await TeclaDesktop(Key.Escape);
        Conferir(_e.Aberta && !menu.Visible, "Esc fecha somente a pesquisa sem levantar da estação");

        _e.Aplicar(new Acao.Roteador(false));
        Definir("_maquinaArquivos", MaquinaId.Servidor);
        Chamar("AbrirMenuAplicativos"); busca.Text = "portal.conf"; busca.EmitSignal(LineEdit.SignalName.TextChanged, busca.Text); await Quadros();
        Conferir(!Descendentes<Button>(menu).Any(b => b.Name == "Resultado-arquivo"),
            "pesquisa não revela arquivos de uma máquina inacessível");
        await TeclaDesktop(Key.Escape);
        Definir("_maquinaArquivos", MaquinaId.Pc);
        _e.Aplicar(new Acao.Roteador(true));
        Chamar("AbrirMenuAplicativos"); await Quadros();
        var pontoFora = Campo<Control>("_area").GetGlobalRect().Position + new Vector2(8, 8);
        Input.ParseInputEvent(new InputEventMouseButton { Position = pontoFora, GlobalPosition = pontoFora, ButtonIndex = MouseButton.Left, Pressed = true });
        await Quadros();
        Input.ParseInputEvent(new InputEventMouseButton { Position = pontoFora, GlobalPosition = pontoFora, ButtonIndex = MouseButton.Left, Pressed = false });
        Conferir(_e.Aberta && !menu.Visible, "clique externo fecha o menu sem levantar da estação");

        var estado = Computadores.Estado(_e.Mundo, MaquinaId.Pc);
        var janelasLegadas = estado.Janelas.SetItem("Terminal", new GeometriaJanela(0, 0, 760, 440, 0, true));
        Partida.Atual.Aplicar(new Acao.GuardarEstacao(MaquinaId.Pc, estado with { AplicativosEmExecucao = null, Janelas = janelasLegadas }));
        Chamar("RestaurarDesktop"); await Quadros();
        Conferir(Computadores.Estado(_e.Mundo, MaquinaId.Pc).AplicativosEmExecucao!.Contains("terminal")
            && _e.EstadoDe(terminal) != EstadoAplicativo.Fechado && terminal.Visible,
            "save legado com campo nulo migra aplicativos a partir das janelas visíveis");
        estado = Computadores.Estado(_e.Mundo, MaquinaId.Pc);
        Partida.Atual.Aplicar(new Acao.GuardarEstacao(MaquinaId.Pc, estado with { AplicativosEmExecucao = System.Collections.Immutable.ImmutableSortedSet<string>.Empty }));
        Chamar("RestaurarDesktop"); await Quadros();
        Conferir(!Campo<System.Collections.Generic.List<Janela>>("_janelas").Any(j => j.Visible)
            && _e.EstadoDe(terminal) == EstadoAplicativo.Fechado,
            "conjunto vazio representa explicitamente todos os aplicativos fechados");
        dashTerminal.EmitSignal(Button.SignalName.Pressed); await Quadros();
        Conferir(terminal.Visible && Computadores.Estado(_e.Mundo, MaquinaId.Pc).AplicativosEmExecucao!.Contains("terminal"),
            "dash abre novamente um aplicativo fechado");
        Foto("apps-aberto-ativo");
        arquivos.Mostrar(); var navegador = Campo<Janela>("_janNavegador"); navegador.Mostrar(); navegador.Minimizar(); arquivos.Focar(); await Quadros();
        Foto("apps-ativo-aberto-minimizado");
    }
}
