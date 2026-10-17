using System;

namespace Manguinhos.Jogo;

/// <summary>Marcadores de leitura da sessão, compartilhados pelas duas apresentações do Papo.</summary>
public sealed class EstadoLeituraPapo
{
    public int UltimaCobra { get; private set; }
    public int FalasGrafica { get; private set; }
    public event Action? Mudou;

    public void MarcarCobra(int id)
    {
        if (id <= UltimaCobra) return;
        UltimaCobra = id;
        Mudou?.Invoke();
    }

    public void MarcarGrafica(int falas)
    {
        if (falas <= FalasGrafica) return;
        FalasGrafica = falas;
        Mudou?.Invoke();
    }

    public void Reiniciar()
    {
        if (UltimaCobra == 0 && FalasGrafica == 0) return;
        UltimaCobra = FalasGrafica = 0;
        Mudou?.Invoke();
    }
}
