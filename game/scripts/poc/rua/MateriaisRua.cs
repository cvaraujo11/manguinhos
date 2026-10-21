using System.Collections.Generic;
using System.Text.RegularExpressions;
using Godot;
using Dicionario = Godot.Collections.Dictionary;

namespace Manguinhos.Jogo;

/// <summary>Variação por cor de instância; atlas e canais PBR continuam compartilhados.</summary>
public sealed class MateriaisRua
{
    readonly Dictionary<(ulong, bool), ShaderMaterial> _materiais = [];
    public static StandardMaterial3D Tileavel(string nome, float periodo = 2) => new()
    {
        ResourceName = "Rua_mundo_" + nome, Metallic = 0, Roughness = 1,
        AlbedoTexture = GD.Load<Texture2D>($"res://assets/texturas/rua_manguinhos/rua_{nome}_albedo.png"),
        NormalEnabled = true, NormalTexture = GD.Load<Texture2D>($"res://assets/texturas/rua_manguinhos/rua_{nome}_normal.png"),
        RoughnessTexture = GD.Load<Texture2D>($"res://assets/texturas/rua_manguinhos/rua_{nome}_orm.png"), RoughnessTextureChannel = BaseMaterial3D.TextureChannel.Green,
        AOEnabled = true, AOTexture = GD.Load<Texture2D>($"res://assets/texturas/rua_manguinhos/rua_{nome}_orm.png"), AOTextureChannel = BaseMaterial3D.TextureChannel.Red,
        Uv1Triplanar = true, Uv1WorldTriplanar = true, Uv1Scale = Vector3.One / periodo,
    };

    static readonly Dictionary<bool, ShaderMaterial> _pisos = [];
    public static ShaderMaterial PisoMundial(bool asfalto)
    {
        if (_pisos.TryGetValue(asfalto, out var pronto)) return pronto;
        var material = new ShaderMaterial { Shader = new Shader { Code = """
            shader_type spatial;
            uniform sampler2D albedo : source_color, filter_linear_mipmap_anisotropic, repeat_enable;
            uniform sampler2D normal_mapa : hint_normal, filter_linear_mipmap_anisotropic, repeat_enable;
            uniform sampler2D orm : hint_default_white, filter_linear_mipmap_anisotropic, repeat_enable;
            uniform float periodo = 2.0;
            varying vec3 mundo;
            void vertex() {
                mundo = (MODEL_MATRIX * vec4(VERTEX,1.0)).xyz;
                TANGENT = vec3(1.0,0.0,0.0); BINORMAL = vec3(0.0,0.0,1.0);
            }
            void fragment() {
                vec2 uv = mundo.xz / periodo;
                ALBEDO = texture(albedo, uv).rgb;
                vec3 pbr = texture(orm, uv).rgb;
                ROUGHNESS = pbr.g; METALLIC = 0.0; AO = pbr.r; AO_LIGHT_AFFECT = 0.0;
                NORMAL_MAP = texture(normal_mapa, uv).rgb; NORMAL_MAP_DEPTH = 1.0;
            }
            """ }, ResourceName = asfalto ? "Asfalto_XZ_4m" : "Passeio_XZ_2m" };
        var nome = asfalto ? "asfalto" : "concreto";
        material.SetShaderParameter("albedo", GD.Load<Texture2D>($"res://assets/texturas/rua_manguinhos/rua_{nome}_albedo.png"));
        material.SetShaderParameter("normal_mapa", GD.Load<Texture2D>($"res://assets/texturas/rua_manguinhos/rua_{nome}_normal.png"));
        material.SetShaderParameter("orm", GD.Load<Texture2D>($"res://assets/texturas/rua_manguinhos/rua_{nome}_orm.png"));
        material.SetShaderParameter("periodo", asfalto ? 4f : 2f);
        _pisos[asfalto] = material;
        return material;
    }

    readonly Shader _shader = new() { Code = """
        shader_type spatial;
        render_mode diffuse_burley, specular_schlick_ggx;
        uniform sampler2D mapa_albedo : source_color, filter_linear_mipmap_anisotropic, repeat_enable;
        uniform sampler2D mapa_normal : hint_normal, filter_linear_mipmap_anisotropic, repeat_enable;
        uniform sampler2D mapa_orm : hint_default_white, filter_linear_mipmap_anisotropic, repeat_enable;
        uniform sampler2D asfalto_mundo : source_color, filter_linear_mipmap_anisotropic, repeat_enable;
        uniform sampler2D asfalto_normal : hint_normal, filter_linear_mipmap_anisotropic, repeat_enable;
        uniform sampler2D asfalto_orm : hint_default_white, filter_linear_mipmap_anisotropic, repeat_enable;
        uniform vec4 fator_albedo : source_color = vec4(1.0);
        uniform float fator_rugosidade = 1.0;
        uniform float fator_normal = 1.0;
        uniform float fator_metalico = 0.0;
        uniform sampler2D concreto_mundo : source_color, filter_linear_mipmap_anisotropic, repeat_enable;
        uniform sampler2D concreto_normal : hint_normal, filter_linear_mipmap_anisotropic, repeat_enable;
        uniform sampler2D concreto_orm : hint_default_white, filter_linear_mipmap_anisotropic, repeat_enable;
        uniform bool pavimento = false;
        uniform bool usar_cor_vertice = false;
        instance uniform vec4 tom_individual : source_color = vec4(1.0);
        varying vec3 local;
        varying vec3 mundo;
        varying vec4 tom;
        void vertex() {
            local = VERTEX;
            mundo = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
            tom = COLOR * tom_individual;
            if (pavimento && (abs(local.y) < 0.0005 || (abs(local.z) >= 3.0 && abs(local.y - 0.15) < 0.001))) {
                TANGENT = vec3(1.0, 0.0, 0.0);
                BINORMAL = vec3(0.0, 0.0, 1.0);
            }
        }
        void fragment() {
            vec3 cor = texture(mapa_albedo, UV).rgb * fator_albedo.rgb;
            vec3 cor_vertice = usar_cor_vertice ? tom.rgb : vec3(1.0);
            vec3 orm = texture(mapa_orm, UV).rgb;
            // Faixa do reboco: exclui rodapé, andar em tijolo, laje e empenas cruas.
            float reboco = smoothstep(0.45, 0.58, local.y) * (1.0 - smoothstep(2.68, 2.82, local.y));
            reboco *= smoothstep(2.95, 3.07, local.z);
            // Esquadrias escuras e saturadas conservam sua pintura própria.
            float claro = smoothstep(0.12, 0.32, max(cor.r, max(cor.g, cor.b)));
            reboco *= claro;
            ALBEDO = cor * mix(vec3(1.0), tom.rgb, reboco) * cor_vertice;
            float superior = smoothstep(3.02, 3.10, local.y) * (1.0 - smoothstep(5.75, 5.84, local.y));
            superior *= claro;
            ALBEDO *= mix(vec3(1.0), mix(vec3(1.0), tom.rgb, 0.5) * mix(0.72, 1.08, tom.a), superior);
            if (pavimento && abs(mundo.z) < 2.699 && abs(local.y) < 0.0005) {
                // UV0 é atlas exclusivo: não deslocá-la. Só a pista plana recebe albedo em metros.
                ALBEDO = texture(asfalto_mundo, mundo.xz / 4.0).rgb * cor_vertice;
                orm = texture(asfalto_orm, mundo.xz / 4.0).rgb;
            }
            if (pavimento && abs(local.z) >= 3.0 && abs(local.y - 0.15) < 0.001) {
                ALBEDO = texture(concreto_mundo, mundo.xz / 2.0).rgb * cor_vertice;
                orm = texture(concreto_orm, mundo.xz / 2.0).rgb;
            }
            ROUGHNESS = orm.g * fator_rugosidade;
            METALLIC = orm.b * fator_metalico;
            AO = orm.r;
            AO_LIGHT_AFFECT = 0.0;
            NORMAL_MAP = texture(mapa_normal, UV).rgb;
            NORMAL_MAP_DEPTH = fator_normal;
            if (pavimento && abs(mundo.z) < 2.699 && abs(local.y) < 0.0005)
                NORMAL_MAP = texture(asfalto_normal, mundo.xz / 4.0).rgb;
            if (pavimento && abs(local.z) >= 3.0 && abs(local.y - 0.15) < 0.001)
                NORMAL_MAP = texture(concreto_normal, mundo.xz / 2.0).rgb;
        }
        """ };

    public static Color Tom(Dicionario p)
    {
        var hexadecimal = Regex.Match(PlantaRua.Texto(p, "variante"), "#[0-9A-Fa-f]{6}");
        if (!hexadecimal.Success) return Colors.White;
        var alvo = new Color(hexadecimal.Value);
        var bloco = p.ContainsKey("variacao_integracao") ? PlantaRua.Numero(p["variacao_integracao"].AsGodotDictionary(), "tom_bloco", 0.777778f) : 0.777778f;
        // Razão em torno do bege médio, limitada a ±16%, sem trocar o atlas nem criar material por casa.
        return new Color(Mathf.Clamp(1 + (alvo.R - 0.75f) * 0.85f, 0.84f, 1.16f),
            Mathf.Clamp(1 + (alvo.G - 0.75f) * 0.85f, 0.84f, 1.16f),
            Mathf.Clamp(1 + (alvo.B - 0.70f) * 0.85f, 0.84f, 1.16f), bloco);
    }

    public Material Adaptar(BaseMaterial3D original, bool pavimento)
    {
        var chave = (original.GetInstanceId(), pavimento);
        if (_materiais.TryGetValue(chave, out var pronto)) return pronto;
        var material = new ShaderMaterial { Shader = _shader, ResourceName = original.ResourceName + "_variacao_rua" };
        material.SetShaderParameter("mapa_albedo", original.AlbedoTexture);
        material.SetShaderParameter("mapa_normal", original.NormalTexture);
        material.SetShaderParameter("mapa_orm", original.RoughnessTexture);
        material.SetShaderParameter("fator_albedo", original.AlbedoColor);
        material.SetShaderParameter("fator_rugosidade", original.Roughness);
        material.SetShaderParameter("fator_metalico", original.Metallic);
        material.SetShaderParameter("fator_normal", original.NormalScale);
        material.SetShaderParameter("pavimento", pavimento);
        material.SetShaderParameter("usar_cor_vertice", original.ResourceName.Contains("_metrico_") || original.ResourceName.Contains("_calcada_metrica"));
        if (pavimento)
        {
            material.SetShaderParameter("concreto_mundo", GD.Load<Texture2D>("res://assets/texturas/rua_manguinhos/rua_concreto_albedo.png"));
            material.SetShaderParameter("concreto_normal", GD.Load<Texture2D>("res://assets/texturas/rua_manguinhos/rua_concreto_normal.png"));
            material.SetShaderParameter("concreto_orm", GD.Load<Texture2D>("res://assets/texturas/rua_manguinhos/rua_concreto_orm.png"));
            material.SetShaderParameter("asfalto_mundo", GD.Load<Texture2D>("res://assets/texturas/rua_manguinhos/rua_asfalto_albedo.png"));
            material.SetShaderParameter("asfalto_normal", GD.Load<Texture2D>("res://assets/texturas/rua_manguinhos/rua_asfalto_normal.png"));
            material.SetShaderParameter("asfalto_orm", GD.Load<Texture2D>("res://assets/texturas/rua_manguinhos/rua_asfalto_orm.png"));
        }
        _materiais[chave] = material;
        return material;
    }
}
