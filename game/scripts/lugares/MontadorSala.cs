using Godot;

namespace Manguinhos.Jogo;

/// <summary>
/// Ferramentas para montar uma sala por código, no padrão de <c>poc/SalaGuanabaraJr.cs</c>: modelos com a base no piso,
/// caixas com colisão, cartazes de parede, a luz no padrão do quarto (<see cref="MontagemQuarto"/>) e o jogador com a mira.
/// Usadas pelo <see cref="Laboratorio"/> e pela <see cref="Grafica"/>. Medidas em metros.
/// </summary>
public sealed class MontadorSala
{
    /// <summary>Tamanho do pixel dos textos 3D: 22 px viram letras de ~3,7 cm.</summary>
    public const float Pixel = 0.0017f;

    readonly Node3D _raiz;

    public MontadorSala(Node3D raiz) => _raiz = raiz;

    // ---------- Luz ----------

    /// <summary>
    /// Luz no padrão do quarto: sem GI, AgX, SSAO leve e glow só acima de 1; um sol com sombra entrando pelas janelas
    /// (<paramref name="giroSol"/>) e o céu como fundo. As lâmpadas do teto, sem sombra, ficam com cada sala.
    /// Rodar com <c>-- --sem-ssao</c> desliga o SSAO para comparar o FPS, como no quarto.
    /// </summary>
    public DirectionalLight3D Ambiente(Vector3 giroSol, float energiaSol = 1.6f, float sombraMaxima = 14, float neblinaFim = 0)
    {
        var ambiente = new Godot.Environment
        {
            BackgroundMode = Godot.Environment.BGMode.Color,
            BackgroundColor = Paleta.CeuMeioDia,
            AmbientLightSource = Godot.Environment.AmbientSource.Color,
            AmbientLightColor = Paleta.CeuMeioDia.Lerp(Paleta.RebocoGasto, 0.5f),
            AmbientLightEnergy = 0.5f,

            TonemapMode = Godot.Environment.ToneMapper.Agx,
            TonemapExposure = 1.1f,
            TonemapWhite = 6f,

            SsaoEnabled = Opcoes.SsaoAtivo,
            SsaoRadius = 0.6f,
            SsaoIntensity = 1.6f,
            SsaoPower = 1.4f,
            SsaoDetail = 0.4f,
            SsaoLightAffect = 0.1f,

            GlowEnabled = true,
            GlowIntensity = 0.35f,
            GlowStrength = 0.9f,
            GlowBloom = 0.02f,
            GlowHdrThreshold = 1.1f,
            GlowBlendMode = Godot.Environment.GlowBlendModeEnum.Softlight,

            AdjustmentEnabled = true,
            AdjustmentContrast = 1.05f,
            AdjustmentSaturation = 1.12f,
        };
        if (neblinaFim > 0)
        {
            // Perspectiva aérea para o que fica longe da janela; a sala não muda.
            ambiente.FogEnabled = true;
            ambiente.FogMode = Godot.Environment.FogModeEnum.Depth;
            ambiente.FogLightColor = Paleta.CeuMeioDia;
            ambiente.FogDepthBegin = 25;
            ambiente.FogDepthEnd = neblinaFim;
            ambiente.FogDepthCurve = 1.3f;
        }
        _raiz.AddChild(new WorldEnvironment { Name = "Ambiente", Environment = ambiente });

        var sol = new DirectionalLight3D
        {
            Name = "Sol",
            RotationDegrees = giroSol,
            LightColor = Paleta.SolDia,
            LightEnergy = energiaSol,
            LightAngularDistance = 1.2f,
            ShadowEnabled = true,
            ShadowBlur = 1.5f,
            ShadowBias = 0.03f,
            ShadowNormalBias = 1.2f,
            DirectionalShadowMode = DirectionalLight3D.ShadowMode.Orthogonal,
            DirectionalShadowMaxDistance = sombraMaxima,
        };
        _raiz.AddChild(sol);
        return sol;
    }

    /// <summary>Calha de fluorescente no teto com uma luz sem sombra embaixo.</summary>
    public void Calha(Vector3 posicaoNoTeto, float comprimento = 1.25f, float energia = 0.9f, float alcance = 4.5f)
    {
        Caixa(new Vector3(0.3f, 0.04f, comprimento), posicaoNoTeto - new Vector3(0, 0.02f, 0), Cor("#D9D9D4"), comColisao: false);
        Caixa(new Vector3(0.22f, 0.01f, comprimento - 0.1f), posicaoNoTeto - new Vector3(0, 0.045f, 0), Brilho("#FFFDF5", 2.5f), comColisao: false);
        _raiz.AddChild(new OmniLight3D { Position = posicaoNoTeto - new Vector3(0, 0.3f, 0), OmniRange = alcance, LightEnergy = energia, LightColor = new Color("#FFF8EC") });
    }

    // ---------- Jogador ----------

    /// <summary>
    /// HUD com aviso e mira, o marcador "Entrada" e o nó "Jogador" nele. Quem liga a sala ao mapa pode reposicionar
    /// o jogador pela "Entrada".
    /// </summary>
    public Jogador CriarJogador(Vector3 posicao, float rotY)
    {
        var hud = new CanvasLayer { Name = "Hud" };
        _raiz.AddChild(hud);
        var aviso = new Label { HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
        aviso.SetAnchorsPreset(Control.LayoutPreset.Center);
        aviso.Position += new Vector2(-150, 40);
        aviso.CustomMinimumSize = new Vector2(300, 30);
        aviso.AddThemeFontSizeOverride("font_size", 20);
        hud.AddChild(aviso);
        var mira = new Label { Text = "·" };
        mira.SetAnchorsPreset(Control.LayoutPreset.Center);
        mira.AddThemeFontSizeOverride("font_size", 28);
        hud.AddChild(mira);

        _raiz.AddChild(new Marker3D { Name = "Entrada", Position = posicao, RotationDegrees = new Vector3(0, rotY, 0) });
        var jogador = new Jogador { Name = "Jogador", Position = posicao + new Vector3(0, 0.05f, 0), RotationDegrees = new Vector3(0, rotY, 0) };
        jogador.Configurar(aviso);
        _raiz.AddChild(jogador);
        return jogador;
    }

    // ---------- Modelos ----------

    public static Node3D Instanciar(string caminho) => GD.Load<PackedScene>(caminho).Instantiate<Node3D>();

    /// <summary>
    /// Coloca um modelo com a base centrada em <paramref name="posicao"/>, girado em y e em escala uniforme.
    /// A caixa é medida pelos nós internos do glTF; com colisão, ganha um corpo estático do tamanho dela.
    /// </summary>
    public Node3D Colocar(string caminho, Vector3 posicao, float rotY, float escala = 1, bool comColisao = true, bool naBase = true, Node3D? pai = null, string? interacao = null)
    {
        var modelo = Instanciar(caminho);
        var caixa = Medir(modelo, Transform3D.Identity);
        var giro = new Basis(Vector3.Up, Mathf.DegToRad(rotY)).Scaled(Vector3.One * escala);
        var ancora = new Vector3(caixa.GetCenter().X, naBase ? caixa.Position.Y : caixa.GetCenter().Y, caixa.GetCenter().Z);
        modelo.Transform = new Transform3D(giro, posicao - giro * ancora);
        (pai ?? _raiz).AddChild(modelo);
        modelo.SetMeta("altura", caixa.Size.Y * escala + (naBase ? 0 : -caixa.Size.Y * escala / 2));
        modelo.SetMeta("base", posicao.Y);
        if (interacao is not null) modelo.SetMeta("interacao", interacao);
        if (comColisao)
        {
            var corpo = new StaticBody3D { Position = posicao + new Vector3(0, caixa.Size.Y * escala / 2, 0), RotationDegrees = new Vector3(0, rotY, 0) };
            corpo.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = caixa.Size * escala } });
            if (interacao is not null) corpo.SetMeta("interacao", interacao);
            _raiz.AddChild(corpo);
        }
        return modelo;
    }

    /// <summary>Altura do topo de um modelo colocado por <see cref="Colocar"/>.</summary>
    public static float Topo(Node3D modelo) => (float)modelo.GetMeta("base") + (float)modelo.GetMeta("altura");

    static Aabb Medir(Node no, Transform3D acumulado)
    {
        var caixa = new Aabb();
        var primeira = true;
        void Juntar(Aabb a)
        {
            caixa = primeira ? a : caixa.Merge(a);
            primeira = false;
        }
        foreach (var filho in no.GetChildren())
        {
            var t = filho is Node3D n3 ? acumulado * n3.Transform : acumulado;
            if (filho is MeshInstance3D m && m.Mesh is not null)
                Juntar(t * m.Mesh.GetAabb());
            var sub = Medir(filho, t);
            if (sub.Size != Vector3.Zero)
                Juntar(sub);
        }
        return caixa;
    }

    // ---------- Primitivas ----------

    public MeshInstance3D Caixa(Vector3 tamanho, Vector3 posicao, Material material, bool comColisao = true, Node3D? pai = null)
    {
        var malha = new MeshInstance3D { Mesh = new BoxMesh { Size = tamanho }, MaterialOverride = material, Position = posicao };
        (pai ?? _raiz).AddChild(malha);
        if (comColisao)
        {
            var corpo = new StaticBody3D { Position = posicao };
            corpo.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = tamanho } });
            (pai ?? _raiz).AddChild(corpo);
        }
        return malha;
    }

    /// <summary>Caixa alinhada aos eixos, dada pelos cantos mínimo e máximo; prática para paredes e pisos.</summary>
    public MeshInstance3D Bloco(Vector3 minimo, Vector3 maximo, Material material, bool comColisao = true) =>
        Caixa(maximo - minimo, (minimo + maximo) / 2, material, comColisao);

    /// <summary>
    /// Papel ou cartaz colado na parede: fundo colorido com texto em cima, de frente para a sala. Com
    /// <paramref name="inclinacao"/> de −90°, fica deitado, virado para cima (etiqueta sobre a mesa).
    /// </summary>
    public void Texto(string texto, Vector3 posicao, float rotY, int tamanho, string cor, string? fundo = null, float largura = 0.4f, Node3D? pai = null, float inclinacao = 0)
    {
        var dono = pai ?? _raiz;
        var giro = new Vector3(inclinacao, rotY, 0);
        var rotulo = new Label3D
        {
            Text = texto,
            FontSize = tamanho,
            PixelSize = Pixel,
            Modulate = new Color(cor),
            OutlineSize = 0,
            Width = largura / Pixel,
            AutowrapMode = TextServer.AutowrapMode.WordSmart,
            Position = posicao,
            RotationDegrees = giro,
            DoubleSided = false,
            Font = Paleta.Interface,
        };
        dono.AddChild(rotulo);
        if (fundo is null)
            return;
        var linhas = texto.Split('\n').Length;
        var altura = linhas * tamanho * Pixel * 1.3f + 0.04f;
        dono.AddChild(new MeshInstance3D
        {
            Mesh = new QuadMesh { Size = new Vector2(largura + 0.04f, altura) },
            MaterialOverride = Cor(fundo, 0.8f),
            Position = posicao - Basis.FromEuler(giro * Mathf.Pi / 180f) * new Vector3(0, 0, 0.004f),
            RotationDegrees = giro,
        });
    }

    /// <summary>Plaqueta de patrimônio colada no móvel.</summary>
    public void Plaqueta(Vector3 posicao, float rotY, string texto) =>
        Texto(texto, posicao, rotY, 6, "#2A2A2C", fundo: "#C9CDD1", largura: 0.08f);

    /// <summary>Folha A4 solta sobre a mesa.</summary>
    public MeshInstance3D Papel(Vector3 posicao, float rotY, Node3D? pai = null)
    {
        var folha = Caixa(new Vector3(0.21f, 0.002f, 0.297f), posicao, Cor("#F7F7F2", 0.9f), comColisao: false, pai);
        folha.RotationDegrees = new Vector3(0, rotY, 0);
        return folha;
    }

    /// <summary>Grupo vazio para o que aparece e some conforme o estado do mundo (marcas de ação, recados).</summary>
    public Node3D Grupo(string nome)
    {
        var grupo = new Node3D { Name = nome };
        _raiz.AddChild(grupo);
        return grupo;
    }

    /// <summary>Bilhete de papel colado (post-it ou recado) com o texto em cima.</summary>
    public void Bilhete(string texto, Vector3 posicao, float rotY, Node3D pai, string fundo = "#FFE873", float largura = 0.075f, int tamanho = 9) =>
        Texto(texto, posicao, rotY, tamanho, "#2A2A2C", fundo: fundo, largura: largura, pai: pai);

    public static StandardMaterial3D Cor(string hex, float aspereza = 0.85f) => new() { AlbedoColor = new Color(hex), Roughness = aspereza };

    public static StandardMaterial3D Brilho(string hex, float energia) => new()
    {
        AlbedoColor = new Color(hex),
        EmissionEnabled = true,
        Emission = new Color(hex),
        EmissionEnergyMultiplier = energia,
        ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
    };
}
