using System;
using System.Text;
using System.Linq;
using Manguinhos.Motor;
using Godot;

namespace Manguinhos.Jogo;

/// <summary>
/// Menu de pausa (<c>Esc</c> na partida), janela de créditos com as licenças de <c>assets/**/LICENCAS.md</c>,
/// <c>CREDITOS.md</c> e <c>musica/faixas.json</c>, e dicas da tela de carregamento (roadmap.md, M5).
/// </summary>
public static class Menu
{
    public static Button BotaoRecusar(Action aoConfirmar)
    {
        var botao = new Button { Text = "Recusar" };
        var confirmar = false;
        botao.Pressed += () =>
        {
            if (confirmar) { aoConfirmar(); return; }
            confirmar = true;
            botao.Text = "Confirmar recusa";
        };
        return botao;
    }

    public static readonly string[] DicasCarregamento =
    {
        "Dica: observe antes de agir. Ler a configuração ou o estado da interface evita mexer onde não está o defeito.",
        "Dica: pingar o roteador só prova a rede local; para comprovar a internet na gráfica, pingue um endereço externo pelo PC.",
        "Dica: página de teste pelo botão da impressora não passa pela fila do PC — imprima um trabalho de teste pelo terminal.",
        "Dica: regra de firewall sem --permanent some no reload; serviço sem systemctl enable não sobe sozinho depois de um reboot.",
        "Dica: mover arquivos de /root com mv preserva o contexto SELinux antigo; use restorecon para corrigir o rótulo em /srv.",
        "Dica: quando uma verificação for recusada, abra a Cobra — ela explica por que o teste parecia certo mas era um falso sucesso.",
        "Dica: a gráfica abre de segunda a sábado, das 8h às 19h; o laboratório do colégio funciona em dia útil, das 7h às 18h.",
        "Dica: depois de destravar a fila da gráfica sem perder os pedidos dos clientes, a dona libera o acesso remoto na janela Objetivos.",
    };

    /// <summary>Monta o menu de pausa (<c>Esc</c>) com Continuar, Opções, Créditos e Sair.</summary>
    public static CanvasLayer CriarPausa(Partida partida, Action aoContinuar, Action aoAbrirOpcoes, Action aoAbrirCreditos)
    {
        var t = TemaMourisco.EscuroPadrao;
        var camada = new CanvasLayer { Name = "MenuPausa", Layer = 24, Visible = false };
        partida.AddChild(camada);

        var sombra = new ColorRect { Color = new Color(0, 0, 0, 0.65f) };
        sombra.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        camada.AddChild(sombra);

        var centro = new CenterContainer { Theme = t.Montar(16) };
        centro.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        Opcoes.ComRolagem(camada, centro);

        var janela = new PanelContainer { CustomMinimumSize = new Vector2(380, 0) };
        janela.AddThemeStyleboxOverride("panel", t.CaixaJanela());
        centro.AddChild(janela);

        var raiz = new VBoxContainer();
        raiz.AddThemeConstantOverride("separation", 0);
        janela.AddChild(raiz);

        var topo = new PanelContainer { CustomMinimumSize = new Vector2(0, TemaMourisco.AlturaBarraTitulo) };
        topo.AddThemeStyleboxOverride("panel", t.CaixaBarraTitulo());
        raiz.AddChild(topo);
        var titulo = new Label
        {
            Text = "Jogo pausado",
            ThemeTypeVariation = "RotuloTitulo",
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
        };
        topo.AddChild(titulo);

        var margem = new MarginContainer();
        foreach (var lado in new[] { "margin_left", "margin_right" }) margem.AddThemeConstantOverride(lado, 24);
        foreach (var lado in new[] { "margin_top", "margin_bottom" }) margem.AddThemeConstantOverride(lado, 20);
        raiz.AddChild(margem);

        var corpo = new VBoxContainer();
        corpo.AddThemeConstantOverride("separation", 10);
        margem.AddChild(corpo);

        var subtitulo = new Label
        {
            ThemeTypeVariation = "RotuloApagado",
            HorizontalAlignment = HorizontalAlignment.Center,
            AutowrapMode = TextServer.AutowrapMode.WordSmart,
            CustomMinimumSize = new Vector2(320, 0),
        };
        corpo.AddChild(subtitulo);

        var guia = new Label
        {
            CustomMinimumSize = new Vector2(360, 0),
            AutowrapMode = TextServer.AutowrapMode.WordSmart,
        };
        corpo.AddChild(guia);
        var continuar = BotaoMenu(corpo, "Continuar (Esc)", aoContinuar, sugerido: true);
        var confirmar = false;
        var esperar = BotaoMenu(corpo, "");
        esperar.Pressed += Aguardar;
        void Aguardar()
        {
            if ((confirmar || partida.PreviaSono is not null) &&
                !partida.Arquivo.Gravar(partida.Estado, VersaoPartida.AntesDeAvancar))
            {
                guia.Text = "Não foi possível guardar o ponto de retorno. Confira o espaço livre e tente novamente. Esc cancela.";
                return;
            }
            if (partida.PreviaSono is not null)
            {
                partida.ConfirmarSono();
                return;
            }
            if (confirmar)
            {
                partida.Esperar();
                aoContinuar();
                return;
            }
            confirmar = true;
            var rotina = partida.Dia.Rotina;
            var previa = rotina.Esperar(partida.Mundo);
            guia.Text = ResumoTempo(rotina, previa);
            esperar.Text = "Confirmar espera";
        }
        var central = BotaoMenu(corpo, "Central de notificações", () => partida.CentralAvisos.Abrir());
        partida.CentralAvisos.VisibilityChanged += () =>
        {
            if (camada.Visible) central.Text = $"Central de notificações ({partida.Dia.Rotina.Diario.Novos})";
        };
        var salvar = BotaoMenu(corpo, "Salvar agora", () =>
        {
            subtitulo.Text = partida.Arquivo.Gravar(partida.Estado, VersaoPartida.Manual)
                ? $"Cópia manual · espaço {partida.Arquivo.Espaco}\n{partida.Dia.Rotina.Relogio}"
                : partida.Arquivo.Situacao;
        });
        salvar.Name = "SalvarAgora";
        var opcoes = BotaoMenu(corpo, "Opções", aoAbrirOpcoes);
        var creditos = BotaoMenu(corpo, "Créditos e licenças", aoAbrirCreditos);
        var sair = BotaoMenu(corpo, "Salvar e sair", () =>
        {
            if (!partida.SalvarESair()) guia.Text = "Não foi possível salvar. Confira o espaço livre e tente novamente.";
        });

        camada.VisibilityChanged += () =>
        {
            if (!camada.Visible) return;
            confirmar = false;
            var r = partida.Dia.Rotina;
            central.Text = $"Central de notificações ({r.Diario.Novos})";
            central.Visible = salvar.Visible = opcoes.Visible = creditos.Visible = sair.Visible = partida.PreviaSono is null;
            if (partida.PreviaSono is { } sono)
            {
                var fim = sono.Rotina.FimDaDemo;
                titulo.Text = fim ? "Encerrar a demo?" : "Dormir até as 6h30?";
                subtitulo.Text = fim ? "Você verá o balanço dos três dias." : $"{r.Relogio} → {sono.Rotina.Relogio}";
                guia.Text = r.Diario.Balanco(r.Dia).Texto() + "\n" + ResumoTempo(r, sono.Rotina);
                continuar.Text = "Cancelar (Esc)";
                esperar.Visible = true;
                esperar.Text = fim ? "Encerrar e ver balanço" : "Confirmar sono";
                continuar.CallDeferred(Control.MethodName.GrabFocus);
                return;
            }
            titulo.Text = "Jogo pausado";
            continuar.Text = "Continuar (Esc)";
            var historia = JornadaDemo.Atual(r, partida.Mundo, partida.Passos);
            guia.Text = Opcoes.Atual.Orientacoes && historia is not null
                ? $"{historia.Titulo} · {historia.Instrucao}\n[J] Chamados · [C] Celular"
                : "[J] Chamados · [C] Celular";
            guia.Text = Entradas.Instrucao(guia.Text);
            esperar.Visible = r.DestinoEspera() is not null && partida.Passos.Concluido;
            esperar.Text = r.DestinoEspera() == Calendario.MinutoDe(Calendario.Segunda, 7)
                ? "Esperar até as 7h" : "Esperar até as 18h";
            subtitulo.Text = $"{Manguinhos.Motor.Homelab.NomeDe(partida.Mundo.Local)} · {partida.Dia.Rotina.Relogio}\nEspaço {partida.Arquivo.Espaco} · {partida.Arquivo.Situacao}";
            if (partida.GetViewport().GetVisibleRect().Size.X < 920)
                subtitulo.Text += $"\nNível {r.Nivel} · {r.Experiencia} XP";
            continuar.CallDeferred(Control.MethodName.GrabFocus);
        };

        return camada;
    }

    static string ResumoTempo(Rotina antes, Rotina depois)
    {
        var vencem = depois.Chamados.Where(c => c.Estado == EstadoChamado.Expirado &&
            !antes.Chamados.Any(a => a.Id == c.Id && a.Estado == EstadoChamado.Expirado)).ToList();
        var assumidos = vencem.Where(c => antes.Chamados.Any(a => a.Id == c.Id && a.Estado == EstadoChamado.EmAndamento)).ToList();
        var texto = assumidos.Count == 0 ? "Nenhum compromisso vence." :
            $"Compromissos que vencem ({assumidos.Count}): " + string.Join(", ", assumidos.Take(2).Select(c => c.Titulo))
            + (assumidos.Count > 2 ? $" e mais {assumidos.Count - 2}" : "");
        if (vencem.Count > assumidos.Count) texto += $"\nOfertas que expiram sem perda: {vencem.Count - assumidos.Count}.";
        texto += $"\nReputação: {antes.Reputacao}% → {depois.Reputacao}%.";
        if (depois.Dia == Calendario.Segunda && !depois.SimuladoFeito && !depois.SimuladoPerdido)
            texto += "\nSimulado às 8h · entrada até 8h15.";
        return texto + "\nEsc cancela e volta ao jogo.";
    }

    /// <summary>Monta a janela modal de créditos e licenças dos assets e músicas.</summary>
    public static CanvasLayer CriarCreditos(Node dono, Action? aoFechar = null)
    {
        var t = TemaMourisco.EscuroPadrao;
        var camada = new CanvasLayer { Name = "JanelaCreditos", Layer = 26, Visible = false };
        dono.AddChild(camada);

        var sombra = new ColorRect { Color = new Color(0, 0, 0, 0.68f) };
        sombra.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        camada.AddChild(sombra);

        var centro = new CenterContainer { Theme = t.Montar(15) };
        centro.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        Opcoes.ComRolagem(camada, centro);

        var janela = new PanelContainer { CustomMinimumSize = new Vector2(600, 480) };
        janela.AddThemeStyleboxOverride("panel", t.CaixaJanela());
        centro.AddChild(janela);

        var raiz = new VBoxContainer();
        raiz.AddThemeConstantOverride("separation", 0);
        janela.AddChild(raiz);

        var topo = new PanelContainer { CustomMinimumSize = new Vector2(0, TemaMourisco.AlturaBarraTitulo) };
        topo.AddThemeStyleboxOverride("panel", t.CaixaBarraTitulo());
        raiz.AddChild(topo);

        var linhaTopo = new HBoxContainer();
        topo.AddChild(linhaTopo);
        linhaTopo.AddChild(new Control { CustomMinimumSize = new Vector2(28, 0) });
        var titulo = new Label
        {
            Text = "Créditos e licenças",
            ThemeTypeVariation = "RotuloTitulo",
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
            SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
        };
        linhaTopo.AddChild(titulo);
        var fecharTopo = new Button
        {
            Icon = Paleta.Icone("cross"),
            ThemeTypeVariation = "BotaoFechar",
            FocusMode = Control.FocusModeEnum.None,
            CustomMinimumSize = new Vector2(28, 28),
            SizeFlagsVertical = Control.SizeFlags.ShrinkCenter,
        };
        fecharTopo.AddThemeConstantOverride("icon_max_width", 14);
        linhaTopo.AddChild(fecharTopo);

        var margem = new MarginContainer { SizeFlagsVertical = Control.SizeFlags.ExpandFill };
        foreach (var lado in new[] { "margin_left", "margin_right" }) margem.AddThemeConstantOverride(lado, 22);
        foreach (var lado in new[] { "margin_top", "margin_bottom" }) margem.AddThemeConstantOverride(lado, 18);
        raiz.AddChild(margem);

        var corpo = new VBoxContainer { SizeFlagsVertical = Control.SizeFlags.ExpandFill };
        corpo.AddThemeConstantOverride("separation", 12);
        margem.AddChild(corpo);

        var texto = new RichTextLabel
        {
            BbcodeEnabled = false,
            SelectionEnabled = true,
            SizeFlagsVertical = Control.SizeFlags.ExpandFill,
            CustomMinimumSize = new Vector2(620, 340),
            Text = MontarTextoCreditos(),
        };
        texto.AddThemeFontOverride("normal_font", Paleta.AdwaitaSans);
        texto.AddThemeFontSizeOverride("normal_font_size", 15);
        texto.AddThemeColorOverride("default_color", t.Texto);
        corpo.AddChild(texto);

        var rodape = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.End };
        corpo.AddChild(rodape);
        var fechar = new Button { Text = "Fechar", ThemeTypeVariation = "BotaoSugerido" };
        rodape.AddChild(fechar);

        void Fechar()
        {
            camada.Visible = false;
            aoFechar?.Invoke();
        }
        fecharTopo.Pressed += Fechar;
        fechar.Pressed += Fechar;

        camada.VisibilityChanged += () =>
        {
            if (camada.Visible) fechar.CallDeferred(Control.MethodName.GrabFocus);
        };

        return camada;
    }

    static Button BotaoMenu(VBoxContainer pai, string texto, Action? acao = null, bool sugerido = false)
    {
        var b = new Button
        {
            Text = texto,
            CustomMinimumSize = new Vector2(0, 40),
            SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
        };
        if (sugerido) b.ThemeTypeVariation = "BotaoSugerido";
        if (acao is not null) b.Pressed += acao;
        pai.AddChild(b);
        return b;
    }

    static string MontarTextoCreditos()
    {
        var sb = new StringBuilder();
        sb.AppendLine("MANGUINHOS");
        sb.AppendLine("Jogo de operação, diagnóstico de redes e sistemas em português brasileiro.");
        sb.AppendLine("Instituições, marcas, bandas, clubes e personagens são fictícios (MouriscoOS, Colégio Imperial, Gráfica Rápida de Manguinhos).");
        sb.AppendLine();

        sb.AppendLine("MÚSICA DO PLAYER (assets/musica/LICENCAS.md)");
        using (var arq = FileAccess.Open(Musica.Manifesto, FileAccess.ModeFlags.Read))
        {
            if (arq is not null && Json.ParseString(arq.GetAsText()).AsGodotArray() is { } lista)
            {
                foreach (var item in lista)
                {
                    var d = item.AsGodotDictionary();
                    string C(string k) => d.TryGetValue(k, out var v) ? v.AsString() : "";
                    sb.AppendLine($"• {C("titulo")} — {C("artista")} ({C("licenca")}): {C("credito")}");
                }
            }
        }
        sb.AppendLine();

        sb.AppendLine("EFEITOS SONOROS E AMBIENTES (assets/sons/LICENCAS.md)");
        sb.AppendLine("• tecla.wav, clique.wav, porta.wav, vibracao.wav, chamado.wav, ambiente_quarto.wav, ambiente_grafica.wav e ambiente_laboratorio.wav: síntese matemática própria (ferramentas/gerar_sons.py), CC0 1.0.");
        sb.AppendLine();

        sb.AppendLine("FONTES E ÍCONES (assets/CREDITOS.md e fontes/LICENSE.txt)");
        sb.AppendLine("• Adwaita Sans e Adwaita Mono 51.0 — GNOME Project (https://gitlab.gnome.org/GNOME/adwaita-fonts), SIL Open Font License 1.1.");
        sb.AppendLine("• Ícones simbólicos do icon-development-kit — GNOME Design Team / Jakub Steiner (https://gitlab.gnome.org/Teams/Design/icon-development-kit), CC0 1.0.");
        sb.AppendLine();

        sb.AppendLine("MODELOS 3D E TEXTURAS (assets/modelos/**/LICENCAS.md)");
        sb.AppendLine("• Quarto, móveis, gráfica rápida, laboratório e colégio: produção própria com geometria procedural no Blender 5.2.2 LTS e geração/reconstrução assistida por FLUX.1-schnell (Black Forest Labs, Apache 2.0), TRELLIS-image-large (Microsoft, MIT) e FlexiCubes (Apache 2.0).");
        sb.AppendLine("• Pôsteres e bandeira do quarto (Raiz do Jacarezinho Sound, Fusível Queimado, Esporte Clube Amorim): arte e nomes fictícios próprios.");
        sb.AppendLine("• Mapa do Estado do Rio de Janeiro: malha territorial do IBGE (API de Malhas v3), uso livre com citação da fonte.");
        sb.AppendLine("• Furniture Kit 2.0 (Kenney, https://kenney.nl/assets/furniture-kit): CC0 1.0.");
        sb.AppendLine();

        sb.AppendLine("MOTOR E FERRAMENTAS");
        sb.AppendLine("• Godot Engine 4 (.NET) — licença MIT (https://godotengine.org/license).");
        return sb.ToString();
    }
}
