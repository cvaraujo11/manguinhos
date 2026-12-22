using Godot;

namespace Manguinhos.Jogo;

/// <summary>Movimento reversível. Um novo destino parte da posição atual, sem disputar com o tween anterior.</summary>
public sealed class MovimentoFisico
{
    Tween? _animacao;

    public void Mover(Node3D alvo, Vector3 destino, double segundos, bool girar = false)
    {
        _animacao?.Kill();
        if (Opcoes.Atual.ReduzirMovimento || segundos <= 0)
        {
            if (girar) alvo.RotationDegrees = destino;
            else alvo.Position = destino;
            return;
        }
        _animacao = alvo.CreateTween().SetTrans(Tween.TransitionType.Sine).SetEase(Tween.EaseType.InOut);
        _animacao.TweenProperty(alvo, girar ? "rotation_degrees" : "position", destino, segundos);
    }
}
