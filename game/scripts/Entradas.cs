using Godot;

namespace Manguinhos.Jogo;

/// <summary>Registra as ações de entrada em código, para não depender do mapa editado à mão no project.godot.</summary>
public static class Entradas
{
    public static void Registrar()
    {
        Acao("frente", Key.W, Key.Up);
        Acao("tras", Key.S, Key.Down);
        Acao("esquerda", Key.A, Key.Left);
        Acao("direita", Key.D, Key.Right);
        Acao("interagir", Key.E);
        Acao("inspecionar", Key.F);
        Acao("celular", Key.C);
    }

    static void Acao(string nome, params Key[] teclas)
    {
        if (InputMap.HasAction(nome)) return;
        InputMap.AddAction(nome);
        foreach (var t in teclas)
            InputMap.ActionAddEvent(nome, new InputEventKey { PhysicalKeycode = t });
    }
}
