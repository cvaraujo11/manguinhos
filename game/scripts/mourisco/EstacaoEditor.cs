using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace Manguinhos.Jogo;

public partial class Estacao
{
    readonly Dictionary<string, (string Texto, string Base)> _edicoesDesktop = new();
    string _arquivoBaseDesktop = "";
    string? _arvoreChaveDesktop;
    bool _montandoArvoreDesktop, _sincronizandoEditorDesktop;
    Label _posicaoEditor = null!;
    string ChaveEdicaoDesktop => $"{_maquinaArquivos}:{_caminho}";

    void AtualizarArvoreDesktop()
    {
        var caminhos = Mundo.ArquivosDe(_maquinaArquivos).OrderBy(p => p, StringComparer.Ordinal).ToList();
        var chave = $"{_maquinaArquivos}:" + string.Join('|', caminhos);
        if (chave == _arvoreChaveDesktop) return;
        _arvoreChaveDesktop = chave;
        _montandoArvoreDesktop = true;
        _lista.Clear();
        var raiz = _lista.CreateItem();
        var pastas = new Dictionary<string, TreeItem> { [""] = raiz };
        foreach (var caminho in caminhos)
        {
            var partes = caminho.Split('/', StringSplitOptions.RemoveEmptyEntries);
            var pai = raiz;
            var prefixo = "";
            for (var i = 0; i < partes.Length; i++)
            {
                prefixo += "/" + partes[i];
                var arquivo = i == partes.Length - 1;
                if (!arquivo && pastas.TryGetValue(prefixo, out var existente)) { pai = existente; continue; }
                var item = _lista.CreateItem(pai);
                item.SetText(0, partes[i]);
                item.SetTooltipText(0, prefixo);
                item.SetIcon(0, Paleta.Icone(arquivo ? "terminal" : "folder"));
                item.SetIconMaxWidth(0, 16);
                item.SetIconModulate(0, arquivo ? _cores.TextoApagado : _cores.TextoDestaque);
                if (arquivo)
                {
                    item.SetMetadata(0, caminho);
                    if (caminho == _caminho) item.Select(0);
                }
                else { item.SetSelectable(0, false); pastas[prefixo] = item; pai = item; }
            }
        }
        _montandoArvoreDesktop = false;
    }

    void DefinirTextoEditor(string texto)
    {
        if (_editor.Text == texto) return;
        _sincronizandoEditorDesktop = true;
        var linha = _editor.GetCaretLine();
        var coluna = _editor.GetCaretColumn();
        var rolagem = _editor.ScrollVertical;
        _editor.Text = texto;
        _editor.SetCaretLine(Math.Min(linha, _editor.GetLineCount() - 1));
        _editor.SetCaretColumn(coluna);
        _editor.ScrollVertical = rolagem;
        _sincronizandoEditorDesktop = false;
    }

    void AoEditarDesktop()
    {
        if (_sincronizandoEditorDesktop || !_editor.Editable || _caminho is null) return;
        var chave = ChaveEdicaoDesktop;
        if (_editor.Text == _arquivoBaseDesktop) _edicoesDesktop.Remove(chave);
        else
        {
            var original = _edicoesDesktop.TryGetValue(chave, out var anterior) ? anterior.Base : _arquivoBaseDesktop;
            _edicoesDesktop[chave] = (_editor.Text, original);
        }
        _estadoArquivo.Text = $"{Manguinhos.Motor.Homelab.DaMaquina(_maquinaArquivos).Nome}:{_caminho}" + (_edicoesDesktop.ContainsKey(chave) ? " · alterações pendentes" : " · salvo");
        GuardarDesktop();
    }

    void AtualizarPosicaoEditor()
    {
        if (_posicaoEditor is not null) _posicaoEditor.Text = $"Ln {_editor.GetCaretLine() + 1}, Col {_editor.GetCaretColumn() + 1} · Ctrl+S salva";
    }

    CodeHighlighter RealceDesktop(string caminho)
    {
        var realce = new CodeHighlighter
        {
            NumberColor = _cores.TextoDestaque, SymbolColor = _cores.TextoDestaque,
            FunctionColor = _cores.TextoDestaque, MemberVariableColor = _cores.Texto,
        };
        realce.AddColorRegion("\"", "\"", _cores.Sucesso);
        realce.AddColorRegion("'", "'", _cores.Sucesso);
        realce.AddColorRegion("#", "", _cores.TextoApagado, true);
        if (caminho.EndsWith(".html", StringComparison.OrdinalIgnoreCase))
        {
            realce.AddColorRegion("<!--", "-->", _cores.TextoApagado);
            realce.AddColorRegion("<", ">", _cores.TextoDestaque);
        }
        foreach (var palavra in new[] { "root", "nameserver", "search", "true", "false", "enabled", "disabled", "Listen", "DeviceURI" })
            realce.AddKeywordColor(palavra, _cores.TextoDestaque);
        return realce;
    }
}
