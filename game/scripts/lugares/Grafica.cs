using System.Linq;
using Godot;
using Manguinhos.Motor;

namespace Manguinhos.Jogo;

/// <summary>
/// A gráfica rápida do bairro, em Manguinhos: uma antiga lan house virada copiadora, com o balcão do atendimento, a
/// multifuncional, a bancada de acabamento (guilhotina, encadernadora e plastificadora), a estante de resmas e o
/// cartaz de preços. Usa as 10 peças de assets/modelos/ia/grafica/ (ferramentas/ia3d/RELATORIO_grafica.md).
/// O PC do balcão abre a estação do MouriscoOS apontada para o PC da gráfica; a multifuncional e o roteador da parede
/// respondem ao [E]. Pela porta de enrolar, a rua com o casario do outro lado.
/// Rode sozinha com <c>godot --path game res://cenas/Grafica.tscn</c>.
/// Medidas em metros. O interior vai de x −2,5 a 2,5, z −2,25 a 2,25 e y 0 a 3; a porta dá para a rua em z 2,25.
/// </summary>
public partial class Grafica : Node3D
{
    const float MeiaLargura = 2.5f, MeiaProfundidade = 2.25f, PeDireito = 3.0f;
    const float VaoInicio = -1.9f, VaoFim = 1.3f, VaoAlto = 2.6f;
    const string Pecas = "res://assets/modelos/ia/grafica/";
    const string Ia = "res://assets/modelos/ia/";
    const string Lab = Ia + "laboratorio/";
    const string Moveis = Ia + "moveis/";
    const string Sede = Ia + "sede/";
    const string Carioca = "res://assets/modelos/carioca/";
    /// <summary>Camada do que fica do lado de fora: só ela recebe o sol, como no laboratório.</summary>
    const uint CamadaFora = 2;

    /// <summary>Segundos que o resultado de mexer na impressora ou no roteador fica na tela.</summary>
    const double SegundosResultado = 7;
    /// <summary>As luzes do roteador piscam neste ritmo com a internet no ar.</summary>
    const double PiscaRoteador = 0.18;

    MontadorSala _m = null!;
    Estacao _estacao = null!;
    /// <summary>Luz do painel da multifuncional: verde pronta, laranja com papel atolado.</summary>
    StandardMaterial3D _luzImpressora = null!;
    /// <summary>Luzes da frente do roteador: piscam com o Wi-Fi no ar, ficam paradas com ele travado.</summary>
    StandardMaterial3D _luzRoteador = null!;
    PanelContainer _quadroResultado = null!;
    Label _resultado = null!;
    double _resultadoAte, _pisca;
    Color _corRoteador;

    /// <summary>A folha do último teste na bandeja da multifuncional e o alvo para lê-la (<see cref="GraficaBairro.Folha"/>).</summary>
    MeshInstance3D _folha = null!, _entradaPapel = null!, _saidaPapel = null!;
    Tween? _cicloPapel;
    bool _imprimindo;
    Resultado? _resultadoDaFolha;
    CollisionShape3D _alvoFolha = null!;
    /// <summary>Marcas que ficam na sala conforme o mundo e a rotina (<see cref="AtualizarMarcas"/>).</summary>
    Node3D _papelPreso = null!, _papelAmassado = null!, _avisoSemInternet = null!, _agradecimento = null!, _prontos = null!;
    float _tampoBalcao;
    int _prontosMostrados = -1;

    public override void _Ready()
    {
        Entradas.Registrar();
        _m = new MontadorSala(this);
        CriarLuz();
        CriarSala();
        CriarRua();
        CriarBalcao();
        CriarAcabamento();
        CriarFundo();
        CriarParedes();
        CriarPapelEspalhado();
        // Na calçada, de frente para o balcão, entrando pela porta de enrolar.
        var jogador = _m.CriarJogador(new Vector3(-0.3f, 0, 2.9f), 0);
        LigarInteracoes(jogador);
        CriarMarcas();
        Partida.Atual.Ouvir(this, mundo: AtualizarEquipamentos, rotina: _ => AtualizarMarcas());
        AtualizarEquipamentos(Partida.Atual.Mundo);
    }

    // ---------- Luz ----------

    void CriarLuz()
    {
        // O sol vem por trás da gráfica e bate nas casas do outro lado da rua; dentro, três calhas e a claridade da porta.
        var sol = _m.Ambiente(new Vector3(-62, 170, 0), sombraMaxima: 30, neblinaFim: 60);
        sol.LightCullMask = CamadaFora;
        // Névoa clara a partir de 7 m: a sala (até ~6 m de quem está dentro) fica limpa e a rua vira um fundo suave,
        // sem pedir detalhe de cena externa (docs/LORE.md, seção 5).
        var ambiente = GetNode<WorldEnvironment>("Ambiente").Environment;
        ambiente.FogDepthBegin = 7;
        ambiente.FogDepthEnd = 60;
        ambiente.FogDepthCurve = 0.6f;
        ambiente.FogDensity = 0.55f;
        _m.Calha(new Vector3(-0.5f, PeDireito, 0.4f), energia: 0.8f);
        _m.Calha(new Vector3(-0.5f, PeDireito, -1.3f), energia: 0.7f);
        _m.Calha(new Vector3(1.5f, PeDireito, -1.0f), energia: 0.8f);
        var claridade = new OmniLight3D { Name = "Claridade", Position = new Vector3(-0.3f, 2.0f, 1.6f), OmniRange = 3.5f, LightEnergy = 0.6f, LightColor = Paleta.SolDia };
        AddChild(claridade);
        // O sol, o céu da rua e a claridade da porta seguem a hora; as calhas ficam acesas o dia todo.
        LuzDoDia.Ligar(this, sol, doDia: new[] { claridade });
    }

    // ---------- Sala ----------

    void CriarSala()
    {
        // Piso cerâmico bege de lan house, paredes de reboco pintado e a porta de enrolar recolhida no alto do vão.
        _m.Bloco(new Vector3(-MeiaLargura - 0.15f, -0.1f, -MeiaProfundidade - 0.15f), new Vector3(MeiaLargura + 0.15f, 0, MeiaProfundidade + 0.15f), MontadorSala.Cor("#B7A48C", 0.6f));
        _m.Bloco(new Vector3(-MeiaLargura - 0.15f, PeDireito, -MeiaProfundidade - 0.15f), new Vector3(MeiaLargura + 0.15f, PeDireito + 0.08f, MeiaProfundidade + 0.15f), MontadorSala.Cor("#EEEDE6"), comColisao: false);
        var tinta = MontadorSala.Cor("#F0E2B8");
        _m.Bloco(new Vector3(-MeiaLargura - 0.15f, 0, -MeiaProfundidade - 0.15f), new Vector3(MeiaLargura + 0.15f, PeDireito, -MeiaProfundidade), tinta);
        _m.Bloco(new Vector3(-MeiaLargura - 0.15f, 0, -MeiaProfundidade), new Vector3(-MeiaLargura, PeDireito, MeiaProfundidade), tinta);
        _m.Bloco(new Vector3(MeiaLargura, 0, -MeiaProfundidade), new Vector3(MeiaLargura + 0.15f, PeDireito, MeiaProfundidade), tinta);
        float z0 = MeiaProfundidade, z1 = MeiaProfundidade + 0.15f;
        _m.Bloco(new Vector3(-MeiaLargura - 0.15f, 0, z0), new Vector3(VaoInicio, PeDireito, z1), tinta);
        _m.Bloco(new Vector3(VaoFim, 0, z0), new Vector3(MeiaLargura + 0.15f, PeDireito, z1), tinta);
        _m.Bloco(new Vector3(VaoInicio, VaoAlto, z0), new Vector3(VaoFim, PeDireito, z1), tinta);
        _m.Caixa(new Vector3(VaoFim - VaoInicio, 0.3f, 0.3f), new Vector3((VaoInicio + VaoFim) / 2, VaoAlto - 0.15f, z0 - 0.15f), MontadorSala.Cor("#9A9A96", 0.5f), comColisao: false);
        // Barra de tinta mais escura até 1,1 m, gasta pelas costas e pelas cadeiras dos tempos de lan house.
        var barra = MontadorSala.Cor("#C9B98E");
        _m.Caixa(new Vector3(2 * MeiaLargura, 1.1f, 0.01f), new Vector3(0, 0.55f, -MeiaProfundidade + 0.005f), barra, comColisao: false);
        _m.Caixa(new Vector3(0.01f, 1.1f, 2 * MeiaProfundidade), new Vector3(-MeiaLargura + 0.005f, 0.55f, 0), barra, comColisao: false);
        _m.Caixa(new Vector3(0.01f, 1.1f, 2 * MeiaProfundidade), new Vector3(MeiaLargura - 0.005f, 0.55f, 0), barra, comColisao: false);
        // Canaleta branca onde passavam os cabos das máquinas da lan house, hoje com uma tomada só em uso.
        _m.Caixa(new Vector3(2 * MeiaLargura - 0.1f, 0.05f, 0.03f), new Vector3(0, 1.2f, -MeiaProfundidade + 0.02f), MontadorSala.Cor("#F2F2EE", 0.5f), comColisao: false);
    }

    void CriarRua()
    {
        // Calçada, rua e as casas do outro lado, numa malha só; caixa d'água azul em cima de cada uma, poste e fiação.
        var fora = new MalhaColorida();
        fora.Caixa(new Vector3(0, -0.05f, 3.4f), new Vector3(40, 0.1f, 2f), new Color("#BDB6A8"));
        fora.Caixa(new Vector3(0, -0.2f, 7.4f), new Vector3(40, 0.1f, 6f), new Color("#6E6E6C"));
        fora.Caixa(new Vector3(0, -0.05f, 11.4f), new Vector3(40, 0.1f, 2f), new Color("#BDB6A8"));
        // Fachada da própria gráfica para quem olha da calçada.
        fora.Caixa(new Vector3(0, PeDireito + 0.4f, MeiaProfundidade + 0.2f), new Vector3(2 * MeiaLargura + 0.3f, 0.8f, 0.1f), Paleta.AmareloComercio);
        string[] cores = { "#D9CBB0", "#B5653F", "#9BC49A", "#E8C35A", "#7FB3C8", "#D98C8C", "#B5653F", "#E8D9B8" };
        var x = -16f;
        for (var i = 0; x < 16; i++)
        {
            var largura = 4f + i * 37 % 5 * 0.5f;
            var andares = 1 + i % 3;
            var alto = andares * 2.9f;
            var cor = new Color(cores[i % cores.Length]);
            var centro = x + largura / 2;
            fora.Caixa(new Vector3(centro, alto / 2, 16.5f), new Vector3(largura - 0.05f, alto, 9), cor);
            fora.Caixa(new Vector3(centro - largura * 0.2f, 1.1f, 11.97f), new Vector3(1.4f, 2.2f, 0.06f), Paleta.VerdePortao);
            for (var a = 0; a < andares; a++)
                fora.Caixa(new Vector3(centro + largura * 0.2f, 1.5f + a * 2.9f, 11.97f), new Vector3(1.1f, 1.0f, 0.06f), new Color("#2A2522"));
            // Laje com a ferragem de espera para o próximo andar.
            for (var f = -1; f <= 1; f += 2)
                fora.Caixa(new Vector3(centro + f * (largura / 2 - 0.3f), alto + 0.3f, 12.3f), new Vector3(0.03f, 0.6f, 0.03f), new Color("#6B4A3A"));
            fora.Caixa(new Vector3(centro + largura * 0.25f, alto + 0.5f, 15.5f), new Vector3(1.0f, 1.0f, 1.0f), Paleta.AzulCaixaDagua);
            x += largura;
        }
        // Poste de concreto na calçada de cá, com a fiação correndo ao longo da rua.
        foreach (var px in new[] { -7.5f, 8.5f })
        {
            fora.Caixa(new Vector3(px, 4.5f, 4.2f), new Vector3(0.24f, 9f, 0.24f), Paleta.CinzaConcreto);
            fora.Caixa(new Vector3(px, 8.2f, 4.9f), new Vector3(0.08f, 0.08f, 1.6f), Paleta.CinzaConcreto);
        }
        foreach (var (y, z) in new[] { (8.8f, 4.2f), (8.5f, 4.45f), (7.9f, 4.0f) })
            fora.Caixa(new Vector3(0, y, z), new Vector3(40, 0.025f, 0.025f), Paleta.FioPreto);
        // Chão firme na calçada da gráfica; a rua fica fora do alcance (meio-fio invisível).
        var chao = new StaticBody3D { Position = new Vector3(0, -0.05f, 3.4f) };
        chao.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = new Vector3(40, 0.1f, 2f) } });
        chao.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = new Vector3(40, 3f, 0.1f) }, Position = new Vector3(0, 1.5f, 1.0f) });
        AddChild(chao);
        var malha = fora.Criar();
        malha.Name = "Rua";
        malha.Layers = CamadaFora;
        AddChild(malha);
        AddChild(new Label3D
        {
            Text = "GRÁFICA RÁPIDA",
            FontSize = 64,
            PixelSize = 0.006f,
            Modulate = new Color("#2A2A2C"),
            OutlineSize = 0,
            Position = new Vector3(0, PeDireito + 0.4f, MeiaProfundidade + 0.26f),
            Font = Paleta.AdwaitaSansNegrito,
            DoubleSided = false,
        });
    }

    // ---------- Móveis ----------

    void CriarBalcao()
    {
        // Balcão de MDF e fórmica de frente para a porta; o atendimento fica do lado de dentro, com o PC e a banqueta.
        var balcao = _m.Colocar(Pecas + "balcao_atendimento.glb", new Vector3(-0.5f, 0, 0.55f), 0);
        var tampo = _tampoBalcao = MontadorSala.Topo(balcao);
        MonitorDoBalcao(new Vector3(-0.2f, tampo, 0.58f), 195);
        _m.Colocar(Moveis + "teclado.glb", new Vector3(-0.25f, tampo, 0.38f), 180, comColisao: false);
        _m.Colocar(Moveis + "mouse.glb", new Vector3(-0.55f, tampo, 0.38f), 180, comColisao: false);
        _m.Colocar(Ia + "gabinete_bege.glb", new Vector3(0.05f, 0, 0.05f), 180, comColisao: false).AddToGroup(SonsEquipamentos.Gabinetes);
        Alvo("computador", new Vector3(-0.2f, tampo + 0.2f, 0.55f), new Vector3(0.55f, 0.42f, 0.35f));
        Alvo("computador", new Vector3(0.05f, 0.22f, 0.05f), new Vector3(0.22f, 0.44f, 0.45f));
        _m.Colocar(Pecas + "maquininha_cartao.glb", new Vector3(-1.05f, tampo, 0.72f), 20, comColisao: false);
        _m.Colocar(Carioca + "caneca_branca.glb", new Vector3(0.12f, tampo, 0.4f), 40, comColisao: false);
        _m.Colocar(Pecas + "cadeira_balcao.glb", new Vector3(-0.3f, 0, -0.15f), 170, comColisao: false);
        _m.Texto("Aceitamos Pix\ne cartão", new Vector3(-0.95f, 0.85f, 0.856f), 0, 18, "#2A2A2C", fundo: "#A8E6A1", largura: 0.24f);
    }

    /// <summary>
    /// Monitor de 17" do laboratório virado para o atendimento, com a área de trabalho do MouriscoOS e a fila de impressão
    /// na tela (área visível em monitor_lcd_17_tela.json). A tela é desenhada uma vez; quem usa o PC abre a estação.
    /// </summary>
    void MonitorDoBalcao(Vector3 posicao, float rotY)
    {
        var cores = TemaMourisco.Claro;
        var viewport = new SubViewport { Size = new Vector2I(320, 240), RenderTargetUpdateMode = SubViewport.UpdateMode.Once };
        AddChild(viewport);
        viewport.AddChild(new TextureRect
        {
            Size = new Vector2(320, 240),
            ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
            StretchMode = TextureRect.StretchModeEnum.Scale,
            Texture = new GradientTexture2D
            {
                Width = 64,
                Height = 64,
                FillTo = new Vector2(0.6f, 1),
                Gradient = new Gradient { Colors = new[] { cores.FundoTelaTopo, cores.FundoTelaBase } },
            },
        });
        viewport.AddChild(new ColorRect { Color = TemaMourisco.FundoPainel, Size = new Vector2(320, 14) });
        var janela = new Panel { Position = new Vector2(30, 34), Size = new Vector2(260, 160) };
        janela.AddThemeStyleboxOverride("panel", TemaMourisco.Caixa(new Color(1, 1, 1, 0.94f), 8));
        viewport.AddChild(janela);
        var texto = new Label
        {
            Text = "Fila de impressão\n\ncurriculo_final.pdf      1 cópia\napostila_enem.pdf    40 cópias\nboleto_luz.pdf          2 cópias",
            Position = new Vector2(42, 42),
            Size = new Vector2(240, 140),
        };
        texto.AddThemeFontOverride("font", Paleta.AdwaitaSans);
        texto.AddThemeFontSizeOverride("font_size", 12);
        texto.AddThemeColorOverride("font_color", new Color("#2A2A2C"));
        viewport.AddChild(texto);

        var modelo = _m.Colocar(Lab + "monitor_lcd_17.glb", posicao, rotY, comColisao: false);
        var centro = modelo.Transform * new Vector3(0, 0.23046f, 0.0378f);
        AddChild(new MeshInstance3D
        {
            Mesh = new QuadMesh { Size = new Vector2(0.345f, 0.259f) },
            MaterialOverride = new StandardMaterial3D { AlbedoTexture = viewport.GetTexture(), ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded },
            Transform = new Transform3D(modelo.Transform.Basis, centro),
        });
    }

    void CriarAcabamento()
    {
        // Bancada de acabamento na parede esquerda: guilhotina, encadernadora e plastificadora, com as aparas no chão.
        var mesa = _m.Colocar(Sede + "mesa_escritorio.glb", new Vector3(-2.1f, 0, -0.75f), 90);
        var tampo = MontadorSala.Topo(mesa);
        _m.Colocar(Pecas + "guilhotina_papel.glb", new Vector3(-2.1f, tampo, -1.2f), 90, comColisao: false);
        _m.Colocar(Pecas + "encadernadora_espiral.glb", new Vector3(-2.12f, tampo, -0.68f), 95, comColisao: false);
        _m.Colocar(Pecas + "plastificadora.glb", new Vector3(-2.25f, tampo, -0.25f), 90, comColisao: false);
        // Espirais e capas transparentes num pote, e a pilha de apostilas esperando a encadernação.
        _m.Caixa(new Vector3(0.21f, 0.06f, 0.297f), new Vector3(-1.98f, tampo + 0.03f, -0.3f), MontadorSala.Cor("#F7F7F2", 0.9f), comColisao: false);
        _m.Caixa(new Vector3(0.21f, 0.004f, 0.297f), new Vector3(-1.98f, tampo + 0.062f, -0.3f), MontadorSala.Cor("#2B5FA8", 0.4f), comColisao: false);
        _m.Caixa(new Vector3(0.08f, 0.1f, 0.08f), new Vector3(-2.35f, tampo + 0.05f, -0.92f), MontadorSala.Cor("#2A2A2C", 0.4f), comColisao: false);
        _m.Colocar(Ia + "cadeira_plastico.glb", new Vector3(-1.5f, 0, -0.9f), -80);
        _m.Colocar(Sede + "lixeira_escritorio.glb", new Vector3(-2.25f, 0, 0.25f), 0);
    }

    void CriarFundo()
    {
        // Multifuncional no canto do fundo, com o filtro de linha no chão e o papel saindo na bandeja.
        var impressora = _m.Colocar(Pecas + "impressora_multifuncional.glb", new Vector3(1.75f, 0, -1.8f), -10, comColisao: false);
        Alvo("impressora", new Vector3(1.75f, 0.3f, -1.8f), new Vector3(0.58f, 0.62f, 0.58f), -10);
        _luzImpressora = MontadorSala.Brilho("#59D97A", 3f);
        var painel = impressora.Transform * new Vector3(0.2f, 0.47f, 0.27f);
        _m.Caixa(new Vector3(0.014f, 0.014f, 0.006f), painel, _luzImpressora, comColisao: false).RotationDegrees = new Vector3(0, -10, 0);
        _m.Colocar(Carioca + "filtro_linha.glb", new Vector3(1.25f, 0, -2.1f), 0, comColisao: false);
        // A folha do último teste fica na bandeja e dá para ler. O alvo dela passa da altura do alvo da impressora,
        // para o raio de quem olha de cima achar a folha primeiro.
        var bandeja = MontadorSala.Topo(impressora);
        _folha = _m.Papel(new Vector3(1.78f, bandeja + 0.002f, -1.75f), -5);
        _folha.Name = "FolhaPronta";
        _entradaPapel = _m.Papel(new(1.69f,.15f,-1.45f), -10);
        _entradaPapel.Name = "EntradaPapel";
        _saidaPapel = _m.Papel(_folha.Position, -5);
        _saidaPapel.Name = "SaidaPapel";
        _entradaPapel.Visible = _saidaPapel.Visible = false;
        var topoAlvo = Mathf.Max(bandeja + 0.06f, 0.66f);
        _alvoFolha = Alvo("folha", new Vector3(1.78f, (bandeja + topoAlvo) / 2, -1.75f), new Vector3(0.24f, topoAlvo - bandeja, 0.32f), -5);
        // Com papel atolado, a ponta da folha presa aparece na frente da multifuncional.
        _papelPreso = _m.Grupo("PapelPreso");
        _m.Caixa(new Vector3(0.2f, 0.003f, 0.1f), impressora.Transform * new Vector3(0, 0.2f, 0.31f), MontadorSala.Cor("#F2F0E6", 0.9f), comColisao: false, _papelPreso)
            .RotationDegrees = new Vector3(-28, -10, 7);
        // Resmas abertas e caixas de toner ao lado dela.
        _m.Colocar(Moveis + "caixa_papelao.glb", new Vector3(0.95f, 0, -1.95f), 8);
        _m.Caixa(new Vector3(0.3f, 0.06f, 0.21f), new Vector3(0.95f, 0.33f, -1.95f), MontadorSala.Cor("#F7F7F2", 0.9f), comColisao: false);

        // Estante de resmas no fundo, à esquerda.
        _m.Colocar(Pecas + "estante_resmas.glb", new Vector3(-1.75f, 0, -2.0f), 0);

        // Roteador da gráfica numa prateleirinha na parede direita, com o cabo descendo pela canaleta.
        var direita = MeiaLargura - 0.01f;
        _m.Caixa(new Vector3(0.22f, 0.02f, 0.4f), new Vector3(direita - 0.11f, 1.8f, -0.6f), MontadorSala.Cor("#8B6440"), comColisao: false);
        _m.Colocar(Ia + "quarto/roteador_domestico.glb", new Vector3(direita - 0.12f, 1.81f, -0.6f), -90, comColisao: false);
        _luzRoteador = MontadorSala.Brilho("#59D97A", 3f);
        for (var i = 0; i < 4; i++)
            _m.Caixa(new Vector3(0.004f, 0.008f, 0.008f), new Vector3(direita - 0.235f, 1.835f, -0.66f + i * 0.04f), _luzRoteador, comColisao: false);
        Alvo("roteador", new Vector3(direita - 0.12f, 1.9f, -0.6f), new Vector3(0.24f, 0.2f, 0.4f));
        _m.Caixa(new Vector3(0.025f, 1.8f, 0.04f), new Vector3(direita - 0.015f, 0.9f, -0.35f), MontadorSala.Cor("#F2F2EE", 0.5f), comColisao: false);

        // A samambaia na porta, que pega a claridade da rua.
        _m.Colocar(Pecas + "samambaia_vaso.glb", new Vector3(1.85f, 0, 1.85f), 25);
        _m.Colocar(Carioca + "extintor.glb", new Vector3(2.35f, 0.25f, 1.2f), -90, comColisao: false);
        // Espera do cliente: cadeira de plástico encostada na parede e o bebedouro de galão.
        _m.Colocar(Ia + "cadeira_plastico.glb", new Vector3(-2.1f, 0, 1.55f), 100);
        _m.Colocar(Carioca + "bebedouro_galao.glb", new Vector3(2.2f, 0, 0.3f), -90);
    }

    void CriarParedes()
    {
        var fundo = -MeiaProfundidade + 0.01f;
        var esquerda = -MeiaLargura + 0.01f;
        var direita = MeiaLargura - 0.01f;
        // Cartaz de preços na parede esquerda, de frente para quem entra.
        _m.Colocar(Pecas + "cartaz_precos.glb", new Vector3(esquerda + 0.003f, 1.15f, 1.15f), 90, comColisao: false);
        _m.Texto("CÓPIAS · IMPRESSÃO · PLASTIFICAÇÃO\nENCADERNAÇÃO · CURRÍCULO", new Vector3(-0.1f, 2.5f, fundo), 0, 44, "#FFFFFF", fundo: "#1E3A8A", largura: 2.3f);
        // O que sobrou da lan house: o adesivo desbotado na parede do fundo.
        _m.Texto("LAN HOUSE · JOGOS · INTERNET\nR$ 2,00 a hora", new Vector3(0.75f, 1.7f, fundo), 0, 22, "#7A8A99", fundo: "#E4DCC4", largura: 0.7f);
        _m.Texto("Wi-Fi clientes\nGRAFICA-CLIENTES\nsenha no balcão", new Vector3(direita, 1.7f, 0.95f), -90, 48, "#2A2A2C", fundo: "#9FD3F0", largura: 0.8f);
        _m.Texto("Pen drive esquecido\nfica só 30 dias.", new Vector3(direita, 1.6f, -1.5f), -90, 44, "#2A2A2C", fundo: "#FFF7C2", largura: 0.75f);
        _m.Colocar(Carioca + "relogio_parede.glb", new Vector3(-1.85f, 2.45f, fundo + 0.03f), 0, comColisao: false, naBase: false);
        _m.Colocar(Carioca + "ventilador_parede.glb", new Vector3(esquerda + 0.08f, 2.6f, 0.4f), 90, comColisao: false, naBase: false);
    }

    void CriarPapelEspalhado()
    {
        // Folhas soltas no balcão, na bancada e pelo chão, e as aparas da guilhotina: o dia está corrido.
        var tampo = 1.05f;
        _m.Papel(new Vector3(-0.95f, tampo + 0.002f, 0.55f), 10);
        _m.Papel(new Vector3(-0.9f, tampo + 0.004f, 0.52f), 25);
        _m.Papel(new Vector3(-0.75f, tampo + 0.006f, 0.6f), -12);
        var sorte = new System.Random(1904);
        for (var i = 0; i < 9; i++)
        {
            var p = new Vector3(-1.95f + (float)sorte.NextDouble() * 0.5f, 0.001f + i * 0.0005f, -1.4f + (float)sorte.NextDouble() * 0.9f);
            _m.Caixa(new Vector3(0.21f, 0.0015f, 0.02f + (float)sorte.NextDouble() * 0.03f), p, MontadorSala.Cor("#F7F7F2", 0.9f), comColisao: false)
                .RotationDegrees = new Vector3(0, sorte.Next(0, 180), 0);
        }
        _m.Papel(new Vector3(1.35f, 0.001f, -1.3f), 33);
        _m.Papel(new Vector3(0.55f, 0.0012f, -0.4f), 70);
        _m.Papel(new Vector3(-1.2f, 0.0014f, 1.6f), -20);
    }

    // ---------- Interação ----------

    /// <summary>Corpo invisível com a meta "interacao", para o raio do jogador achar um equipamento.</summary>
    CollisionShape3D Alvo(string interacao, Vector3 centro, Vector3 tamanho, float rotY = 0)
    {
        var corpo = new StaticBody3D { Name = "Alvo_" + interacao, Position = centro, RotationDegrees = new Vector3(0, rotY, 0) };
        corpo.SetMeta("interacao", interacao);
        var forma = new CollisionShape3D { Shape = new BoxShape3D { Size = tamanho } };
        corpo.AddChild(forma);
        AddChild(corpo);
        return forma;
    }

    // ---------- Marcas no mundo ----------

    /// <summary>
    /// O que muda na sala com o que aconteceu: a folha amassada no chão depois de desatolar, a pilha de pedidos prontos
    /// no balcão, o aviso escrito à mão da dona com a internet travada e o agradecimento depois de um chamado resolvido.
    /// </summary>
    void CriarMarcas()
    {
        _papelAmassado = _m.Grupo("PapelAmassado");
        var amassado = MontadorSala.Cor("#EDEBE2", 0.95f);
        foreach (var (d, giro) in new[] { (new Vector3(0, 0.03f, 0), new Vector3(20, 35, 10)), (new Vector3(0.01f, 0.035f, 0.005f), new Vector3(-30, 80, 45)) })
            _m.Caixa(new Vector3(0.06f, 0.05f, 0.055f), new Vector3(1.55f, 0, -1.12f) + d, amassado, comColisao: false, _papelAmassado).RotationDegrees = giro;

        _prontos = _m.Grupo("PedidosProntos");

        var direita = MeiaLargura - 0.01f;
        _avisoSemInternet = _m.Grupo("AvisoSemInternet");
        _m.Bilhete("SEM INTERNET\nHOJE. Desculpe!", new Vector3(direita - 0.006f, 1.42f, 0.95f), -90, _avisoSemInternet, fundo: "#FFFFFF", largura: 0.4f, tamanho: 30);
        _agradecimento = _m.Grupo("Agradecimento");
        _m.Bilhete("Valeu pela ajuda!\nCafé por conta da casa.", new Vector3(direita - 0.006f, 1.32f, -1.5f), -90, _agradecimento, largura: 0.32f, tamanho: 22);
    }

    // A borda que entra na carcaça fica oculta. A de saída avança da fenda até a bandeja.
    public void IniciarFolha(double segundos)
    {
        if (Opcoes.Atual.ReduzirMovimento) return;
        _cicloPapel?.Kill();
        _imprimindo = true;
        _quadroResultado.Visible = false;
        AtualizarMarcas();
        _entradaPapel.Visible = true;
        _saidaPapel.Visible = false;
        _cicloPapel = CreateTween().SetTrans(Tween.TransitionType.Sine);
        _cicloPapel.TweenMethod(Callable.From<float>(AvancarPapel), 0f, 1f, segundos * .95);
        _cicloPapel.TweenCallback(Callable.From(ConcluirFolha));
    }

    void AvancarPapel(float t)
    {
        var entrada = 1 - Mathf.SmoothStep(0, .46f, t);
        var saida = Mathf.SmoothStep(.48f, 1, t);
        _entradaPapel.Visible = entrada > 0;
        _entradaPapel.Position = new Vector3(1.704f,.15f,-1.54f) + _entradaPapel.Basis.Z * (.21f * entrada - .1f);
        _saidaPapel.Visible = saida > 0;
        _saidaPapel.Scale = new(1, 1, Mathf.Max(.001f, saida));
        _saidaPapel.Position = _folha.Position - _folha.Basis.Z * (.1485f * (1 - saida));
    }

    public void CancelarFolha()
    {
        _resultadoDaFolha = null;
        _cicloPapel?.Kill();
        ConcluirFolha();
    }

    void ConcluirFolha()
    {
        _imprimindo = false;
        _entradaPapel.Visible = _saidaPapel.Visible = false;
        AtualizarMarcas();
        if (_resultadoDaFolha is { } resultado)
        {
            _resultadoDaFolha = null;
            Mostrar(resultado);
        }
    }

    void AtualizarMarcas()
    {
        var m = Partida.Atual.Mundo;
        var g = m.Grafica;
        var folha = GraficaBairro.Folha(m);
        _folha.Visible = folha is not null && !_imprimindo;
        _alvoFolha.Disabled = !_folha.Visible;
        _papelPreso.Visible = g.PapelAtolado;
        _papelAmassado.Visible = !g.PapelAtolado && g.Ocorridas.Contains(GraficaBairro.ChamadoFila);
        _avisoSemInternet.Visible = g.RoteadorTravado;
        _agradecimento.Visible = Partida.Atual.Dia.Rotina.Chamados.Any(c => GraficaBairro.EhChamado(c.Id) && c.Estado == EstadoChamado.Resolvido);
        if (!_imprimindo) MostrarProntos(g.Impressos);
    }

    /// <summary>Uma folha por pedido de cliente que saiu hoje, empilhadas no balcão, com o nome do último por cima.</summary>
    void MostrarProntos(System.Collections.Immutable.ImmutableList<string> impressos)
    {
        if (impressos.Count == _prontosMostrados) return;
        _prontosMostrados = impressos.Count;
        foreach (var filho in _prontos.GetChildren()) filho.QueueFree();
        var quantas = Mathf.Min(impressos.Count, 12);
        var base_ = new Vector3(-1.0f, _tampoBalcao, 0.32f);
        for (var i = 0; i < quantas; i++)
            _m.Papel(base_ + new Vector3(0, 0.002f + i * 0.0025f, 0), 82 + i * 37 % 11 - 5, _prontos);
        if (quantas == 0) return;
        var nome = System.IO.Path.GetFileName(impressos[^1]);
        _m.Texto($"PRONTO\n{nome}", base_ + new Vector3(0, 0.004f + quantas * 0.0025f, 0), 172, 10, "#2A2A2C", largura: 0.18f, pai: _prontos, inclinacao: -90);
    }

    void LigarInteracoes(Jogador jogador)
    {
        var partida = Partida.Atual;
        // O PC do balcão vem primeiro: é onde o terminal começa.
        _estacao = new Estacao { Name = "Estacao", ComputadorInicial = MaquinaId.PcGrafica, Maquinas = GraficaBairro.Maquinas.Select(m => m.Id).ToArray() };
        AddChild(_estacao);
        MontarQuadroResultado();
        partida.BloquearCelular(this, () => _estacao.Aberta);
        jogador.Ocupado = () => _estacao.Aberta;
        jogador.TextoDoAlvo = TextoDoAlvo;
        jogador.Interagiu += Interagir;
    }

    static string? TextoDoAlvo(string alvo) => alvo switch
    {
        "computador" => "[E] Usar o PC do balcão",
        "impressora" => Partida.Atual.Mundo.Grafica.PapelAtolado
            ? "Multifuncional · luz laranja · [E] Abrir a tampa e tirar o papel"
            : "Multifuncional · [E] Imprimir a página de configuração pelo painel",
        "roteador" => "Roteador da gráfica · [E] Tirar da tomada e ligar de novo",
        "folha" => GraficaBairro.Folha(Partida.Atual.Mundo) is null ? null : "Folha na bandeja · [E] Ler",
        _ => alvo,
    };

    /// <summary>Mãos no equipamento: as ações físicas do motor, que só valem estando na gráfica.</summary>
    void Interagir(string alvo)
    {
        if (alvo is not ("computador" or "impressora")) Sons.Atual?.TocarInteracao();
        var partida = Partida.Atual;
        switch (alvo)
        {
            case "computador":
                _estacao.Abrir();
                break;
            case "impressora":
                var resultado = partida.Aplicar(partida.Mundo.Grafica.PapelAtolado ? new Acao.DesatolarImpressora() : new Acao.PaginaConfiguracao());
                if (_imprimindo && resultado.Aceita) _resultadoDaFolha = resultado;
                else Mostrar(resultado);
                break;
            case "roteador":
                Mostrar(partida.Aplicar(new Acao.ReiniciarRoteadorGrafica()));
                break;
            case "folha":
                // Ler a folha é olhar: não muda o mundo. Folha antiga aparece em âmbar, como uma recusa.
                if (GraficaBairro.Folha(partida.Mundo) is { } folha) Mostrar(new Resultado(partida.Mundo, folha.Texto, folha.Atual));
                break;
        }
    }

    /// <summary>Luz laranja na multifuncional com papel atolado; luzes paradas e âmbar no roteador travado.</summary>
    void AtualizarEquipamentos(Mundo m)
    {
        var luz = new Color(m.Grafica.PapelAtolado ? "#F28C28" : "#59D97A");
        _luzImpressora.AlbedoColor = _luzImpressora.Emission = luz;
        _corRoteador = new Color(m.Grafica.RoteadorTravado ? "#F2A33A" : "#59D97A");
        _luzRoteador.AlbedoColor = _luzRoteador.Emission = _corRoteador;
        AtualizarMarcas();
    }

    public override void _Process(double delta)
    {
        if (_quadroResultado.Visible && Time.GetTicksMsec() / 1000.0 > _resultadoAte) _quadroResultado.Visible = false;
        // Com a internet no ar, as luzes do roteador piscam com o tráfego; travado, ficam acesas e paradas.
        if (_imprimindo && Opcoes.Atual.ReduzirMovimento)
        {
            _cicloPapel?.Kill();
            ConcluirFolha();
        }
        if (Partida.Atual.Mundo.Grafica.RoteadorTravado || Opcoes.Atual.ReduzirMovimento) return;
        _pisca += delta;
        if (_pisca < PiscaRoteador) return;
        _pisca = 0;
        _luzRoteador.AlbedoColor = _luzRoteador.AlbedoColor == _corRoteador ? _corRoteador.Darkened(0.7f) : _corRoteador;
    }

    /// <summary>Quadro no rodapé com o que aconteceu ao mexer no equipamento (por exemplo, a página de configuração).</summary>
    void MontarQuadroResultado()
    {
        var camada = new CanvasLayer { Name = "Resultado", Layer = 4 };
        AddChild(camada);
        _quadroResultado = new PanelContainer { Visible = false, Theme = Paleta.Tema(18), MouseFilter = Control.MouseFilterEnum.Ignore };
        _quadroResultado.AddThemeStyleboxOverride("panel", Paleta.Caixa(new Color(Paleta.FundoEstacao, 0.92f), Paleta.FosforoApagado, 16, 10));
        _quadroResultado.SetAnchorsPreset(Control.LayoutPreset.CenterBottom);
        _quadroResultado.OffsetLeft = -360;
        _quadroResultado.OffsetRight = 360;
        _quadroResultado.OffsetTop = -220;
        _quadroResultado.OffsetBottom = -40;
        camada.AddChild(_quadroResultado);
        _resultado = Paleta.Rotulo("", Paleta.RebocoGasto, 20);
        _resultado.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        _quadroResultado.AddChild(_resultado);
    }

    void Mostrar(Resultado r)
    {
        _resultadoDaFolha = null;
        _resultado.Text = r.Saida;
        _resultado.AddThemeColorOverride("font_color", r.Aceita ? Paleta.RebocoGasto : Paleta.AmbarAlerta);
        _quadroResultado.Visible = true;
        _resultadoAte = Time.GetTicksMsec() / 1000.0 + SegundosResultado;
    }
}
