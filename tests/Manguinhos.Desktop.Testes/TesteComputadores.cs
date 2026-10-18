using System;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using Godot;
using Manguinhos.Jogo;
using Manguinhos.Motor;

/// <summary>Integração com cenas reais e outro processo, usando exclusivamente o perfil temporário do script.</summary>
public partial class TesteComputadores : Node
{
    Estacao _e = null!;
    int _checagens;
    const BindingFlags Campos = BindingFlags.Instance | BindingFlags.NonPublic;
    T Campo<T>(string nome) => (T)typeof(Estacao).GetField(nome, Campos)!.GetValue(_e)!;
    void Definir(string nome, object? v) => typeof(Estacao).GetField(nome, Campos)!.SetValue(_e, v);
    void Chamar(string nome, params object[] args) => typeof(Estacao).GetMethod(nome, Campos)!.Invoke(_e, args);
    void EscreverEditor(string texto)
    {
        var editor = Campo<TextEdit>("_editor");
        editor.SetCaretLine(editor.GetLineCount() - 1);
        editor.SetCaretColumn(editor.GetLine(editor.GetCaretLine()).Length);
        editor.InsertTextAtCaret(texto);
    }
    void Exigir(bool ok, string msg) { if (!ok) throw new Exception(msg); _checagens++; GD.Print("PASS: " + msg); }
    async Task Quadros(int n = 4) { for (var i = 0; i < n; i++) await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame); }
    async Task Cena(Local local)
    {
        for (var i = 0; i < 1800; i++)
        {
            await Quadros(1);
            if (!Partida.Atual.Carregando && GetTree().CurrentScene?.SceneFilePath == Partida.Cenas[local])
            {
                // Exercita montagem/descarregamento reais; a geometria 3D fica oculta no renderizador de software.
                if (GetTree().CurrentScene is Node3D ambiente) ambiente.Visible = false;
                await Quadros(8);
                Estacao? Procurar(Node n) => n as Estacao ?? n.GetChildren().Select(Procurar).FirstOrDefault(e => e is not null);
                _e = Procurar(GetTree().CurrentScene) ?? throw new Exception("Cena sem estação");
                return;
            }
        }
        throw new Exception("Cena não carregou: " + local);
    }
    void Foto(string nome)
    {
        if (DisplayServer.GetName() == "headless") return;
        var pasta = OS.GetEnvironment("MOURISCO_TEST_OUTPUT");
        if (!string.IsNullOrEmpty(pasta)) GetViewport().GetTexture().GetImage().SavePng(pasta + "/" + nome + ".png");
    }
    void ConferirPc07()
    {
        var e = Computadores.Estado(_e.Mundo, MaquinaId.Pc07Lab);
        Exigir(_e.Computador == MaquinaId.Pc07Lab && Campo<MaquinaId>("_maquinaArquivos") == MaquinaId.Pc07Lab, "PC 07 restaura contexto físico e arquivos");
        Exigir(e.Escuro && e.Fundo == "bairro" && e.Usuario == Computadores.Protagonista && Campo<Control>("_raiz").Theme.DefaultFontSize == 17, "PC 07 restaura aparência e conta");
        Exigir(_e.Mundo.Ler(MaquinaId.Pc07Lab, "/etc/hosts")!.Contains("arquivo do PC 07"), "arquivo salvo permanece no PC 07");
        Exigir(Campo<TextEdit>("_editor").Text.Contains("rascunho do PC 07"), "rascunho do PC 07 sobrevive sem virar arquivo salvo");
        Exigir(Campo<Janela>("_janTerminal").Modo == ModoJanela.Direita, "encaixe do PC 07 restaurado");
        Exigir(Campo<LineEdit>("_enderecoWeb").Text.Contains("colegio.sistemas/extensao") && Campo<RichTextLabel>("_paginaWeb").Text.Contains("Inscrição registrada"), "navegador restaura página e inscrição compartilhada");
        var navegador = Campo<Janela>("_janNavegador");
        Exigir(navegador.Ativa && navegador.IsAncestorOf(GetViewport().GuiGetFocusOwner()), "janela ativa e foco restaurados sem desvio para o Terminal");
        Exigir(Campo<Label>("_contextoEstacao").Text.Contains("PC 07") && Campo<Label>("_contextoEstacao").Text.Contains("Colégio Imperial")
            && Campo<Label>("_contextoEstacao").Text.Contains("Sua conta conectada"), "identificação visível acompanha estação e conta restauradas");
        Exigir(Campo<MaquinaId>("_maquina") == MaquinaId.PcProfessorLab && Campo<Label>("_contextoTerminal").Text.Contains("Alvo remoto"),
            "alvo remoto do Terminal persiste sem alterar origem e Arquivos locais");
    }

    public override async void _Ready()
    {
        try
        {
            await Quadros(1);
            Reparent(Partida.Atual); // O executor acompanha a partida enquanto as cenas reais são descarregadas.
            if (OS.GetCmdlineUserArgs().Contains("restaurar"))
            {
                var l = SaveJogo.Ler();
                if (l?.Estado is not { } salvo) throw new Exception("Save de contexto ausente: " + l?.Mensagem);
                Partida.Atual.Restaurar(salvo);
                await Cena(Local.Colegio);
                _e.Abrir(MaquinaId.Pc07Lab); await Quadros();
                ConferirPc07(); Foto("pc07-outro-processo");
                GD.Print($"DESKTOP OK: {_checagens} verificações de contexto em outro processo");
                await EncerramentoTeste.Concluir(this); return;
            }
            var e = EstadoJogo.Novo();
            var m = Homelab.Aplicar(e.Mundo, new Acao.Cabo(true)).Mundo with { Local = Local.Colegio };
            e = e with { Mundo = m, PrimeirosPassos = e.PrimeirosPassos.Pular(), Rotina = e.Rotina.Avancar(2 * 1440 + 9 * 60 - Rotina.Inicio, m) };
            Partida.Atual.Restaurar(e);
            await Cena(Local.Colegio);
            _e.Abrir(MaquinaId.Pc07Lab); await Quadros();
            Exigir(Campo<MaquinaId>("_maquinaArquivos") == MaquinaId.Pc07Lab, "abrir PC 07 contextualiza também Arquivos");
            Chamar("MostrarCorreio"); await Quadros();
            Exigir(Campo<Label>("_resumoCorreio").Text == "Sessão visitante", "computador institucional não expõe correio pessoal do visitante");
            Chamar("AlternarConta");
            new PreferenciasDesktop(MaquinaId.Pc07Lab).Alterar(escuro: true, fundo: "bairro", texto: 17);
            await Quadros();
            Campo<Janela>("_janArquivos").Mostrar();
            Definir("_caminho", "/etc/hosts"); Chamar("MostrarArquivo");
            EscreverEditor("# arquivo do PC 07\n"); await Quadros();
            Chamar("Salvar"); await Quadros();
            EscreverEditor("# rascunho do PC 07\n"); await Quadros();
            Exigir(Computadores.Estado(_e.Mundo, MaquinaId.Pc07Lab).Edicoes.Count == 1, "edição do usuário persiste como rascunho local");
            Campo<Janela>("_janTerminal").Encaixar(true);
            var seletor = Campo<System.Collections.Generic.List<OptionButton>>("_seletores")[0];
            var indice = seletor.GetItemIndex((int)MaquinaId.PcProfessorLab);
            seletor.Select(indice); seletor.EmitSignal(OptionButton.SignalName.ItemSelected, indice);
            Campo<Janela>("_janNavegador").Mostrar();
            Chamar("NavegarWeb", "http://colegio.sistemas/extensao"); await Quadros();
            Campo<Button>("_acaoWeb").EmitSignal(Button.SignalName.Pressed); await Quadros();
            Exigir(Campo<RichTextLabel>("_paginaWeb").Text.Contains("Inscrição registrada"), "inscrição pelo navegador altera o serviço institucional");
            Foto("navegador-colegio");
            _e.Fechar(); _e.Abrir(MaquinaId.Pc05Lab); await Quadros();
            var pc05 = Computadores.Estado(_e.Mundo, MaquinaId.Pc05Lab);
            Exigir(!pc05.Escuro && pc05.Fundo == "cabos" && pc05.Usuario is null, "PC 05 mantém aparência e sessão próprias");
            Exigir(Campo<MaquinaId>("_maquinaArquivos") == MaquinaId.Pc05Lab && !Campo<TextEdit>("_editor").Text.Contains("PC 07"), "PC 05 não herda arquivo nem rascunho do PC 07");
            Exigir(Campo<LineEdit>("_enderecoWeb").Text == "", "histórico do navegador não vaza para PC 05");
            Exigir(Campo<Label>("_contextoEstacao").Text.Contains("PC 05") && Campo<Label>("_contextoEstacao").Text.Contains("Sessão visitante")
                && Campo<System.Collections.Generic.List<OptionButton>>("_seletores")[0].GetItemText(Campo<System.Collections.Generic.List<OptionButton>>("_seletores")[0].Selected).StartsWith("Local:"),
                "trocar de estação atualiza identificação, sessão e rótulo local do seletor");
            Foto("pc05-independente");
            _e.Fechar();
            Exigir(Partida.Atual.IrPara(Local.Quarto), "mapa aceita voltar ao quarto");
            await Cena(Local.Quarto);
            _e.Abrir(); Chamar("NavegarWeb", "http://colegio.sistemas/extensao"); await Quadros();
            Exigir(Campo<RichTextLabel>("_paginaWeb").Text.Contains("Inscrição registrada"), "computador pessoal consulta a mesma inscrição");
            _e.Fechar();
            Exigir(Partida.Atual.IrPara(Local.Colegio), "mapa aceita retornar ao colégio");
            await Cena(Local.Colegio);
            _e.Abrir(MaquinaId.Pc07Lab); await Quadros();
            ConferirPc07();
            var salvoNaCena = Save.Restaurar(Save.Serializar(Partida.Atual.Estado)).Estado!;
            Campo<Janela>("_janTerminal").Mostrar();
            Partida.Atual.Restaurar(salvoNaCena); await Quadros();
            ConferirPc07();
            Exigir(Campo<Janela>("_janNavegador").Ativa, "carregar save na mesma cena recupera a janela ativa salva");
            Chamar("AlternarConta"); await Quadros();
            Exigir(Campo<Label>("_resumoCorreio").Text == "Sessão visitante" && Campo<RichTextLabel>("_paginaWeb").Text.Contains("Entre com sua conta"), "sair da conta retira acesso a dados pessoais");
            Chamar("AlternarConta"); await Quadros();
            _e.Fechar();
            Exigir(Partida.Atual.GetNode<SaveJogo>("SaveJogo").Gravar(Partida.Atual.Estado), "save completo gravado para outro processo");
            GD.Print($"DESKTOP OK: {_checagens} verificações de contextos e cenas reais");
            await EncerramentoTeste.Concluir(this);
        }
        catch (Exception ex) { GD.PushError(ex.ToString()); await EncerramentoTeste.Concluir(this, 1); }
    }
}
