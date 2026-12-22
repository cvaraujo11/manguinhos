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
    async Task AbrirLinkCorreio(string id, string rotulo)
    {
        Chamar("MostrarCorreio");
        Campo<TabBar>("_abasCorreio").CurrentTab = 0;
        Definir("_emailSelecionado", id);
        Chamar("AtualizarCorreioDesktop", true); await Quadros();
        Campo<VBoxContainer>("_detalheCorreio").FindChildren("*", "Button", true, false).OfType<Button>().Single(b => b.Text == rotulo).EmitSignal(Button.SignalName.Pressed);
        await Quadros();
    }
    void ConferirPc07()
    {
        var e = Computadores.Estado(_e.Mundo, MaquinaId.Pc07Lab);
        Exigir(_e.Computador == MaquinaId.Pc07Lab && Campo<MaquinaId>("_maquinaArquivos") == MaquinaId.Pc07Lab, "PC 07 restaura contexto físico e arquivos");
        Exigir(e.Escuro && e.Fundo == "bairro" && e.Usuario == Computadores.Protagonista && Campo<Control>("_raiz").Theme.DefaultFontSize == 17, "PC 07 restaura aparência e conta");
        Exigir(_e.Mundo.Ler(MaquinaId.Pc07Lab, "/etc/hosts")!.Contains("arquivo do PC 07"), "arquivo salvo permanece no PC 07");
        Exigir(Campo<TextEdit>("_editor").Text.Contains("rascunho do PC 07"), "rascunho do PC 07 sobrevive sem virar arquivo salvo");
        var terminal = Campo<Janela>("_janTerminal");
        Exigir(terminal.Modo == ModoJanela.Direita, "encaixe do PC 07 restaurado");
        var geometria = Computadores.Estado(_e.Mundo, MaquinaId.Pc07Lab).Janelas["Terminal"];
        Exigir(geometria.Modo == (int)ModoJanela.Direita && Mathf.IsEqualApprox(geometria.X, 37) && Mathf.IsEqualApprox(geometria.Y, 41)
            && Mathf.IsEqualApprox(geometria.Largura, 555) && Mathf.IsEqualApprox(geometria.Altura, 333)
            && terminal.RetanguloLivre.Position.IsEqualApprox(new Vector2(37, 41)) && terminal.RetanguloLivre.Size.IsEqualApprox(new Vector2(555, 333)),
            "posição, dimensões livres e modo do PC 07 restaurados");
        Exigir(Campo<LineEdit>("_enderecoWeb").Text.Contains("colegio.sistemas/extensao") && Campo<RichTextLabel>("_paginaWeb").Text.Contains("Inscrição registrada"), "navegador restaura página e inscrição compartilhada");
        var inscricao = _e.Mundo.Web.Servicos[InstituicaoWeb.Colegio].Inscricoes.Values.Single();
        Exigir(inscricao.Protocolo.StartsWith("CI-EXT-2026-") && inscricao.Computador == MaquinaId.Pc07Lab
            && Campo<Container>("_secoesWeb").FindChildren("*", "Label", true, false).OfType<Label>().Any(l => l.Text.Contains(inscricao.Protocolo)),
            "comprovante restaurado exibe protocolo persistente e estação original");
        var confirmacoes = Partida.Atual.Dia.Rotina.Caixa.Where(x => x.Id == CorreioInstitucional.IdConfirmacaoExtensao).ToList();
        Exigir(confirmacoes.Count == 1 && confirmacoes[0].Lida && confirmacoes[0].Corpo.Contains(inscricao.Protocolo),
            "confirmação e leitura retornam uma única vez com o mesmo protocolo");
        var navegador = Campo<Janela>("_janNavegador");
        Exigir(navegador.Ativa && navegador.IsAncestorOf(GetViewport().GuiGetFocusOwner()), "janela ativa e foco restaurados sem desvio para o Terminal");
        Exigir(Campo<Label>("_contextoEstacao").Text.Contains("PC 07") && Campo<Label>("_contextoEstacao").Text.Contains("Colégio Imperial")
            && Campo<Label>("_contextoEstacao").Text.Contains("Sua conta conectada"), "identificação visível acompanha estação e conta restauradas");
        Exigir(Campo<MaquinaId>("_maquina") == MaquinaId.PcProfessorLab && Campo<OptionButton>("_seletorMaquinaTerminal").TooltipText.Contains("Alvo remoto"),
            "alvo remoto do Terminal persiste sem alterar origem e Arquivos locais");
        var atalhos = Campo<System.Collections.Generic.List<string>>("_atalhosDesktop");
        var posicoes = Campo<System.Collections.Generic.Dictionary<string, PosicaoAtalho>>("_posicoesAtalhos");
        Exigir(e.Escala == 125 && Campo<Control>("_raiz").Scale.IsEqualApprox(Vector2.One * 1.25f)
            && atalhos.SequenceEqual(new[] { "arquivos", "terminal", "navegador", "correio" })
            && posicoes["correio"] == new PosicaoAtalho(4, 2),
            "escala, ordem e posições dos atalhos do PC 07 restauradas");
    }

    public override async void _Ready()
    {
        try
        {
            await Quadros(1);
            Reparent(Partida.Atual); // O executor acompanha a partida enquanto as cenas reais são descarregadas.
            if (OS.GetCmdlineUserArgs().Contains("equipamentos"))
            {
                await VerificarSons();
                GD.Print($"DESKTOP OK: {_checagens} verificações dos sons dos equipamentos");
                Partida.Atual.Encerrar(0);
                return;
            }
            if (OS.GetCmdlineUserArgs().Contains("restaurar"))
            {
                var l = SaveJogo.Ler();
                if (l?.Estado is not { } salvo) throw new Exception("Save de contexto ausente: " + l?.Mensagem);
                Partida.Atual.Restaurar(salvo);
                await Cena(Local.Colegio);
                _e.Abrir(MaquinaId.Pc07Lab); await Quadros();
                ConferirPc07(); Foto("pc07-outro-processo");
                GD.Print($"DESKTOP OK: {_checagens} verificações de contexto em outro processo");
                Partida.Atual.Encerrar(0); return;
            }
            var e = EstadoJogo.Novo();
            var m = Homelab.Aplicar(e.Mundo, new Acao.Cabo(true)).Mundo with { Local = Local.Colegio };
            e = e with { Mundo = m, PrimeirosPassos = e.PrimeirosPassos.Pular(), Rotina = e.Rotina.Avancar(2 * 1440 + 12 * 60 - Rotina.Inicio, m) };
            Partida.Atual.Restaurar(e);
            await Cena(Local.Colegio);
            _e.Abrir(MaquinaId.Pc07Lab); await Quadros();
            Exigir(Campo<MaquinaId>("_maquinaArquivos") == MaquinaId.Pc07Lab, "abrir PC 07 contextualiza também Arquivos");
            Chamar("AdicionarAtalhoDesktop", "correio");
            Chamar("MoverAtalhoDesktop", "terminal", 1);
            Chamar("AplicarEscalaDesktop", 125, true);
            Campo<System.Collections.Generic.Dictionary<string, PosicaoAtalho>>("_posicoesAtalhos")["correio"] = new PosicaoAtalho(4, 2);
            Chamar("AplicarDisposicaoIcones"); Chamar("GuardarDesktop"); await Quadros();
            var estadoAtalhosPc07 = Computadores.Estado(_e.Mundo, MaquinaId.Pc07Lab);
            Exigir(estadoAtalhosPc07.Escala == 125 && estadoAtalhosPc07.AtalhosDesktop!.SequenceEqual(new[] { "arquivos", "terminal", "navegador", "correio" })
                && estadoAtalhosPc07.PosicoesAtalhos!["correio"] == new PosicaoAtalho(4, 2),
                "escala, ordem e posições dos atalhos gravadas no PC 07");
            var terminalPc07 = Campo<Janela>("_janTerminal");
            terminalPc07.RestaurarModo(ModoJanela.Livre); await Quadros();
            terminalPc07.Position = new Vector2(37, 41);
            terminalPc07.Size = new Vector2(555, 333);
            terminalPc07.AjustarNaArea(); await Quadros();
            Chamar("GuardarDesktop");
            var salva = Computadores.Estado(_e.Mundo, MaquinaId.Pc07Lab).Janelas["Terminal"];
            Exigir(salva.X == 37 && salva.Y == 41 && salva.Largura == 555 && salva.Altura == 333 && salva.Modo == (int)ModoJanela.Livre,
                "posição e dimensões do PC 07 gravadas por computador");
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
            await AbrirLinkCorreio(CorreioInstitucional.IdDivulgacaoExtensao, "Ler edital");
            Exigir(_e.Computador == MaquinaId.Pc07Lab && Campo<Janela>("_janNavegador").Ativa
                && Campo<LineEdit>("_enderecoWeb").Text == CorreioInstitucional.UrlExtensao
                && Computadores.Estado(_e.Mundo, MaquinaId.Pc).Navegacao.Count == 0,
                "link da divulgação abre navegador na estação atual sem mudar o PC pessoal");
            Campo<Button>("_acaoWeb").EmitSignal(Button.SignalName.Pressed); await Quadros();
            Exigir(Campo<LineEdit>("_enderecoWeb").Text.EndsWith("/extensao/revisao")
                && _e.Mundo.Web.Servicos[InstituicaoWeb.Colegio].Inscricoes.Count == 0,
                "preparar inscrição abre revisão sem enviar");
            Chamar("NavegarWeb", "http://colegio.sistemas/extensao"); await Quadros();
            Exigir(_e.Mundo.Web.Servicos[InstituicaoWeb.Colegio].Inscricoes.Count == 0, "voltar ao edital não envia candidatura");
            Campo<Button>("_acaoWeb").EmitSignal(Button.SignalName.Pressed); await Quadros();
            Campo<Button>("_acaoWeb").EmitSignal(Button.SignalName.Pressed); await Quadros();
            Exigir(Campo<RichTextLabel>("_paginaWeb").Text.Contains("Inscrição registrada"), "confirmar inscrição pelo navegador altera o serviço institucional");
            var protocoloInicial = _e.Mundo.Web.Servicos[InstituicaoWeb.Colegio].Inscricoes.Values.Single().Protocolo;
            Exigir(Campo<Label>("_statusWeb").Text.Contains(protocoloInicial), "confirmação exibe o protocolo da inscrição");
            Exigir(Partida.Atual.Dia.Rotina.Caixa.Single(x => x.Id == CorreioInstitucional.IdConfirmacaoExtensao).Corpo.Contains(protocoloInicial),
                "inscrição aceita produz confirmação com protocolo antes da gravação do save");
            await AbrirLinkCorreio(CorreioInstitucional.IdConfirmacaoExtensao, "Consultar comprovante");
            Exigir(Campo<RichTextLabel>("_paginaWeb").Text.Contains("Inscrição registrada"), "link da confirmação consulta o comprovante");
            Foto("navegador-colegio");
            foreach (var site in WebSimulada.Sites)
            {
                Chamar("NavegarWeb", "http://" + site.Host); await Quadros(8);
                Exigir(Campo<HBoxContainer>("_assinaturaInstitucionalWeb").Visible
                    && Campo<TextureRect>("_simboloInstitucionalWeb").Texture is not null,
                    "portal carrega identidade própria: " + site.Nome);
            }
            Chamar("NavegarWeb", "http://colegio.sistemas/extensao"); await Quadros();
            _e.Fechar(); _e.Abrir(MaquinaId.Pc05Lab); await Quadros();
            var pc05 = Computadores.Estado(_e.Mundo, MaquinaId.Pc05Lab);
            Exigir(!pc05.Escuro && pc05.Fundo == "cabos" && pc05.Usuario is null, "PC 05 mantém aparência e sessão próprias");
            Exigir(pc05.Escala == 100 && Campo<Control>("_raiz").Scale.IsEqualApprox(Vector2.One)
                && (pc05.AtalhosDesktop is null || pc05.AtalhosDesktop.SequenceEqual(new[] { "terminal", "arquivos", "navegador" }))
                && Campo<System.Collections.Generic.List<string>>("_atalhosDesktop").SequenceEqual(new[] { "terminal", "arquivos", "navegador" }),
                "PC 05 não herda escala nem atalhos personalizados do PC 07");
            Exigir(Campo<MaquinaId>("_maquinaArquivos") == MaquinaId.Pc05Lab && !Campo<TextEdit>("_editor").Text.Contains("PC 07"), "PC 05 não herda arquivo nem rascunho do PC 07");
            var terminalPc05 = Campo<Janela>("_janTerminal");
            var janelasPc05 = Computadores.Estado(_e.Mundo, MaquinaId.Pc05Lab).Janelas;
            var herdouPc07 = janelasPc05.TryGetValue("Terminal", out var salvaPc05)
                && (salvaPc05.X != 0 || salvaPc05.Y != 0 || salvaPc05.Largura != 760 || salvaPc05.Altura != 440 || salvaPc05.Modo != (int)ModoJanela.Livre);
            Exigir(terminalPc05.Modo == ModoJanela.Livre && terminalPc05.Position.IsEqualApprox(Vector2.Zero)
                && terminalPc05.Size.IsEqualApprox(new Vector2(760, 440)) && !herdouPc07,
                "PC 05 não herda posição, dimensões nem encaixe do PC 07");
            Exigir(Campo<LineEdit>("_enderecoWeb").Text == "", "histórico do navegador não vaza para PC 05");
            Exigir(Campo<Label>("_contextoEstacao").Text.Contains("PC 05") && Campo<Label>("_contextoEstacao").Text.Contains("Sessão visitante")
                && Campo<System.Collections.Generic.List<OptionButton>>("_seletores")[0].GetItemText(Campo<System.Collections.Generic.List<OptionButton>>("_seletores")[0].Selected).StartsWith("Local:"),
                "trocar de estação atualiza identificação, sessão e rótulo local do seletor");
            Foto("pc05-independente");
            _e.Fechar();
            Exigir(Partida.Atual.IrPara(Local.Quarto), "mapa aceita voltar ao quarto");
            await Cena(Local.Quarto);
            _e.Abrir(); await AbrirLinkCorreio(CorreioInstitucional.IdConfirmacaoExtensao, "Consultar comprovante");
            Exigir(Campo<RichTextLabel>("_paginaWeb").Text.Contains("Inscrição registrada")
                && Campo<Container>("_secoesWeb").FindChildren("*", "Label", true, false).OfType<Label>().Any(l => l.Text.Contains(protocoloInicial)),
                "computador pessoal consulta o mesmo protocolo da inscrição");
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
            Exigir(Campo<Label>("_resumoCorreio").Text == "Sessão visitante"
                && !Campo<RichTextLabel>("_paginaWeb").Text.Contains("Inscrição registrada")
                && !Campo<Button>("_acaoWeb").Visible
                && WebSimulada.Consultar(_e.Mundo, MaquinaId.Pc07Lab, "http://colegio.sistemas/extensao").Corpo.Contains("Entre com sua conta"),
                "sair da conta retira acesso a dados pessoais e mantém o edital público");
            Chamar("AlternarConta"); await Quadros();
            _e.Fechar();
            Exigir(Partida.Atual.GetNode<SaveJogo>("SaveJogo").Gravar(Partida.Atual.Estado), "save completo gravado para outro processo");
            GD.Print($"DESKTOP OK: {_checagens} verificações de contextos e cenas reais");
            Partida.Atual.Encerrar(0);
        }
        catch (Exception ex) { GD.PushError(ex.ToString()); Partida.Atual.Encerrar(1); }
    }
}
