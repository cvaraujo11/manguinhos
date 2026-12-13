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
        camada.AddChild(centro);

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
            if (confirmar)
            {
                partida.Esperar();
                aoContinuar();
                return;
            }
            confirmar = true;
            var rotina = partida.Dia.Rotina;
            var previa = rotina.Esperar(partida.Mundo);
            int Vencidos(Rotina r) => r.Chamados.Count(c => c.Estado == EstadoChamado.Expirado);
            var perdas = Vencidos(previa) - Vencidos(rotina);
            guia.Text = (perdas > 0 ? $"Chamados que vão vencer: {perdas}. Reputação após a espera: {previa.Reputacao}%." : "Nenhum chamado vence nesse intervalo.")
                + "\nEsc cancela e volta ao jogo.";
            esperar.Text = "Confirmar espera";
        }
        BotaoMenu(corpo, "Opções", aoAbrirOpcoes);
        BotaoMenu(corpo, "Créditos e licenças", aoAbrirCreditos);
        BotaoMenu(corpo, "Salvar e sair", () =>
        {
            if (!partida.SalvarESair()) guia.Text = "Não foi possível salvar. Confira o espaço livre e tente novamente.";
        });

        camada.VisibilityChanged += () =>
        {
            if (!camada.Visible) return;
            confirmar = false;
            var r = partida.Dia.Rotina;
            guia.Text = Roteiro(r) + "\n[J] Chamados · [C] Celular";
            esperar.Visible = r.DestinoEspera() is not null && partida.Passos.Concluido;
            esperar.Text = r.DestinoEspera() == Calendario.MinutoDe(Calendario.Segunda, 7)
                ? "Esperar até as 7h" : "Esperar até as 18h";
            subtitulo.Text = $"{Manguinhos.Motor.Homelab.NomeDe(partida.Mundo.Local)} · {partida.Dia.Rotina.Relogio}";
            continuar.CallDeferred(Control.MethodName.GrabFocus);
        };

        return camada;
    }

    public static string Roteiro(Rotina r)
    {
        if (r.PodeEncerrar()) return "Volte ao quarto pelo Mapa. Use E na cama para encerrar a demo e ver seu balanço.";
        if (Calendario.HoraDoDia(r.Minuto) is >= Calendario.HoraDeDormir or < 5 * 60)
            return "Use E na cama do quarto para acordar às 6h30. Confira os prazos antes de dormir.";
        if (r.Dia == Calendario.Sabado)
            return "Sábado · Conheça seu computador. Abra o celular com C e confira os chamados da gráfica. Às 18h, já dá para dormir.";
        if (r.Dia == Calendario.Domingo)
            return "Domingo · Trabalhe no servidor de casa. Confira os objetivos no computador. Durma a partir das 18h para acordar a tempo da prova.";
        if (!r.SimuladoFeito && !r.SimuladoPerdido)
            return "Segunda · Às 7h, vá ao colégio pelo Mapa do celular. Use E no aviso perto da porta do laboratório. A prova começa às 8h, com entrada até 8h15.";
        return (r.SimuladoFeito ? "Prova feita!" : "O portão da prova fechou.") +
            " Confira os chamados do laboratório. A partir das 18h, durma em casa para concluir a demo.";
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
        camada.AddChild(centro);

        var janela = new PanelContainer { CustomMinimumSize = new Vector2(680, 480) };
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
