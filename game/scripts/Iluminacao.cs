using Godot;

namespace Manguinhos.Jogo;

/// <summary>Resposta comum dos interiores. Cada sala determina a luz que entra e a que se reflete.</summary>
public static class Iluminacao
{
    public static bool Forward => RenderingServer.GetCurrentRenderingMethod() == "forward_plus";
    public static bool Ssil => Forward && !Opcoes.Atual.Leve && Opcoes.Atual.Indireta;

    public static void Perfil(Godot.Environment ambiente)
    {
        ambiente.SsaoEnabled = Opcoes.SsaoAtivo;
        ambiente.SsilEnabled = Ssil;
        ambiente.GlowEnabled = !Opcoes.Atual.Leve;
    }

    public static Godot.Environment Interior(float energia)
    {
        var ambiente = new Godot.Environment
        {
            BackgroundMode = Godot.Environment.BGMode.Color,
            BackgroundColor = Paleta.CeuMeioDia,
            AmbientLightSource = Godot.Environment.AmbientSource.Color,
            AmbientLightColor = Paleta.CeuMeioDia.Lerp(Paleta.RebocoGasto, 0.5f),
            AmbientLightEnergy = energia,
            TonemapMode = Godot.Environment.ToneMapper.Agx,
            TonemapExposure = 1.08f,
            SsaoRadius = 0.36f,
            SsaoIntensity = 2.1f,
            SsaoPower = 1.65f,
            SsaoDetail = 0.63f,
            SsaoLightAffect = 0.16f,
            SsilRadius = 1.65f,
            SsilIntensity = 0.75f,
            SsilNormalRejection = 1.1f,
            GlowIntensity = 0.22f,
            GlowStrength = 0.86f,
            GlowBloom = 0,
            GlowHdrThreshold = 1.18f,
            GlowBlendMode = Godot.Environment.GlowBlendModeEnum.Additive,
            AdjustmentEnabled = true,
            AdjustmentContrast = 1.04f,
            AdjustmentSaturation = 1.06f,
        };
        Perfil(ambiente);
        return ambiente;
    }
}
