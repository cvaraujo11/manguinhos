namespace Manguinhos.Motor;

/// <summary>Estado do Wi-Fi visto pelo celular (barra de status).</summary>
public static class Rede
{
    public const int SinalMaximo = 3;

    /// <summary>
    /// O celular está no Wi-Fi: o do roteador de casa, no quarto, ou o do laboratório, no colégio, se o access point
    /// estiver no ar. Roteador ou access point caído, celular sem Wi-Fi.
    /// </summary>
    public static bool WifiConectado(Mundo m) => m.Local switch
    {
        Local.Quarto => m.RoteadorLigado,
        Local.Colegio => LaboratorioColegio.ApNoAr(m.Laboratorio),
        _ => false,
    };

    /// <summary>Barras de sinal, de 0 (sem Wi-Fi) a <see cref="SinalMaximo"/>.</summary>
    public static int SinalWifi(Mundo m) => WifiConectado(m) ? SinalMaximo : 0;
}
