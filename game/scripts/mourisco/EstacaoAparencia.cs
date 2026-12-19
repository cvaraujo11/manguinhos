using System;
using Godot;

namespace Manguinhos.Jogo;

public partial class Estacao
{
    PreferenciasDesktop _preferencias => new(Computador);
    Janela _janConfiguracoes = null!;
    VBoxContainer _paginaConfiguracoes = null!;
    PanelContainer _lateralConfiguracoes = null!;
    BoxContainer _layoutConfiguracoes = null!;
    VBoxContainer _marcaConfiguracoes = null!;
    readonly System.Collections.Generic.Dictionary<string, Button> _categorias = new();
    string _categoriaConfiguracoes = "Aparência";

    static Texture2D FundoDesktop(string id) => GD.Load<Texture2D>($"res://assets/mourisco/{id}.svg");
    static Texture2D SimboloDesktop => GD.Load<Texture2D>("res://assets/mourisco/simbolo.svg");

    void MontarConfiguracoes()
    {
        _janConfiguracoes = NovaJanela("Configurações", new Vector2(150, 4), new Vector2(920, 480));
        var linha = _layoutConfiguracoes = new BoxContainer { SizeFlagsVertical = Control.SizeFlags.ExpandFill };
        linha.AddThemeConstantOverride("separation", 20);
        _janConfiguracoes.Conteudo.AddChild(linha);
        _lateralConfiguracoes = new PanelContainer { CustomMinimumSize = new Vector2(170, 0) };
        linha.AddChild(_lateralConfiguracoes);
        var lateral = new VBoxContainer();
        lateral.AddThemeConstantOverride("separation", 8);
        _lateralConfiguracoes.AddChild(lateral);
        _marcaConfiguracoes = new VBoxContainer();
        lateral.AddChild(_marcaConfiguracoes);
        var marca = new TextureRect { Texture = SimboloDesktop, CustomMinimumSize = new Vector2(48, 48), ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered };
        _marcaConfiguracoes.AddChild(marca);
        _marcaConfiguracoes.AddChild(new Label { Text = "MouriscoOS", ThemeTypeVariation = "RotuloTitulo", HorizontalAlignment = HorizontalAlignment.Center });
        _marcaConfiguracoes.AddChild(new Control { CustomMinimumSize = new Vector2(0, 12) });
        var categorias = new HFlowContainer();
        lateral.AddChild(categorias);
        foreach (var nome in new[] { "Aparência", "Área de trabalho", "Rede", "Som", "Sobre" })
        {
            var categoria = nome;
            var b = new Button { Text = nome, Alignment = HorizontalAlignment.Left, CustomMinimumSize = new Vector2(130, 40), SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
            b.Pressed += () => { _categoriaConfiguracoes = categoria; AtualizarConfiguracoes(); };
            categorias.AddChild(b);
            _categorias.Add(nome, b);
        }
        var rolagem = new ScrollContainer { FollowFocus = true, SizeFlagsHorizontal = Control.SizeFlags.ExpandFill, SizeFlagsVertical = Control.SizeFlags.ExpandFill };
        linha.AddChild(rolagem);
        _paginaConfiguracoes = new VBoxContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        _paginaConfiguracoes.AddThemeConstantOverride("separation", 10);
        rolagem.AddChild(_paginaConfiguracoes);
        _janConfiguracoes.Visible = false;
        _janConfiguracoes.Resized += AjustarLayoutConfiguracoes;
        AjustarLayoutConfiguracoes();
        AppNoDash("wrench", _janConfiguracoes, AtualizarConfiguracoes);
    }

    void AjustarLayoutConfiguracoes()
    {
        var estreita = _janConfiguracoes.Size.X < 720;
        _layoutConfiguracoes.Vertical = estreita;
        _marcaConfiguracoes.Visible = !estreita;
        _lateralConfiguracoes.CustomMinimumSize = new Vector2(estreita ? 0 : 170, 0);
    }

    void AbrirConfiguracoes(string categoria = "Aparência")
    {
        _categoriaConfiguracoes = categoria;
        AtualizarConfiguracoes();
        _janConfiguracoes.Mostrar();
    }

    static void LimparDesktop(Container c)
    {
        foreach (var no in c.GetChildren()) { c.RemoveChild(no); no.QueueFree(); }
    }

    Label TextoDesktop(string texto, bool suave = false) => new()
    {
        Text = texto, AutowrapMode = TextServer.AutowrapMode.WordSmart,
        ThemeTypeVariation = suave ? "RotuloApagado" : "Label",
        SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
    };

    void AtualizarConfiguracoes()
    {
        if (_paginaConfiguracoes is null) return;
        _lateralConfiguracoes.AddThemeStyleboxOverride("panel", TemaMourisco.Caixa(_cores.FundoLateral, 10, 10, 14));
        foreach (var (nome, botao) in _categorias)
        {
            var ativo = nome == _categoriaConfiguracoes;
            botao.AddThemeStyleboxOverride("normal", TemaMourisco.Caixa(ativo ? _cores.Destaque : Colors.Transparent, 7, 12, 8));
            botao.AddThemeColorOverride("font_color", ativo ? Colors.White : _cores.Texto);
        }
        LimparDesktop(_paginaConfiguracoes);
        var titulo = TextoDesktop(_categoriaConfiguracoes);
        titulo.AddThemeFontOverride("font", Paleta.AdwaitaSansNegrito);
        titulo.AddThemeFontSizeOverride("font_size", _preferencias.Texto + 7);
        _paginaConfiguracoes.AddChild(titulo);
        switch (_categoriaConfiguracoes)
        {
            case "Aparência": MontarAparencia(); break;
            case "Área de trabalho": MontarAreaTrabalho(); break;
            case "Rede": MontarRedeConfiguracoes(); break;
            case "Som": MontarSomDesktop(); break;
            default: MontarSobreDesktop(); break;
        }
    }

    void MontarAparencia()
    {
        var c = _paginaConfiguracoes;
        c.AddChild(TextoDesktop("Seu espaço de trabalho, do seu jeito.", true));
        var apresentacao = new HBoxContainer();
        apresentacao.AddThemeConstantOverride("separation", 16);
        c.AddChild(apresentacao);
        var previa = new TextureRect
        {
            Texture = FundoDesktop(_preferencias.Fundo), CustomMinimumSize = new Vector2(245, 122),
            ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, StretchMode = TextureRect.StretchModeEnum.KeepAspectCovered,
            ClipContents = true, Modulate = _preferencias.Escuro ? new Color(.48f, .48f, .54f) : Colors.White,
            MouseFilter = Control.MouseFilterEnum.Ignore, SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
        };
        apresentacao.AddChild(previa);
        var escolhas = new VBoxContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        escolhas.AddThemeConstantOverride("separation", 8);
        apresentacao.AddChild(escolhas);
        var tema = new HBoxContainer();
        tema.AddThemeConstantOverride("separation", 10);
        escolhas.AddChild(tema);
        foreach (var (nome, escuro) in new[] { ("Claro", false), ("Escuro", true) })
        {
            var valor = escuro;
            var b = Botao(tema, nome, () => _preferencias.Alterar(escuro: valor), _preferencias.Escuro == escuro);
            b.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        }
        escolhas.AddChild(TextoDesktop("Cor de destaque"));
        var acentos = new GridContainer { Columns = 2 };
        acentos.AddThemeConstantOverride("separation", 6);
        escolhas.AddChild(acentos);
        foreach (var (id, nome, cor) in new[] { ("terracota", "Terracota", "#a3452e"), ("cobre", "Cobre", "#24664f"), ("azul", "Azul", "#1c65b4"), ("violeta", "Violeta", "#7045ac") })
        {
            var valor = id;
            var b = Botao(acentos, (_preferencias.Acento == id ? "✓ " : "") + nome, () => _preferencias.Alterar(acento: valor));
            b.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
            b.AddThemeStyleboxOverride("normal", TemaMourisco.Caixa(Color.FromHtml(cor), 7, 10, 9));
            b.AddThemeColorOverride("font_color", Colors.White);
        }
        c.AddChild(TextoDesktop("Papel de parede"));
        var fundos = new HBoxContainer();
        fundos.AddThemeConstantOverride("separation", 10);
        c.AddChild(fundos);
        foreach (var (id, nome) in new[] { ("castelo", "Castelo geométrico"), ("bairro", "Entardecer no bairro"), ("cabos", "Trama de cabos") })
        {
            var valor = id;
            var coluna = new VBoxContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
            fundos.AddChild(coluna);
            var b = new Button
            {
                Icon = FundoDesktop(id), ExpandIcon = true, CustomMinimumSize = new Vector2(130, 82),
                TooltipText = nome, IconAlignment = HorizontalAlignment.Center,
            };
            var caixa = TemaMourisco.Caixa(_cores.FundoVista, 8, 4, 4);
            caixa.BorderColor = _preferencias.Fundo == id ? _cores.TextoDestaque : _cores.Borda;
            caixa.SetBorderWidthAll(_preferencias.Fundo == id ? 3 : 1);
            b.AddThemeStyleboxOverride("normal", caixa);
            foreach (var estado in new[] { "icon_normal_color", "icon_hover_color", "icon_pressed_color", "icon_focus_color" }) b.AddThemeColorOverride(estado, Colors.White);
            b.Pressed += () => _preferencias.Alterar(fundo: valor);
            coluna.AddChild(b);
            var legenda = TextoDesktop(nome, true);
            legenda.HorizontalAlignment = HorizontalAlignment.Center;
            coluna.AddChild(legenda);
        }
        var tamanho = new HBoxContainer();
        tamanho.AddThemeConstantOverride("separation", 10);
        c.AddChild(tamanho);
        tamanho.AddChild(TextoDesktop("Tamanho do texto"));
        var seletor = new OptionButton();
        seletor.AddItem("Padrão", 15);
        seletor.AddItem("Maior", 17);
        seletor.AddItem("Grande", 19);
        seletor.Select(seletor.GetItemIndex(_preferencias.Texto));
        seletor.ItemSelected += i => _preferencias.Alterar(texto: seletor.GetItemId((int)i));
        tamanho.AddChild(seletor);
        c.AddChild(TextoDesktop("As alterações são aplicadas e salvas automaticamente.", true));
    }

    void MontarSomDesktop()
    {
        _paginaConfiguracoes.AddChild(TextoDesktop("Ajuste o som que acompanha seu trabalho.", true));
        foreach (var (nome, ler, gravar) in new (string, Func<int>, Action<int>)[]
        {
            ("Volume geral", () => Opcoes.Atual.VolumeMaster, v => Opcoes.Atual.VolumeMaster = v),
            ("Música", () => Opcoes.Atual.VolumeMusica, v => Opcoes.Atual.VolumeMusica = v),
            ("Efeitos e ambiente", () => Opcoes.Atual.VolumeEfeitos, v => Opcoes.Atual.VolumeEfeitos = v),
        })
        {
            _paginaConfiguracoes.AddChild(TextoDesktop(nome));
            var linha = new HBoxContainer();
            _paginaConfiguracoes.AddChild(linha);
            var barra = new HSlider { MinValue = 0, MaxValue = 100, Step = 5, Value = ler(), SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
            var valor = new Label { Text = $"{ler()}%", CustomMinimumSize = new Vector2(50, 0), HorizontalAlignment = HorizontalAlignment.Right };
            linha.AddChild(barra);
            linha.AddChild(valor);
            barra.ValueChanged += v => { gravar((int)v); valor.Text = $"{(int)v}%"; Opcoes.Aplicar(GetTree()); Opcoes.Salvar(); };
        }
    }

    void MontarSobreDesktop()
    {
        _paginaConfiguracoes.AddChild(new TextureRect { Texture = SimboloDesktop, CustomMinimumSize = new Vector2(72, 72), ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered, SizeFlagsHorizontal = Control.SizeFlags.ShrinkBegin });
        _paginaConfiguracoes.AddChild(TextoDesktop("MouriscoOS"));
        _paginaConfiguracoes.AddChild(TextoDesktop("Um sistema para aprender, experimentar e cuidar da infraestrutura.", true));
        _paginaConfiguracoes.AddChild(TextoDesktop($"Computador: {Manguinhos.Motor.Homelab.DaMaquina(_pcDesktop).Nome}"));
        _paginaConfiguracoes.AddChild(TextoDesktop($"Instituição: {Manguinhos.Motor.Computadores.Perfil(Computador).Instituicao}\nRede: {Manguinhos.Motor.Computadores.Perfil(Computador).Rede}\nSessão: {(ContaConectada ? "sua conta conectada" : "visitante")}"));
        _paginaConfiguracoes.AddChild(TextoDesktop("Ambiente: GNOME / Adwaita\nInterface: Adwaita Sans · Terminal: Adwaita Mono"));
        _paginaConfiguracoes.AddChild(TextoDesktop("Feito para a história de Manguinhos, Rio de Janeiro.", true));
        _paginaConfiguracoes.AddChild(TextoDesktop("Teclado: Ctrl+Tab alterna janelas · Ctrl+W fecha · Ctrl+Shift+L organiza duas lado a lado\nTab percorre controles · F6 alterna painel superior, dash e janela\nShift inverte o sentido de Ctrl+Tab, Tab e F6\nAlt+F9 minimiza · Alt+F10 maximiza · Alt+←/→ encaixa\nArraste as bordas ou cantos para redimensionar · clique direito na barra abre o menu\nNavegador: Ctrl+L seleciona o endereço · F5 atualiza\nEsc cancela um arraste ou fecha um menu; sem esses contextos, levanta da estação.", true));
    }

    void AoMudarPreferencias()
    {
        AplicarTema(_preferencias.Tema);
        Callable.From(() =>
        {
            AtualizarConfiguracoes();
            foreach (var j in _janelas) j.AjustarNaArea();
        }).CallDeferred();
    }

    void CompletarTemaDesktop(Theme tema)
    {
        tema.SetStylebox("panel", "Tree", TemaMourisco.Caixa(_cores.FundoVista, 6, 6, 6));
        tema.SetColor("font_color", "Tree", _cores.Texto);
        tema.SetColor("font_selected_color", "Tree", _cores.Texto);
        tema.SetColor("children_hl_line_color", "Tree", _cores.Borda);
        tema.SetColor("parent_hl_line_color", "Tree", _cores.Borda);
        foreach (var estado in new[] { "selected", "selected_focus" })
        {
            var selecao = TemaMourisco.Caixa(new Color(_cores.Destaque, .2f), 5, 4, 4);
            selecao.BorderColor = _cores.TextoDestaque;
            selecao.BorderWidthLeft = 3;
            tema.SetStylebox(estado, "Tree", selecao);
        }
        tema.SetStylebox("hovered", "Tree", TemaMourisco.Caixa(_cores.BotaoSobre, 5, 4, 4));
        tema.SetStylebox("tab_selected", "TabBar", TemaMourisco.Caixa(_cores.FundoVista, 7, 16, 8));
        tema.SetStylebox("tab_unselected", "TabBar", TemaMourisco.Caixa(_cores.Botao, 7, 16, 8));
        tema.SetStylebox("tab_hovered", "TabBar", TemaMourisco.Caixa(_cores.BotaoSobre, 7, 16, 8));
        tema.SetColor("font_selected_color", "TabBar", _cores.TextoDestaque);
        tema.SetColor("font_unselected_color", "TabBar", _cores.Texto);
        var foco = new StyleBoxFlat { DrawCenter = false, BorderColor = _cores.TextoDestaque };
        foco.SetCornerRadiusAll(7);
        foco.SetBorderWidthAll(2);
        foreach (var tipo in new[] { "Button", "OptionButton", "Tree", "ItemList" }) tema.SetStylebox("focus", tipo, foco);
    }
}
