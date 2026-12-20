using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Manguinhos.Jogo;
using Manguinhos.Motor;

public partial class TesteDesktop
{
    async Task VerificarMentoriaM527()
    {
        var partida = Partida.Atual;
        var cel = partida.Celular;
        var corpoCel = (VBoxContainer)CampoCel(cel, "_corpo")!;
        var corpoPc = Campo<VBoxContainer>("_corpoPapo");
        var papoPc = Campo<Janela>("_janPapo");
        var prefs = PreferenciasDesktop.Atual;

        // Estado limpo com duas recusas para acionar detecção de erro recorrente
        typeof(Partida).GetProperty(nameof(Partida.Mundo))!.SetValue(partida, Homelab.CriarMundo());
        partida.MudarPassos(PrimeirosPassos.Novo(partida.Mundo).Pular());
        var geracao = partida.Mundo.Geracao;
        var avisosAntes = partida.Dia.Rotina.Diario.Itens.Count;
        partida.Aplicar(new Acao.Verificar());
        partida.Aplicar(new Acao.Verificar());
        await Quadros(2);

        // Separação de camadas: mentoria não polui notificações do SO / Central
        Conferir(!partida.Dia.Rotina.Diario.Itens.Skip(avisosAntes).Any(a => a.Texto.Contains("Nível 1") || a.Texto.Contains("Bora pensar")),
            "M5.2.7: mentoria não gera notificações de sistema na Central");

        // Superfície do celular (fecha a estação antes para liberar o bloqueio do aparelho)
        _e.Fechar();
        cel.Reiniciar();
        cel.Abrir();
        cel.AbrirAppExterna("papo", AppPapo.Cobra);
        await Quadros(4);
        Conferir(Descendentes<VBoxContainer>(corpoCel).Any(v => v.Name == "ContextoMentoriaCobra"),
            "M5.2.7: celular exibe contexto da mentoria dentro da conversa da Cobra");
        Conferir(Descendentes<Label>(corpoCel).Any(l => l.Text.Contains("Erro recorrente · 2×")),
            "M5.2.7: celular destaca erro recorrente no cabeçalho da mentoria");
        Conferir(Descendentes<Label>(corpoCel).Any(l => l.Text.Contains("Offline")),
            "M5.2.7: celular indica funcionamento offline da Cobra");
        foreach (var rotulo in new[] { "1 · Orientação", "2 · Conceito", "3 · Investigar", "4 · Guiar", "Confirmar" })
            Conferir(Descendentes<Button>(corpoCel).Any(b => b.Text == rotulo),
                $"M5.2.7: botão de mentoria disponível no celular: {rotulo}");

        // Aciona nível 1 no celular e confere sincronia sem alterar geração
        Descendentes<Button>(corpoCel).First(b => b.Text == "1 · Orientação").EmitSignal(Button.SignalName.Pressed);
        await ToSignal(GetTree().CreateTimer(1.05), SceneTreeTimer.SignalName.Timeout);
        await Quadros(3);
        Conferir(partida.Mundo.Cobra.NivelMentoriaAtual == 1, "M5.2.7: nível 1 registrado no motor pelo celular");
        Conferir(partida.Mundo.Geracao == geracao, "M5.2.7: mentoria no celular não altera Geracao");

        // Capturas do celular em 1024x600 e 1920x1080 (mostra cabeçalho de contexto + conversa)
        var rolCel = (ScrollContainer)CampoCel(cel, "_rolagem")!;
        foreach (var (w, h) in new[] { (1024, 600), (1920, 1080) })
        {
            GetWindow().Size = new Vector2I(w, h);
            await Quadros(3);
            rolCel.ScrollVertical = 0;
            await Quadros(2);
            Foto($"m527-{w}x{h}-celular-cobra");
        }
        cel.Fechar();

        // Superfície do MouriscoOS desktop (Papo) nas 6 combinações da seção 9
        _e.Abrir();
        Chamar("AbrirPapo", AppPapo.Cobra);
        await Quadros(4);
        Conferir(Descendentes<VBoxContainer>(corpoPc).Any(v => v.Name == "ContextoMentoriaCobra"),
            "M5.2.7: desktop exibe contexto da mentoria dentro do Papo");
        Conferir(Descendentes<Label>(corpoPc).Any(l => l.Text.Contains("Computador")),
            "M5.2.7: desktop adapta contexto ao equipamento atual");
        Descendentes<Button>(corpoPc).First(b => b.Text == "2 · Conceito").EmitSignal(Button.SignalName.Pressed);
        await ToSignal(GetTree().CreateTimer(1.05), SceneTreeTimer.SignalName.Timeout);
        await Quadros(4);
        Conferir(partida.Mundo.Cobra.NivelMentoriaAtual == 2, "M5.2.7: nível 2 acionado no PC sincroniza com o mesmo estado");
        Conferir(partida.Mundo.Geracao == geracao, "M5.2.7: mentoria no desktop não altera Geracao");

        var combinacoes = new[]
        {
            (1024, 600, 150, false, "claro"),
            (1024, 600, 150, true, "escuro"),
            (1920, 1080, 80, false, "claro"),
            (1920, 1080, 80, true, "escuro"),
            (1920, 1080, 100, false, "claro"),
            (1920, 1080, 100, true, "escuro"),
        };
        Opcoes.Atual.ReduzirMovimento = true;
        foreach (var (w, h, esc, escuro, tema) in combinacoes)
        {
            GetWindow().Size = new Vector2I(w, h);
            prefs.Alterar(escuro: escuro, texto: 15);
            Chamar("AplicarEscalaDesktop", esc, false);
            foreach (var j in Campo<List<Janela>>("_janelas")) j.Fechar();
            papoPc.Mostrar();
            await PrepararJanelaLivre(papoPc, new Vector2(36, 12), new Vector2(Mathf.Min(640, 880), 420));
            Chamar("AtualizarPapo", true);
            await Quadros(4);
            var barra = papoPc.Acoes.GetParent().GetParent<PanelContainer>();
            var util = 100.0 * (papoPc.Size.Y - 2 - barra.Size.Y) / (papoPc.Size.Y - 2);
            Conferir(barra.Size.Y == 40 && util >= 80.0, $"M5.2.7 {w}x{h}@{esc}%-{tema} papo barra={barra.Size.Y:0} util={util:0.0}%");
            Foto($"m527-{w}x{h}-{esc}-{tema}-papo");
        }
        Chamar("AplicarEscalaDesktop", 100, false);
        _e.Fechar();
        GD.Print($"M5.2.7 MENTORIA OK: {_checagens} verificações");
    }
}
