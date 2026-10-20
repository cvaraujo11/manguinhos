using System;
using Godot;

namespace Manguinhos.Jogo;

public sealed class QualidadeRua
{
    public string Nome { get; }
    public bool Ssao => Nome != "baixa";
    public float Sombra => Nome == "alta" ? 90 : Nome == "media" ? 65 : 40;
    public float Escala => Nome == "baixa" ? 0.75f : Nome == "media" ? 0.9f : 1;
    public QualidadeRua(string nome)
    {
        if (nome is not ("baixa" or "media" or "alta")) throw new ArgumentException("Qualidade deve ser baixa, media ou alta");
        Nome = nome;
    }
    public void Aplicar(Node3D raiz, PlantaRua planta, bool filmic, bool semSsao)
    {
        var viewport = raiz.GetViewport();
        viewport.Msaa3D = Nome == "alta" ? Viewport.Msaa.Msaa4X : Nome == "media" ? Viewport.Msaa.Msaa2X : Viewport.Msaa.Disabled;
        viewport.Scaling3DScale = Escala;
        viewport.Scaling3DMode = Escala < 1 ? Viewport.Scaling3DModeEnum.Fsr : Viewport.Scaling3DModeEnum.Bilinear;
        RenderingServer.DirectionalShadowAtlasSetSize(Nome == "alta" ? 4096 : 2048, true);
        RenderingServer.DirectionalSoftShadowFilterSetQuality(Nome == "alta" ? RenderingServer.ShadowQuality.SoftMedium : RenderingServer.ShadowQuality.SoftLow);
        RenderingServer.EnvironmentSetSsaoQuality(Nome == "alta" ? RenderingServer.EnvironmentSsaoQuality.High : RenderingServer.EnvironmentSsaoQuality.Medium,
            Nome != "alta", 0.5f, 2, 50, 300);
        var ceu = new ProceduralSkyMaterial
        {
            SkyTopColor = new Color("#548DB8"), SkyHorizonColor = new Color("#D5D8CE"), SkyCurve = 0.18f,
            GroundBottomColor = new Color("#676A5F"), GroundHorizonColor = new Color("#CECBB9"),
            SunAngleMax = 2.2f, SunCurve = 0.1f, UseDebanding = true,
        };
        var ambiente = new Godot.Environment
        {
            BackgroundMode = Godot.Environment.BGMode.Sky,
            Sky = new Sky { SkyMaterial = ceu, RadianceSize = Sky.RadianceSizeEnum.Size128 },
            AmbientLightSource = Godot.Environment.AmbientSource.Sky, AmbientLightEnergy = 0.65f,
            ReflectedLightSource = Godot.Environment.ReflectionSource.Sky,
            TonemapMode = filmic ? Godot.Environment.ToneMapper.Filmic : Godot.Environment.ToneMapper.Agx,
            TonemapExposure = 1.0f, TonemapWhite = 6,
            SsaoEnabled = Ssao && !semSsao, SsaoRadius = 0.65f, SsaoIntensity = 1.15f,
            SsaoPower = 1.2f, SsaoDetail = 0.35f, SsaoLightAffect = 0.05f,
            GlowEnabled = Nome != "baixa", GlowIntensity = 0.12f, GlowBloom = 0,
            GlowHdrThreshold = 1.8f, GlowBlendMode = Godot.Environment.GlowBlendModeEnum.Softlight,
            FogEnabled = true, FogMode = Godot.Environment.FogModeEnum.Depth,
            FogLightColor = new Color("#C7D5D8"), FogLightEnergy = 0.85f,
            FogDepthBegin = Nome == "baixa" ? 100 : 120, FogDepthEnd = Nome == "baixa" ? 900 : 1100,
            FogDepthCurve = 1.4f, FogDensity = 0.36f, FogAerialPerspective = 0.45f, FogSkyAffect = 0.15f,
            SdfgiEnabled = false, SsrEnabled = false, VolumetricFogEnabled = false,
        };
        raiz.AddChild(new WorldEnvironment { Name = "AtmosferaFimDeTarde", Environment = ambiente });
        var sol = planta.Dados["sol"].AsGodotDictionary();
        raiz.AddChild(new DirectionalLight3D
        {
            Name = "Sol", RotationDegrees = new Vector3(PlantaRua.Numero(sol, "rot_x_graus"), PlantaRua.Numero(sol, "rot_y_graus"), 0),
            LightColor = new Color(PlantaRua.Texto(sol, "cor")), LightEnergy = PlantaRua.Numero(sol, "energia"),
            LightAngularDistance = 0.65f, ShadowEnabled = true, ShadowBias = 0.08f, ShadowNormalBias = 1.0f,
            ShadowBlur = Nome == "alta" ? 1.1f : 0.8f,
            DirectionalShadowMode = Nome == "baixa" ? DirectionalLight3D.ShadowMode.Parallel2Splits : DirectionalLight3D.ShadowMode.Parallel4Splits,
            DirectionalShadowMaxDistance = Sombra, DirectionalShadowBlendSplits = Nome == "alta",
            DirectionalShadowSplit1 = 0.12f, DirectionalShadowSplit2 = 0.32f, DirectionalShadowSplit3 = 0.62f,
            DirectionalShadowFadeStart = 0.85f,
        });
    }
}
