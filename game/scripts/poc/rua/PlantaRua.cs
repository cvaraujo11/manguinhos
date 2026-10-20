using System;
using System.Collections.Generic;
using Godot;
using Dicionario = Godot.Collections.Dictionary;

namespace Manguinhos.Jogo;

/// <summary>Cópia de execução da planta canônica em docs/rua_manguinhos, sem coordenadas duplicadas no código.</summary>
public sealed class PlantaRua
{
    public const string Caminho = "res://cenas/poc/RuaManguinhos.planta.json";
    public Dicionario Dados { get; }
    public PlantaRua()
    {
        using var arquivo = FileAccess.Open(Caminho, FileAccess.ModeFlags.Read)
            ?? throw new InvalidOperationException($"Planta indisponível: {FileAccess.GetOpenError()}");
        var json = new Json();
        if (json.Parse(arquivo.GetAsText()) != Error.Ok)
            throw new InvalidOperationException($"Planta inválida na linha {json.GetErrorLine()}: {json.GetErrorMessage()}");
        Dados = json.Data.AsGodotDictionary();
        foreach (var campo in new[] { "pecas", "spawn", "sol", "cameras", "limites_jogaveis", "fundo", "cabos" })
            if (!Dados.ContainsKey(campo)) throw new InvalidOperationException($"Planta sem {campo}");
    }
    public IEnumerable<Dicionario> Lista(string campo)
    {
        foreach (var item in Dados[campo].AsGodotArray()) yield return item.AsGodotDictionary();
    }
    public static string Texto(Dicionario d, string chave, string padrao = "") => d.ContainsKey(chave) ? d[chave].AsString() : padrao;
    public static float Numero(Dicionario d, string chave, float padrao = 0) => d.ContainsKey(chave) ? (float)d[chave].AsDouble() : padrao;
    public static Vector3 Vetor(Dicionario d, string chave)
    {
        var a = d[chave].AsGodotArray();
        return new((float)a[0].AsDouble(), (float)a[1].AsDouble(), (float)a[2].AsDouble());
    }
    public static Transform3D Transformacao(Dicionario d) => new(
        new Basis(Vector3.Up, Mathf.DegToRad(Numero(d, "rot_y_graus"))), Vetor(d, "posicao"));
}
