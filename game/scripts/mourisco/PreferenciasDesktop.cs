using System;
using Godot;
using Manguinhos.Motor;

namespace Manguinhos.Jogo;

/// <summary>Preferências de uma máquina no save. O cfg antigo só é lido para migrar a estação pessoal.</summary>
public sealed class PreferenciasDesktop
{
    public const string Caminho = "user://mourisco-desktop.cfg";
    public static PreferenciasDesktop Atual => new(MaquinaId.Pc);
    readonly MaquinaId _computador;
    public PreferenciasDesktop(MaquinaId computador) => _computador = computador;
    public EstadoEstacao Estado => Computadores.Estado(Partida.Atual.Mundo, _computador);
    public bool Escuro => Estado.Escuro;
    public string Fundo => Estado.Fundo;
    public string Acento => Estado.Acento;
    public int Texto => Estado.Texto;

    public void Alterar(bool? escuro = null, string? fundo = null, string? acento = null, int? texto = null)
    {
        var e = Estado;
        var novo = e with
        {
            Escuro = escuro ?? e.Escuro,
            Fundo = fundo is "castelo" or "bairro" or "cabos" ? fundo : e.Fundo,
            Acento = acento is "terracota" or "cobre" or "azul" or "violeta" ? acento : e.Acento,
            Texto = texto is 15 or 17 or 19 ? texto.Value : e.Texto,
        };
        if (e != novo) Partida.Atual.Aplicar(new Acao.GuardarEstacao(_computador, novo));
    }

    public TemaMourisco Tema
    {
        get
        {
            if (Acento == "terracota") return Escuro ? TemaMourisco.EscuroPadrao : TemaMourisco.Claro;
            var (claro, escuro) = Acento switch
            {
                "cobre" => ("#24664f", "#8bd5b0"),
                "azul" => ("#1c65b4", "#8cc2ff"),
                "violeta" => ("#7045ac", "#cbb0ff"),
                _ => ("#a3452e", "#ffb099"),
            };
            var destaque = Color.FromHtml(claro);
            return (Escuro ? TemaMourisco.EscuroPadrao : TemaMourisco.Claro) with
            {
                Destaque = destaque,
                TextoDestaque = Color.FromHtml(Escuro ? escuro : claro),
            };
        }
    }

    public void RestaurarJanela(string id, Janela janela)
    {
        if (!Estado.Janelas.TryGetValue(id, out var g)) return;
        janela.Position = new Vector2(g.X, g.Y);
        janela.Size = new Vector2(g.Largura, g.Altura).Clamp(new Vector2(320, 200), new Vector2(3840, 2160));
        janela.RestaurarModo((ModoJanela)g.Modo);
        janela.Visible = g.Visivel;
    }

    public void MigrarLegado()
    {
        if (_computador != MaquinaId.Pc || !Estado.ImportarPreferenciasLegadas) return;
        var e = Estado;
        using var config = new ConfigFile();
        Variant Ler(string secao, string chave, Variant padrao)
        {
            var v = config.GetValue(secao, chave, padrao);
            return v.VariantType == padrao.VariantType ? v : padrao;
        }
        if (config.Load(Caminho) == Error.Ok)
        {
            var fundo = Ler("aparencia", "fundo", e.Fundo).AsString();
            var acento = Ler("aparencia", "acento", e.Acento).AsString();
            var texto = Ler("aparencia", "texto", e.Texto).AsInt32();
            e = e with
            {
                Escuro = Ler("aparencia", "escuro", e.Escuro).AsBool(),
                Fundo = fundo is "castelo" or "bairro" or "cabos" ? fundo : e.Fundo,
                Acento = acento is "terracota" or "cobre" or "azul" or "violeta" ? acento : e.Acento,
                Texto = texto is 15 or 17 or 19 ? texto : e.Texto,
            };
            foreach (var secao in config.GetSections())
            {
                const string prefixo = "janela-quarto-";
                if (!secao.StartsWith(prefixo, StringComparison.Ordinal)) continue;
                var pos = Ler(secao, "posicao", Vector2.Zero).AsVector2();
                var tam = Ler(secao, "tamanho", new Vector2(760, 440)).AsVector2();
                var modo = Ler(secao, "modo", 0).AsInt32();
                if (float.IsFinite(pos.X) && float.IsFinite(pos.Y) && float.IsFinite(tam.X) && float.IsFinite(tam.Y))
                    e = e with { Janelas = e.Janelas.SetItem(secao[prefixo.Length..], new GeometriaJanela(pos.X, pos.Y, Math.Clamp(tam.X, 320, 3840), Math.Clamp(tam.Y, 200, 2160), modo is >= 0 and <= 3 ? modo : 0)) };
            }
        }
        Partida.Atual.Aplicar(new Acao.GuardarEstacao(_computador, e with { ImportarPreferenciasLegadas = false }));
    }
}
