using System;
using System.Linq;
using Godot;

namespace Manguinhos.Jogo;

public partial class Estacao
{
    static readonly Vector2 TamanhoBaseDesktop = new(960, 540);
    static readonly int[] EscalasDesktop = { 80, 100, 125, 150 };
    Control _envolventeDesktop = null!;
    int _escalaDesktop = 100;

    void AplicarEscalaDesktop(int porcentagem, bool persistir = true)
    {
        _escalaDesktop = EscalasDesktop.Contains(porcentagem) ? porcentagem : 100;
        AjustarEscalaDesktop();
        Callable.From(() =>
        {
            AjustarEscalaDesktop();
            foreach (var j in _janelas) j.AjustarNaArea();
            AjustarSobreposicoes();
        }).CallDeferred();
        if (persistir) GuardarDesktop();
    }

    void AjustarEscalaDesktop()
    {
        if (_raiz is null || _envolventeDesktop is null) return;
        var fator = _escalaDesktop / 100f;
        _envolventeDesktop.CustomMinimumSize = TamanhoBaseDesktop * fator;
        _raiz.Scale = Vector2.One * fator;
        _raiz.Position = Vector2.Zero;
        _raiz.Size = (_envolventeDesktop.Size / fator).Max(TamanhoBaseDesktop);
    }

    bool _revelarFoco;

    void AgendarRolagemDoFoco(Control foco)
    {
        _revelarFoco = Aberta && _raiz.IsAncestorOf(foco);
    }

    // O Godot 4.8 rejeita EnsureControlVisible se um painel interno encobrir o alvo.
    // Revele primeiro o conteúdo do aplicativo, depois a janela e por fim o monitor.
    void RevelarFocoDesktop()
    {
        var foco = GetViewport().GuiGetFocusOwner();
        if (foco is null || !_raiz.IsAncestorOf(foco) || !foco.IsVisibleInTree()) return;
        var trecho = foco.GetGlobalRect();
        for (Node? pai = foco.GetParent(); pai != this && pai != null; pai = pai.GetParent())
        {
            if (pai is not ScrollContainer rolagem) continue;
            var transformacao = rolagem.GetGlobalTransform();
            var local = transformacao.AffineInverse() * trecho;
            var horizontal = rolagem.GetHScrollBar();
            var vertical = rolagem.GetVScrollBar();
            var tamanho = rolagem.Size - new Vector2(vertical.Visible ? vertical.Size.X : 0,
                horizontal.Visible ? horizontal.Size.Y : 0);
            if (!local.HasArea() || tamanho.X <= 0 || tamanho.Y <= 0) return;

            static int Deslocar(float inicio, float fim, float limite) =>
                inicio < 0 || fim - inicio > limite ? Mathf.FloorToInt(inicio) : Mathf.Max(0, Mathf.CeilToInt(fim - limite));

            var antes = new Vector2(rolagem.ScrollHorizontal, rolagem.ScrollVertical);
            if (horizontal.Visible) rolagem.ScrollHorizontal += Deslocar(local.Position.X, local.End.X, tamanho.X);
            if (vertical.Visible) rolagem.ScrollVertical += Deslocar(local.Position.Y, local.End.Y, tamanho.Y);
            local.Position += antes - new Vector2(rolagem.ScrollHorizontal, rolagem.ScrollVertical);
            trecho = transformacao * local.Intersection(new Rect2(Vector2.Zero, tamanho));
        }
    }

    void MontarAreaTrabalho()
    {
        var c = _paginaConfiguracoes;
        c.AddChild(TextoDesktop("Escala do MouriscoOS", true));
        c.AddChild(TextoDesktop("Amplia somente esta área de trabalho. A interface geral do jogo não muda. Em telas menores, a rolagem mantém todos os controles acessíveis.", true));
        var linhaEscala = new HBoxContainer();
        linhaEscala.AddThemeConstantOverride("separation", 10);
        c.AddChild(linhaEscala);
        linhaEscala.AddChild(TextoDesktop("Escala da interface"));
        var seletor = new OptionButton { Name = "EscalaMouriscoOS", TooltipText = "Escala independente do MouriscoOS" };
        foreach (var escala in EscalasDesktop) seletor.AddItem(escala + "%", escala);
        seletor.Select(Math.Max(0, Array.IndexOf(EscalasDesktop, _escalaDesktop)));
        seletor.ItemSelected += indice => AplicarEscalaDesktop(seletor.GetItemId((int)indice));
        linhaEscala.AddChild(seletor);
        Botao(linhaEscala, "Usar 100%", () => AplicarEscalaDesktop(100));
        c.AddChild(new HSeparator());
        c.AddChild(TextoDesktop("Atalhos da área de trabalho", true));
        c.AddChild(TextoDesktop("Duplo clique abre. Arraste para outra célula da grade. Botão direito mostra as ações disponíveis.", true));
        for (var i = 0; i < _atalhosDesktop.Count; i++)
        {
            var indice = i;
            var id = _atalhosDesktop[i];
            var app = CatalogoAplicativos.Obter(id);
            var linha = new HBoxContainer();
            linha.AddThemeConstantOverride("separation", 6);
            c.AddChild(linha);
            var nome = TextoDesktop($"{i + 1}. {app.Nome}");
            linha.AddChild(nome);
            var subir = Botao(linha, "↑", () => { MoverAtalhoDesktop(id, -1); AtualizarConfiguracoes(); });
            subir.Disabled = indice == 0;
            subir.TooltipText = "Mover atalho para cima";
            var descer = Botao(linha, "↓", () => { MoverAtalhoDesktop(id, 1); AtualizarConfiguracoes(); });
            descer.Disabled = indice == _atalhosDesktop.Count - 1;
            descer.TooltipText = "Mover atalho para baixo";
            var remover = Botao(linha, "Remover", () => { RemoverAtalhoDesktop(id); AtualizarConfiguracoes(); });
            remover.TooltipText = "Remove somente o atalho; não fecha o aplicativo";
        }
        if (_atalhosDesktop.Count == 0) c.AddChild(TextoDesktop("Nenhum atalho. Adicione um aplicativo abaixo.", true));
        var adicionar = new HBoxContainer();
        adicionar.AddThemeConstantOverride("separation", 8);
        c.AddChild(adicionar);
        var disponiveis = CatalogoAplicativos.Todos.Where(a => !_atalhosDesktop.Contains(a.Id, StringComparer.Ordinal)).ToList();
        var aplicativos = new OptionButton { Name = "NovoAtalhoDesktop", SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        foreach (var app in disponiveis) aplicativos.AddItem(app.Nome + " · " + app.Categoria);
        adicionar.AddChild(aplicativos);
        var botaoAdicionar = Botao(adicionar, "Adicionar atalho", () =>
        {
            if (aplicativos.Selected >= 0 && aplicativos.Selected < disponiveis.Count) AdicionarAtalhoDesktop(disponiveis[aplicativos.Selected].Id);
            AtualizarConfiguracoes();
        });
        aplicativos.Disabled = botaoAdicionar.Disabled = disponiveis.Count == 0;
        if (disponiveis.Count == 0) aplicativos.AddItem("Todos os aplicativos já têm atalho");
        var acoes = new HBoxContainer();
        acoes.AddThemeConstantOverride("separation", 8);
        c.AddChild(acoes);
        var organizar = Botao(acoes, "Organizar em grade", () => OrganizarIconesEmGrade());
        organizar.Disabled = _atalhosDesktop.Count == 0;
        Botao(acoes, "Restaurar padrão", () => { RestaurarAtalhosPadrao(); AplicarEscalaDesktop(100); AtualizarConfiguracoes(); });
        c.AddChild(TextoDesktop("As preferências são salvas por computador. Restaurar padrão recupera Terminal, Arquivos e Navegador, a grade inicial e a escala de 100%.", true));
    }
}
