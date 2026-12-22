using Godot;

namespace Manguinhos.Jogo;

/// <summary>Casa experimental montada a partir das medidas de docs/casa/planta.json.</summary>
public partial class Casa : Node3D
{
    const float Largura = 9.4f, Profundidade = 6.8f, PeDireito = 2.6f;
    const float ParedeExterna = 0.15f, ParedeInterna = 0.10f;

    MontadorSala _m = null!;

    static Vector3 P(float x, float y, float z) => new(x - 4.7f, y, z - 3.4f);

    Node3D _dobradicaQuarto = null!;
    bool _portaQuartoAberta = true;
    readonly MovimentoFisico _porta = new();
    Tween? _servindo;

    public override void _Ready()
    {
        Entradas.Registrar();
        _m = new MontadorSala(this);
        CriarBase();
        CriarParedes();
        CriarEscadaELaje();
        CriarIluminacao();
        CriarQuartoProvisorio();
        CriarPortaQuarto();

        // Estes componentes são montados por código e usam as coordenadas globais locais da raiz Casa.
        CasaCozinhaSala.Montar(this);
        CasaBanheiroServico.Montar(this);

        // No corredor, saindo do quarto e voltado ao corredor/distribuição
        var jogador = _m.CriarJogador(P(4.2f, 0, 4.2f), -90);
        jogador.Name = "Jogador";
        jogador.TextoDoAlvo = alvo => alvo switch
        {
            "porta_quarto" => _portaQuartoAberta ? "Porta do quarto · [E] Fechar porta" : "Porta do quarto · [E] Abrir porta",
            "passagem_quarto" => "Quarto · [E] Entrar no quarto",
            "geladeira" => "Geladeira · [E] Olhar",
            "fogao" => "Fogão · [E] Olhar",
            "garrafa_termica" => "Garrafa de café · [E] Tomar café",
            "tanque" => "Tanque de serviço · [E] Olhar",
            "quadro_luz" => "Quadro de disjuntores · [E] Inspecionar",
            _ => alvo
        };
        jogador.Interagiu += alvo =>
        {
            switch (alvo)
            {
                case "porta_quarto":
                    AlternarPortaQuarto();
                    break;
                case "passagem_quarto":
                    IrParaQuarto();
                    break;
                case "garrafa_termica":
                    ServirCafe();
                    Partida.Atual?.Avisar("Café da manhã", "Café quentinho preparado pela mãe. Disposição renovada!", Paleta.AmareloComercio);
                    break;
                case "geladeira":
                    Partida.Atual?.Avisar("Geladeira", "Garrafa de água gelada, manteiga e marmita para mais tarde.", Paleta.AzulEstacao);
                    break;
                case "fogao":
                    Partida.Atual?.Avisar("Fogão", "Fogão 4 bocas limpo. O botijão de gás está com a capa de crochê que a avó fez.", Paleta.Grafite);
                    break;
                case "tanque":
                    Partida.Atual?.Avisar("Área de serviço", "Tanque duplo de concreto. Uniforme do Colégio Imperial secando no varal.", Paleta.AzulEstacao);
                    break;
                case "quadro_luz":
                    Partida.Atual?.Avisar("Quadro elétrico", "Disjuntores DIN identificados: Tomadas, Chuveiro, Iluminação e Homelab (20A).", Paleta.AzulEstacao);
                    break;
            }
        };
    }

    void ServirCafe()
    {
        if (Opcoes.Atual.ReduzirMovimento || _servindo?.IsRunning() == true) return;
        var garrafa = GetNode<Node3D>("Garrafa");
        var baseInicial = garrafa.Position;
        var servir = baseInicial + new Vector3(.22f,.17f,.18f);
        _servindo = garrafa.CreateTween().SetTrans(Tween.TransitionType.Sine).SetEase(Tween.EaseType.InOut);
        _servindo.TweenProperty(garrafa, "position", servir, .38);
        _servindo.TweenProperty(garrafa, "rotation_degrees:z", -48f, .28);
        _servindo.TweenInterval(.35);
        _servindo.TweenProperty(garrafa, "rotation_degrees:z", 0f, .28);
        _servindo.TweenProperty(garrafa, "position", baseInicial, .38);
    }

    void CriarPortaQuarto()
    {
        var batente = MontadorSala.Cor("#76563C");
        // Dobradiça no batente norte do vão do quarto (z = 3.8m na planta -> Z = +0.4m no Godot)
        _dobradicaQuarto = new Node3D { Name = "DobradicaPortaQuarto", Position = P(5.35f, 0, 3.8f) };
        AddChild(_dobradicaQuarto);

        // Folha da porta: largura 0.8m em Z, espessura 0.04m em X, altura 2.05m
        var folha = new StaticBody3D { Name = "PortaQuarto" };
        folha.SetMeta("interacao", "porta_quarto");
        _dobradicaQuarto.AddChild(folha);
        folha.AddChild(new CollisionShape3D
        {
            Shape = new BoxShape3D { Size = new Vector3(0.045f, 2.05f, 0.8f) },
            Position = new Vector3(0, 1.025f, 0.4f)
        });
        _m.Caixa(new Vector3(0.045f, 2.05f, 0.8f), new Vector3(0, 1.025f, 0.4f), batente, comColisao: false, pai: folha);

        // Começa aberta a -90 graus para dentro do quarto
        _dobradicaQuarto.RotationDegrees = new Vector3(0, -90, 0);

        // Passagem para o quarto ao cruzar o vão em direção ao quarto (X > 5.35m)
        var passagem = new Area3D { Name = "PassagemParaQuarto", Position = P(5.45f, 1.05f, 4.2f) };
        passagem.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = new Vector3(0.35f, 2.1f, 0.75f) } });
        AddChild(passagem);
        passagem.BodyEntered += corpo =>
        {
            if (corpo is Jogador && _portaQuartoAberta)
                IrParaQuarto();
        };
    }

    public void AlternarPortaQuarto()
    {
        _portaQuartoAberta = !_portaQuartoAberta;
        _porta.Mover(_dobradicaQuarto, new(0, _portaQuartoAberta ? -90 : 0, 0), .35, true);
        Partida.Atual?.Sons?.TocarPorta();
    }

    bool _trocandoCena;

    public void IrParaQuarto()
    {
        if (_trocandoCena) return;
        _trocandoCena = true;
        Partida.Atual?.Sons?.TocarPorta();
        Callable.From(() => GetTree().ChangeSceneToFile("res://cenas/Quarto.tscn")).CallDeferred();
    }

    void CriarBase()
    {
        var piso = MontadorSala.Cor("#B8B3A9", 0.72f);
        _m.Bloco(P(0, -0.12f, 0), P(Largura, 0, Profundidade), piso);
        // A laje cobre o teto e serve de piso caminhável no terraço. O vão sobre a escada fica aberto.
        var laje = MontadorSala.Cor("#B7B4AA", 0.78f);
        TrechoLaje(-4.7f, -3.4f, -3.4f, 3.4f, laje);
        TrechoLaje(-2.52f, 4.7f, -3.4f, 3.4f, laje);
        TrechoLaje(-3.4f, -2.52f, -3.4f, 0, laje);
        TrechoLaje(-3.4f, -2.52f, 3.2f, 3.4f, laje);

        // Juntas de cerâmica simples, aplicadas como linhas finas sobre o piso.
        var junta = MontadorSala.Cor("#9B978F", 0.9f);
        for (var x = 0.4f; x < Largura; x += 0.4f)
            _m.Caixa(new Vector3(0.008f, 0.003f, Profundidade), P(x, 0.002f, Profundidade / 2), junta, comColisao: false);
        for (var z = 0.4f; z < Profundidade; z += 0.4f)
            _m.Caixa(new Vector3(Largura, 0.003f, 0.008f), P(Largura / 2, 0.002f, z), junta, comColisao: false);
    }

    void CriarParedes()
    {
        var externa = MontadorSala.Cor("#AFA99E");
        var interna = MontadorSala.Cor("#D8D0C1");
        var batente = MontadorSala.Cor("#76563C");

        // Fachada frontal com vão de 0,9 m na porta de entrada (centro x=7,0).
        ParedeZ(0.075f, 0, 6.55f, ParedeExterna, PeDireito, externa);
        ParedeZ(0.075f, 7.45f, Largura, ParedeExterna, PeDireito, externa);
        _m.Caixa(new Vector3(0.9f, 0.08f, ParedeExterna), P(7.0f, PeDireito - 0.04f, 0.075f), externa);
        // Laterais e fundo da residência.
        ParedeXExterior(0.075f, 0, Profundidade, externa);
        ParedeXExterior(Largura - 0.075f, 0, Profundidade, externa);
        ParedeZ(Profundidade - 0.075f, 0, Largura, ParedeExterna, PeDireito, externa);
        // Folha visual da porta de entrada, aberta junto à parede.
        _m.Caixa(new Vector3(0.045f, 2.05f, 0.82f), P(6.58f, 1.025f, 0.19f), batente, comColisao: false);

        // Divisória quarto/corredor: porta de 0,8 m centrada em z=4,2.
        ParedeXInterior(5.35f, 3.4f, 3.8f, interna);
        ParedeXInterior(5.35f, 4.6f, 6.6f, interna);
        LintelX(5.35f, 3.8f, 4.6f, interna);

        // Divisória banheiro/corredor: preserva o vão do corredor e abre a porta de 0,7 m em z=5,0.
        ParedeXInterior(3.95f, 4.35f, 4.65f, interna);
        ParedeXInterior(3.95f, 5.35f, 6.6f, interna);
        LintelX(3.95f, 4.65f, 5.35f, interna);
        // Parede frontal do banheiro; a faixa z=3,4..4,4 continua como área de circulação.
        ParedeZInterior(4.35f, 2.25f, 3.95f, interna);

        // Separação serviço/cozinha e frente/fundo. Os vãos seguem a porta de serviço e a passagem do corredor.
        ParedeZInterior(3.325f, 0.15f, 0.45f, interna);
        ParedeZInterior(3.325f, 2.2f, 4.0f, interna);
        ParedeZInterior(3.325f, 5.35f, Largura - 0.15f, interna);
        // Passagem ampla e sem folha entre cozinha e serviço, útil tanto para circulação quanto para acessar a escada.
        LintelZ(3.325f, 0.45f, 2.2f, interna);
        LintelZ(3.325f, 4.0f, 5.35f, interna);

        // A divisória começa após o vão da porta de serviço, respeitando o vão de 0,8 m da planta.
        ParedeXInterior(2.225f, 4.35f, 6.6f, interna);

        // Sala e cozinha são ambientes distintos na planta; uma passagem ampla mantém o percurso da entrada.
        ParedeXInterior(4.725f, 0.15f, 1.0f, interna);
        ParedeXInterior(4.725f, 2.2f, 3.25f, interna);
        _m.Caixa(new Vector3(ParedeInterna, 0.08f, 1.2f), P(4.725f, PeDireito - 0.04f, 1.6f), interna);

        // Batentes marcados nos vãos internos para tornar legíveis as passagens.
        BatenteX(5.35f, 3.8f, 4.6f, batente);
        BatenteZ(3.325f, 4.0f, 5.35f, batente);
    }

    void ParedeXInterior(float x, float z0, float z1, Material material) =>
        _m.Caixa(new Vector3(ParedeInterna, PeDireito, z1 - z0), P(x, PeDireito / 2, (z0 + z1) / 2), material);

    void TrechoLaje(float x0, float x1, float z0, float z1, Material material) =>
        _m.Bloco(new Vector3(x0, PeDireito, z0), new Vector3(x1, PeDireito + 0.15f, z1), material);

    void ParedeXExterior(float x, float z0, float z1, Material material) =>
        _m.Caixa(new Vector3(ParedeExterna, PeDireito, z1 - z0), P(x, PeDireito / 2, (z0 + z1) / 2), material);

    void LintelX(float x, float z0, float z1, Material material) =>
        _m.Caixa(new Vector3(ParedeInterna, 0.08f, z1 - z0), P(x, PeDireito - 0.04f, (z0 + z1) / 2), material);

    void ParedeZ(float z, float x0, float x1, float espessura, float altura, Material material) =>
        _m.Caixa(new Vector3(x1 - x0, altura, espessura), P((x0 + x1) / 2, altura / 2, z), material);

    void ParedeZInterior(float z, float x0, float x1, Material material) =>
        _m.Caixa(new Vector3(x1 - x0, PeDireito, ParedeInterna), P((x0 + x1) / 2, PeDireito / 2, z), material);

    void LintelZ(float z, float x0, float x1, Material material) =>
        _m.Caixa(new Vector3(x1 - x0, 0.08f, ParedeInterna), P((x0 + x1) / 2, PeDireito - 0.04f, z), material);

    void BatenteX(float x, float z0, float z1, Material material)
    {
        foreach (var z in new[] { z0, z1 })
            _m.Caixa(new Vector3(0.12f, 2.04f, 0.045f), P(x, 1.02f, z), material, comColisao: false);
    }

    void BatenteZ(float z, float x0, float x1, Material material)
    {
        foreach (var x in new[] { x0, x1 })
            _m.Caixa(new Vector3(0.045f, 2.04f, 0.12f), P(x, 1.02f, z), material, comColisao: false);
    }

    void CriarEscadaELaje()
    {
        // Escada reta experimental no lado leste do serviço: 16 espelhos sobem 2,75 m em 3,04 m.
        // Os degraus são visuais; a rampa contínua de colisão permite a cápsula sem depender de step-up.
        const int Degraus = 16;
        const float x = -2.97f, largura = 0.80f, zInicio = 0.02f, pisoSuperior = 2.75f;
        const float comprimento = 2.90f, passada = comprimento / Degraus;
        var espelho = pisoSuperior / Degraus;
        var concreto = MontadorSala.Cor("#A9A79F", 0.82f);
        for (var i = 0; i < Degraus; i++)
        {
            var topo = espelho * (i + 1);
            var frente = zInicio + passada * i;
            // Degraus abertos: a lavadora pode ficar sob a parte alta da escada sem bloquear o caminho.
            _m.Caixa(new Vector3(largura, 0.07f, passada), new Vector3(x, topo - 0.035f, frente + passada / 2), concreto, comColisao: false);
            _m.Caixa(new Vector3(largura, espelho, 0.035f), new Vector3(x, topo - espelho / 2, frente + 0.018f), concreto, comColisao: false);
        }

        var angulo = Mathf.RadToDeg(Mathf.Atan2(pisoSuperior, comprimento));
        const float espessuraRampa = 0.10f;
        var hipotenusa = Mathf.Sqrt(comprimento * comprimento + pisoSuperior * pisoSuperior);
        var rampa = new StaticBody3D
        {
            Name = "RampaColisaoEscadaLaje",
            // A caixa acompanha a hipotenusa; a posição compensa a espessura para alinhar a face superior aos pisos.
            Position = new Vector3(x, pisoSuperior / 2 - espessuraRampa * Mathf.Cos(Mathf.DegToRad(angulo)) / 2,
                zInicio + comprimento / 2 + espessuraRampa * Mathf.Sin(Mathf.DegToRad(angulo)) / 2),
            RotationDegrees = new Vector3(-angulo, 0, 0),
        };
        rampa.AddChild(new CollisionShape3D
        {
            Shape = new BoxShape3D { Size = new Vector3(largura, espessuraRampa, hipotenusa) },
        });
        AddChild(rampa);

        // Parapeito baixo em todo o perímetro da cobertura.
        var pedra = MontadorSala.Cor("#8B8981", 0.9f);
        _m.Caixa(new Vector3(0.15f, 0.9f, Profundidade), new Vector3(-4.625f, 3.20f, 0), pedra);
        _m.Caixa(new Vector3(0.15f, 0.9f, Profundidade), new Vector3(4.625f, 3.20f, 0), pedra);
        _m.Caixa(new Vector3(Largura, 0.9f, 0.15f), new Vector3(0, 3.20f, -3.325f), pedra);
        _m.Caixa(new Vector3(Largura, 0.9f, 0.15f), new Vector3(0, 3.20f, 3.325f), pedra);
    }

    void CriarIluminacao()
    {
        var sol = _m.Ambiente(new Vector3(-48, 35, 0), energiaSol: 1.25f, sombraMaxima: 22);
        LuzDoDia.Ligar(this, sol);

        // Uma calha por ambiente, com luz local e sem sombra para manter custo baixo.
        foreach (var ponto in new[]
        {
            (2.2f, 0.15f, 1.7f), (6.8f, 0.15f, 1.7f), (4.65f, 0.15f, 5.0f),
            (3.1f, 0.15f, 5.4f), (1.1f, 0.15f, 5.0f), (7.3f, 0.15f, 5.0f),
        })
            _m.Calha(P(ponto.Item1, PeDireito, ponto.Item3), comprimento: 1.0f, energia: 0.7f, alcance: 3.8f);
    }

    void CriarQuartoProvisorio()
    {
        var madeira = MontadorSala.Cor("#775A43");
        var tecido = MontadorSala.Cor("#C8BBA9");
        // Volumes simples e com colisão para testar escala e circulação enquanto os modelos não entram.
        _m.Caixa(new Vector3(0.95f, 0.42f, 1.95f), P(7.8f, 0.22f, 5.55f), madeira);
        _m.Caixa(new Vector3(0.91f, 0.12f, 1.9f), P(7.8f, 0.49f, 5.55f), tecido, comColisao: false);
        _m.Caixa(new Vector3(1.45f, 0.72f, 0.55f), P(7.4f, 0.36f, 3.78f), madeira);
        _m.Caixa(new Vector3(1.38f, 0.035f, 0.48f), P(7.4f, 0.74f, 3.78f), MontadorSala.Cor("#B39B79"), comColisao: false);
        _m.Caixa(new Vector3(0.34f, 0.27f, 0.26f), P(7.4f, 0.9f, 3.78f), MontadorSala.Cor("#252A2B"), comColisao: false);
    }
}
