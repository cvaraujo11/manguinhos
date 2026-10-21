using Godot;
using Dicionario = Godot.Collections.Dictionary;

namespace Manguinhos.Jogo;

/// <summary>Câmeras de revisão reproduzíveis; ativadas somente com --detalhes.</summary>
public static class CamerasDetalhesRua
{
    static Dicionario Camera(string nome, Vector3 posicao, Vector3 alvo, float fov) => new()
    {
        ["nome"] = nome, ["posicao"] = new Godot.Collections.Array { posicao.X, posicao.Y, posicao.Z },
        ["alvo"] = new Godot.Collections.Array { alvo.X, alvo.Y, alvo.Z }, ["fov"] = fov,
    };
    public static Dicionario[] Criar() =>
    [
        Camera("cabos_fixacao", new(37, 8.6f, -2.7f), new(37, 9, -6.475f), 50),
        Camera("arvore_3m", new(44.9f, 1.75f, -3.8f), new(44.9f, 3.05f, -7.1f), 70),
        Camera("arvore_contato", new(44, 1.7f, -6.4f), new(44.9f, .25f, -7.1f), 65),
        Camera("transicao_80m", new(77, 1.75f, -3.9f), new(91, 1.5f, 0), 70),
        Camera("transicao_0m", new(3, 1.75f, 3.9f), new(-12, 1.5f, 0), 70),
        Camera("numero_residencia", new(11.4f, 2.1f, 5.5f), new(11.4f, 2, 7.15f), 45),
        Camera("numero_comercio", new(27.1f, 2, -7.7f), new(27.1f, 2, -9.04f), 48),
    ];
}
