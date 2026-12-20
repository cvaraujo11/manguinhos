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
    static readonly BindingFlags FlagsCel = BindingFlags.Instance | BindingFlags.NonPublic;

    static object? CampoCel(Celular cel, string nome) => typeof(Celular).GetField(nome, FlagsCel)!.GetValue(cel);
    static void DefinirCel(Celular cel, string nome, object? valor) => typeof(Celular).GetField(nome, FlagsCel)!.SetValue(cel, valor);
    static object? ChamarCel(Celular cel, string nome, params object?[] args) => typeof(Celular).GetMethod(nome, FlagsCel)!.Invoke(cel, args);

    async Task VerificarCelularM526()
    {
        var partida = Partida.Atual;
        var cel = partida.Celular;
        var dia = partida.Dia;
        var sons = partida.Sons;
        var apps = (List<AppCelular>)CampoCel(cel, "_apps")!;
        var corpo = (VBoxContainer)CampoCel(cel, "_corpo")!;
        var rolagem = (ScrollContainer)CampoCel(cel, "_rolagem")!;
        var aparelho = (Control)CampoCel(cel, "_aparelho")!;
        var notificacao = (NotificacaoBorda)CampoCel(cel, "_notificacao")!;
        var ctx = (ContextoCelular)CampoCel(cel, "_contexto")!;

        // 4.2 — Ordem e cadastro dos seis aplicativos (sem duplicar E-mail/Correio ou Horário/agenda)
        Conferir(string.Join(",", apps.Select(a => a.Id)) == "papo,chamados,mapa,email,horario,som",
            "M5.2.6: seis aplicativos registrados na ordem esperada");
        Conferir(apps.Select(a => a.Id).Distinct().Count() == 6,
            "M5.2.6: sem IDs duplicados no cadastro do celular");

        // Preserva estado de opções para restaurar ao final
        var somAnt = Opcoes.Atual.SomCelular;
        var vibAnt = Opcoes.Atual.VibracaoCelular;
        var redAnt = Opcoes.Atual.ReduzirMovimento;
        var tecCelAnt = Opcoes.Atual.Teclas["celular"];
        var tecChaAnt = Opcoes.Atual.Teclas["chamados"];
        var oriAnt = Opcoes.Atual.Orientacoes;
        Opcoes.Atual.SomCelular = true;
        Opcoes.Atual.VibracaoCelular = true;
        Opcoes.Atual.ReduzirMovimento = false;
        Opcoes.Atual.Orientacoes = true;

        // 4.5 — Recentes começa vazio após Reiniciar
        cel.Reiniciar();
        cel.Abrir();
        await Quadros(3);
        Conferir(cel.Recentes.Count == 0, "M5.2.6: Recentes inicia vazio após Reiniciar");
        ChamarCel(cel, "AlternarRecentes");
        await Quadros(2);
        Conferir(cel.MostrandoRecentes, "M5.2.6: botão Recentes abre a lista de recentes");
        Conferir(Descendentes<Label>(corpo).Any(l => l.Text.Contains("Nenhum aplicativo aberto recentemente")),
            "M5.2.6: Recentes vazio exibe mensagem orientativa");

        // 4.1 — Tela inicial, foco acessível e ausência de duplicação do HUD
        ChamarCel(cel, "IrParaInicio");
        await Quadros(2);
        Conferir(Descendentes<Button>(corpo).Any(b => b.Name == "BotaoCentralInicio"),
            "M5.2.6: Início mantém acesso compacto à Central de notificações");
        Conferir(!Descendentes<Label>(corpo).Any(l => l.Text.Contains("Reputação") || l.Text.Contains("Levantar (Esc)")),
            "M5.2.6: Início não duplica HUD do jogo (sem Reputação ou Levantar)");
        foreach (var app in apps)
        {
            var iconeBtn = Descendentes<Button>(corpo).FirstOrDefault(b => b.Name == "Icone_" + app.Id);
            Conferir(iconeBtn is not null && iconeBtn.FocusMode == Control.FocusModeEnum.All,
                $"M5.2.6: ícone de {app.Nome} está acessível por teclado");
        }
        var grade = Descendentes<GridContainer>(corpo).First(g => g.Name == "GradeApps");
        var ordemVisual = grade.GetChildren().Select(n => n.Name.ToString()).ToArray();
        Conferir(string.Join(",", ordemVisual) == "App_papo,App_chamados,App_mapa,App_email,App_horario,App_som",
            "M5.2.6: ordem visual e de foco da grade acompanha o cadastro");

        // 4.3 — Mensagens não lidas vs chamados novos (sem consumir ao abrir Início/Recentes)
        var rotinaBase = Rotina.Nova(AgendaHomelab.Itens, partida.Mundo).ConcluirTutorial(partida.Mundo);
        dia.Restaurar(rotinaBase.Avancar(4 * 60 + 5, partida.Mundo));
        partida.Aplicar(new Acao.FalarComCobra("Mensagem inicial para selo.", CanalCobra.Celular));
        await Quadros(2);
        var papo = apps.First(a => a.Id == "papo");
        var email = apps.First(a => a.Id == "email");
        var chamadosApp = apps.First(a => a.Id == "chamados");
        var seloPapoAntes = papo.Selo(ctx);
        var seloEmailAntes = email.Selo(ctx);
        var seloChamadosAntes = chamadosApp.Selo(ctx);
        Conferir(seloPapoAntes > 0 && seloEmailAntes > 0 && seloChamadosAntes > 0,
            "M5.2.6: pendências distintas disponíveis em Papo, E-mail e Chamados");
        Conferir(papo.CorSelo != chamadosApp.CorSelo && papo.DescricaoSelo(seloPapoAntes) != chamadosApp.DescricaoSelo(seloChamadosAntes),
            "M5.2.6: não lidas e chamados novos diferem por cor e texto");
        ChamarCel(cel, "AlternarRecentes");
        await Quadros(2);
        ChamarCel(cel, "IrParaInicio");
        await Quadros(2);
        Conferir(papo.Selo(ctx) == seloPapoAntes && email.Selo(ctx) == seloEmailAntes && chamadosApp.Selo(ctx) == seloChamadosAntes,
            "M5.2.6: abrir Início e Recentes não consome mensagens nem chamados");
        // Notificação de borda deve sumir imediatamente ao abrir o celular (sem vazar atrás do aparelho)
        cel.Fechar();
        notificacao.Mostrar("Papo", "chat-bubble", TemaCelular.Ok, "Teste", "Aviso de borda");
        await Quadros(1);
        Conferir(notificacao.Visible, "M5.2.6: notificação de borda aparece com o celular guardado");
        cel.Abrir();
        await Quadros(1);
        Conferir(!notificacao.Visible, "M5.2.6: notificação de borda fecha imediatamente ao abrir o celular");

        // 4.5 — Ordem de Recentes por uso efetivo e sem alteração em segundo plano
        cel.AbrirAppExterna("email", null);
        await Quadros(2);
        cel.AbrirAppExterna("mapa", null);
        await Quadros(2);
        cel.AbrirAppExterna("email", null);
        await Quadros(2);
        Conferir(string.Join(",", cel.Recentes.Take(2)) == "email,mapa" && cel.Recentes.Count(id => id == "email") == 1,
            "M5.2.6: Recentes ordena por uso efetivo com uma entrada por app");
        var ordemRecentesAntes = string.Join(",", cel.Recentes);
        dia.Restaurar(dia.Rotina.Avancar(5, partida.Mundo));
        await Quadros(2);
        Conferir(string.Join(",", cel.Recentes) == ordemRecentesAntes,
            "M5.2.6: atualização de minuto em segundo plano não reordena Recentes");

        // 4.6 — Leitura segura, recuperação de destino inválido e rascunho no Papo
        cel.AbrirAppExterna("papo", "contato-inexistente");
        await Quadros(2);
        Conferir(Descendentes<Label>(corpo).Any(l => l.Text.Contains("Conversa indisponível")),
            "M5.2.6: Papo recupera contato inválido com aviso claro");
        cel.AbrirAppExterna("email", "email-inexistente");
        await Quadros(2);
        Conferir(Descendentes<Label>(corpo).Any(l => l.Text.Contains("E-mail indisponível")),
            "M5.2.6: E-mail recupera mensagem inexistente com aviso claro");
        cel.AbrirAppExterna("chamados", "chamado-inexistente");
        await Quadros(2);
        Conferir(Descendentes<Label>(corpo).Any(l => l.Text.Contains("Chamado indisponível")),
            "M5.2.6: Chamados recupera ID inválido com aviso claro");

        // Leitura adiada da Mãe cancelada se sair imediatamente
        var maeNaoLida = dia.Rotina.Caixa.FirstOrDefault(m => m.De == AppPapo.RemetenteMae && !m.Lida);
        if (maeNaoLida is not null)
        {
            cel.AbrirAppExterna("papo", AppPapo.Mae);
            ChamarCel(cel, "IrParaInicio"); // sai no mesmo quadro antes do CallDeferred
            await Quadros(3);
            Conferir(!dia.Rotina.Caixa.First(m => m.Id == maeNaoLida.Id).Lida,
                "M5.2.6: sair da conversa da Mãe no mesmo quadro não consome leitura indevida");
        }

        // Roteamento da Central para e-mail (correção do bug que abria chamados)
        var emailReal = dia.Rotina.Caixa.First(m => m.De != AppPapo.RemetenteMae && !m.Lida);
        var avisoEmail = new Aviso(dia.Rotina.Minuto, TipoAviso.Mensagem, $"{emailReal.De} · {emailReal.Assunto}",
            DestinoApp: IntegracaoApps.AppCorreio, DestinoId: emailReal.Id);
        var abrirDestinoCentral = typeof(Central).GetMethod("AbrirDestino", FlagsCel)!;
        abrirDestinoCentral.Invoke(partida.CentralAvisos, new object[] { avisoEmail });
        await Quadros(3);
        Conferir(cel.AppAtualId == "email" && Descendentes<Label>(corpo).Any(l => l.Text.Contains(emailReal.Assunto)),
            "M5.2.6: aviso de e-mail pela Central abre E-mail no item exato");
        Conferir(dia.Rotina.Caixa.First(m => m.Id == emailReal.Id).Lida,
            "M5.2.6: abrir e-mail visível marca a mensagem como lida");

        // Preservação de rascunho no Papo
        cel.AbrirAppExterna("papo", AppPapo.Cobra);
        await Quadros(2);
        var entradaPapo = Descendentes<LineEdit>(corpo).Single();
        entradaPapo.Text = "Rascunho persistente M526";
        entradaPapo.EmitSignal(LineEdit.SignalName.TextChanged, entradaPapo.Text);
        cel.AbrirAppExterna("horario", null);
        await Quadros(2);
        cel.Fechar();
        cel.Abrir();
        await Quadros(2);
        Conferir(cel.AppAtualId == "horario", "M5.2.6: reabrir normalmente retoma o último app");
        ChamarCel(cel, "AbrirOuRetomarApp", "papo");
        await Quadros(2);
        Conferir(Descendentes<LineEdit>(corpo).Single().Text == "Rascunho persistente M526",
            "M5.2.6: alternar app e reabrir preserva rascunho e conversa no Papo");

        // 4.4 — Navegação com origem (Chamados -> Mapa -> Voltar, Esc sem abrir pausa)
        var chamadoPortal = dia.Rotina.Chamados.First(c => c.Id == AgendaHomelab.ChamadoPortal);
        dia.Aceitar(chamadoPortal.Id);
        cel.AbrirAppExterna("chamados", chamadoPortal.Id);
        await Quadros(2);
        var geracaoAntes = partida.Mundo.Geracao;
        var xpAntes = dia.Rotina.Experiencia;

        // 4.8 — Prioridade do chamado ativo e tentativa de conclusão sem requisitos
        var ativo = Celular.ResolverChamadoAtivo(dia.Rotina, out var ehFixado);
        Conferir(ativo?.Id == chamadoPortal.Id && ehFixado,
            "M5.2.6: chamado fixado em andamento tem prioridade na resolução do ativo");
        var btnMapaRapido = Descendentes<Button>(corpo).First(b => b.Text == "Ver no Mapa");
        btnMapaRapido.EmitSignal(Button.SignalName.Pressed);
        await Quadros(2);
        Conferir(cel.AppAtualId == "mapa", "M5.2.6: ação rápida abre Mapa sem viajar");
        Conferir(partida.Mundo.Local == Local.Quarto, "M5.2.6: consultar Mapa não inicia deslocamento");

        // 4.7 — Consultar local fechado vs aberto no Mapa
        var btnConsultarCol = Descendentes<Button>(corpo).First(b => b.Name == "Consultar_colegio");
        btnConsultarCol.EmitSignal(Button.SignalName.Pressed);
        await Quadros(2);
        Conferir(Descendentes<Label>(corpo).Any(l => l.Text.Contains("Consultando · Colégio Imperial")),
            "M5.2.6: Consultar destaca o local e exibe detalhes sem viajar");
        var btnIrCol = Descendentes<Button>(corpo).First(b => b.Name == "Ir_colegio");
        Conferir(btnIrCol.Disabled, "M5.2.6: viagem para local fechado fica desabilitada");

        // Retorno ao chamado via Esc (sem abrir MenuPausa)
        cel._UnhandledInput(new InputEventKey { Keycode = Key.Escape, Pressed = true });
        await Quadros(2);
        Conferir(cel.AppAtualId == "mapa", "M5.2.6: primeiro Esc sai do modo consulta do Mapa");
        cel._UnhandledInput(new InputEventKey { Keycode = Key.Escape, Pressed = true });
        await Quadros(2);
        Conferir(cel.AppAtualId == "chamados" && Descendentes<Label>(corpo).Any(l => l.Text.Contains(chamadoPortal.Titulo)),
            "M5.2.6: Esc volta à origem exata em Chamados");
        Conferir(!((CanvasLayer)typeof(Partida).GetField("_menuPausa", FlagsCel)!.GetValue(partida)!).Visible,
            "M5.2.6: Esc no celular não abre o Menu de Pausa");

        // Tenta comprovar sem requisitos (recusado, sem XP, sem alterar geração)
        var btnComprovar = Descendentes<Button>(corpo).First(b => b.Text == "Comprovar");
        btnComprovar.EmitSignal(Button.SignalName.Pressed);
        await Quadros(2);
        Conferir(dia.Rotina.Experiencia == xpAntes && dia.Rotina.Chamados.First(c => c.Id == chamadoPortal.Id).Estado == EstadoChamado.EmAndamento,
            "M5.2.6: comprovar sem requisitos recusa conclusão e não concede XP");
        Conferir(partida.Mundo.Geracao == geracaoAntes,
            "M5.2.6: ações visuais e recusa no celular não alteram Geracao técnica");

        // 4.7 — Horário com prazo clicável e retorno à origem
        var btnHorarioRapido = Descendentes<Button>(corpo).First(b => b.Text == "Ver no Horário");
        btnHorarioRapido.EmitSignal(Button.SignalName.Pressed);
        await Quadros(2);
        Conferir(cel.AppAtualId == "horario", "M5.2.6: ação rápida abre Horário destacado no chamado");
        Conferir(Descendentes<Label>(corpo).Any(l => l.Text.Contains("Funcionamento dos locais")),
            "M5.2.6: Horário exibe funcionamento real dos locais");

        // Atalho remapeado de Chamados e Celular + bloqueio
        Opcoes.Atual.Teclas["celular"] = Key.V;
        Opcoes.Atual.Teclas["chamados"] = Key.K;
        Entradas.Registrar();
        cel.Fechar();
        Conferir(Input.MouseMode == Input.MouseModeEnum.Captured, "M5.2.6: fechar celular devolve MouseMode Captured");
        cel._UnhandledInput(new InputEventKey { PhysicalKeycode = Key.K, Keycode = Key.K, Pressed = true });
        await Quadros(2);
        Conferir(cel.Aberto && cel.AppAtualId == "chamados", "M5.2.6: atalho remapeado abre Chamados no celular");
        cel.Fechar();
        partida.BloquearCelular(this, () => true);
        cel.AbrirAppExterna("papo", AppPapo.Cobra);
        await Quadros(1);
        Conferir(!cel.Aberto, "M5.2.6: AbrirAppExterna respeita CelularBloqueado");
        partida.BloquearCelular(this, () => false);

        // 4.9 — Rolagem preservada no Papo ao receber mensagem lendo histórico
        cel.AbrirAppExterna("papo", AppPapo.Cobra);
        for (var i = 0; i < 8; i++)
            partida.Aplicar(new Acao.FalarComCobra($"Histórico linha {i + 1}: verificando rolagem.", CanalCobra.Celular));
        await Quadros(4);
        var maxScroll = Math.Max(0, (int)(rolagem.GetVScrollBar().MaxValue - rolagem.Size.Y));
        Conferir(maxScroll > 40, $"M5.2.6: conversa longa gera rolagem observável (max={maxScroll})");
        rolagem.ScrollVertical = 0;
        ChamarCel(cel, "SalvarSessaoAtual");
        partida.Aplicar(new Acao.FalarComCobra("Mensagem chegou com leitor no topo.", CanalCobra.Pc));
        await Quadros(4);
        Conferir(rolagem.ScrollVertical < Math.Max(40, maxScroll / 2),
            $"M5.2.6: mensagem nova preserva leitura do histórico (scroll={rolagem.ScrollVertical}/{maxScroll})");

        // 4.10 — Quatro combinações de som e vibração + persistência + redução de movimento
        var combos = new[]
        {
            (Som: true, Vib: true),
            (Som: true, Vib: false),
            (Som: false, Vib: true),
            (Som: false, Vib: false),
        };
        foreach (var (s, v) in combos)
        {
            Opcoes.Atual.SomCelular = s;
            Opcoes.Atual.VibracaoCelular = v;
            Opcoes.Atual.ReduzirMovimento = false;
            Opcoes.Salvar();
            sons.ReiniciarContadoresAlerta();
            VibracaoCelular.ReiniciarContadores();
            cel.Fechar();
            ChamarCel(cel, "Avisar", "papo", AppPapo.Mae, "Mãe", $"Aviso som={s} vib={v}");
            await Quadros(2);
            Conferir(notificacao.Visible, $"M5.2.6: aviso visual permanece visível (som={s}, vib={v})");
            Conferir(sons.AlertasVibracaoTocados == (s ? 1 : 0),
                $"M5.2.6: som de alerta respeita preferência SomCelular={s}");
            Conferir(VibracaoCelular.PedidosVibracao == (v ? 1 : 0) && VibracaoCelular.Suprimidas == (v ? 0 : 1),
                $"M5.2.6: vibração respeita preferência VibracaoCelular={v}");
        }
        Opcoes.Atual.VibracaoCelular = true;
        Opcoes.Atual.ReduzirMovimento = true;
        VibracaoCelular.ReiniciarContadores();
        VibracaoCelular.Disparar();
        Conferir(VibracaoCelular.PedidosVibracao == 1 && !VibracaoCelular.UltimaRespostaVisualAnimada,
            "M5.2.6: ReduzirMovimento suprime animação de vibração mantendo pedido lógico");
        Conferir(!VibracaoCelular.SuportaHardware,
            "M5.2.6: Linux/VM reporta corretamente ausência de hardware físico de vibração");

        // Persistência de preferências via Opcoes.Carregar
        Opcoes.Atual.SomCelular = false;
        Opcoes.Atual.VibracaoCelular = true;
        Opcoes.Salvar();
        Opcoes.Carregar(GetTree());
        Conferir(!Opcoes.Atual.SomCelular && Opcoes.Atual.VibracaoCelular,
            "M5.2.6: preferências de som e vibração persistem em user://opcoes.cfg");

        // 4.9 — Isolamento entre partidas ao chamar Reiniciar
        cel.Reiniciar();
        cel.Abrir();
        await Quadros(2);
        Conferir(cel.Recentes.Count == 0 && cel.AppAtualId is null,
            "M5.2.6: Reiniciar limpa recentes e app selecionado entre partidas");
        cel.AbrirAppExterna("papo", AppPapo.Cobra);
        await Quadros(2);
        Conferir(Descendentes<LineEdit>(corpo).Single().Text == "",
            "M5.2.6: Reiniciar não transfere rascunho de outra partida");

        // Restaurar opções originais
        Opcoes.Atual.SomCelular = somAnt;
        Opcoes.Atual.VibracaoCelular = vibAnt;
        Opcoes.Atual.ReduzirMovimento = redAnt;
        Opcoes.Atual.Teclas["celular"] = tecCelAnt;
        Opcoes.Atual.Teclas["chamados"] = tecChaAnt;
        Opcoes.Atual.Orientacoes = oriAnt;
        Entradas.Registrar();
        Opcoes.Salvar();
        cel.Fechar();
    }

    async Task VerificarCelularMatriz()
    {
        var partida = Partida.Atual;
        var cel = partida.Celular;
        var dia = partida.Dia;
        var aparelho = (Control)CampoCel(cel, "_aparelho")!;
        var notificacao = (NotificacaoBorda)CampoCel(cel, "_notificacao")!;
        var corpo = (VBoxContainer)CampoCel(cel, "_corpo")!;

        var resolucoes = new[] { (1024, 600), (1920, 1080) };
        foreach (var (largura, altura) in resolucoes)
        {
            GetWindow().Size = new Vector2I(largura, altura);
            await Quadros(5);
            var tag = $"{largura}x{altura}";

            // Verifica independência da escala do MouriscoOS (80%, 100%, 150%)
            cel.Reiniciar();
            var tamanhos = new List<Vector2>();
            foreach (var esc in new[] { 80, 100, 150 })
            {
                Chamar("AplicarEscalaDesktop", esc, false);
                await Quadros(3);
                cel.Abrir();
                await Quadros(3);
                tamanhos.Add(aparelho.Size);
                cel.Fechar();
            }
            Conferir(tamanhos.All(t => t.IsEqualApprox(tamanhos[0])),
                $"M5.2.6 {tag}: escala do MouriscoOS (80/100/150%) não altera dimensões do celular ({tamanhos[0].X:0}x{tamanhos[0].Y:0})");
            GD.Print($"CELULAR MEDIDA {tag}: aparelho={tamanhos[0].X:0}x{tamanhos[0].Y:0} area_corpo={corpo.Size.X:0}x{corpo.Size.Y:0}");
            Chamar("AplicarEscalaDesktop", 100, false);
            await Quadros(2);

            // Início vazio + Recentes vazio (estado limpo sem mensagens da Cobra pendentes)
            typeof(Partida).GetProperty(nameof(Partida.Mundo))!.SetValue(partida, PrimeirosPassos.MundoInicial() with { CaboPcConectado = true });
            partida.MudarPassos(PrimeirosPassos.Novo(partida.Mundo).Pular());
            cel.Reiniciar();
            dia.Restaurar(Rotina.Nova(AgendaHomelab.Itens, partida.Mundo).ConcluirTutorial(partida.Mundo));
            cel.Abrir();
            await Quadros(4);
            Foto($"m526-{tag}-inicio-vazio");
            ChamarCel(cel, "AlternarRecentes");
            await Quadros(3);
            Foto($"m526-{tag}-recentes-vazio");

            // Notificação de borda com celular guardado (aguarda animação concluir)
            cel.Fechar();
            notificacao.Mostrar("Papo", "chat-bubble", TemaCelular.Ok, "Gráfica do bairro", "Consegue dar uma olhada no portal.lab hoje?", vibrar: true);
            await ToSignal(GetTree().CreateTimer(0.55), SceneTreeTimer.SignalName.Timeout);
            await Quadros(2);
            Foto($"m526-{tag}-notificacao-borda");
            notificacao.EsconderImediato();

            // Avança para ter pendências reais + chamado ativo + conversa longa
            dia.Restaurar(dia.Rotina.Avancar(4 * 60 + 5, partida.Mundo));
            var chPortal = dia.Rotina.Chamados.First(c => c.Id == AgendaHomelab.ChamadoPortal);
            dia.Aceitar(chPortal.Id);
            for (var i = 0; i < 6; i++)
                partida.Aplicar(new Acao.FalarComCobra($"Revisão {i + 1}: verificando certificado e hash de portal.lab.", CanalCobra.Celular));
            await Quadros(3);

            cel.Reiniciar();
            cel.Abrir();
            await Quadros(4);
            Foto($"m526-{tag}-inicio-pendencias");

            // Foco visível no ícone do Papo
            var iconePapo = Descendentes<Button>(corpo).First(b => b.Name == "Icone_papo");
            iconePapo.GrabFocus();
            await Quadros(3);
            Foto($"m526-{tag}-papo-foco");

            // Lista do Papo e conversa longa
            cel.AbrirAppExterna("papo", null);
            await Quadros(4);
            Foto($"m526-{tag}-papo-lista");
            cel.AbrirAppExterna("papo", AppPapo.Cobra);
            await Quadros(4);
            Foto($"m526-{tag}-papo-conversa-longa");

            // E-mail lista, detalhe e recuperação de indisponível
            cel.AbrirAppExterna("email", null);
            await Quadros(4);
            Foto($"m526-{tag}-email-lista");
            var emailItem = dia.Rotina.Caixa.First(m => m.De != AppPapo.RemetenteMae);
            cel.AbrirAppExterna("email", emailItem.Id);
            await Quadros(4);
            Foto($"m526-{tag}-email-detalhe");
            cel.AbrirAppExterna("email", "inexistente");
            await Quadros(4);
            Foto($"m526-{tag}-email-indisponivel");

            // Chamados lista e ativo com ações rápidas
            cel.AbrirAppExterna("chamados", null);
            await Quadros(4);
            Foto($"m526-{tag}-chamados-lista");
            cel.AbrirAppExterna("chamados", chPortal.Id);
            await Quadros(4);
            Foto($"m526-{tag}-chamados-ativo");

            // Mapa consultando e Horário com objetivo + prazos
            cel.AbrirAppExterna("mapa", "colegio");
            await Quadros(4);
            Foto($"m526-{tag}-mapa-consultando");
            cel.AbrirAppExterna("horario", chPortal.Id);
            await Quadros(4);
            Foto($"m526-{tag}-horario-objetivo");

            // Som com preferências de alertas
            cel.AbrirAppExterna("som", null);
            await Quadros(4);
            Foto($"m526-{tag}-som-preferencias");

            // Recentes preenchido
            ChamarCel(cel, "AlternarRecentes");
            await Quadros(4);
            Foto($"m526-{tag}-recentes-preenchido");

            cel.Fechar();
            await Quadros(2);
        }
        GD.Print($"M5.2.6 CELULAR OK: {_checagens} verificações");
    }
}
