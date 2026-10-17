using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using Godot;
using Manguinhos.Jogo;
using Manguinhos.Motor;

public partial class TesteDesktop
{
    static IEnumerable<Node> Descendentes(Node n) => n.GetChildren().SelectMany(f => new[] { f }.Concat(Descendentes(f)));
    static IEnumerable<string> TextosPapo(Node n) => Descendentes(n).Select(f => f is Label l ? l.Text : f is Button b ? b.Text : "");
    async Task VerificarPapo()
    {
        var celular = Partida.Atual.Celular;
        var flags = BindingFlags.Instance | BindingFlags.NonPublic;
        var contextoCelular = (ContextoCelular)typeof(Celular).GetField("_contexto", flags)!.GetValue(celular)!;
        var papoPc = Campo<AppPapo>("_papoPc");
        var corpoPc = Campo<VBoxContainer>("_corpoPapo");
        var janelaPapo = Campo<Janela>("_janPapo");
        Conferir(janelaPapo.Titulo == "Papo", "desktop apresenta o app como Papo");
        Conferir(ReferenceEquals(papoPc.Leituras, celular.Papo.Leituras), "PC e celular compartilham marcadores de leitura");
        Chamar("AbrirPapo", ""); await Quadros();
        foreach (var contato in new[] { "Cobra", "Gráfica do bairro", "Professora do laboratório", "Mãe" })
            Conferir(Descendentes(corpoPc).OfType<Button>().Any(b => b.Text.Contains(contato)), "Papo do PC inclui " + contato);
        Foto("papo-contatos");
        Chamar("AbrirPapo", AppPapo.Grafica); await Quadros();
        Descendentes(corpoPc).OfType<Button>().First(b => b.Text == "Organizar a visita").EmitSignal(Button.SignalName.Pressed);
        await Quadros();
        Conferir(Partida.Atual.Passos.Resposta == "organizar", "resposta à gráfica pelo PC altera o estado compartilhado");
        _e.Fechar();
        typeof(Celular).GetField("_aviso", flags)!.SetValue(celular, null);
        celular.Abrir();
        typeof(Celular).GetMethod("AbrirApp", flags)!.Invoke(celular, new object?[] { "papo", AppPapo.Grafica }); await Quadros();
        var corpoCelular = (VBoxContainer)typeof(Celular).GetField("_corpo", flags)!.GetValue(celular)!;
        Conferir(TextosPapo(corpoCelular).Contains(Narrativa.RespostasGrafica[0].Texto), "resposta escolhida no PC aparece no celular");
        Conferir(!Descendentes(corpoCelular).OfType<Button>().Any(b => b.Text == "Organizar a visita"), "celular não oferece novamente uma resposta já dada no PC");
        celular.Fechar(); _e.Abrir(); Chamar("AbrirPapo", AppPapo.Cobra); await Quadros();
        var geracao = _e.Mundo.Geracao;
        var entradaPc = Descendentes(corpoPc).OfType<LineEdit>().Single();
        entradaPc.Text = "Mensagem enviada no PC"; entradaPc.EmitSignal(LineEdit.SignalName.TextSubmitted, entradaPc.Text);
        await ToSignal(GetTree().CreateTimer(1.1), SceneTreeTimer.SignalName.Timeout); await Quadros();
        Conferir(_e.Mundo.Cobra.Historico.Any(m => m.Texto == "Mensagem enviada no PC" && m.Canal == CanalCobra.Pc), "envio no desktop registra o canal PC");
        _e.Fechar(); celular.Abrir();
        typeof(Celular).GetMethod("AbrirApp", flags)!.Invoke(celular, new object?[] { "papo", AppPapo.Cobra }); await Quadros();
        Conferir(TextosPapo(corpoCelular).Contains("Mensagem enviada no PC"), "mensagem do PC aparece na conversa do celular");
        Conferir(TextosPapo(corpoCelular).Contains("no PC"), "celular identifica a origem da mensagem do desktop");
        var entradaCelular = Descendentes(corpoCelular).OfType<LineEdit>().Single();
        entradaCelular.Text = "Mensagem enviada no celular"; entradaCelular.EmitSignal(LineEdit.SignalName.TextSubmitted, entradaCelular.Text);
        await ToSignal(GetTree().CreateTimer(1.1), SceneTreeTimer.SignalName.Timeout); await Quadros();
        celular.Fechar(); _e.Abrir(); Chamar("AbrirPapo", AppPapo.Cobra); await Quadros();
        Conferir(TextosPapo(corpoPc).Contains("Mensagem enviada no celular"), "mensagem do celular aparece na conversa do PC");
        Conferir(TextosPapo(corpoPc).Contains("pelo celular"), "PC identifica a origem da mensagem do celular");
        Conferir(_e.Mundo.Cobra.Historico.Count(m => m.Texto == "Mensagem enviada no PC") == 1 && _e.Mundo.Cobra.Historico.Count(m => m.Texto == "Mensagem enviada no celular") == 1, "sincronização não duplica mensagens");
        Conferir(_e.Mundo.Geracao == geracao, "conversa não altera a geração técnica");
        var entradaRascunho = Descendentes(corpoPc).OfType<LineEdit>().Single();
        entradaRascunho.Text = "Rascunho ainda não enviado";
        entradaRascunho.EmitSignal(LineEdit.SignalName.TextChanged, entradaRascunho.Text);
        Chamar("AtualizarPapo", true); await Quadros();
        Conferir(Descendentes(corpoPc).OfType<LineEdit>().Single().Text == "Rascunho ainda não enviado", "atualizar conversa preserva o rascunho do desktop");
        Foto("papo-cobra");
        janelaPapo.Visible = false; await Quadros();
        var ultimaLida = papoPc.Leituras.UltimaCobra;
        _e.Aplicar(new Acao.FalarComCobra("Nova mensagem com Papo escondido", CanalCobra.Celular)); await Quadros();
        Conferir(papoPc.Leituras.UltimaCobra == ultimaLida, "janela escondida não marca mensagem como lida");
        Chamar("AbrirPapo", AppPapo.Cobra); await Quadros();
        Conferir(celular.Papo.Leituras.UltimaCobra == _e.Mundo.Cobra.Historico.Last().Id, "leitura no PC atualiza o marcador do celular");
        var dia = Partida.Atual.Dia;
        dia.Restaurar(dia.Rotina.Avancar(Math.Max(0, 12 * 60 - dia.Rotina.Minuto), _e.Mundo)); await Quadros();
        Conferir(dia.Rotina.Caixa.Any(m => m.De == AppPapo.RemetenteMae && !m.Lida), "recado da mãe chega à mesma agenda");
        Chamar("AbrirPapo", AppPapo.Mae); await Quadros();
        Conferir(dia.Rotina.Caixa.Where(m => m.De == AppPapo.RemetenteMae).All(m => m.Lida), "ler a mãe no PC marca os recados no celular");
        Conferir(TextosPapo(corpoPc).Contains(dia.Rotina.Caixa.First(m => m.De == AppPapo.RemetenteMae).Corpo), "PC mostra o mesmo texto da mãe");
        Chamar("AbrirPapo", AppPapo.Professora); await Quadros();
        Conferir(TextosPapo(corpoPc).Contains("Nenhuma mensagem ainda."), "professora aparece com o mesmo estado vazio do celular");
        Chamar("AbrirPapo", ""); await Quadros();
        Conferir(celular.Papo.Selo(contextoCelular) == papoPc.Selo(Campo<ContextoCelular>("_contextoPapoPc")), "selos de não lidas são iguais nos dois dispositivos");
        Foto("papo-contatos-final");
        janelaPapo.Visible = false;
    }
}
