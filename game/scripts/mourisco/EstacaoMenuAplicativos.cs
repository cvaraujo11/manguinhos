using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using Godot;
using Manguinhos.Motor;

namespace Manguinhos.Jogo;

public partial class Estacao
{
    PanelContainer _menuAplicativos = null!;
    LineEdit _buscaAplicativos = null!;
    VBoxContainer _resultadosAplicativos = null!;
    ScrollContainer _rolagemAplicativos = null!;
    Label _statusPesquisa = null!;
    readonly List<Button> _resultadosNavegaveis = new();
    int _indiceResultado = -1;

    static string NormalizarPesquisa(string texto)
    {
        var decomposto = texto.Normalize(NormalizationForm.FormD);
        var resultado = new StringBuilder(decomposto.Length);
        foreach (var c in decomposto)
            if (CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark) resultado.Append(char.ToLowerInvariant(c));
        return resultado.ToString().Normalize(NormalizationForm.FormC);
    }

    void MontarMenuAplicativos()
    {
        _menuAplicativos = new PanelContainer { Name = "MenuAplicativos", Visible = false, ZIndex = 100 };
        _raiz.AddChild(_menuAplicativos);
        var coluna = new VBoxContainer();
        coluna.AddThemeConstantOverride("separation", 10);
        _menuAplicativos.AddChild(coluna);
        var titulo = TextoDesktop("Aplicativos e pesquisa");
        titulo.AddThemeFontOverride("font", Paleta.AdwaitaSansNegrito);
        titulo.AddThemeFontSizeOverride("font_size", _preferencias.Texto + 3);
        coluna.AddChild(titulo);
        _buscaAplicativos = new LineEdit
        {
            Name = "PesquisaUnificada",
            PlaceholderText = "Pesquisar aplicativos e arquivos",
            ClearButtonEnabled = true,
            TooltipText = "Setas selecionam · Enter abre · Esc fecha",
        };
        _buscaAplicativos.TextChanged += _ => AtualizarMenuAplicativos();
        coluna.AddChild(_buscaAplicativos);
        _statusPesquisa = TextoDesktop("Digite parte de um nome, com ou sem acentos.", true);
        coluna.AddChild(_statusPesquisa);
        _rolagemAplicativos = new ScrollContainer
        {
            Name = "ResultadosPesquisa",
            HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled,
            FollowFocus = true,
            SizeFlagsVertical = Control.SizeFlags.ExpandFill,
        };
        coluna.AddChild(_rolagemAplicativos);
        _resultadosAplicativos = new VBoxContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        _resultadosAplicativos.AddThemeConstantOverride("separation", 5);
        _rolagemAplicativos.AddChild(_resultadosAplicativos);
        _raiz.Resized += AjustarMenuAplicativos;
        AjustarMenuAplicativos();
        AtualizarTemaMenuAplicativos();
        AtualizarMenuAplicativos();
    }

    void AjustarMenuAplicativos()
    {
        if (_menuAplicativos is null || _raiz is null) return;
        var largura = Mathf.Clamp(_raiz.Size.X - 24, 280, 450);
        var altura = Mathf.Clamp(_raiz.Size.Y - TemaMourisco.AlturaPainel - 92, 220, 520);
        _menuAplicativos.Position = new Vector2(12, TemaMourisco.AlturaPainel + 8);
        _menuAplicativos.CustomMinimumSize = new Vector2(largura, altura);
        _menuAplicativos.Size = new Vector2(largura, altura);
        _rolagemAplicativos.CustomMinimumSize = new Vector2(0, Mathf.Max(100, altura - 142));
    }

    void AtualizarTemaMenuAplicativos()
    {
        if (_menuAplicativos is null) return;
        _menuAplicativos.AddThemeStyleboxOverride("panel", CaixaSobrepostaDesktop());
    }

    void AlternarMenuAplicativos()
    {
        if (_menuAplicativos.Visible) FecharMenuAplicativos();
        else AbrirMenuAplicativos();
    }

    void AbrirMenuAplicativos()
    {
        _painelEstado.Visible = _notificacaoDesktop.Visible = false;
        _menuAplicativos.Visible = true;
        _menuAplicativos.MoveToFront();
        _buscaAplicativos.Clear();
        AjustarMenuAplicativos();
        AtualizarMenuAplicativos();
        Callable.From(() => _buscaAplicativos.GrabFocus()).CallDeferred();
    }

    void FecharMenuAplicativos(bool devolverFoco = true)
    {
        if (_menuAplicativos is null) return;
        _menuAplicativos.Visible = false;
        if (devolverFoco && Aberta) _botaoAtividades.GrabFocus();
    }

    void AdicionarCabecalhoResultados(string texto)
    {
        var rotulo = TextoDesktop(texto, true);
        rotulo.AddThemeFontOverride("font", Paleta.AdwaitaSansNegrito);
        _resultadosAplicativos.AddChild(rotulo);
    }

    Button AdicionarResultado(AplicativoDesktop app)
    {
        var b = new Button
        {
            Name = "Resultado-" + app.Id,
            Text = app.Nome,
            TooltipText = app.Descricao,
            Icon = Paleta.Icone(app.Icone),
            Alignment = HorizontalAlignment.Left,
            SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
            ClipText = true,
        };
        b.AddThemeConstantOverride("icon_max_width", 20);
        b.Pressed += () => AbrirResultadoAplicativo(app.Id);
        _resultadosAplicativos.AddChild(b);
        _resultadosNavegaveis.Add(b);
        return b;
    }

    void AdicionarResultadoArquivo(string caminho)
    {
        var nome = caminho.Split('/', StringSplitOptions.RemoveEmptyEntries).LastOrDefault() ?? caminho;
        var b = new Button
        {
            Name = "Resultado-arquivo",
            Text = nome + "  ·  " + caminho,
            TooltipText = $"{Homelab.DaMaquina(_maquinaArquivos).Nome}:{caminho}\nAbrir em Arquivos",
            Icon = Paleta.Icone("terminal"),
            Alignment = HorizontalAlignment.Left,
            SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
            ClipText = true,
        };
        b.AddThemeConstantOverride("icon_max_width", 18);
        b.Pressed += () => AbrirResultadoArquivo(caminho);
        _resultadosAplicativos.AddChild(b);
        _resultadosNavegaveis.Add(b);
    }

    void AtualizarMenuAplicativos()
    {
        if (_resultadosAplicativos is null) return;
        LimparDesktop(_resultadosAplicativos);
        _resultadosNavegaveis.Clear();
        _indiceResultado = -1;
        var consulta = NormalizarPesquisa(_buscaAplicativos.Text.Trim());
        if (consulta.Length == 0)
        {
            _statusPesquisa.Text = "Enter abre o aplicativo em foco · Ctrl+K abre ou fecha esta visão.";
            foreach (var categoria in CatalogoAplicativos.Todos.Select(a => a.Categoria).Distinct())
            {
                AdicionarCabecalhoResultados(categoria);
                foreach (var app in CatalogoAplicativos.Todos.Where(a => a.Categoria == categoria)) AdicionarResultado(app);
            }
        }
        else
        {
            var apps = CatalogoAplicativos.Todos.Where(a =>
                NormalizarPesquisa(a.Nome + " " + a.Descricao + " " + a.Categoria).Contains(consulta, StringComparison.Ordinal)).ToList();
            if (apps.Count > 0)
            {
                AdicionarCabecalhoResultados("Aplicativos");
                foreach (var app in apps) AdicionarResultado(app);
            }
            if (Computadores.Acessivel(Mundo, Computador, _maquinaArquivos))
            {
                var arquivos = Mundo.ArquivosDe(_maquinaArquivos)
                    .Where(c => NormalizarPesquisa(c).Contains(consulta, StringComparison.Ordinal))
                    .OrderBy(c => c, StringComparer.Ordinal).Take(12).ToList();
                if (arquivos.Count > 0)
                {
                    AdicionarCabecalhoResultados("Arquivos · " + Homelab.DaMaquina(_maquinaArquivos).Nome);
                    foreach (var caminho in arquivos) AdicionarResultadoArquivo(caminho);
                }
            }
            _statusPesquisa.Text = _resultadosNavegaveis.Count == 0
                ? "Nenhum resultado acessível neste contexto. Tente outro termo."
                : $"{_resultadosNavegaveis.Count} resultado(s) · setas e Enter para abrir";
        }
        if (_resultadosNavegaveis.Count > 0) SelecionarResultadoPesquisa(0);
    }

    void SelecionarResultadoPesquisa(int indice)
    {
        if (_resultadosNavegaveis.Count == 0) return;
        _indiceResultado = (indice % _resultadosNavegaveis.Count + _resultadosNavegaveis.Count) % _resultadosNavegaveis.Count;
        for (var i = 0; i < _resultadosNavegaveis.Count; i++)
        {
            var selecionado = i == _indiceResultado;
            _resultadosNavegaveis[i].AddThemeStyleboxOverride("normal", TemaMourisco.Caixa(
                selecionado ? new Color(_cores.Destaque, .30f) : Colors.Transparent, TemaMourisco.RaioBotao, 10, 6));
        }
        _rolagemAplicativos.EnsureControlVisible(_resultadosNavegaveis[_indiceResultado]);
    }

    void AbrirResultadoAplicativo(string id)
    {
        var janela = _janelas.First(j => j.IdAplicativo == id);
        FecharMenuAplicativos(devolverFoco: false);
        AbrirAplicativo(janela, id switch
        {
            "terminal" => () => _entrada.GrabFocus(),
            "arquivos" => AtualizarArquivos,
            "navegador" => AtualizarNavegador,
            "rede" => AtualizarRede,
            "papo" => () => AtualizarPapo(forcar: true),
            "correio" => () => AtualizarCorreioDesktop(forcar: true),
            "registros" => () => AtualizarRegistrosDesktop(forcar: true),
            "configuracoes" => AtualizarConfiguracoes,
            _ => null,
        });
    }

    void AbrirResultadoArquivo(string caminho)
    {
        if (!Computadores.Acessivel(Mundo, Computador, _maquinaArquivos) || Mundo.Ler(_maquinaArquivos, caminho) is null) return;
        FecharMenuAplicativos(devolverFoco: false);
        _caminho = caminho;
        AbrirAplicativo(_janArquivos, AtualizarArquivos);
        MostrarArquivo();
        GuardarDesktop();
    }
}
