using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Manguinhos.Motor;

namespace Manguinhos.Jogo;

public partial class Estacao
{
    static readonly Vector2 CelulaAtalho = new(88, 88);
    static readonly Vector2 MargemAtalhos = new(8, 8);
    static readonly string[] AtalhosPadrao = { "terminal", "arquivos", "navegador" };
    readonly List<string> _atalhosDesktop = new();
    readonly Dictionary<string, PosicaoAtalho> _posicoesAtalhos = new(StringComparer.Ordinal);
    readonly Dictionary<string, AtalhoDesktop> _iconesAtalhos = new(StringComparer.Ordinal);
    Control _iconesDesktop = null!;
    AtalhoDesktop? _atalhoEmInteracao;

    int ColunasAtalhos => Mathf.Max(1, Mathf.FloorToInt((_area.Size.X - MargemAtalhos.X * 2) / CelulaAtalho.X));
    int LinhasAtalhos => Mathf.Max(1, Mathf.FloorToInt((_area.Size.Y - MargemAtalhos.Y * 2) / CelulaAtalho.Y));

    void MontarAtalhosDesktop()
    {
        _iconesDesktop = new Control { Name = "IconesDesktop", MouseFilter = Control.MouseFilterEnum.Ignore };
        _iconesDesktop.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        _area.AddChild(_iconesDesktop);
        _area.GuiInput += evento =>
        {
            if (evento is not InputEventMouseButton { ButtonIndex: MouseButton.Right, Pressed: true } botao) return;
            AbrirMenuContextoAreaDesktop(botao.GlobalPosition);
            _area.AcceptEvent();
        };
        _area.Resized += () => AplicarDisposicaoIcones();
    }

    void RestaurarAtalhosDesktop(EstadoEstacao e)
    {
        _atalhoEmInteracao?.CancelarInteracao();
        _atalhosDesktop.Clear();
        IEnumerable<string> ids = e.AtalhosDesktop is { } salvos ? salvos : AtalhosPadrao;
        foreach (var id in ids)
            if (CatalogoAplicativos.Todos.Any(a => a.Id == id) && !_atalhosDesktop.Contains(id, StringComparer.Ordinal)) _atalhosDesktop.Add(id);
        _posicoesAtalhos.Clear();
        if (e.PosicoesAtalhos is { } posicoes)
            foreach (var (id, posicao) in posicoes)
                if (_atalhosDesktop.Contains(id, StringComparer.Ordinal)) _posicoesAtalhos[id] = posicao;
        ReconstruirIconesDesktop();
    }

    void ReconstruirIconesDesktop()
    {
        foreach (var no in _iconesDesktop.GetChildren())
        {
            _iconesDesktop.RemoveChild(no);
            no.QueueFree();
        }
        _iconesAtalhos.Clear();
        foreach (var id in _atalhosDesktop) CriarIconeDesktop(id);
        AplicarDisposicaoIcones();
    }

    void CriarIconeDesktop(string id)
    {
        if (_iconesAtalhos.ContainsKey(id) || CatalogoAplicativos.Todos.FirstOrDefault(a => a.Id == id) is not { } app) return;
        var icone = new AtalhoDesktop(app);
        icone.AplicarTema(_cores);
        _iconesDesktop.AddChild(icone);
        _iconesAtalhos.Add(id, icone);
        icone.InteracaoIniciou += a => _atalhoEmInteracao = a;
        icone.InteracaoTerminou += _ => _atalhoEmInteracao = null;
        icone.SolicitouAbrir += a => AbrirResultadoAplicativo(a.IdAplicativo);
        icone.SolicitouContexto += (a, ponteiro) => AbrirMenuContextoAtalho(a, ponteiro);
        icone.SolicitouEncaixe += EncaixarAtalhoDesktop;
    }

    PosicaoAtalho CelulaPadrao(int indice)
    {
        var linhas = LinhasAtalhos;
        return new PosicaoAtalho(indice / linhas, indice % linhas);
    }

    PosicaoAtalho LimitarCelula(PosicaoAtalho celula) => new(
        Math.Clamp(celula.Coluna, 0, ColunasAtalhos - 1), Math.Clamp(celula.Linha, 0, LinhasAtalhos - 1));

    Vector2 PontoDaCelula(PosicaoAtalho celula) => MargemAtalhos + new Vector2(celula.Coluna * CelulaAtalho.X, celula.Linha * CelulaAtalho.Y);

    PosicaoAtalho CelulaLivreMaisProxima(PosicaoAtalho desejada, string id, IReadOnlySet<PosicaoAtalho>? ocupadasExtras = null)
    {
        var ocupadas = _posicoesAtalhos.Where(p => p.Key != id).Select(p => p.Value).ToHashSet();
        if (ocupadasExtras is not null) ocupadas.UnionWith(ocupadasExtras);
        var celula = LimitarCelula(desejada);
        var livres = new List<PosicaoAtalho>();
        for (var coluna = 0; coluna < ColunasAtalhos; coluna++)
            for (var linha = 0; linha < LinhasAtalhos; linha++)
                if (!ocupadas.Contains(new PosicaoAtalho(coluna, linha))) livres.Add(new PosicaoAtalho(coluna, linha));
        return livres.OrderBy(p => MathF.Pow(p.Coluna - celula.Coluna, 2) + MathF.Pow(p.Linha - celula.Linha, 2))
            .ThenBy(p => p.Coluna).ThenBy(p => p.Linha).FirstOrDefault(celula);
    }

    void AplicarDisposicaoIcones()
    {
        if (_iconesDesktop is null || _area.Size.X <= 0 || _area.Size.Y <= 0) return;
        var definitivas = new Dictionary<string, PosicaoAtalho>(StringComparer.Ordinal);
        for (var i = 0; i < _atalhosDesktop.Count; i++)
        {
            var id = _atalhosDesktop[i];
            if (!_iconesAtalhos.TryGetValue(id, out var icone)) continue;
            var desejada = _posicoesAtalhos.TryGetValue(id, out var salva) ? LimitarCelula(salva) : LimitarCelula(CelulaPadrao(i));
            desejada = CelulaLivreMaisProxima(desejada, id, definitivas.Values.ToHashSet());
            definitivas[id] = desejada;
            icone.Position = PontoDaCelula(desejada);
        }
        _posicoesAtalhos.Clear();
        foreach (var (id, celula) in definitivas) _posicoesAtalhos[id] = celula;
    }

    void EncaixarAtalhoDesktop(AtalhoDesktop icone)
    {
        var posicao = icone.Position - MargemAtalhos;
        var desejada = new PosicaoAtalho(Mathf.RoundToInt(posicao.X / CelulaAtalho.X), Mathf.RoundToInt(posicao.Y / CelulaAtalho.Y));
        _posicoesAtalhos[icone.IdAplicativo] = CelulaLivreMaisProxima(desejada, icone.IdAplicativo);
        AplicarDisposicaoIcones();
        GuardarDesktop();
    }

    void AdicionarAtalhoDesktop(string id)
    {
        if (_atalhosDesktop.Contains(id, StringComparer.Ordinal) || CatalogoAplicativos.Todos.All(a => a.Id != id)) return;
        _atalhosDesktop.Add(id);
        _posicoesAtalhos[id] = CelulaPadrao(_atalhosDesktop.Count - 1);
        CriarIconeDesktop(id);
        AplicarDisposicaoIcones();
        GuardarDesktop();
    }

    void RemoverAtalhoDesktop(string id)
    {
        if (!_atalhosDesktop.Remove(id)) return;
        if (_iconesAtalhos.Remove(id, out var icone))
        {
            if (_atalhoEmInteracao == icone) icone.CancelarInteracao();
            _iconesDesktop.RemoveChild(icone);
            icone.QueueFree();
        }
        _posicoesAtalhos.Remove(id);
        AplicarDisposicaoIcones();
        GuardarDesktop();
    }

    void MoverAtalhoDesktop(string id, int deslocamento)
    {
        var indice = _atalhosDesktop.IndexOf(id);
        var destino = indice + deslocamento;
        if (indice < 0 || destino < 0 || destino >= _atalhosDesktop.Count) return;
        (_atalhosDesktop[indice], _atalhosDesktop[destino]) = (_atalhosDesktop[destino], _atalhosDesktop[indice]);
        if (_posicoesAtalhos.ContainsKey(id) && _posicoesAtalhos.ContainsKey(_atalhosDesktop[indice]))
            (_posicoesAtalhos[id], _posicoesAtalhos[_atalhosDesktop[indice]]) = (_posicoesAtalhos[_atalhosDesktop[indice]], _posicoesAtalhos[id]);
        AplicarDisposicaoIcones();
        GuardarDesktop();
    }

    void OrganizarIconesEmGrade()
    {
        _posicoesAtalhos.Clear();
        AplicarDisposicaoIcones();
        GuardarDesktop();
    }

    void RestaurarAtalhosPadrao()
    {
        _atalhoEmInteracao?.CancelarInteracao();
        _atalhosDesktop.Clear();
        _atalhosDesktop.AddRange(AtalhosPadrao);
        _posicoesAtalhos.Clear();
        ReconstruirIconesDesktop();
        GuardarDesktop();
    }

    void AbrirMenuContextoAreaDesktop(Vector2 ponteiro)
    {
        var itens = new List<ItemMenuContexto> { new("Adicionar atalho", Disponivel: false) };
        var ausentes = CatalogoAplicativos.Todos.Where(a => !_atalhosDesktop.Contains(a.Id, StringComparer.Ordinal)).ToList();
        if (ausentes.Count == 0) itens.Add(new ItemMenuContexto("Todos os aplicativos já têm atalho", Disponivel: false));
        foreach (var app in ausentes) itens.Add(new ItemMenuContexto(app.Nome, () => AdicionarAtalhoDesktop(app.Id)));
        itens.Add(new ItemMenuContexto(""));
        itens.Add(new ItemMenuContexto("Organizar ícones em grade", OrganizarIconesEmGrade, _atalhosDesktop.Count > 0));
        itens.Add(new ItemMenuContexto("Restaurar atalhos e disposição padrão", RestaurarAtalhosPadrao));
        itens.Add(new ItemMenuContexto("Personalizar em Configurações", () => AbrirConfiguracoes("Área de trabalho")));
        AbrirMenuContextoDesktop(itens, ponteiro);
    }

    void AbrirMenuContextoAtalho(AtalhoDesktop atalho, Vector2 ponteiro)
    {
        AbrirMenuContextoDesktop(new[]
        {
            new ItemMenuContexto("Abrir " + atalho.Text, () => AbrirResultadoAplicativo(atalho.IdAplicativo)),
            new ItemMenuContexto("Remover atalho", () => RemoverAtalhoDesktop(atalho.IdAplicativo)),
            new ItemMenuContexto(""),
            new ItemMenuContexto("Organizar ícones em grade", OrganizarIconesEmGrade),
            new ItemMenuContexto("Personalizar em Configurações", () => AbrirConfiguracoes("Área de trabalho")),
        }, ponteiro, atalho);
    }

    void AbrirMenuContextoDash(Janela janela, Vector2 ponteiro, Button origem)
    {
        var id = janela.IdAplicativo;
        var estado = EstadoDe(janela);
        var itens = new List<ItemMenuContexto>
        {
            new(estado == EstadoAplicativo.Minimizado ? "Restaurar" : "Abrir", () => AbrirResultadoAplicativo(id)),
            new("Minimizar", janela.Minimizar, janela.Visible),
            new("Fechar", janela.Fechar, estado != EstadoAplicativo.Fechado),
            new(""),
        };
        if (_atalhosDesktop.Contains(id, StringComparer.Ordinal)) itens.Add(new ItemMenuContexto("Remover da área de trabalho", () => RemoverAtalhoDesktop(id)));
        else itens.Add(new ItemMenuContexto("Adicionar à área de trabalho", () => AdicionarAtalhoDesktop(id)));
        itens.Add(new ItemMenuContexto("Personalizar atalhos", () => AbrirConfiguracoes("Área de trabalho")));
        AbrirMenuContextoDesktop(itens, ponteiro, origem);
    }
}
