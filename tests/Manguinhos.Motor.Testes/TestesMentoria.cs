using System.Linq;
using Manguinhos.Motor;

static class TestesMentoria
{
    public static void Registrar(Action<string, Action> teste)
    {
        static void Verdade(bool ok, string msg)
        {
            if (!ok) throw new Exception(msg);
        }

        static void Igual<T>(T esperado, T obtido, string msg = "")
        {
            if (!Equals(esperado, obtido))
                throw new Exception($"{msg}: esperado '{esperado}', obtido '{obtido}'");
        }

        teste("Mentoria M5.2.7: quatro níveis graduais cobrem orientação, conceito, investigação e resolução guiada", () =>
        {
            var m = Homelab.CriarMundo() with
            {
                Local = Local.Grafica,
                Grafica = new EstadoGrafica { IpImpressora = GraficaBairro.IpImpressoraNovo },
            };
            var geracao = m.Geracao;
            var g1 = MentoriaCobra.Montar(m, NivelMentoria.Orientacao, maquina: MaquinaId.PcGrafica);
            var g2 = MentoriaCobra.Montar(m, NivelMentoria.Conceito, maquina: MaquinaId.PcGrafica);
            var g3 = MentoriaCobra.Montar(m, NivelMentoria.Investigacao, maquina: MaquinaId.PcGrafica);
            var g4 = MentoriaCobra.Montar(m, NivelMentoria.ResolucaoGuiada, maquina: MaquinaId.PcGrafica);

            Verdade(g1.Offline && g2.Offline && g3.Offline && g4.Offline, "mentoria deve ser offline");
            Igual("Nível 1 · Orientação", g1.TituloNivel);
            Igual("Nível 2 · Conceito", g2.TituloNivel);
            Igual("Nível 3 · Investigação", g3.TituloNivel);
            Igual("Nível 4 · Resolução guiada", g4.TituloNivel);
            Verdade(g1.Mensagem.Contains("?"), "nível 1 orienta com pergunta");
            Verdade(g2.Mensagem.Contains("CUPS") || g2.Mensagem.Contains("impressora"), "nível 2 explica conceito");
            Verdade(g3.Mensagem.Contains("PC do balcão") || g3.Mensagem.Contains("configuração"), "nível 3 investiga no equipamento");
            Verdade(g4.Mensagem.Contains("1)") && g4.Mensagem.Contains("confirma"), "nível 4 guia passo a passo e pede confirmação");
            Igual(geracao, m.Geracao, "montar mentoria não altera geração");
        });

        teste("Mentoria M5.2.7: progressão automática avança de 1 até 4 sem avançar Geracao", () =>
        {
            var m = Homelab.CriarMundo();
            var geracao = m.Geracao;
            var r1 = Homelab.Aplicar(m, new Acao.PedirMentoriaCobra(CanalCobra.Celular));
            var r2 = Homelab.Aplicar(r1.Mundo, new Acao.PedirMentoriaCobra(CanalCobra.Pc));
            var r3 = Homelab.Aplicar(r2.Mundo, new Acao.PedirMentoriaCobra(CanalCobra.Celular));
            var r4 = Homelab.Aplicar(r3.Mundo, new Acao.PedirMentoriaCobra(CanalCobra.Pc));

            Igual(1, r1.Mundo.Cobra.NivelMentoriaAtual);
            Igual(2, r2.Mundo.Cobra.NivelMentoriaAtual);
            Igual(3, r3.Mundo.Cobra.NivelMentoriaAtual);
            Igual(4, r4.Mundo.Cobra.NivelMentoriaAtual);
            Igual(geracao, r4.Mundo.Geracao, "mentoria não invalida evidências nem avança geração");
            Verdade(r1.Mundo.Cobra.Historico.Count == 2 && r4.Mundo.Cobra.Historico.Count == 8, "histórico compartilhado entre canais");
        });

        teste("Mentoria M5.2.7: registra tentativas anteriores e reconhece erros recorrentes", () =>
        {
            var m = Homelab.CriarMundo();
            var r1 = Homelab.Aplicar(m, new Acao.Verificar());
            var r2 = Homelab.Aplicar(r1.Mundo, new Acao.Verificar());
            var topico = MentoriaCobra.ResolverTopico(r2.Mundo);
            Igual(2, MentoriaCobra.ContarTentativas(r2.Mundo.Cobra, topico), "tentativas acumuladas");
            var rec = MentoriaCobra.ErroMaisRecorrente(r2.Mundo.Cobra, topico);
            Verdade(rec is { Vezes: 2 }, "deve identificar erro recorrente");
            var guia = MentoriaCobra.Montar(r2.Mundo, NivelMentoria.Orientacao);
            Verdade(guia.ErroRecorrente && guia.Mensagem.Contains("2×"), $"mensagem deve citar recorrência: {guia.Mensagem}");
        });

        teste("Mentoria M5.2.7: adapta orientação ao equipamento em uso e preserva contexto", () =>
        {
            var m = Homelab.CriarMundo() with
            {
                Local = Local.Colegio,
                Laboratorio = new EstadoLaboratorio { PontaPc07Ruim = true },
            };
            var r = Homelab.Aplicar(m, new Acao.PedirMentoriaCobra(CanalCobra.Pc, NivelMentoria.Investigacao, Maquina: MaquinaId.Pc07Lab));
            Verdade(r.Saida.Contains("PC 07"), $"deve citar PC 07: {r.Saida}");
            Igual(MaquinaId.Pc07Lab, r.Mundo.Cobra.MaquinaAtiva);
            Igual("PC 07", r.Mundo.Cobra.UltimoEquipamento);
            Igual("lab:CaboPc07", r.Mundo.Cobra.UltimoTopico);
        });

        teste("Mentoria M5.2.7: reconhece solução correta apenas com evidência válida", () =>
        {
            var m = Homelab.CriarMundo();
            var falso = Homelab.Aplicar(m, new Acao.FalarComCobra("Resolvi, pode conferir?", CanalCobra.Celular));
            Verdade(falso.Saida.Contains("Ainda não"), "sem evidência não deve comemorar solução");

            m = Homelab.Aplicar(m, new Acao.Editar(MaquinaId.Servidor, "/etc/portal.conf", "root=/srv/portal\n")).Mundo;
            m = Homelab.Aplicar(m, new Acao.Servico("start")).Mundo;
            m = Homelab.Aplicar(m, new Acao.Comando(MaquinaId.Pc, "curl http://portal.lab")).Mundo;
            var ok = Homelab.Aplicar(m, new Acao.FalarComCobra("Resolvi, deu certo!", CanalCobra.Pc));
            Verdade(!ok.Saida.Contains("Ainda não") && ok.Saida.Contains("validada"), $"deve reconhecer solução real: {ok.Saida}");
            Verdade(ok.Mundo.Cobra.TopicosReconhecidos?.Contains("etapa:Implantacao") == true, "tópico salvo em reconhecidos");
        });

        teste("Mentoria M5.2.7: varia respostas mantendo personalidade e determinismo", () =>
        {
            var m = Homelab.CriarMundo();
            var a = Homelab.Aplicar(m, new Acao.PedirMentoriaCobra(CanalCobra.Celular, NivelMentoria.Orientacao));
            var b = Homelab.Aplicar(a.Mundo, new Acao.PedirMentoriaCobra(CanalCobra.Celular, NivelMentoria.Orientacao));
            Verdade(a.Saida != b.Saida, "duas falas seguidas devem variar a formulação");
            var a2 = Homelab.Aplicar(m, new Acao.PedirMentoriaCobra(CanalCobra.Celular, NivelMentoria.Orientacao));
            Igual(a.Saida, a2.Saida, "mesmo estado deve produzir resposta determinística");
        });

        teste("Mentoria M5.2.7: conversa detecta pedido por conceito e passo a passo offline", () =>
        {
            var m = Homelab.CriarMundo();
            var conceito = Homelab.Aplicar(m, new Acao.FalarComCobra("Me explica o conceito disso", CanalCobra.Celular));
            Verdade(conceito.Saida.Contains("HTTP 200"), $"pedido de conceito: {conceito.Saida}");
            var guiado = Homelab.Aplicar(conceito.Mundo, new Acao.FalarComCobra("Quero um passo a passo guiado", CanalCobra.Pc));
            Verdade(guiado.Saida.Contains("1)"), $"pedido guiado: {guiado.Saida}");
        });

        teste("Mentoria M5.2.7: compatibilidade com save legado sem campos de mentoria", () =>
        {
            var estado = EstadoJogo.Novo();
            var json = Save.Serializar(estado);
            var restaurado = Save.Restaurar(json);
            Verdade(restaurado.Aceito, restaurado.Mensagem);
            var comMentoria = Homelab.Aplicar(estado.Mundo, new Acao.PedirMentoriaCobra(CanalCobra.Celular, NivelMentoria.Conceito, Maquina: MaquinaId.Pc)).Mundo;
            var salvo = Save.Restaurar(Save.Serializar(estado with { Mundo = comMentoria })).Estado!;
            Igual(2, salvo.Mundo.Cobra.NivelMentoriaAtual);
            Igual(MaquinaId.Pc, salvo.Mundo.Cobra.MaquinaAtiva);
            Igual("Computador", salvo.Mundo.Cobra.UltimoEquipamento);
        });
    }
}
