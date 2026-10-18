using System.Linq;
using System;
using System.Threading.Tasks;
using Godot;

static class EncerramentoTeste
{
    /// <summary>Libera o áudio antes de encerrar o backend Dummy usado pelos testes.</summary>
    public static async Task Concluir(Node executor, int codigo = 0)
    {
        void Parar(Node n)
        {
            if (n is AudioStreamPlayer p) { p.Stop(); p.Stream = null; }
            foreach (var filho in n.GetChildren().ToArray()) Parar(filho);
        }
        var arvore = executor.GetTree();
        Parar(arvore.Root);
        await executor.ToSignal(arvore.CreateTimer(0.15), SceneTreeTimer.SignalName.Timeout);
        // Trocar/restaurar desktops deixa recursos de tema substituídos aguardando o GC.
        // Dê ao Godot quadros para consumir as liberações antes de desmontar o runtime C#.
        GC.Collect();
        GC.WaitForPendingFinalizers();
        await executor.ToSignal(arvore, SceneTree.SignalName.ProcessFrame);
        await executor.ToSignal(arvore, SceneTree.SignalName.ProcessFrame);
        arvore.Quit(codigo);
    }
}
