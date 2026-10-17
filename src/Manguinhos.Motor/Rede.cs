namespace Manguinhos.Motor;

/// <summary>Estado da rede de casa visto pelo celular (barra de status).</summary>
public static class Rede
{
    public const int SinalMaximo = 3;

    /// <summary>
    /// O celular está no Wi-Fi do roteador de casa. Só alcança o Wi-Fi quem está no quarto; roteador caído, celular sem Wi-Fi.
    /// </summary>
    public static bool WifiConectado(Mundo m) => m.Local == Local.Quarto && m.RoteadorLigado;

    /// <summary>Barras de sinal, de 0 (sem Wi-Fi) a <see cref="SinalMaximo"/>.</summary>
    public static int SinalWifi(Mundo m) => WifiConectado(m) ? SinalMaximo : 0;
}
