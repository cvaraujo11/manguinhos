using System.Linq;
using Godot;
using Manguinhos.Motor;

namespace Manguinhos.Jogo;

public partial class Estacao
{
    Janela _janRegistros = null!;
    ItemList _listaRegistros = null!;
    TextEdit _detalheRegistro = null!;
    OptionButton _origemRegistros = null!;
    Button _btnCopiarRegistro = null!;
    Button _btnCompartilharRegistro = null!;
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
        _btnCopiarRegistro = Botao(barra, "Copiar", () =>
        {
            if (_detalhesRegistros.Count > 0 && !string.IsNullOrWhiteSpace(_detalheRegistro.Text))
                CopiarTextoCompartilhado(_detalheRegistro.Text, "Registros");
        });
        _btnCompartilharRegistro = Botao(barra, "Compartilhar com a Cobra", () =>
        {
            if (_detalhesRegistros.Count == 0) return;
            var idx = _listaRegistros.GetSelectedItems().FirstOrDefault(-1);
            var texto = idx >= 0 && idx < _detalhesRegistros.Count ? _detalhesRegistros[idx] : _detalheRegistro.Text;
            if (string.IsNullOrWhiteSpace(texto)) return;
            AbrirModalCompartilharCobra(new ContextoDiagnostico(
                "Registros", Computador, null, texto, Partida.Atual.Dia.Rotina.ChamadoFixado, ValidadeDiagnosticoAtual()), _janRegistros);
        });
        var paineis = new VSplitContainer { SizeFlagsVertical = Control.SizeFlags.ExpandFill, SplitOffsets = new[] { 175 } };
        c.AddChild(paineis);
        _listaRegistros = new ItemList { CustomMinimumSize = new Vector2(0, 110) };
        _listaRegistros.ItemSelected += i => _detalheRegistro.Text = _detalhesRegistros[(int)i];
        paineis.AddChild(_listaRegistros);
        _detalheRegistro = new TextEdit { Editable = false, CustomMinimumSize = new Vector2(0, 100), WrapMode = TextEdit.LineWrappingMode.Boundary };
        _detalheRegistro.AddThemeFontOverride("font", TemaMourisco.Mono);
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
            foreach (var e in HistoricoDestaEstacao().Reverse())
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
        var temRegistros = _detalhesRegistros.Count > 0;
        _listaRegistros.Visible = temRegistros;
        if (_btnCopiarRegistro is not null)
        {
            _btnCopiarRegistro.Disabled = !temRegistros;
            _btnCopiarRegistro.TooltipText = temRegistros
                ? "Copiar registro selecionado para a área de transferência compartilhada."
                : "Nenhum registro disponível nesta origem.";
        }
        if (_btnCompartilharRegistro is not null)
        {
            _btnCompartilharRegistro.Disabled = !temRegistros;
            _btnCompartilharRegistro.TooltipText = temRegistros
                ? "Abrir prévia para compartilhar o registro com a Cobra."
                : "Nenhum registro disponível nesta origem.";
        }
        _detalheRegistro.Text = !temRegistros ? "Nenhum registro nesta origem. As operações aparecerão aqui conforme você trabalhar." : "Selecione um registro para consultar o detalhe.";
        _detalheRegistro.AddThemeFontSizeOverride("font_size", _preferencias.Texto);
    }
}
