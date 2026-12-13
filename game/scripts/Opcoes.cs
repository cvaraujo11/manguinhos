using System;
using Godot;

namespace Manguinhos.Jogo;

public enum RitmoJogo { Aprendizado, Equilibrado, Simulacao }

/// <summary>
/// Opções do jogador gravadas em <c>user://opcoes.cfg</c>, fora do save da partida (roadmap.md, M5):
/// volumes (Master, Música e Efeitos), sensibilidade do mouse, SSAO e tela cheia.
/// Também cria os buses de áudio <c>Musica</c> e <c>Efeitos</c> ligados ao <c>Master</c> e monta a janela de ajuste.
/// </summary>
public sealed class Opcoes
{
    public const string Caminho = "user://opcoes.cfg";
    public const string BusMaster = "Master";
    public const string BusMusica = "Musica";
    public const string BusEfeitos = "Efeitos";
    const float SensibilidadeBase = 0.0025f;

    public int VolumeMaster { get; set; } = 100;
    public int VolumeMusica { get; set; } = 80;
    public int VolumeEfeitos { get; set; } = 100;
    /// <summary>Escala percentual da sensibilidade do mouse (100% = 0,0025 rad/px).</summary>
    public int Sensibilidade { get; set; } = 100;
    public bool Ssao { get; set; } = true;
    public RitmoJogo Ritmo { get; set; } = RitmoJogo.Equilibrado;
    public double MinutosPorSegundo => Ritmo switch
    {
        RitmoJogo.Aprendizado => .25,
        RitmoJogo.Simulacao => 1,
        _ => .5,
    };
    public bool Orientacoes { get; set; } = true;
    public bool TelaCheia { get; set; }

    public static Opcoes Atual { get; private set; } = new();
    public static event Action? Mudou;

    /// <summary>Sensibilidade em radianos por pixel usada pelo <see cref="Jogador"/>.</summary>
    public static float SensibilidadeMouse => SensibilidadeBase * Mathf.Clamp(Atual.Sensibilidade, 20, 250) / 100f;

    /// <summary>SSAO ativo: respeita <c>-- --sem-ssao</c> na linha de comando para medições de FPS; sem ele, vale a opção.</summary>
    public static bool SsaoAtivo =>
        Array.IndexOf(OS.GetCmdlineUserArgs(), MontagemQuarto.ArgumentoSemSsao) < 0 && Atual.Ssao;

    static Variant Ler(ConfigFile cfg, string secao, string chave, Variant padrao)
    {
        var valor = cfg.GetValue(secao, chave, padrao);
        return valor.VariantType == padrao.VariantType ? valor : padrao;
    }

    /// <summary>Garante os buses Master, Musica e Efeitos, lê <c>user://opcoes.cfg</c> se existir e aplica tudo.</summary>
    public static void Carregar(SceneTree? arvore = null)
    {
        GarantirBuses();
        var lida = new Opcoes();
        var cfg = new ConfigFile();
        if (cfg.Load(Caminho) == Error.Ok)
        {
            lida.VolumeMaster = Math.Clamp(Ler(cfg, "audio", "master", 100).AsInt32(), 0, 100);
            lida.VolumeMusica = Math.Clamp(Ler(cfg, "audio", "musica", 80).AsInt32(), 0, 100);
            lida.VolumeEfeitos = Math.Clamp(Ler(cfg, "audio", "efeitos", 100).AsInt32(), 0, 100);
            lida.Sensibilidade = Math.Clamp(Ler(cfg, "controles", "sensibilidade", 100).AsInt32(), 20, 250);
            var ritmo = Ler(cfg, "jogo", "ritmo", (int)RitmoJogo.Equilibrado).AsInt32();
            if (Enum.IsDefined((RitmoJogo)ritmo)) lida.Ritmo = (RitmoJogo)ritmo;
            lida.Orientacoes = Ler(cfg, "jogo", "orientacoes", true).AsBool();
            lida.Ssao = Ler(cfg, "video", "ssao", true).AsBool();
            lida.TelaCheia = Ler(cfg, "video", "tela_cheia", false).AsBool();
        }
        if (Array.IndexOf(OS.GetCmdlineUserArgs(), MontagemQuarto.ArgumentoSemSsao) >= 0)
            lida.Ssao = false;
        Atual = lida;
        Aplicar(arvore);
        Mudou?.Invoke();
    }

    public static void Salvar()
    {
        var cfg = new ConfigFile();
        cfg.SetValue("audio", "master", Atual.VolumeMaster);
        cfg.SetValue("audio", "musica", Atual.VolumeMusica);
        cfg.SetValue("audio", "efeitos", Atual.VolumeEfeitos);
        cfg.SetValue("controles", "sensibilidade", Atual.Sensibilidade);
        cfg.SetValue("jogo", "ritmo", (int)Atual.Ritmo);
        cfg.SetValue("jogo", "orientacoes", Atual.Orientacoes);
        cfg.SetValue("video", "ssao", Atual.Ssao);
        cfg.SetValue("video", "tela_cheia", Atual.TelaCheia);
        var erro = cfg.Save(Caminho);
        if (erro != Error.Ok) GD.PushWarning($"Opcoes: não deu para gravar {Caminho} ({erro}).");
        Mudou?.Invoke();
    }

    public static void GarantirBuses()
    {
        foreach (var nome in new[] { BusMusica, BusEfeitos })
        {
            if (AudioServer.GetBusIndex(nome) >= 0) continue;
            var indice = AudioServer.BusCount;
            AudioServer.AddBus(indice);
            AudioServer.SetBusName(indice, nome);
            AudioServer.SetBusSend(indice, BusMaster);
        }
    }

    /// <summary>Aplica volumes nos buses, modo de janela e SSAO em qualquer <see cref="WorldEnvironment"/> ativo.</summary>
    public static void Aplicar(SceneTree? arvore = null)
    {
        GarantirBuses();
        AplicarBus(BusMaster, Atual.VolumeMaster);
        AplicarBus(BusMusica, Atual.VolumeMusica);
        AplicarBus(BusEfeitos, Atual.VolumeEfeitos);

        if (DisplayServer.GetName() != "headless")
        {
            var atual = DisplayServer.WindowGetMode() is DisplayServer.WindowMode.Fullscreen or DisplayServer.WindowMode.ExclusiveFullscreen;
            if (atual != Atual.TelaCheia)
                DisplayServer.WindowSetMode(Atual.TelaCheia ? DisplayServer.WindowMode.Fullscreen : DisplayServer.WindowMode.Windowed);
        }

        if (arvore?.Root is { } raiz) AplicarSsaoNaArvore(raiz);
    }

    public static void AplicarSsaoNaArvore(Node raiz)
    {
        foreach (var no in raiz.FindChildren("*", "WorldEnvironment", recursive: true, owned: false))
            if (no is WorldEnvironment we && we.Environment is not null)
                we.Environment.SsaoEnabled = Atual.Ssao;
    }

    static void AplicarBus(string bus, int porCento)
    {
        var idx = AudioServer.GetBusIndex(bus);
        if (idx < 0) return;
        var v = Math.Clamp(porCento, 0, 100);
        AudioServer.SetBusMute(idx, v == 0);
        if (v > 0) AudioServer.SetBusVolumeDb(idx, Mathf.LinearToDb(v / 100f));
    }

    /// <summary>Monta o painel modal de opções no tema escuro do MouriscoOS/Adwaita.</summary>
    public static CanvasLayer CriarCamada(Node dono, Action? aoFechar = null)
    {
        var t = TemaMourisco.EscuroPadrao;
        var camada = new CanvasLayer { Name = "JanelaOpcoes", Layer = 25, Visible = false };
        dono.AddChild(camada);

        var sombra = new ColorRect { Color = new Color(0, 0, 0, 0.65f) };
        sombra.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        camada.AddChild(sombra);

        var centro = new CenterContainer { Theme = t.Montar(15) };
        centro.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        camada.AddChild(centro);

        var janela = new PanelContainer { CustomMinimumSize = new Vector2(540, 0) };
        janela.AddThemeStyleboxOverride("panel", t.CaixaJanela());
        centro.AddChild(janela);

        var raiz = new VBoxContainer();
        raiz.AddThemeConstantOverride("separation", 0);
        janela.AddChild(raiz);

        // Barra de título estilo GNOME/Adwaita
        var topo = new PanelContainer { CustomMinimumSize = new Vector2(0, TemaMourisco.AlturaBarraTitulo) };
        topo.AddThemeStyleboxOverride("panel", t.CaixaBarraTitulo());
        raiz.AddChild(topo);
        var linhaTopo = new HBoxContainer();
        topo.AddChild(linhaTopo);
        linhaTopo.AddChild(new Control { CustomMinimumSize = new Vector2(28, 0) });
        var titulo = new Label
        {
            Text = "Opções",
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

        // Corpo com controles
        var margem = new MarginContainer();
        foreach (var lado in new[] { "margin_left", "margin_right" }) margem.AddThemeConstantOverride(lado, 22);
        foreach (var lado in new[] { "margin_top", "margin_bottom" }) margem.AddThemeConstantOverride(lado, 18);
        raiz.AddChild(margem);

        var corpo = new VBoxContainer();
        corpo.AddThemeConstantOverride("separation", 10);
        margem.AddChild(corpo);

        corpo.AddChild(Secao("Áudio", t));
        var slMaster = LinhaBarra(corpo, "Volume geral (Master)", 0, 100, 5, "%", () => Atual.VolumeMaster, v =>
        {
            Atual.VolumeMaster = v;
            Aplicar(dono.GetTree());
            Salvar();
        });
        var slMusica = LinhaBarra(corpo, "Volume da música", 0, 100, 5, "%", () => Atual.VolumeMusica, v =>
        {
            Atual.VolumeMusica = v;
            Aplicar(dono.GetTree());
            Salvar();
        });
        var slEfeitos = LinhaBarra(corpo, "Volume dos efeitos", 0, 100, 5, "%", () => Atual.VolumeEfeitos, v =>
        {
            Atual.VolumeEfeitos = v;
            Aplicar(dono.GetTree());
            Salvar();
        });

        corpo.AddChild(Secao("Controles", t));
        var slSens = LinhaBarra(corpo, "Sensibilidade do mouse", 20, 250, 5, "%", () => Atual.Sensibilidade, v =>
        {
            Atual.Sensibilidade = v;
            Salvar();
        });

        corpo.AddChild(Secao("Ritmo do jogo", t));
        var ritmo = new OptionButton { Name = "RitmoJogo" };
        ritmo.AddItem("Aprendizado · 4 min por hora · celular pausa o tempo");
        ritmo.AddItem("Equilibrado · 2 min por hora");
        ritmo.AddItem("Simulação · 1 min por hora");
        ritmo.ItemSelected += indice =>
        {
            Atual.Ritmo = (RitmoJogo)indice;
            Salvar();
        };
        corpo.AddChild(ritmo);
        corpo.AddChild(Secao("Vídeo", t));
        var chkGuia = LinhaChave(corpo, "Orientações e marcadores", () => Atual.Orientacoes, ligado =>
        {
            Atual.Orientacoes = ligado;
            Salvar();
        });
        var chkSsao = LinhaChave(corpo, "Oclusão de ambiente (SSAO)", () => Atual.Ssao, ligado =>
        {
            Atual.Ssao = ligado;
            Aplicar(dono.GetTree());
            Salvar();
        });
        var chkTelaCheia = LinhaChave(corpo, "Tela cheia", () => Atual.TelaCheia, ligado =>
        {
            Atual.TelaCheia = ligado;
            Aplicar(dono.GetTree());
            Salvar();
        });

        var rodape = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.End };
        rodape.AddThemeConstantOverride("separation", 10);
        corpo.AddChild(rodape);

        var restaurar = new Button { Text = "Padrões", FocusMode = Control.FocusModeEnum.None };
        rodape.AddChild(restaurar);

        var concluir = new Button { Text = "Fechar", ThemeTypeVariation = "BotaoSugerido" };
        rodape.AddChild(concluir);

        void SincronizarControles()
        {
            slMaster();
            slMusica();
            slEfeitos();
            slSens();
            ritmo.Select((int)Atual.Ritmo);
            chkGuia();
            chkSsao();
            chkTelaCheia();
        }

        restaurar.Pressed += () =>
        {
            Atual = new Opcoes();
            Aplicar(dono.GetTree());
            Salvar();
            SincronizarControles();
        };

        void Fechar()
        {
            camada.Visible = false;
            aoFechar?.Invoke();
        }
        fecharTopo.Pressed += Fechar;
        concluir.Pressed += Fechar;

        camada.VisibilityChanged += () =>
        {
            if (camada.Visible)
            {
                SincronizarControles();
                concluir.CallDeferred(Control.MethodName.GrabFocus);
            }
        };

        return camada;
    }

    static Label Secao(string texto, TemaMourisco t)
    {
        var l = Paleta.Rotulo(texto, t.TextoDestaque, 14, Paleta.AdwaitaSansNegrito);
        return l;
    }

    static Action LinhaBarra(VBoxContainer pai, string rotulo, int min, int max, int passo, string sufixo, Func<int> ler, Action<int> gravar)
    {
        var linha = new HBoxContainer();
        linha.AddThemeConstantOverride("separation", 12);
        pai.AddChild(linha);

        var nome = new Label { Text = rotulo, CustomMinimumSize = new Vector2(210, 0) };
        linha.AddChild(nome);

        var barra = new HSlider
        {
            MinValue = min,
            MaxValue = max,
            Step = passo,
            Value = ler(),
            SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
            SizeFlagsVertical = Control.SizeFlags.ShrinkCenter,
        };
        linha.AddChild(barra);

        var valor = new Label
        {
            Text = $"{ler()}{sufixo}",
            CustomMinimumSize = new Vector2(56, 0),
            HorizontalAlignment = HorizontalAlignment.Right,
        };
        linha.AddChild(valor);

        var atualizando = false;
        barra.ValueChanged += v =>
        {
            var inteiro = (int)Math.Round(v);
            valor.Text = $"{inteiro}{sufixo}";
            if (!atualizando) gravar(inteiro);
        };

        return () =>
        {
            atualizando = true;
            barra.Value = ler();
            valor.Text = $"{ler()}{sufixo}";
            atualizando = false;
        };
    }

    static Action LinhaChave(VBoxContainer pai, string rotulo, Func<bool> ler, Action<bool> gravar)
    {
        var linha = new HBoxContainer();
        linha.AddThemeConstantOverride("separation", 12);
        pai.AddChild(linha);

        var nome = new Label { Text = rotulo, SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        linha.AddChild(nome);

        var chave = new CheckButton { ButtonPressed = ler(), FocusMode = Control.FocusModeEnum.None };
        linha.AddChild(chave);

        var atualizando = false;
        chave.Toggled += ligado =>
        {
            if (!atualizando) gravar(ligado);
        };

        return () =>
        {
            atualizando = true;
            chave.ButtonPressed = ler();
            atualizando = false;
        };
    }
}
