using System.Linq;
using System.Text.RegularExpressions;
using Godot;

namespace Manguinhos.Jogo;

public static class Entradas
{
    public static readonly (string Id, string Nome, Key Padrao, Key Alternativa)[] Acoes =
    {
        ("frente", "Avançar", Key.W, Key.Up),
        ("tras", "Recuar", Key.S, Key.Down),
        ("esquerda", "Esquerda", Key.A, Key.Left),
        ("direita", "Direita", Key.D, Key.Right),
        ("interagir", "Interagir", Key.E, Key.None),
        ("inspecionar", "Inspecionar", Key.F, Key.None),
        ("celular", "Celular", Key.C, Key.None),
        ("chamados", "Chamados", Key.J, Key.None),
    };

    public static void Registrar()
    {
        foreach (var (id, _, _, alternativa) in Acoes)
        {
            if (!InputMap.HasAction(id)) InputMap.AddAction(id);
            InputMap.ActionEraseEvents(id);
            InputMap.ActionAddEvent(id, new InputEventKey { PhysicalKeycode = Opcoes.Atual.Teclas[id] });
            if (alternativa != Key.None) InputMap.ActionAddEvent(id, new InputEventKey { PhysicalKeycode = alternativa });
        }
    }

    public static bool Permitida(Key tecla) => tecla is >= Key.A and <= Key.Z or >= Key.Key0 and <= Key.Key9 or Key.Space;

    public static string Nome(string id) => Opcoes.Atual.Teclas[id] == Key.Space ? "Espaço" : OS.GetKeycodeString(Opcoes.Atual.Teclas[id]);

    // Substituição em uma passagem para permitir inclusive trocas de teclas entre ações.
    static readonly Regex Atalhos = new(@"\[(W A S D|W|E|C|J|F)\]|W A S D|(?<=[Uu]se )E\b|(?<=com )J\b");
    public static string Instrucao(string texto) => Atalhos.Replace(texto, m =>
    {
        var codigo = m.Value.Trim('[', ']');
        var nome = codigo == "W A S D" ? string.Join(" ", new[] { "frente", "esquerda", "tras", "direita" }.Select(Nome))
            : Nome(Acoes.First(a => a.Padrao == (Key)codigo[0]).Id);
        return m.Value.StartsWith('[') ? $"[{nome}]" : nome;
    });
}
