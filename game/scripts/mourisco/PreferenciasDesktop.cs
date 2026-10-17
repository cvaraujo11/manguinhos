using System;
using Godot;

namespace Manguinhos.Jogo;

/// <summary>Preferências do desktop, independentes do save e das opções da abertura.</summary>
public sealed class PreferenciasDesktop
{
    public const string Caminho = "user://mourisco-desktop.cfg";
    static PreferenciasDesktop? _atual;
    public static PreferenciasDesktop Atual => _atual ??= Carregar();
    public static event Action? Mudou;

    readonly ConfigFile _config = new();
    public bool Escuro { get; private set; }
    public string Fundo { get; private set; } = "castelo";
    public string Acento { get; private set; } = "terracota";
    public int Texto { get; private set; } = 15;

    static PreferenciasDesktop Carregar()
    {
        var p = new PreferenciasDesktop();
        if (p._config.Load(Caminho) != Error.Ok) return p;
        p.Escuro = p.Ler("aparencia", "escuro", false).AsBool();
        var fundo = p.Ler("aparencia", "fundo", "castelo").AsString();
        p.Fundo = fundo is "castelo" or "bairro" or "cabos" ? fundo : "castelo";
        var acento = p.Ler("aparencia", "acento", "terracota").AsString();
        p.Acento = acento is "terracota" or "cobre" or "azul" or "violeta" ? acento : "terracota";
        var texto = p.Ler("aparencia", "texto", 15).AsInt32();
        p.Texto = texto is 15 or 17 or 19 ? texto : 15;
        return p;
    }

    Variant Ler(string secao, string chave, Variant padrao)
    {
        var valor = _config.GetValue(secao, chave, padrao);
        return valor.VariantType == padrao.VariantType ? valor : padrao;
    }

    public void Alterar(bool? escuro = null, string? fundo = null, string? acento = null, int? texto = null)
    {
        if (escuro is { } e) Escuro = e;
        if (fundo is "castelo" or "bairro" or "cabos") Fundo = fundo;
        if (acento is "terracota" or "cobre" or "azul" or "violeta") Acento = acento;
        if (texto is 15 or 17 or 19) Texto = texto.Value;
        _config.SetValue("aparencia", "escuro", Escuro);
        _config.SetValue("aparencia", "fundo", Fundo);
        _config.SetValue("aparencia", "acento", Acento);
        _config.SetValue("aparencia", "texto", Texto);
        Gravar();
        Mudou?.Invoke();
    }

    public TemaMourisco Tema
    {
        get
        {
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
        var pos = Ler(id, "posicao", janela.Position).AsVector2();
        var tam = Ler(id, "tamanho", janela.Size).AsVector2();
        if (float.IsFinite(pos.X) && float.IsFinite(pos.Y) && float.IsFinite(tam.X) && float.IsFinite(tam.Y))
        {
            janela.Position = pos;
            janela.Size = tam.Clamp(new Vector2(320, 200), new Vector2(3840, 2160));
        }
        var modo = Ler(id, "modo", 0).AsInt32();
        janela.RestaurarModo(modo is >= 0 and <= 3 ? (ModoJanela)modo : ModoJanela.Livre);
    }

    public void GuardarJanela(string id, Janela janela)
    {
        _config.SetValue(id, "posicao", janela.RetanguloLivre.Position);
        _config.SetValue(id, "tamanho", janela.RetanguloLivre.Size);
        _config.SetValue(id, "modo", (int)janela.Modo);
        Gravar();
    }

    void Gravar()
    {
        var erro = _config.Save(Caminho);
        if (erro != Error.Ok) GD.PushWarning($"MouriscoOS: não foi possível salvar as preferências ({erro}).");
    }
}
