using System.Linq;
using Godot;

namespace Manguinhos.Jogo;

public partial class Estacao
{
    Janela _janRegistros = null!;
    ItemList _listaRegistros = null!;
    TextEdit _detalheRegistro = null!;
    OptionButton _origemRegistros = null!;
    readonly System.Collections.Generic.List<string> _detalhesRegistros = new();
    string? _assinaturaRegistros;

    void MontarRegistrosDesktop()
    {
        _janRegistros = NovaJanela("Registros", new Vector2(250, 10), new Vector2(800, 470));
        var c = _janRegistros.Conteudo;
        var barra = new HBoxContainer();
        c.AddChild(barra);
        barra.AddChild(TextoDesktop("Origem dos registros"));
        _origemRegistros = new OptionButton();
        _origemRegistros.AddItem("Comandos desta estação");
        _origemRegistros.AddItem("Serviço portal · homelab");
        _origemRegistros.ItemSelected += _ => AtualizarRegistrosDesktop(forcar: true);
        barra.AddChild(_origemRegistros);
        var paineis = new VSplitContainer { SizeFlagsVertical = Control.SizeFlags.ExpandFill, SplitOffsets = new[] { 175 } };
        c.AddChild(paineis);
        _listaRegistros = new ItemList { CustomMinimumSize = new Vector2(0, 110) };
        _listaRegistros.ItemSelected += i => _detalheRegistro.Text = _detalhesRegistros[(int)i];
        paineis.AddChild(_listaRegistros);
        _detalheRegistro = new TextEdit { Editable = false, CustomMinimumSize = new Vector2(0, 100), WrapMode = TextEdit.LineWrappingMode.Boundary };
        _detalheRegistro.AddThemeFontOverride("font", Paleta.AdwaitaMono);
        paineis.AddChild(_detalheRegistro);
        _janRegistros.Visible = false;
        AppNoDash("calendar", _janRegistros, () => AtualizarRegistrosDesktop(forcar: true));
    }

    void AtualizarRegistrosDesktop(bool forcar = false)
    {
        if (_listaRegistros is null) return;
        _origemRegistros.SetItemDisabled(1, !EhOPcDeCasa);
        if (!EhOPcDeCasa && _origemRegistros.Selected == 1) _origemRegistros.Select(0);
        var assinatura = $"{_origemRegistros.Selected}:" + string.Join('|', Mundo.Historico.Select(e => $"{e.Maquina}:{e.Entrada}:{e.Saida}")) + string.Join('|', Mundo.Journal);
        if (!forcar && assinatura == _assinaturaRegistros) return;
        _assinaturaRegistros = assinatura;
        _listaRegistros.Clear();
        _detalhesRegistros.Clear();
        if (_origemRegistros.Selected == 0)
        {
            foreach (var e in Mundo.Historico.Where(e => MaquinasVisiveis.Any(m => m.Id == e.Maquina)).Reverse())
            {
                _listaRegistros.AddItem($"{Manguinhos.Motor.Homelab.DaMaquina(e.Maquina).Nome}  ·  {e.Entrada}");
                _detalhesRegistros.Add($"Máquina: {Manguinhos.Motor.Homelab.DaMaquina(e.Maquina).Nome}\nComando: {e.Entrada}\n\n{e.Saida}");
            }
        }
        else
        {
            foreach (var linha in Mundo.Journal.Reverse())
            {
                _listaRegistros.AddItem(linha);
                _detalhesRegistros.Add($"Origem: serviço portal do homelab\n\n{linha}");
            }
        }
        _detalheRegistro.Text = _detalhesRegistros.Count == 0 ? "Nenhum registro nesta origem. As operações aparecerão aqui conforme você trabalhar." : "Selecione um registro para consultar o detalhe.";
        _detalheRegistro.AddThemeFontSizeOverride("font_size", _preferencias.Texto);
    }
}
