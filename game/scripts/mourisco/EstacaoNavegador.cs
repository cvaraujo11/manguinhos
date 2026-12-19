using System;
using System.Linq;
using System.Text.RegularExpressions;
using Godot;
using Manguinhos.Motor;

namespace Manguinhos.Jogo;

public partial class Estacao
{
    Janela _janNavegador = null!;
    LineEdit _enderecoWeb = null!;
    Button _voltarWeb = null!, _avancarWeb = null!, _acaoWeb = null!;
    Label _tituloWeb = null!, _subtituloWeb = null!, _statusWeb = null!, _creditoWeb = null!;
    PanelContainer _cabecalhoWeb = null!, _rodapeWeb = null!;
    HFlowContainer _rotasWeb = null!;
    GridContainer _secoesWeb = null!;
    TextureRect _simboloInstitucionalWeb = null!;
    HBoxContainer _assinaturaInstitucionalWeb = null!;
    Label _nomeInstitucionalWeb = null!;
    BoxContainer _estruturaPortalWeb = null!;

    sealed record IdentidadePortal(string Nome, string Linha, string Simbolo, string Cor, string Papel, string Tinta);
    static IdentidadePortal? IdentidadeWeb(InstituicaoWeb? id) => id switch
    {
        InstituicaoWeb.Colegio => new("COLÉGIO IMPERIAL", "CAMPUS CENTRO  /  ENSINO PÚBLICO", "colegio_imperial", "#254f45", "#f5f0e4", "#233c34"),
        InstituicaoWeb.Universidade => new("UFGB", "UNIVERSIDADE FEDERAL DA GUANABARA", "ufgb", "#183e68", "#eef3f9", "#18334f"),
        InstituicaoWeb.Telecentro => new("Fundação Manguinhos", "TELECENTRO  /  TECNOLOGIA NO TERRITÓRIO", "fundacao_manguinhos", "#9d442e", "#fbf1e6", "#502e25"),
        _ => null,
    };

    void ComporPortalWeb()
    {
        if (_secoesWeb is null) return;
        var identidade = IdentidadeWeb(_respostaWeb?.Instituicao);
        var largo = _estruturaPortalWeb.Size.X >= Math.Max(640, _preferencias.Texto * 40);
        var lateral = largo && _respostaWeb?.Instituicao == InstituicaoWeb.Universidade;
        _estruturaPortalWeb.Vertical = !lateral;
        _rotasWeb.CustomMinimumSize = new Vector2(lateral ? 190 : 0, 0);
        _rotasWeb.SizeFlagsHorizontal = lateral ? Control.SizeFlags.Fill : Control.SizeFlags.ExpandFill;
        foreach (var rota in _rotasWeb.GetChildren().OfType<Control>())
            rota.CustomMinimumSize = new Vector2(lateral ? 190 : 0, 0);
        var caminho = _respostaWeb is { } resposta && WebSimulada.Endereco(resposta.Url, out var uri) ? uri.AbsolutePath : "";
        // Editais e artigos conservam a leitura contínua; portais e diretório abrem duas colunas.
        _secoesWeb.Columns = largo && _respostaWeb?.Instituicao != InstituicaoWeb.Universidade && (identidade is null || caminho is "/" or "/oficinas" or "/rede") ? 2 : 1;
    }

    void AplicarIdentidadeWeb()
    {
        var identidade = IdentidadeWeb(_respostaWeb?.Instituicao);
        _assinaturaInstitucionalWeb.Visible = identidade is not null;
        _tituloWeb.Visible = identidade is null;
        if (identidade is null) return;
        _nomeInstitucionalWeb.Text = identidade.Nome + "\n" + identidade.Linha;
        _simboloInstitucionalWeb.Texture = GD.Load<Texture2D>($"res://assets/identidade/{identidade.Simbolo}.svg");
        _nomeInstitucionalWeb.AddThemeColorOverride("font_color", Colors.White);
        _nomeInstitucionalWeb.AddThemeFontSizeOverride("font_size", _preferencias.Texto);
        _cabecalhoWeb.AddThemeStyleboxOverride("panel", TemaMourisco.Caixa(Color.FromHtml(identidade.Cor), 0, 16, 14));
        foreach (var texto in new[] { _tituloWeb, _subtituloWeb })
            texto.AddThemeColorOverride("font_color", Colors.White);
    }
    TextureRect _marcaPublicaWeb = null!;
    RichTextLabel _paginaWeb = null!;
    RespostaWeb? _respostaWeb;

    void MontarNavegador()
    {
        _janNavegador = NovaJanela("Navegador", new Vector2(110, 8), new Vector2(920, 490));
        var c = _janNavegador.Conteudo;
        c.AddThemeConstantOverride("separation", 0);
        var barra = new HBoxContainer { CustomMinimumSize = new Vector2(0, 34) };
        barra.AddThemeConstantOverride("separation", 6);
        c.AddChild(barra);
        _voltarWeb = Botao(barra, "‹", () => MoverWeb(-1));
        _avancarWeb = Botao(barra, "›", () => MoverWeb(1));
        _enderecoWeb = new LineEdit { PlaceholderText = "http://colegio.sistemas", SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        _enderecoWeb.TextSubmitted += NavegarWeb;
        barra.AddChild(_enderecoWeb);
        Botao(barra, "Ir", () => NavegarWeb(_enderecoWeb.Text), sugerido: true);
        Botao(barra, "Atualizar", () => { if (!string.IsNullOrEmpty(_enderecoWeb.Text)) NavegarWeb(_enderecoWeb.Text); });

        var favoritos = new HFlowContainer();
        favoritos.AddThemeConstantOverride("separation", 6);

        foreach (var site in WebSimulada.Sites)
        {
            var url = "http://" + site.Host;
            Botao(favoritos, site.Id switch
            {
                InstituicaoWeb.Colegio => "Colégio Imperial",
                InstituicaoWeb.Universidade => "UFGB · Universidade",
                _ => "Telecentro · Manguinhos",
            }, () => NavegarWeb(url));
        }
        Botao(favoritos, "Portal Homelab", () => NavegarWeb(Homelab.UrlPortal));

        var rolagem = new ScrollContainer
        {
            HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled,
            FollowFocus = true,
            SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
            SizeFlagsVertical = Control.SizeFlags.ExpandFill,
        };
        c.AddChild(rolagem);
        var corpo = new VBoxContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        corpo.AddThemeConstantOverride("separation", 10);
        rolagem.AddChild(corpo);
        corpo.AddChild(favoritos);
        foreach (var controle in barra.GetChildren().OfType<Control>())
            controle.AddThemeFontSizeOverride("font_size", 13);
        void AjustarEndereco()
        {
            // Em altura compacta o endereço acompanha a rolagem da página.
            var destino = _janNavegador.Compacta(34) ? corpo : c;
            if (barra.GetParent() == destino) return;
            var focado = _enderecoWeb.HasFocus();
            barra.Reparent(destino, false);
            destino.MoveChild(barra, 0);
            if (focado) _enderecoWeb.GrabFocus();
        }
        _janNavegador.Resized += AjustarEndereco;
        AjustarEndereco();
        corpo.Resized += ComporPortalWeb;

        _cabecalhoWeb = new PanelContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        corpo.AddChild(_cabecalhoWeb);
        var colCabecalho = new VBoxContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        colCabecalho.AddThemeConstantOverride("separation", 6);
        _cabecalhoWeb.AddChild(colCabecalho);

        _assinaturaInstitucionalWeb = new HBoxContainer();
        _assinaturaInstitucionalWeb.AddThemeConstantOverride("separation", 12);
        colCabecalho.AddChild(_assinaturaInstitucionalWeb);
        _simboloInstitucionalWeb = new TextureRect
        {
            CustomMinimumSize = new Vector2(44, 44),
            ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
            StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
        };
        _assinaturaInstitucionalWeb.AddChild(_simboloInstitucionalWeb);
        _nomeInstitucionalWeb = TextoDesktop("");
        _nomeInstitucionalWeb.AddThemeFontOverride("font", TemaMourisco.Seminegrito);
        _assinaturaInstitucionalWeb.AddChild(_nomeInstitucionalWeb);

        _statusWeb = TextoDesktop("", true);
        c.AddChild(_statusWeb);
        c.MoveChild(_statusWeb, 2);
        _tituloWeb = TextoDesktop("Rede de serviços");
        _tituloWeb.AddThemeFontOverride("font", TemaMourisco.Seminegrito);
        colCabecalho.AddChild(_tituloWeb);
        _subtituloWeb = TextoDesktop("", true);
        _subtituloWeb.FocusMode = Control.FocusModeEnum.All;
        colCabecalho.AddChild(_subtituloWeb);

        _estruturaPortalWeb = new BoxContainer { Vertical = true, SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        _estruturaPortalWeb.AddThemeConstantOverride("separation", 16);
        corpo.AddChild(_estruturaPortalWeb);
        _estruturaPortalWeb.Resized += ComporPortalWeb;
        _rotasWeb = new HFlowContainer();
        _rotasWeb.AddThemeConstantOverride("separation", 6);
        _estruturaPortalWeb.AddChild(_rotasWeb);
        var conteudoPortal = new VBoxContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        conteudoPortal.AddThemeConstantOverride("separation", 12);
        _estruturaPortalWeb.AddChild(conteudoPortal);
        conteudoPortal.Resized += ComporPortalWeb;

        _paginaWeb = new RichTextLabel
        {
            FitContent = true,
            ScrollActive = false,
            SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
            BbcodeEnabled = false,
            SelectionEnabled = true,
        };
        conteudoPortal.AddChild(_paginaWeb);

        _acaoWeb = Botao(conteudoPortal, "", AcionarPaginaWeb, sugerido: true);
        _acaoWeb.SizeFlagsHorizontal = Control.SizeFlags.ShrinkBegin;

        _secoesWeb = new GridContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        _secoesWeb.AddThemeConstantOverride("separation", 8);
        conteudoPortal.AddChild(_secoesWeb);
        conteudoPortal.MoveChild(_acaoWeb, conteudoPortal.GetChildCount() - 1);

        _rodapeWeb = new PanelContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        c.AddChild(_rodapeWeb);
        var sustentacao = new HBoxContainer();
        sustentacao.AddThemeConstantOverride("separation", 10);
        _rodapeWeb.AddChild(sustentacao);
        _marcaPublicaWeb = new TextureRect
        {
            Name = "MarcaEmpresaPublica",
            Texture = GD.Load<Texture2D>("res://assets/identidade/empresa_publica.svg"),
            CustomMinimumSize = new Vector2(28, 28),
            ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
            StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
        };
        sustentacao.AddChild(_marcaPublicaWeb);
        _creditoWeb = TextoDesktop(WebSimulada.Credito, true);
        sustentacao.AddChild(_creditoWeb);

        _janNavegador.Visible = false;
        AppNoDash("globo", _janNavegador, AtualizarNavegador);
    }

    void NavegarWeb(string endereco)
    {
        var url = endereco.Trim();
        if (!url.Contains("://", StringComparison.Ordinal)) url = "http://" + url;
        var r = Partida.Atual.Aplicar(new Acao.Navegar(Computador, url));
        _enderecoWeb.Text = url;
        AtualizarNavegador();
        if (_respostaWeb is { Instituicao: InstituicaoWeb.Colegio, Operacao: "inscrever" })
            _subtituloWeb.GrabFocus();
        if (!WebSimulada.Endereco(url, out _)) _statusWeb.Text = r.Saida;
    }

    void MoverWeb(int direcao)
    {
        Partida.Atual.Aplicar(new Acao.HistoricoNavegador(Computador, direcao));
        var e = Computadores.Estado(Mundo, Computador);
        if (e.Pagina >= 0) _enderecoWeb.Text = e.Navegacao[e.Pagina];
        AtualizarNavegador();
    }

    void AcionarPaginaWeb()
    {
        if (_respostaWeb is not { } p) return;
        if (p.Operacao == "inscrever")
        {
            var resultado = Partida.Atual.Aplicar(new Acao.Inscrever(Computador, p.Url));
            if (resultado.Aceita && p.Instituicao == InstituicaoWeb.Colegio)
                NavegarWeb("http://colegio.sistemas/extensao");
            else
                AtualizarNavegador();
            _statusWeb.Text = resultado.Saida;
        }
        else if (p.Operacao is { } caminho && WebSimulada.Endereco(p.Url, out var uri))
            NavegarWeb(new Uri(uri, caminho).AbsoluteUri);
    }

    Color CorInstituicaoWeb(RespostaWeb? p)
    {
        if (p is { Status: not 200 }) return p.Status is 401 or 403 ? _cores.Alerta : _cores.Erro;
        return p?.Instituicao switch
        {
            InstituicaoWeb.Colegio => Color.FromHtml("#1c65b4"),
            InstituicaoWeb.Universidade => Color.FromHtml("#24664f"),
            InstituicaoWeb.Telecentro => Color.FromHtml("#235C59"),
            _ => _cores.Destaque,
        };
    }

    void AdicionarCartaoWeb(string titulo, string texto, string? etiqueta = null, string? urlAcao = null, string? rotuloAcao = null)
    {
        var cartao = new PanelContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        var identidade = IdentidadeWeb(_respostaWeb?.Instituicao);
        var cor = identidade is null ? _cores.Destaque : Color.FromHtml(identidade.Cor);
        var estilo = TemaMourisco.Caixa(identidade is null ? _cores.FundoVista : Color.FromHtml(identidade.Papel), identidade is null ? 8 : 0, 16, 12);
        estilo.BorderColor = _cores.Borda;
        estilo.SetBorderWidthAll(1);
        if (identidade is not null)
        {
            estilo.BorderColor = cor;
            if (_respostaWeb?.Instituicao == InstituicaoWeb.Colegio) estilo.BorderWidthTop = 4;
            else if (_respostaWeb?.Instituicao == InstituicaoWeb.Universidade) estilo.BorderWidthLeft = 4;
            else estilo.BorderWidthBottom = 4;
        }
        cartao.AddThemeStyleboxOverride("panel", estilo);

        var col = new VBoxContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        col.AddThemeConstantOverride("separation", 5);
        cartao.AddChild(col);

        var topo = new HFlowContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        topo.AddThemeConstantOverride("separation", 8);
        col.AddChild(topo);

        var rotuloTitulo = TextoDesktop(titulo);
        rotuloTitulo.AddThemeFontOverride("font", TemaMourisco.Seminegrito);
        rotuloTitulo.AddThemeColorOverride("font_color", identidade is null ? _cores.Texto : Color.FromHtml(identidade.Tinta));
        topo.AddChild(rotuloTitulo);

        if (!string.IsNullOrEmpty(etiqueta))
        {
            var selo = new Label { Text = etiqueta, AutowrapMode = TextServer.AutowrapMode.WordSmart, SizeFlagsHorizontal = Control.SizeFlags.ExpandFill, SizeFlagsVertical = Control.SizeFlags.ShrinkCenter };
            selo.AddThemeFontSizeOverride("font_size", Math.Max(12, _preferencias.Texto - 2));
            selo.AddThemeColorOverride("font_color", identidade is null ? _cores.TextoDestaque : cor);
            selo.AddThemeStyleboxOverride("normal", TemaMourisco.Caixa(new Color(cor, .12f), 6, 8, 2));
            topo.AddChild(selo);
        }

        var conteudo = TextoDesktop(texto);
        conteudo.AddThemeColorOverride("font_color", identidade is null ? _cores.Texto : Color.FromHtml(identidade.Tinta));
        col.AddChild(conteudo);
        if (urlAcao is not null && rotuloAcao is not null)
        {
            var destino = urlAcao;
            var b = Botao(col, rotuloAcao, () => NavegarWeb(destino));
            b.SizeFlagsHorizontal = Control.SizeFlags.ShrinkBegin;
        }
        _secoesWeb.AddChild(cartao);
    }

    void AtualizarNavegador()
    {
        if (_paginaWeb is null) return;
        var e = Computadores.Estado(Mundo, Computador);
        _voltarWeb.Disabled = e.Pagina <= 0;
        _avancarWeb.Disabled = e.Pagina < 0 || e.Pagina >= e.Navegacao.Count - 1;
        _acaoWeb.Visible = false;
        _rodapeWeb.Visible = false;
        _creditoWeb.Visible = false;
        _marcaPublicaWeb.Visible = false;
        _respostaWeb = null;
        _assinaturaInstitucionalWeb.Visible = false;
        _tituloWeb.Visible = true;
        _paginaWeb.Visible = true;
        foreach (var texto in new[] { _tituloWeb, _subtituloWeb, _statusWeb })
            texto.RemoveThemeColorOverride("font_color");
        LimparDesktop(_rotasWeb);
        LimparDesktop(_secoesWeb);
        _tituloWeb.AddThemeFontSizeOverride("font_size", _preferencias.Texto + 4);
        _paginaWeb.AddThemeFontSizeOverride("normal_font_size", _preferencias.Texto);

        var sessao = e.Usuario is null ? "Sessão visitante" : $"Conta: {e.Usuario}";
        if (e.Pagina < 0)
        {
            var estiloInicial = TemaMourisco.Caixa(_cores.FundoVista, 8, 14, 12);
            estiloInicial.BorderColor = _cores.Destaque;
            estiloInicial.SetBorderWidthAll(1);
            estiloInicial.BorderWidthLeft = 5;
            _cabecalhoWeb.AddThemeStyleboxOverride("panel", estiloInicial);
            _enderecoWeb.Text = "";
            _statusWeb.Text = $"{Homelab.DaMaquina(Computador).Nome} · Rede '{Computadores.Perfil(Computador).Rede}' · {sessao}";
            _tituloWeb.Text = "Rede de serviços";
            _subtituloWeb.Text = "Diretório de portais institucionais e serviços locais disponíveis no MouriscoOS";
            _subtituloWeb.Visible = true;
            _rotasWeb.Visible = false;
            _paginaWeb.Text = "Escolha uma instituição nos favoritos, clique em um portal abaixo ou digite um endereço HTTP.\nO alcance e as permissões dependem da rede física desta estação e da conta conectada no painel superior.";

            AdicionarCartaoWeb("Colégio Imperial · http://colegio.sistemas",
                "Portal acadêmico do Campus Centro: avisos do simulado, documentação do Laboratório de Informática (LAB-INFO-CI) e inscrição no Edital CI/EXT nº 04/2026 para atuação como bolsista no Telecentro.",
                "198.51.100.10 · Ensino e Extensão", "http://colegio.sistemas", "Abrir portal do Colégio");
            AdicionarCartaoWeb("Universidade Federal da Guanabara · http://universidade.sistemas",
                "Portal da Escola de Informática (Campus Urca): Bacharelado em Ciência da Computação, empresa júnior Guanabara Jr. e Edital PIBIC/UFGB nº 11/2026 de Iniciação Científica.",
                "198.51.100.20 · Ensino e Pesquisa", "http://universidade.sistemas", "Abrir portal da UFGB");
            AdicionarCartaoWeb("Telecentro · Fundação Manguinhos · http://telecentro.sistemas",
                "Espaço comunitário em Manguinhos com 10 postos públicos MouriscoOS, oficinas abertas de redes e manutenção e integração dos bolsistas do Colégio Imperial e da UFGB.",
                "198.51.100.30 · Território e Cidadania", "http://telecentro.sistemas", "Abrir portal do Telecentro");
            AdicionarCartaoWeb("Portal do Homelab · http://portal.lab",
                "Serviço HTTP do laboratório residencial (rede de casa), utilizado para testar resolução DNS, systemd, firewalld, SELinux e a página de encomendas da gráfica.",
                "Rede local · Casa", Homelab.UrlPortal, "Testar portal.lab");
            ComporPortalWeb();
            return;
        }

        var url = e.Navegacao[e.Pagina];
        var p = _respostaWeb = WebSimulada.Consultar(Mundo, Computador, url);
        if (!_enderecoWeb.HasFocus()) _enderecoWeb.Text = url;

        var destaque = CorInstituicaoWeb(p);
        var estiloCabecalho = TemaMourisco.Caixa(_cores.FundoVista, 8, 14, 12);
        estiloCabecalho.BorderColor = destaque;
        estiloCabecalho.SetBorderWidthAll(1);
        estiloCabecalho.BorderWidthLeft = 5;
        _cabecalhoWeb.AddThemeStyleboxOverride("panel", estiloCabecalho);

        AplicarIdentidadeWeb();

        var ipInfo = p.Ip is null ? "" : $" · {p.Ip}";
        _statusWeb.Text = $"{Homelab.DaMaquina(Computador).Nome} · {(p.Status == 0 ? "Sem resposta HTTP" : "HTTP " + p.Status)}{ipInfo} · {sessao}";
        _tituloWeb.Text = p.Titulo;
        _subtituloWeb.Text = p.Subtitulo ?? p.Url;
        var inicioInstitucional = p.Instituicao is not null && WebSimulada.Endereco(url, out var enderecoPagina) && enderecoPagina.AbsolutePath == "/";
        _subtituloWeb.Visible = !inicioInstitucional && !string.IsNullOrEmpty(_subtituloWeb.Text);
        _paginaWeb.Visible = !inicioInstitucional || p.Secoes.IsDefaultOrEmpty;

        var atalhos = p.Atalhos.IsDefaultOrEmpty ? default : p.Atalhos;
        _rotasWeb.Visible = !atalhos.IsDefaultOrEmpty;
        if (!atalhos.IsDefaultOrEmpty)
        {
            var urlLimpa = url.TrimEnd('/');
            foreach (var atalho in atalhos)
            {
                var destino = atalho.Url;
                var ativo = destino.TrimEnd('/') == urlLimpa;
                var b = Botao(_rotasWeb, atalho.Rotulo, () => NavegarWeb(destino), sugerido: ativo);
                b.AddThemeFontSizeOverride("font_size", Math.Max(12, _preferencias.Texto - 1));
                if (IdentidadeWeb(p.Instituicao) is { } identidade)
                {
                    var cor = Color.FromHtml(identidade.Cor);
                    b.AddThemeStyleboxOverride("normal", TemaMourisco.Caixa(ativo ? cor : Color.FromHtml(identidade.Papel), 0, 12, 8));
                    b.AddThemeStyleboxOverride("hover", TemaMourisco.Caixa(cor.Lightened(.15f), 0, 12, 8));
                    b.AddThemeStyleboxOverride("pressed", TemaMourisco.Caixa(cor, 0, 12, 8));
                    b.AddThemeColorOverride("font_color", ativo ? Colors.White : cor);
                    b.AddThemeColorOverride("font_hover_color", Colors.White);
                    b.AddThemeColorOverride("font_pressed_color", Colors.White);
                }
            }
        }

        var textoResumo = p.Secoes.IsDefaultOrEmpty ? p.Corpo : p.Resumo;
        _paginaWeb.Text = Regex.Replace(textoResumo, "<[^>]*>", "").Trim();

        if (!p.Secoes.IsDefaultOrEmpty)
            foreach (var s in p.Secoes)
                AdicionarCartaoWeb(s.Titulo, s.Texto, s.Etiqueta);

        ComporPortalWeb();

        var temCredito = p.Instituicao is not null;
        _rodapeWeb.Visible = temCredito;
        _creditoWeb.Visible = temCredito;
        _marcaPublicaWeb.Visible = temCredito;
        if (temCredito)
            _rodapeWeb.AddThemeStyleboxOverride("panel", TemaMourisco.Caixa(_cores.FundoLateral, 7, 10, 6));

        _acaoWeb.Visible = p.Operacao is not null;
        _acaoWeb.Text = p.Operacao switch
        {
            "inscrever" => p.Instituicao == InstituicaoWeb.Colegio ? "Confirmar inscrição" : "Inscrever-se no processo seletivo",
            "/extensao/revisao" => "Preparar inscrição",
            "/extensao" => "Consultar edital de extensão (/extensao)",
            "/pesquisa" => "Consultar edital de iniciação científica (/pesquisa)",
            _ => "Consultar processo seletivo",
        };
    }
}
