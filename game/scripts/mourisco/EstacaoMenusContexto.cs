using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace Manguinhos.Jogo;

public sealed record ItemMenuContexto(string Texto, Action? Acao = null, bool Disponivel = true);

public partial class Estacao
{
    PanelContainer _menuContextoDesktop = null!;
    VBoxContainer _itensMenuContexto = null!;
    Control? _origemMenuContexto;

    void MontarMenuContextoDesktop()
    {
        _menuContextoDesktop = new PanelContainer
        {
            Name = "MenuContextoDesktop", Visible = false, ZIndex = 120,
            MouseFilter = Control.MouseFilterEnum.Stop,
        };
        _raiz.AddChild(_menuContextoDesktop);
        _itensMenuContexto = new VBoxContainer();
        _itensMenuContexto.AddThemeConstantOverride("separation", 3);
        _menuContextoDesktop.AddChild(_itensMenuContexto);
        AtualizarTemaMenuContexto();
    }

    void AtualizarTemaMenuContexto()
    {
        if (_menuContextoDesktop is not null)
            _menuContextoDesktop.AddThemeStyleboxOverride("panel", CaixaSobrepostaDesktop());
    }

    void AbrirMenuContextoDesktop(IEnumerable<ItemMenuContexto> itens, Vector2 ponteiroGlobal, Control? origem = null)
    {
        FecharMenuAplicativos(devolverFoco: false);
        FecharMenuContextoDesktop();
        foreach (var no in _itensMenuContexto.GetChildren())
        {
            _itensMenuContexto.RemoveChild(no);
            no.QueueFree();
        }
        _origemMenuContexto = origem;
        Button? primeiro = null;
        foreach (var item in itens)
        {
            if (item.Texto.Length == 0)
            {
                _itensMenuContexto.AddChild(new HSeparator());
                continue;
            }
            var acao = item.Acao;
            var b = new Button
            {
                Text = item.Texto, Disabled = !item.Disponivel || acao is null,
                Alignment = HorizontalAlignment.Left, SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
                TooltipText = item.Disponivel ? item.Texto : item.Texto + " · indisponível neste contexto",
            };
            b.Pressed += () =>
            {
                FecharMenuContextoDesktop();
                acao?.Invoke();
            };
            _itensMenuContexto.AddChild(b);
            if (primeiro is null && !b.Disabled) primeiro = b;
        }
        AtualizarTemaMenuContexto();
        _menuContextoDesktop.Visible = true;
        _menuContextoDesktop.MoveToFront();
        _menuContextoDesktop.ResetSize();
        var tamanho = _menuContextoDesktop.GetCombinedMinimumSize();
        _menuContextoDesktop.Size = tamanho;
        var ponteiro = _raiz.GetGlobalTransformWithCanvas().AffineInverse() * ponteiroGlobal;
        _menuContextoDesktop.Position = ponteiro.Clamp(Vector2.Zero, (_raiz.Size - tamanho).Max(Vector2.Zero));
        if (primeiro is not null)
            Callable.From(() => { if (_menuContextoDesktop.Visible && GodotObject.IsInstanceValid(primeiro)) primeiro.GrabFocus(); }).CallDeferred();
    }

    void FecharMenuContextoDesktop(bool devolverFoco = false)
    {
        if (_menuContextoDesktop is null) return;
        var origem = _origemMenuContexto;
        _menuContextoDesktop.Visible = false;
        _origemMenuContexto = null;
        if (devolverFoco && origem is not null && GodotObject.IsInstanceValid(origem) && origem.IsVisibleInTree()) origem.GrabFocus();
    }
}
