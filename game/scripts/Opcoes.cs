using System;
using System.Linq;
using System.Collections.Generic;
using Godot;

namespace Manguinhos.Jogo;

public enum RitmoJogo { Aprendizado, Equilibrado, Simulacao }

/// <summary>
/// Opções do jogador gravadas em <c>user://opcoes.cfg</c>, fora do save da partida (roadmap.md, M5):
/// áudio, ritmo, teclado, câmera, acessibilidade e qualidade gráfica.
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
    public bool SomCelular { get; set; } = true;
    public bool VibracaoCelular { get; set; } = true;
    /// <summary>Escala percentual da sensibilidade do mouse (100% = 0,0025 rad/px).</summary>
    public int Sensibilidade { get; set; } = 100;
    public int Escala { get; set; } = 100;
    public int FonteTerminal { get; set; } = 13;
    public int CampoVisao { get; set; } = 70;
    public bool ReduzirMovimento { get; set; }
    public bool Contraste { get; set; }
    public bool Indireta { get; set; }
    public bool Leve { get; set; }
    public Dictionary<string, Key> Teclas { get; } = Entradas.Acoes.ToDictionary(a => a.Id, a => a.Padrao);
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
        Iluminacao.Forward && Array.IndexOf(OS.GetCmdlineUserArgs(), MontagemQuarto.ArgumentoSemSsao) < 0 && Atual.Ssao && !Atual.Leve;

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
            lida.SomCelular = Ler(cfg, "celular", "som", true).AsBool();
            lida.VibracaoCelular = Ler(cfg, "celular", "vibracao", true).AsBool();
            lida.Sensibilidade = Math.Clamp(Ler(cfg, "controles", "sensibilidade", 100).AsInt32(), 20, 250);
            lida.Escala = Math.Clamp(Ler(cfg, "interface", "escala", 100).AsInt32(), 75, 200);
            lida.FonteTerminal = Math.Clamp(Ler(cfg, "interface", "terminal", 13).AsInt32(), 12, 32);
            lida.CampoVisao = Math.Clamp(Ler(cfg, "video", "campo", 70).AsInt32(), 55, 100);
            lida.ReduzirMovimento = Ler(cfg, "video", "reduzir", false).AsBool();
            lida.Contraste = Ler(cfg, "interface", "contraste", false).AsBool();
            lida.Indireta = Ler(cfg, "video", "ssil", false).AsBool();
            lida.Leve = Ler(cfg, "video", "leve", false).AsBool();
            var teclas = Entradas.Acoes.ToDictionary(a => a.Id, a => (Key)Ler(cfg, "teclas", a.Id, (long)a.Padrao).AsInt64());
            if (teclas.Values.All(Entradas.Permitida) && teclas.Values.Distinct().Count() == teclas.Count)
                foreach (var (id, tecla) in teclas) lida.Teclas[id] = tecla;
            var ritmo = Ler(cfg, "jogo", "ritmo", (int)RitmoJogo.Equilibrado).AsInt32();
            if (Enum.IsDefined((RitmoJogo)ritmo)) lida.Ritmo = (RitmoJogo)ritmo;
            lida.Orientacoes = Ler(cfg, "jogo", "orientacoes", true).AsBool();
            lida.Ssao = Ler(cfg, "video", "ssao", true).AsBool();
            lida.TelaCheia = Ler(cfg, "video", "tela_cheia", false).AsBool();
        }
        if (Array.IndexOf(OS.GetCmdlineUserArgs(), MontagemQuarto.ArgumentoSemSsao) >= 0)
            lida.Ssao = false;
        Atual = lida;
        Entradas.Registrar();
        Aplicar(arvore);
        Mudou?.Invoke();
    }

    public static void Salvar()
    {
        var cfg = new ConfigFile();
        cfg.SetValue("audio", "master", Atual.VolumeMaster);
        cfg.SetValue("audio", "musica", Atual.VolumeMusica);
        cfg.SetValue("audio", "efeitos", Atual.VolumeEfeitos);
        cfg.SetValue("celular", "som", Atual.SomCelular);
        cfg.SetValue("celular", "vibracao", Atual.VibracaoCelular);
        cfg.SetValue("controles", "sensibilidade", Atual.Sensibilidade);
        cfg.SetValue("interface", "escala", Atual.Escala);
        cfg.SetValue("interface", "terminal", Atual.FonteTerminal);
        cfg.SetValue("interface", "contraste", Atual.Contraste);
        cfg.SetValue("video", "campo", Atual.CampoVisao);
        cfg.SetValue("video", "reduzir", Atual.ReduzirMovimento);
        cfg.SetValue("video", "ssil", Atual.Indireta);
        cfg.SetValue("video", "leve", Atual.Leve);
        foreach (var (id, tecla) in Atual.Teclas) cfg.SetValue("teclas", id, (long)tecla);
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

    /// <summary>Aplica volumes nos buses, modo de janela e iluminação em qualquer <see cref="WorldEnvironment"/> ativo.</summary>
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

        if (arvore?.Root is { } raiz)
        {
            raiz.ContentScaleFactor = Atual.Escala / 100f;
            RenderingServer.DirectionalSoftShadowFilterSetQuality(Atual.Leve
                ? RenderingServer.ShadowQuality.SoftLow : RenderingServer.ShadowQuality.SoftHigh);
            raiz.Scaling3DScale = Atual.Leve ? .70f : 1f;
            raiz.Msaa3D = Atual.Leve ? Viewport.Msaa.Disabled : Viewport.Msaa.Msaa2X;
            AplicarLuzNaArvore(raiz);
        }
    }

    public static void AplicarLuzNaArvore(Node raiz)
    {
        foreach (var no in raiz.FindChildren("*", "WorldEnvironment", recursive: true, owned: false))
            if (no is WorldEnvironment we && we.Environment is not null)
            {
                Iluminacao.Perfil(we.Environment);
            }
        foreach (var luz in raiz.FindChildren("LuzDoDia", "Node", true, false).OfType<LuzDoDia>())
            luz.AtualizarPerfil();
    }

    static void AplicarBus(string bus, int porCento)
    {
        var idx = AudioServer.GetBusIndex(bus);
        if (idx < 0) return;
        var v = Math.Clamp(porCento, 0, 100);
        AudioServer.SetBusMute(idx, v == 0);
        if (v > 0) AudioServer.SetBusVolumeDb(idx, Mathf.LinearToDb(v / 100f));
    }

    // Conserva as dimensões mínimas do conteúdo e acompanha o foco em telas ampliadas.
    public static void ComRolagem(Node pai, Control conteudo)
    {
        var rolagem = new ScrollContainer { FollowFocus = true };
        pai.AddChild(rolagem);
        rolagem.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        conteudo.SizeFlagsHorizontal = conteudo.SizeFlagsVertical = Control.SizeFlags.ExpandFill;
        rolagem.AddChild(conteudo);
    }

    static Action<InputEventKey>? _capturar;

    public static bool Capturar(InputEvent evento)
    {
        if (_capturar is null || evento is not InputEventKey tecla) return false;
        if (tecla.Pressed && !tecla.Echo) _capturar(tecla);
        return true;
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

        var coluna = new VBoxContainer();
        coluna.AddThemeConstantOverride("separation", 12);
        margem.AddChild(coluna);
        var abas = new TabContainer { Name = "AbasOpcoes" };
        coluna.AddChild(abas);
        void Ajustar()
        {
            var altura = dono.GetViewport().GetVisibleRect().Size.Y;
            abas.CustomMinimumSize = new Vector2(500, Mathf.Clamp(altura - 164, 190, 380));
        }
        Ajustar();
        centro.Resized += Ajustar;

        VBoxContainer Aba(string nome)
        {
            var rolagem = new ScrollContainer { Name = nome, FollowFocus = true, HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled };
            abas.AddChild(rolagem);
            var conteudo = new VBoxContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
            conteudo.AddThemeConstantOverride("separation", 8);
            rolagem.AddChild(conteudo);
            conteudo.AddChild(new Control { CustomMinimumSize = new Vector2(0, 2) });
            return conteudo;
        }
        var corpo = Aba("Geral");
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
        corpo.AddChild(Secao("Alertas do celular", t));
        var chkSomCelular = LinhaChave(corpo, "Som de alerta do celular", () => Atual.SomCelular,
            v => { Atual.SomCelular = v; Salvar(); }, "SomCelular");
        var chkVibracaoCelular = LinhaChave(corpo, "Vibração do celular", () => Atual.VibracaoCelular,
            v => { Atual.VibracaoCelular = v; Salvar(); }, "VibracaoCelular");
        corpo.AddChild(new Label
        {
            Text = Jogo.VibracaoCelular.StatusPlataforma(),
            AutowrapMode = TextServer.AutowrapMode.WordSmart,
        });

        var geral = corpo;
        corpo = Aba("Controles");
        var slSens = LinhaBarra(corpo, "Sensibilidade do mouse", 20, 250, 5, "%", () => Atual.Sensibilidade, v =>
        {
            Atual.Sensibilidade = v;
            Salvar();
        });

        var aviso = new Label { AutowrapMode = TextServer.AutowrapMode.WordSmart };
        corpo.AddChild(aviso);
        var botoes = new Dictionary<string, Button>();
        void Cancelar()
        {
            _capturar = null;
            aviso.Text = "Escolha uma ação e pressione uma letra, número ou espaço.";
            foreach (var (id, b) in botoes) b.Text = Entradas.Nome(id);
        }
        foreach (var (id, nome, _, alternativa) in Entradas.Acoes)
        {
            var linha = new HBoxContainer();
            corpo.AddChild(linha);
            linha.AddChild(new Label { Text = nome + (alternativa == Key.None ? "" : $" · {OS.GetKeycodeString(alternativa)}"),
                SizeFlagsHorizontal = Control.SizeFlags.ExpandFill });
            var botao = new Button { Name = "Tecla_" + id, Text = Entradas.Nome(id), CustomMinimumSize = new Vector2(146, 30) };
            botoes.Add(id, botao);
            linha.AddChild(botao);
            botao.Pressed += () =>
            {
                Cancelar();
                botao.Text = "Tecla…";
                aviso.Text = $"{nome} · Esc cancela.";
                _capturar = evento =>
                {
                    if (evento.Keycode == Key.Escape) { Cancelar(); return; }
                    var tecla = evento.PhysicalKeycode == Key.None ? evento.Keycode : evento.PhysicalKeycode;
                    var outra = Entradas.Acoes.FirstOrDefault(a => a.Id != id && Atual.Teclas[a.Id] == tecla);
                    if (outra.Id is not null || !Entradas.Permitida(tecla) || evento.AltPressed || evento.CtrlPressed || evento.MetaPressed)
                    {
                        botao.Text = outra.Id is null ? "Tecla inválida" : $"Em uso · {outra.Nome}";
                        return;
                    }
                    Atual.Teclas[id] = tecla;
                    Entradas.Registrar();
                    Salvar();
                    Cancelar();
                };
            };
        }
        abas.TabChanged += _ => Cancelar();
        corpo = geral;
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
        corpo = Aba("Acessibilidade");
        void AplicarESalvar() { Aplicar(dono.GetTree()); Salvar(); }
        var escala = LinhaBarra(corpo, "Escala da interface", 75, 200, 5, "%", () => Atual.Escala,
            v => { Atual.Escala = v; AplicarESalvar(); }, "Escala");
        var fonte = LinhaBarra(corpo, "Fonte do terminal", 12, 32, 1, " px", () => Atual.FonteTerminal,
            v => { Atual.FonteTerminal = v; Salvar(); }, "FonteTerminal");
        var contraste = LinhaChave(corpo, "Alto contraste", () => Atual.Contraste,
            v => { Atual.Contraste = v; Salvar(); }, "Contraste");
        var reduzir = LinhaChave(corpo, "Reduzir movimento", () => Atual.ReduzirMovimento,
            v => { Atual.ReduzirMovimento = v; AplicarESalvar(); }, "Reduzir");

        var chkGuia = LinhaChave(corpo, "Orientações e marcadores", () => Atual.Orientacoes, ligado =>
        {
            Atual.Orientacoes = ligado;
            Salvar();
        });
        corpo = Aba("Vídeo");
        var campo = LinhaBarra(corpo, "Campo de visão", 55, 100, 5, "°", () => Atual.CampoVisao,
            v => { Atual.CampoVisao = v; Salvar(); }, "CampoVisao");
        var leve = LinhaChave(corpo, "Modo gráfico leve", () => Atual.Leve,
            v => { Atual.Leve = v; AplicarESalvar(); AtualizarLuz(); }, "Leve");
        corpo.AddChild(new Label { Text = "Modo leve · 3D a 70%, sem MSAA, brilho, poeira, SSAO ou SSIL.", AutowrapMode = TextServer.AutowrapMode.WordSmart });
        var chkSsao = LinhaChave(corpo, "Oclusão de ambiente (SSAO)", () => SsaoAtivo, ligado =>
        {
            Atual.Ssao = ligado;
            Aplicar(dono.GetTree());
            Salvar();
        }, "Ssao");
        LinhaChave(corpo, "Luz indireta (SSIL · Forward+)", () => Iluminacao.Ssil, ligado =>
        {
            Atual.Indireta = ligado;
            AplicarESalvar();
        }, "Ssil");
        void AtualizarLuz()
        {
            var chave = abas.FindChild("Ssao", true, false) as CheckButton;
            if (chave is null) return;
            chave.Disabled = !Iluminacao.Forward || Atual.Leve || Array.IndexOf(OS.GetCmdlineUserArgs(), MontagemQuarto.ArgumentoSemSsao) >= 0;
            chave.SetPressedNoSignal(SsaoAtivo);
            chave.Text = SsaoAtivo ? "Sim" : "Não";
            var ssil = (CheckButton)abas.FindChild("Ssil", true, false);
            ssil.Disabled = Atual.Leve || !Iluminacao.Forward;
            ssil.SetPressedNoSignal(Iluminacao.Ssil);
            ssil.Text = Iluminacao.Ssil ? "Sim" : "Não";
        }
        var chkTelaCheia = LinhaChave(corpo, "Tela cheia", () => Atual.TelaCheia, ligado =>
        {
            Atual.TelaCheia = ligado;
            Aplicar(dono.GetTree());
            Salvar();
        });

        var rodape = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.End };
        rodape.AddThemeConstantOverride("separation", 10);
        coluna.AddChild(rodape);

        var restaurar = new Button { Name = "Padroes", Text = "Padrões" };
        rodape.AddChild(restaurar);

        var concluir = new Button { Text = "Fechar", ThemeTypeVariation = "BotaoSugerido" };
        rodape.AddChild(concluir);

        void SincronizarControles()
        {
            Cancelar();
            escala();
            fonte();
            contraste();
            reduzir();
            campo();
            leve();
            slMaster();
            slMusica();
            slEfeitos();
            chkSomCelular();
            chkVibracaoCelular();
            slSens();
            ritmo.Select((int)Atual.Ritmo);
            chkGuia();
            chkSsao();
            AtualizarLuz();
            chkTelaCheia();
        }

        restaurar.Pressed += () =>
        {
            Atual = new Opcoes();
            Entradas.Registrar();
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
            Cancelar();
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

    static Action LinhaBarra(VBoxContainer pai, string rotulo, int min, int max, int passo, string sufixo, Func<int> ler, Action<int> gravar, string? id = null)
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
        if (id is not null) barra.Name = id;
        var arrastando = false;
        if (id == "Escala")
        {
            // Manter o cursor sobre a barra enquanto a janela ainda está sendo redimensionada.
            barra.DragStarted += () => arrastando = true;
            barra.DragEnded += mudou =>
            {
                arrastando = false;
                if (mudou) gravar((int)barra.Value);
            };
        }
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
            if (!atualizando && !arrastando) gravar(inteiro);
        };

        return () =>
        {
            atualizando = true;
            barra.Value = ler();
            valor.Text = $"{ler()}{sufixo}";
            atualizando = false;
        };
    }

    static Action LinhaChave(VBoxContainer pai, string rotulo, Func<bool> ler, Action<bool> gravar, string? id = null)
    {
        var linha = new HBoxContainer();
        linha.AddThemeConstantOverride("separation", 12);
        pai.AddChild(linha);

        var nome = new Label { Text = rotulo, SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        linha.AddChild(nome);

        var chave = new CheckButton { ButtonPressed = ler(), TooltipText = rotulo, Text = ler() ? "Sim" : "Não" };
        if (id is not null) chave.Name = id;
        linha.AddChild(chave);

        var atualizando = false;
        chave.Toggled += ligado =>
        {
            chave.Text = ligado ? "Sim" : "Não";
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
