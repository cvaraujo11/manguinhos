using System;
using Godot;

namespace Manguinhos.Jogo;

/// <summary>
/// Controle central de vibração e alerta visual do celular.
/// Diferencia suporte físico da plataforma, pedido lógico de vibração e resposta visual.
/// </summary>
public static class VibracaoCelular
{
    public static bool SuportaHardware => OS.GetName() is "Android" or "iOS";

    public static int PedidosVibracao { get; private set; }
    public static int Suprimidas { get; private set; }
    public static bool UltimaRespostaVisualAnimada { get; private set; }
    public static string UltimoEstado { get; private set; } = "Nenhum alerta disparado.";

    /// <summary>Emitido quando um alerta solicita vibração. O argumento indica se animação visual é permitida.</summary>
    public static event Action<bool>? Solicitada;

    public static void ReiniciarContadores()
    {
        PedidosVibracao = 0;
        Suprimidas = 0;
        UltimaRespostaVisualAnimada = false;
        UltimoEstado = "Nenhum alerta disparado.";
    }

    public static string StatusPlataforma() => SuportaHardware
        ? "Hardware compatível detectado: o aparelho pode vibrar fisicamente."
        : "Sem motor de vibração neste dispositivo: quando ativa, a vibração usa alerta visual discreto (estático se reduzir movimento).";

    public static bool Disparar(int duracaoMs = 80)
    {
        if (!Opcoes.Atual.VibracaoCelular)
        {
            Suprimidas++;
            UltimaRespostaVisualAnimada = false;
            UltimoEstado = "Vibração suprimida pelas preferências.";
            return false;
        }

        PedidosVibracao++;
        var animar = !Opcoes.Atual.ReduzirMovimento;
        UltimaRespostaVisualAnimada = animar;

        if (SuportaHardware)
        {
            Input.VibrateHandheld(duracaoMs);
            UltimoEstado = $"Pedido enviado ao hardware ({duracaoMs} ms).";
        }
        else
        {
            UltimoEstado = animar
                ? "Vibração solicitada · simulação visual (sem hardware compatível)."
                : "Vibração solicitada · destaque visual estático (movimento reduzido).";
        }

        Solicitada?.Invoke(animar);
        return true;
    }
}
