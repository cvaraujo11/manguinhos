using System.Collections.Generic;
using System.Linq;
using Godot;
using Manguinhos.Motor;

namespace Manguinhos.Jogo;

/// <summary>
/// Laboratório de informática do Colégio Imperial, no segundo andar do prédio antigo do campus Centro (docs/LORE.md).
/// Montado por código no padrão de <c>poc/SalaGuanabaraJr.cs</c>, com as 7 peças de assets/modelos/ia/laboratorio/:
/// três bancadas de três PCs, cadeiras azuis, quadro branco, estabilizadores e a samambaia do peitoril.
/// Pelas três janelas da parede esquerda, o casario do Centro do outro lado da rua.
/// Rode sozinho com <c>godot --path game res://cenas/Laboratorio.tscn</c>; a ligação com o Mapa é do M2a (Thread G).
/// Medidas em metros. O interior vai de x −3,2 a 3,2, z −4,2 a 4,2 e y 0 a 3,4; o quadro fica na parede da frente (z −4,2).
/// </summary>
public partial class Laboratorio : Node3D
{
    const float MeiaLargura = 3.2f, MeiaProfundidade = 4.2f, PeDireito = 3.4f;
    const float Rua = -4.6f;   // a rua fica 4,6 m abaixo do piso do laboratório
    const string Lab = "res://assets/modelos/ia/laboratorio/";
    const string Ia = "res://assets/modelos/ia/";
    const string Sede = Ia + "sede/";
    const string Moveis = Ia + "moveis/";
    const string Carioca = "res://assets/modelos/carioca/";
    const string Chamados = Lab + "chamados/";

    /// <summary>As janelas da parede esquerda: centro em z, meia largura, peitoril e verga.</summary>
    static readonly float[] Janelas = { -2.6f, 0f, 2.6f };
    const float MeiaJanela = 0.6f, Peitoril = 0.95f, Verga = 2.95f;

    /// <summary>Camada do que fica do lado de fora: só ela recebe o sol (veja <see cref="CriarLuz"/>).</summary>
    const uint CamadaFora = 2;

    /// <summary>Segundos que o resultado de mexer num equipamento fica na tela.</summary>
    const double SegundosResultado = 7;

    MontadorSala _m = null!;
    StandardMaterial3D _telaLigada = null!;
    Estacao _estacao = null!;
    /// <summary>Lugar de cada PC dos chamados na bancada: x do lugar, altura do tampo e z da bancada.</summary>
    Vector3 _lugarPc05, _lugarPc07;
    float _tampoProfessor;
    MeshInstance3D _telaPc05 = null!;
    StandardMaterial3D _ledAp = null!;
    SubViewport _projecao = null!;
    ColorRect _fundoProjecao = null!;
    Label _textoProjecao = null!;
    PanelContainer _quadroResultado = null!;
    Label _resultado = null!;
    double _resultadoAte;

    /// <summary>Peças que mudam de lugar com as ações físicas e recados que vêm e vão com os chamados (<see cref="AtualizarMarcas"/>).</summary>
    Node3D _hdReserva = null!, _kitNaCaixa = null!, _hdVelho = null!, _kitNaBancada = null!, _recadoPc05 = null!, _recadoPc07 = null!,
        _obrigadaRegina = null!, _obrigadoValdir = null!, _coisasRegina = null!;

    public override void _Ready()
    {
        Entradas.Registrar();
        _m = new MontadorSala(this);
        CriarLuz();
        CriarSala();
        CriarJanelas();
        CriarCasario();
        CriarTelas();
        CriarBancadas();
        CriarMesaProfessor();
        CriarParedes();
        CriarCantos();
        CriarEquipamentosDosChamados();
        CriarMarcas();
        // Na porta, olhando para as bancadas e as janelas.
        var jogador = _m.CriarJogador(new Vector3(2.5f, 0, 3.0f), 50);
        LigarInteracoes(jogador);
        Partida.Atual.Ouvir(this, mundo: AtualizarEquipamentos, rotina: _ => AtualizarMarcas());
        AtualizarEquipamentos(Partida.Atual.Mundo);
    }

    // ---------- Luz ----------

    void CriarLuz()
    {
        // Tarde no Centro: o sol vem por trás do prédio do colégio e bate de frente no casario. Ele só ilumina a camada
        // de fora: assim a sombra cobre a rua e as fachadas e não gasta o mapa de sombra com o interior, que é fechado.
        var sol = _m.Ambiente(new Vector3(-48, 78, 0), energiaSol: 1.7f, sombraMaxima: 40, neblinaFim: 450);
        sol.LightCullMask = CamadaFora;
        var claridades = new List<Light3D>();

        // Sem GI: seis calhas de fluorescente acesas e a claridade das janelas como luzes sem sombra.
        foreach (var x in new[] { -1.4f, 1.2f })
            foreach (var z in new[] { -2.6f, 0f, 2.6f })
                _m.Calha(new Vector3(x, PeDireito, z), energia: 0.75f, alcance: 4.2f);
        foreach (var z in Janelas)
        {
            var claridade = new OmniLight3D { Name = "Claridade", Position = new Vector3(-2.4f, 2.1f, z), OmniRange = 3.2f, LightEnergy = 0.45f, LightColor = Paleta.CeuMeioDia.Lerp(Colors.White, 0.5f) };
            AddChild(claridade);
            claridades.Add(claridade);
        }
        // O sol no casario, o céu e a claridade das janelas seguem a hora; as calhas ficam acesas.
        LuzDoDia.Ligar(this, sol, doDia: claridades);
    }

    // ---------- Cômodo ----------

    void CriarSala()
    {
        // Piso de granilite com juntas a cada 50 cm, forro claro e parede com barrado azul até 1,2 m (escola pública).
        _m.Bloco(new Vector3(-MeiaLargura - 0.3f, -0.1f, -MeiaProfundidade - 0.15f), new Vector3(MeiaLargura + 0.15f, 0, MeiaProfundidade + 0.15f), MontadorSala.Cor("#A9ADA3", 0.5f));
        var juntas = new MalhaColorida();
        var junta = new Color("#7F837B");
        for (var x = -MeiaLargura + 0.5f; x < MeiaLargura; x += 0.5f)
            juntas.Caixa(new Vector3(x, 0.001f, 0), new Vector3(0.008f, 0.002f, 2 * MeiaProfundidade), junta);
        for (var z = -MeiaProfundidade + 0.5f; z < MeiaProfundidade; z += 0.5f)
            juntas.Caixa(new Vector3(0, 0.001f, z), new Vector3(2 * MeiaLargura, 0.002f, 0.008f), junta);
        AddChild(juntas.Criar(0.6f));
        _m.Bloco(new Vector3(-MeiaLargura - 0.3f, PeDireito, -MeiaProfundidade - 0.15f), new Vector3(MeiaLargura + 0.15f, PeDireito + 0.08f, MeiaProfundidade + 0.15f), MontadorSala.Cor("#EEEDE6"), comColisao: false);

        var barrado = MontadorSala.Cor("#9DB8C7", 0.45f);
        var tinta = MontadorSala.Cor("#EFE8D6");
        void Parede(Vector3 a, Vector3 b)
        {
            if (a.Y < 1.2f)
                _m.Bloco(a, new Vector3(b.X, Mathf.Min(b.Y, 1.2f), b.Z), barrado);
            if (b.Y > 1.2f)
                _m.Bloco(new Vector3(a.X, Mathf.Max(a.Y, 1.2f), a.Z), b, tinta);
        }
        // Frente (quadro) e fundo, inteiras.
        Parede(new Vector3(-MeiaLargura - 0.3f, 0, -MeiaProfundidade - 0.15f), new Vector3(MeiaLargura + 0.15f, PeDireito, -MeiaProfundidade));
        Parede(new Vector3(-MeiaLargura - 0.3f, 0, MeiaProfundidade), new Vector3(MeiaLargura + 0.15f, PeDireito, MeiaProfundidade + 0.15f));
        // Direita, com o vão da porta para o corredor em z 2,55 a 3,45.
        Parede(new Vector3(MeiaLargura, 0, -MeiaProfundidade), new Vector3(MeiaLargura + 0.15f, PeDireito, 2.55f));
        Parede(new Vector3(MeiaLargura, 0, 3.45f), new Vector3(MeiaLargura + 0.15f, PeDireito, MeiaProfundidade));
        Parede(new Vector3(MeiaLargura, 2.1f, 2.55f), new Vector3(MeiaLargura + 0.15f, PeDireito, 3.45f));
        // Esquerda, de 30 cm (prédio antigo), com as três janelas.
        float x0 = -MeiaLargura - 0.3f, x1 = -MeiaLargura;
        var inicio = -MeiaProfundidade;
        foreach (var z in Janelas)
        {
            Parede(new Vector3(x0, 0, inicio), new Vector3(x1, PeDireito, z - MeiaJanela));
            Parede(new Vector3(x0, 0, z - MeiaJanela), new Vector3(x1, Peitoril, z + MeiaJanela));
            Parede(new Vector3(x0, Verga, z - MeiaJanela), new Vector3(x1, PeDireito, z + MeiaJanela));
            inicio = z + MeiaJanela;
        }
        Parede(new Vector3(x0, 0, inicio), new Vector3(x1, PeDireito, MeiaProfundidade));

        // Filete escuro entre o barrado e a tinta, e rodapé.
        var filete = MontadorSala.Cor("#4F6573");
        var rodape = MontadorSala.Cor("#3F4A50");
        foreach (var (y, alto, m) in new[] { (1.2f, 0.025f, filete), (0.05f, 0.1f, rodape) })
        {
            _m.Caixa(new Vector3(2 * MeiaLargura, alto, 0.01f), new Vector3(0, y, -MeiaProfundidade + 0.005f), m, comColisao: false);
            _m.Caixa(new Vector3(2 * MeiaLargura, alto, 0.01f), new Vector3(0, y, MeiaProfundidade - 0.005f), m, comColisao: false);
            _m.Caixa(new Vector3(0.01f, alto, 2 * MeiaProfundidade), new Vector3(MeiaLargura - 0.005f, y, 0), m, comColisao: false);
        }

        // Porta de madeira aberta para o corredor, com a placa do laboratório.
        var porta = _m.Caixa(new Vector3(0.04f, 2.08f, 0.86f), Vector3.Zero, MontadorSala.Cor("#7A5A3A"));
        porta.Position = new Vector3(MeiaLargura - 0.43f * Mathf.Sin(Mathf.DegToRad(75)), 1.04f, 2.57f + 0.43f * Mathf.Cos(Mathf.DegToRad(75)));
        porta.RotationDegrees = new Vector3(0, -75, 0);
        _m.Texto("LAB. 2\nInformática", new Vector3(MeiaLargura - 0.01f, 2.3f, 3.0f), -90, 22, "#FFFFFF", fundo: "#1E3A8A", largura: 0.3f);
        // O corredor: um pedaço de parede em frente à porta, para o vão não dar no céu.
        _m.Bloco(new Vector3(MeiaLargura + 1.6f, 0, 1.8f), new Vector3(MeiaLargura + 1.75f, PeDireito, 4.2f), tinta);
        _m.Bloco(new Vector3(MeiaLargura + 0.15f, -0.1f, 1.8f), new Vector3(MeiaLargura + 1.75f, 0, 4.2f), MontadorSala.Cor("#A9ADA3", 0.5f));
        _m.Bloco(new Vector3(MeiaLargura + 0.15f, PeDireito, 1.8f), new Vector3(MeiaLargura + 1.75f, PeDireito + 0.08f, 4.2f), MontadorSala.Cor("#EEEDE6"), comColisao: false);
    }

    void CriarJanelas()
    {
        // Janelas de madeira pintada de branco: duas folhas envidraçadas e bandeira fixa, na face de fora da parede grossa.
        // A folha da esquerda fica aberta para dentro.
        var madeira = MontadorSala.Cor("#F2EEE4", 0.6f);
        var vidro = new StandardMaterial3D { AlbedoColor = new Color(0.82f, 0.9f, 0.95f, 0.16f), Transparency = BaseMaterial3D.TransparencyEnum.Alpha, Roughness = 0.05f };
        var pedra = MontadorSala.Cor("#D8D2C4", 0.5f);
        const float xVidro = -MeiaLargura - 0.24f, bandeira = 2.45f;
        foreach (var z in Janelas)
        {
            _m.Caixa(new Vector3(0.38f, 0.04f, 2 * MeiaJanela + 0.08f), new Vector3(-MeiaLargura - 0.13f, Peitoril + 0.02f, z), pedra);
            // Marco, travessa da bandeira e o vidro dela.
            foreach (var dz in new[] { -MeiaJanela, MeiaJanela })
                _m.Caixa(new Vector3(0.08f, Verga - Peitoril, 0.07f), new Vector3(xVidro, (Peitoril + Verga) / 2, z + dz - Mathf.Sign(dz) * 0.035f), madeira, comColisao: false);
            foreach (var y in new[] { Peitoril + 0.06f, bandeira, Verga - 0.035f })
                _m.Caixa(new Vector3(0.08f, 0.07f, 2 * MeiaJanela), new Vector3(xVidro, y, z), madeira, comColisao: false);
            _m.Caixa(new Vector3(0.006f, Verga - bandeira - 0.07f, 2 * MeiaJanela - 0.07f), new Vector3(xVidro, (bandeira + Verga) / 2, z), vidro, comColisao: false);
            // Barreira invisível no vão, para o jogador não sair pela janela aberta.
            var trava = new StaticBody3D { Position = new Vector3(xVidro, (Peitoril + Verga) / 2, z) };
            trava.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = new Vector3(0.05f, Verga - Peitoril, 2 * MeiaJanela) } });
            AddChild(trava);

            // As duas folhas, de 0,6 m x 1,4 m, presas pelas dobradiças nos lados do marco.
            for (var lado = 0; lado < 2; lado++)
            {
                var folha = new Node3D
                {
                    Position = new Vector3(xVidro + 0.03f, Peitoril + 0.1f, lado == 0 ? z - MeiaJanela + 0.07f : z + MeiaJanela - 0.07f),
                    RotationDegrees = new Vector3(0, lado == 0 ? 70 : 180, 0),
                };
                AddChild(folha);
                const float largura = MeiaJanela - 0.07f, altura = bandeira - Peitoril - 0.14f;
                foreach (var zz in new[] { 0.025f, largura - 0.025f })
                    _m.Caixa(new Vector3(0.04f, altura, 0.05f), new Vector3(0, altura / 2, zz), madeira, comColisao: false, pai: folha);
                foreach (var yy in new[] { 0.025f, altura / 3, 2 * altura / 3, altura - 0.025f })
                    _m.Caixa(new Vector3(0.04f, 0.04f, largura), new Vector3(0, yy, largura / 2), madeira, comColisao: false, pai: folha);
                _m.Caixa(new Vector3(0.005f, altura - 0.04f, largura - 0.04f), new Vector3(0, altura / 2, largura / 2), vidro, comColisao: false, pai: folha);
            }
        }
    }

    // ---------- Lá fora ----------

    void CriarCasario()
    {
        // Tudo numa malha só, com a cor no vértice: rua, calçadas, a fachada do colégio, os sobrados e as torres do Centro.
        var fora = new MalhaColorida();
        var calcada = new Color("#CFC8BA");
        fora.Caixa(new Vector3(-4.95f, Rua + 0.075f, 0), new Vector3(2.5f, 0.15f, 140), calcada);
        fora.Caixa(new Vector3(-10f, Rua - 0.05f, 0), new Vector3(7.6f, 0.1f, 140), new Color("#6E6E6C"));
        fora.Caixa(new Vector3(-15.05f, Rua + 0.075f, 0), new Vector3(2.5f, 0.15f, 140), calcada);
        foreach (var x in new[] { -6.25f, -13.75f })
            fora.Caixa(new Vector3(x, Rua + 0.07f, 0), new Vector3(0.12f, 0.16f, 140), new Color("#E2DDD2"));
        for (var z = -60f; z < 60; z += 4)
            fora.Caixa(new Vector3(-10f, Rua + 0.002f, z), new Vector3(0.12f, 0.01f, 2), new Color("#E9C24A"));
        // Faixa de pedestres em frente ao portão do colégio.
        for (var x = -13.2f; x < -6.5f; x += 0.9f)
            fora.Caixa(new Vector3(x, Rua + 0.002f, 7f), new Vector3(0.45f, 0.01f, 3f), new Color("#ECEAE4"));

        // A fachada do próprio colégio, abaixo e em volta das janelas, com a cornija do primeiro andar.
        var creme = Paleta.CremeCastelo;
        fora.Caixa(new Vector3(-MeiaLargura - 0.4f, Rua / 2 - 0.05f, 0), new Vector3(0.2f, -Rua, 40), creme);
        fora.Caixa(new Vector3(-MeiaLargura - 0.55f, -0.35f, 0), new Vector3(0.3f, 0.25f, 40), new Color("#F2EEE4"));
        fora.Caixa(new Vector3(-MeiaLargura - 0.4f, Rua + 0.6f, 0), new Vector3(0.24f, 1.2f, 40), creme.Darkened(0.2f));

        var sorte = new System.Random(1808);
        var letreiros = new List<(Vector3 posicao, string texto, Color fundo)>();
        string[] lojas = { "PAPELARIA DO CENTRO", "BAR E LANCHONETE", "ALFAIATARIA", "ÓTICA SÃO JOSÉ", "CHAVEIRO", "LIVROS USADOS" };
        var proximaLoja = 0;
        const float xf = -16.3f;

        // Trecho sul (-48 a -9,6 m): sobrados genéricos do Centro.
        for (var z = -48f; z < -9.6f;)
        {
            var largura = Mathf.Min(5f + (float)sorte.NextDouble() * 2.2f, -9.6f - z);
            if (-9.6f - (z + largura) < 4.2f) largura = -9.6f - z;
            var letreiro = Sobrado(fora, sorte, xf, z + largura / 2, largura);
            if (letreiro is { } l && proximaLoja < lojas.Length && Mathf.Abs(z) < 20)
                letreiros.Add((l.posicao, lojas[proximaLoja++], l.cor));
            z += largura;
        }

        // Marco 1 (em frente à janela z = -2,6 e ao meio): Sobrado Imperial Azulejado (z de -9,6 a -2,0; centro -5,8, 7,6 m).
        letreiros.Add(SobradoAzulejado(fora, xf, zc: -5.8f, largura: 7.6f));

        // Marco 2 (em frente às janelas z = 0 e z = 2,6): Edifício Eclético da Rua Larga / Belle Époque (z de -2,0 a +7,6; centro +2,8, 9,6 m).
        letreiros.Add(FachadaEcleticaCentro(fora, xf, zc: 2.8f, largura: 9.6f));

        // Trecho norte (+7,6 a 48 m): sobrados genéricos do Centro.
        for (var z = 7.6f; z < 48f;)
        {
            var largura = 5f + (float)sorte.NextDouble() * 2.5f;
            var letreiro = Sobrado(fora, sorte, xf, z + largura / 2, largura);
            if (letreiro is { } l && proximaLoja < lojas.Length && Mathf.Abs(z) < 24)
                letreiros.Add((l.posicao, lojas[proximaLoja++], l.cor));
            z += largura;
        }
        Torres(fora, sorte);
        Postes(fora);

        var malha = fora.Criar();
        malha.Name = "Casario";
        malha.Layers = CamadaFora;
        AddChild(malha);

        foreach (var (posicao, texto, fundo) in letreiros)
            AddChild(new Label3D
            {
                Text = texto,
                FontSize = 72,
                PixelSize = 0.006f,
                Modulate = fundo.Luminance > 0.55f ? new Color("#2A2A2C") : Colors.White,
                OutlineSize = 0,
                Position = posicao,
                RotationDegrees = new Vector3(0, 90, 0),
                DoubleSided = false,
                Font = Paleta.AdwaitaSansNegrito,
                Layers = CamadaFora,
            });
    }

    /// <summary>
    /// Marco 1 do Centro (visível das janelas do laboratório): sobrado oitocentista de 3 pavimentos com fachada revestida
    /// em azulejos portugueses azuis e brancos (padrão de tapete em relevo), cunhais e cercaduras de cantaria de gnaisse,
    /// portas-janelas em arco abatido com bandeira de ferro e vitral colorido, sacada corrida no 1º andar e platibanda
    /// com frontão curvo e compoteiras de louça.
    /// </summary>
    static (Vector3 posicao, string texto, Color cor) SobradoAzulejado(MalhaColorida m, float xf, float zc, float largura)
    {
        var azulejoBase = new Color("#2E638C");
        var azulejoClaro = new Color("#6BA3C8");
        var azulejoBranco = new Color("#EEF3F7");
        var cantaria = new Color("#B9B2A3");
        var cantariaEscura = new Color("#8F887A");
        var branco = new Color("#F4F0E6");
        var madeira = new Color("#4F3322");
        var veneziana = new Color("#1F5E46");
        var ferro = new Color("#222528");
        const float terreo = 4.2f, andar = 3.7f;
        const float alto = terreo + 2 * andar;
        var meio = largura / 2f - 0.03f;

        // Corpo principal e embasamento de cantaria no térreo.
        m.Caixa(new Vector3(xf - 5f, Rua + alto / 2f, zc), new Vector3(10f, alto, 2 * meio), azulejoBase);
        m.Caixa(new Vector3(xf + 0.04f, Rua + terreo / 2f, zc), new Vector3(0.10f, terreo, 2 * meio), cantaria);
        m.Caixa(new Vector3(xf + 0.08f, Rua + 0.45f, zc), new Vector3(0.14f, 0.9f, 2 * meio), cantariaEscura);

        // Cunhais de cantaria nas extremidades e frisos horizontais nos entrepisos.
        foreach (var sz in new[] { -1f, 1f })
            m.Caixa(new Vector3(xf + 0.08f, Rua + alto / 2f, zc + sz * (meio - 0.22f)), new Vector3(0.18f, alto, 0.44f), cantaria);
        foreach (var y in new[] { Rua + terreo, Rua + terreo + andar, Rua + alto })
            m.Caixa(new Vector3(xf + 0.14f, y, zc), new Vector3(0.32f, 0.24f, 2 * meio + 0.08f), branco);

        // Padrão de azulejaria nos dois andares superiores: faixas e losangos claros sobre o pano azul.
        for (var a = 1; a <= 2; a++)
        {
            var piso = Rua + terreo + (a - 1) * andar;
            m.Caixa(new Vector3(xf + 0.03f, piso + 0.32f, zc), new Vector3(0.06f, 0.28f, 2 * meio - 0.8f), azulejoBranco);
            m.Caixa(new Vector3(xf + 0.03f, piso + andar - 0.28f, zc), new Vector3(0.06f, 0.22f, 2 * meio - 0.8f), azulejoClaro);
            for (var z = zc - meio + 0.65f; z <= zc + meio - 0.65f; z += 0.62f)
            {
                m.Caixa(new Vector3(xf + 0.04f, piso + 0.32f, z), new Vector3(0.08f, 0.16f, 0.16f), azulejoBase);
                m.Caixa(new Vector3(xf + 0.035f, piso + 1.85f, z), new Vector3(0.06f, 0.22f, 0.22f), azulejoClaro);
            }
        }

        // Térreo: três portas altas em arco com Ombreiras de pedra (Antiquário / Livraria São Joaquim).
        for (var i = 0; i < 3; i++)
        {
            var z = zc + (i - 1) * 2.2f;
            m.Caixa(new Vector3(xf + 0.08f, Rua + 1.75f, z), new Vector3(0.14f, 3.3f, 1.55f), cantariaEscura);
            m.Caixa(new Vector3(xf + 0.11f, Rua + 1.65f, z), new Vector3(0.12f, 3.0f, 1.25f), madeira);
            m.Caixa(new Vector3(xf + 0.13f, Rua + 2.95f, z), new Vector3(0.12f, 0.45f, 1.2f), azulejoClaro);
        }
        var placaCor = new Color("#1B365D");
        m.Caixa(new Vector3(xf + 0.14f, Rua + 3.72f, zc), new Vector3(0.12f, 0.56f, 2 * meio * 0.82f), placaCor);

        // Sacada corrida de pedra e ferro batido no 1º andar + sacadas individuais no 2º andar.
        var piso1 = Rua + terreo;
        m.Caixa(new Vector3(xf + 0.32f, piso1 + 0.38f, zc), new Vector3(0.64f, 0.14f, 2 * meio - 0.4f), branco);
        m.Caixa(new Vector3(xf + 0.58f, piso1 + 1.28f, zc), new Vector3(0.05f, 0.05f, 2 * meio - 0.45f), ferro);
        for (var z = zc - meio + 0.35f; z <= zc + meio - 0.35f; z += 0.28f)
            m.Caixa(new Vector3(xf + 0.58f, piso1 + 0.85f, z), new Vector3(0.025f, 0.82f, 0.025f), ferro);

        for (var a = 1; a <= 2; a++)
        {
            var piso = Rua + terreo + (a - 1) * andar;
            for (var j = 0; j < 3; j++)
            {
                var z = zc + (j - 1) * 2.2f;
                // Moldura branca com verga arqueada e bandeira em vitral colorido (âmbar e rubi).
                m.Caixa(new Vector3(xf + 0.06f, piso + 1.72f, z), new Vector3(0.10f, 2.75f, 1.32f), branco);
                m.Caixa(new Vector3(xf + 0.09f, piso + 3.12f, z), new Vector3(0.14f, 0.22f, 1.42f), branco);
                m.Caixa(new Vector3(xf + 0.09f, piso + 1.52f, z), new Vector3(0.10f, 2.2f, 1.05f), veneziana);
                m.Caixa(new Vector3(xf + 0.11f, piso + 2.82f, z), new Vector3(0.10f, 0.36f, 1.02f), j == 1 ? new Color("#D99B26") : new Color("#B83B32"));
                if (a == 2)
                {
                    m.Caixa(new Vector3(xf + 0.26f, piso + 0.42f, z), new Vector3(0.52f, 0.12f, 1.48f), branco);
                    m.Caixa(new Vector3(xf + 0.48f, piso + 1.25f, z), new Vector3(0.04f, 0.04f, 1.42f), ferro);
                    for (var b = -2; b <= 2; b++)
                        m.Caixa(new Vector3(xf + 0.48f, piso + 0.85f, z + b * 0.28f), new Vector3(0.025f, 0.78f, 0.025f), ferro);
                }
            }
        }

        // Platibanda azulejada com frontão central escalonado e quatro pináculos/compoteiras brancas.
        m.Caixa(new Vector3(xf - 0.1f, Rua + alto + 0.65f, zc), new Vector3(0.32f, 1.1f, 2 * meio), azulejoBase);
        m.Caixa(new Vector3(xf + 0.08f, Rua + alto + 0.65f, zc), new Vector3(0.08f, 0.75f, 2 * meio - 0.9f), azulejoClaro);
        m.Caixa(new Vector3(xf - 0.06f, Rua + alto + 1.25f, zc), new Vector3(0.42f, 0.16f, 2 * meio + 0.1f), branco);
        m.Caixa(new Vector3(xf - 0.08f, Rua + alto + 1.75f, zc), new Vector3(0.34f, 0.95f, 2.8f), branco);
        m.Caixa(new Vector3(xf + 0.06f, Rua + alto + 1.75f, zc), new Vector3(0.12f, 0.55f, 1.8f), azulejoBase);
        foreach (var dz in new[] { -meio + 0.25f, -1.5f, 1.5f, meio - 0.25f })
            m.Caixa(new Vector3(xf + 0.02f, Rua + alto + 1.62f, zc + dz), new Vector3(0.28f, 0.62f, 0.28f), branco);

        return (new Vector3(xf + 0.22f, Rua + 3.72f, zc), "LIVRARIA SÃO JOAQUIM", placaCor);
    }

    /// <summary>
    /// Marco 2 do Centro (inspirado nos edifícios ecléticos da Av. Marechal Floriano / Centro Cultural Light e cúpulas da
    /// Rua Larga): fachada monumental em tijolo aparente terracota e cantaria ocre-creme, 3 pavimentos nobres, pilastras
    /// de ordem colossal, marquise de ferro e vidro sobre o térreo, arco central de dupla altura com vitral, frontão com
    /// relógio circular e torreão coroado por cúpula de cobre oxidado verde.
    /// </summary>
    static (Vector3 posicao, string texto, Color cor) FachadaEcleticaCentro(MalhaColorida m, float xf, float zc, float largura)
    {
        var terracota = new Color("#B85D43");
        var creme = new Color("#E8DEC8");
        var cremeEscuro = new Color("#C8BCA4");
        var pedra = new Color("#A69F91");
        var ferro = new Color("#23272A");
        var vidro = new Color("#263847");
        var vidroClaro = new Color("#5E87A3");
        var cobre = Paleta.CobreOxidado;
        var dourado = new Color("#D4A843");
        const float terreo = 4.5f, andar = 3.9f;
        const float alto = terreo + 2 * andar; // 12,3 m até a cornija principal
        var meio = largura / 2f - 0.03f;

        // Volume principal em alvenaria terracota e embasamento rústico de pedra no térreo.
        m.Caixa(new Vector3(xf - 5.5f, Rua + alto / 2f, zc), new Vector3(11f, alto, 2 * meio), terracota);
        m.Caixa(new Vector3(xf + 0.08f, Rua + terreo / 2f, zc), new Vector3(0.22f, terreo, 2 * meio), pedra);

        // Quatro pilastras colossais creme dividindo a fachada em 3 panos (central mais largo e dois laterais).
        float[] zPilastras = { -meio + 0.35f, -1.75f, 1.75f, meio - 0.35f };
        foreach (var dz in zPilastras)
        {
            m.Caixa(new Vector3(xf + 0.16f, Rua + terreo + andar, zc + dz), new Vector3(0.34f, 2 * andar, 0.58f), creme);
            m.Caixa(new Vector3(xf + 0.24f, Rua + alto - 0.25f, zc + dz), new Vector3(0.46f, 0.42f, 0.72f), cremeEscuro);
        }

        // Térreo: portal central em arco pleno e vitrines laterais sob marquise de ferro fundido e vidro.
        m.Caixa(new Vector3(xf + 0.14f, Rua + 2.0f, zc), new Vector3(0.18f, 3.8f, 2.4f), creme);
        m.Caixa(new Vector3(xf + 0.18f, Rua + 1.85f, zc), new Vector3(0.16f, 3.4f, 1.85f), ferro);
        foreach (var sz in new[] { -1f, 1f })
        {
            var zv = zc + sz * 3.15f;
            m.Caixa(new Vector3(xf + 0.14f, Rua + 1.85f, zv), new Vector3(0.16f, 3.2f, 2.1f), ferro);
            m.Caixa(new Vector3(xf + 0.16f, Rua + 1.95f, zv), new Vector3(0.14f, 2.6f, 1.8f), vidro);
        }
        // Marquise metálica avançando sobre a calçada, com mãos-francesas.
        m.Caixa(new Vector3(xf + 0.85f, Rua + 3.95f, zc), new Vector3(1.5f, 0.16f, 2 * meio - 0.4f), ferro);
        m.Caixa(new Vector3(xf + 0.85f, Rua + 4.04f, zc), new Vector3(1.36f, 0.06f, 2 * meio - 0.6f), vidroClaro);
        var placaCor = new Color("#23272A");
        m.Caixa(new Vector3(xf + 0.22f, Rua + 4.32f, zc), new Vector3(0.14f, 0.52f, 5.6f), placaCor);

        // Pano central (2º e 3º pavimentos): grande vão em arco com vitral e sacada nobre de balaustrada de pedra.
        var piso1 = Rua + terreo;
        m.Caixa(new Vector3(xf + 0.42f, piso1 + 0.35f, zc), new Vector3(0.8f, 0.22f, 3.1f), creme);
        m.Caixa(new Vector3(xf + 0.76f, piso1 + 0.85f, zc), new Vector3(0.16f, 0.82f, 3.0f), cremeEscuro);
        m.Caixa(new Vector3(xf + 0.12f, piso1 + andar, zc), new Vector3(0.22f, 2 * andar - 0.6f, 2.6f), creme);
        m.Caixa(new Vector3(xf + 0.16f, piso1 + andar - 0.1f, zc), new Vector3(0.18f, 2 * andar - 1.1f, 2.1f), vidro);
        // Rosácea/bandeira do arco central e montantes metálicos.
        m.Caixa(new Vector3(xf + 0.20f, piso1 + andar, zc), new Vector3(0.14f, 0.14f, 2.1f), ferro);
        for (var dz = -0.7f; dz <= 0.7f; dz += 0.7f)
            m.Caixa(new Vector3(xf + 0.20f, piso1 + andar - 0.1f, zc + dz), new Vector3(0.14f, 2 * andar - 1.1f, 0.08f), ferro);
        m.Caixa(new Vector3(xf + 0.21f, piso1 + 2 * andar - 1.25f, zc), new Vector3(0.14f, 0.65f, 1.3f), dourado);

        // Panos laterais: janelas geminadas (bíforas ecléticas) com frontão triangular no 2º pavimento e verga reta no 3º.
        foreach (var sz in new[] { -1f, 1f })
        {
            var zl = zc + sz * 3.15f;
            for (var a = 1; a <= 2; a++)
            {
                var y0 = Rua + terreo + (a - 1) * andar;
                m.Caixa(new Vector3(xf + 0.12f, y0 + 1.8f, zl), new Vector3(0.20f, 2.8f, 2.15f), creme);
                foreach (var dj in new[] { -0.48f, 0.48f })
                    m.Caixa(new Vector3(xf + 0.16f, y0 + 1.75f, zl + dj), new Vector3(0.16f, 2.35f, 0.72f), vidro);
                m.Caixa(new Vector3(xf + 0.26f, y0 + 0.35f, zl), new Vector3(0.48f, 0.16f, 2.25f), cremeEscuro);
                if (a == 1)
                    m.Caixa(new Vector3(xf + 0.22f, y0 + 3.32f, zl), new Vector3(0.36f, 0.38f, 1.65f), creme);
            }
        }

        // Cornija monumental em balanço, balaustrada do coroamento e frontão central com o relógio histórico.
        m.Caixa(new Vector3(xf + 0.35f, Rua + alto + 0.22f, zc), new Vector3(0.85f, 0.44f, 2 * meio + 0.2f), creme);
        m.Caixa(new Vector3(xf - 0.05f, Rua + alto + 0.95f, zc), new Vector3(0.38f, 1.05f, 2 * meio), cremeEscuro);
        m.Caixa(new Vector3(xf + 0.12f, Rua + alto + 1.65f, zc), new Vector3(0.52f, 2.2f, 3.5f), creme);
        m.Caixa(new Vector3(xf + 0.18f, Rua + alto + 2.95f, zc), new Vector3(0.58f, 0.55f, 2.4f), creme);
        // Mostrador circular (octogonal) do relógio no frontão central, com aro dourado e ponteiros.
        var g45 = new Basis(Vector3.Right, Mathf.DegToRad(45));
        foreach (var g in new[] { Basis.Identity, g45 })
        {
            m.Caixa(new Vector3(xf + 0.38f, Rua + alto + 1.75f, zc), new Vector3(0.14f, 1.25f, 1.25f), dourado, g);
            m.Caixa(new Vector3(xf + 0.42f, Rua + alto + 1.75f, zc), new Vector3(0.14f, 1.02f, 1.02f), new Color("#F7F4EB"), g);
        }
        m.Caixa(new Vector3(xf + 0.48f, Rua + alto + 1.92f, zc), new Vector3(0.08f, 0.42f, 0.07f), ferro);
        m.Caixa(new Vector3(xf + 0.48f, Rua + alto + 1.75f, zc + 0.16f), new Vector3(0.08f, 0.07f, 0.34f), ferro);

        // Cúpula eclética de cobre oxidado verde (estilo Bethencourt da Silva / Rua Larga) coroada por lanternim.
        var baseCupula = new Vector3(xf - 1.4f, Rua + alto + 1.5f, zc);
        var gYaw45 = new Basis(Vector3.Up, Mathf.DegToRad(45));
        foreach (var g in new[] { Basis.Identity, gYaw45 })
        {
            m.Caixa(baseCupula + new Vector3(0, 1.1f, 0), new Vector3(3.4f, 2.2f, 3.4f), creme, g);
            m.Caixa(baseCupula + new Vector3(0, 2.6f, 0), new Vector3(3.2f, 1.1f, 3.2f), cobre, g);
            m.Caixa(baseCupula + new Vector3(0, 3.5f, 0), new Vector3(2.6f, 0.95f, 2.6f), cobre.Lightened(0.08f), g);
            m.Caixa(baseCupula + new Vector3(0, 4.25f, 0), new Vector3(1.7f, 0.7f, 1.7f), cobre, g);
        }
        m.Caixa(baseCupula + new Vector3(0, 5.0f, 0), new Vector3(0.85f, 0.95f, 0.85f), creme);
        m.Caixa(baseCupula + new Vector3(0, 5.85f, 0), new Vector3(0.22f, 1.1f, 0.22f), cobre.Darkened(0.2f));

        return (new Vector3(xf + 0.32f, Rua + 4.32f, zc), "GALERIA MARECHAL", placaCor);
    }

    /// <summary>
    /// Sobrado do século XIX com a fachada em x = <paramref name="xf"/>, virada para +x: loja no térreo, dois ou três andares
    /// com portas-janelas, sacadas de ferro e cornijas brancas, platibanda e às vezes frontão. Devolve onde vai o letreiro.
    /// </summary>
    static (Vector3 posicao, Color cor)? Sobrado(MalhaColorida m, System.Random sorte, float xf, float zc, float largura)
    {
        string[] fachadas = { "#E8C35A", "#7FB3C8", "#D98C8C", "#9BC49A", "#E8D9B8", "#F0E0A8", "#E09A6A", "#B9A3C9" };
        string[] venezianas = { "#2F7D5B", "#2F7D5B", "#3E6F8F", "#6B3F2A" };
        string[] placas = { "#1E3A8A", "#C8262B", "#F2C230", "#2F7D5B", "#FFFFFF" };
        var cor = new Color(fachadas[sorte.Next(fachadas.Length)]);
        var branco = new Color("#F2EEE4");
        var escuro = new Color("#2A2522");
        var andares = sorte.Next(2, 4);
        const float terreo = 4.2f, andar = 3.6f;
        var alto = terreo + (andares - 1) * andar;
        var meio = largura / 2 - 0.03f;

        m.Caixa(new Vector3(xf - 5, Rua + alto / 2, zc), new Vector3(10, alto, 2 * meio), cor);
        m.Caixa(new Vector3(xf + 0.03f, Rua + 0.4f, zc), new Vector3(0.06f, 0.8f, 2 * meio), cor.Darkened(0.25f));
        // Cornija do topo, platibanda e, às vezes, o frontão no meio.
        m.Caixa(new Vector3(xf + 0.1f, Rua + alto, zc), new Vector3(0.4f, 0.24f, 2 * meio + 0.1f), branco);
        m.Caixa(new Vector3(xf - 0.15f, Rua + alto + 0.6f, zc), new Vector3(0.3f, 1.0f, 2 * meio), cor.Lightened(0.08f));
        m.Caixa(new Vector3(xf - 0.1f, Rua + alto + 1.12f, zc), new Vector3(0.4f, 0.1f, 2 * meio + 0.04f), branco);
        if (sorte.NextDouble() < 0.5)
            m.Caixa(new Vector3(xf - 0.15f, Rua + alto + 1.45f, zc), new Vector3(0.3f, 0.6f, largura * 0.35f), cor.Lightened(0.08f));

        // Térreo: duas ou três portas de loja, abertas, de enrolar ou de madeira.
        var portas = largura > 6.2f ? 3 : 2;
        for (var i = 0; i < portas; i++)
        {
            var z = zc - meio + (i + 0.5f) * 2 * meio / portas;
            m.Caixa(new Vector3(xf + 0.02f, Rua + 1.65f, z), new Vector3(0.04f, 3.3f, 1.75f), branco);
            var tipo = sorte.Next(3);
            m.Caixa(new Vector3(xf + 0.05f, Rua + 1.55f, z), new Vector3(0.04f, 3.1f, 1.45f), tipo == 1 ? new Color("#9A9A96") : escuro);
            if (tipo == 2)
                m.Caixa(new Vector3(xf + 0.06f, Rua + 2.6f, z), new Vector3(0.04f, 1.0f, 1.45f), new Color("#9A9A96"));
        }
        (Vector3, Color)? letreiro = null;
        if (sorte.NextDouble() < 0.7)
        {
            var placa = new Color(placas[sorte.Next(placas.Length)]);
            m.Caixa(new Vector3(xf + 0.08f, Rua + 3.65f, zc), new Vector3(0.08f, 0.6f, 2 * meio * 0.85f), placa);
            letreiro = (new Vector3(xf + 0.13f, Rua + 3.65f, zc), placa);
        }

        // Andares de cima: cornija na linha do piso, portas-janelas com venezianas e sacadas de ferro.
        var janelas = Mathf.Max(2, (int)(largura / 1.7f));
        var veneziana = new Color(venezianas[sorte.Next(venezianas.Length)]);
        for (var a = 1; a < andares; a++)
        {
            var piso = Rua + terreo + (a - 1) * andar;
            m.Caixa(new Vector3(xf + 0.08f, piso, zc), new Vector3(0.16f, 0.18f, 2 * meio), branco);
            for (var j = 0; j < janelas; j++)
            {
                var z = zc - meio + (j + 0.5f) * 2 * meio / janelas;
                m.Caixa(new Vector3(xf + 0.02f, piso + 1.65f, z), new Vector3(0.04f, 2.6f, 1.25f), branco);
                var aberta = sorte.NextDouble() < 0.35;
                m.Caixa(new Vector3(xf + 0.04f, piso + 1.6f, z), new Vector3(0.04f, 2.3f, 1.0f), aberta ? escuro : veneziana);
                if (aberta)
                    foreach (var dz in new[] { -0.62f, 0.62f })
                        m.Caixa(new Vector3(xf + 0.06f, piso + 1.6f, z + dz), new Vector3(0.04f, 2.3f, 0.48f), veneziana);
                // Sacada: laje, corrimão e balaústres finos.
                m.Caixa(new Vector3(xf + 0.25f, piso + 0.45f, z), new Vector3(0.5f, 0.1f, 1.45f), branco);
                var ferro = new Color("#26282A");
                m.Caixa(new Vector3(xf + 0.47f, piso + 1.4f, z), new Vector3(0.04f, 0.04f, 1.4f), ferro);
                m.Caixa(new Vector3(xf + 0.47f, piso + 0.6f, z), new Vector3(0.03f, 0.03f, 1.4f), ferro);
                for (var b = 0; b < 7; b++)
                    m.Caixa(new Vector3(xf + 0.47f, piso + 1.0f, z - 0.68f + b * 1.36f / 6), new Vector3(0.02f, 0.82f, 0.02f), ferro);
                if (sorte.NextDouble() < 0.15)
                    m.Caixa(new Vector3(xf + 0.2f, piso + 3.15f, z + 0.3f), new Vector3(0.4f, 0.4f, 0.6f), new Color("#E6E4DE"));   // ar de janela
            }
        }
        return letreiro;
    }

    /// <summary>Prédios altos do Centro atrás do casario, com as faixas de janela de cada andar.</summary>
    static void Torres(MalhaColorida m, System.Random sorte)
    {
        string[] cores = { "#B8BCC0", "#8FA3B0", "#D2CEC4", "#A9B4BC", "#C7B9A6" };
        for (var z = -70f; z < 70;)
        {
            var largura = 14f + (float)sorte.NextDouble() * 12;
            var alto = 28f + (float)sorte.NextDouble() * 45;
            var x = -55f - (float)sorte.NextDouble() * 35;
            var cor = new Color(cores[sorte.Next(cores.Length)]);
            m.Caixa(new Vector3(x - 10, Rua + alto / 2, z + largura / 2), new Vector3(20, alto, largura), cor);
            var vidro = cor.Darkened(0.45f).Lerp(new Color("#3E5A70"), 0.4f);
            for (var y = 4f; y < alto - 2; y += 3.3f)
                m.Caixa(new Vector3(x + 0.03f, Rua + y, z + largura / 2), new Vector3(0.06f, 1.5f, largura * 0.92f), vidro);
            z += largura + 3 + (float)sorte.NextDouble() * 6;
        }
    }

    /// <summary>Postes de concreto na calçada de lá, com a fiação correndo junto à rua.</summary>
    static void Postes(MalhaColorida m)
    {
        var concreto = Paleta.CinzaConcreto;
        var fio = Paleta.FioPreto;
        foreach (var z in new[] { -22f, -6f, 10f, 26f })
        {
            m.Caixa(new Vector3(-14.4f, Rua + 4.5f, z), new Vector3(0.24f, 9f, 0.24f), concreto);
            m.Caixa(new Vector3(-13.4f, Rua + 8.2f, z), new Vector3(2f, 0.08f, 0.08f), concreto);
            m.Caixa(new Vector3(-12.45f, Rua + 8.1f, z), new Vector3(0.45f, 0.14f, 0.22f), new Color("#D7D3C8"));
            m.Caixa(new Vector3(-14.4f, Rua + 7.4f, z + 0.2f), new Vector3(0.5f, 0.7f, 0.3f), new Color("#5D6B66"));   // transformador
        }
        foreach (var (x, y) in new[] { (-14.4f, 8.8f), (-14.25f, 8.5f), (-14.55f, 7.9f) })
            m.Caixa(new Vector3(x, Rua + y, 2), new Vector3(0.025f, 0.025f, 56), fio);
    }

    // ---------- Móveis ----------

    void CriarTelas()
    {
        // Tela de login do MouriscoOS, desenhada uma vez e usada por todos os monitores ligados.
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
        var cartao = new Panel { Position = new Vector2(85, 80), Size = new Vector2(150, 90) };
        cartao.AddThemeStyleboxOverride("panel", TemaMourisco.Caixa(new Color(1, 1, 1, 0.85f), 10));
        viewport.AddChild(cartao);
        var texto = new Label
        {
            Text = "MouriscoOS\n\naluno\n••••••",
            Position = new Vector2(85, 88),
            Size = new Vector2(150, 80),
            HorizontalAlignment = HorizontalAlignment.Center,
        };
        texto.AddThemeFontOverride("font", Paleta.AdwaitaSans);
        texto.AddThemeFontSizeOverride("font_size", 12);
        texto.AddThemeColorOverride("font_color", new Color("#2A2A2C"));
        viewport.AddChild(texto);
        _telaLigada = new StandardMaterial3D { AlbedoTexture = viewport.GetTexture(), ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded };
    }

    /// <summary>Monitor de 17" com a tela por cima da área visível do modelo (monitor_lcd_17_tela.json).</summary>
    MeshInstance3D Monitor(Vector3 posicao, float rotY, bool ligado)
    {
        var modelo = _m.Colocar(Lab + "monitor_lcd_17.glb", posicao, rotY, comColisao: false);
        var centro = modelo.Transform * new Vector3(0, 0.23046f, 0.0378f);
        var tela = new MeshInstance3D
        {
            Mesh = new QuadMesh { Size = new Vector2(0.345f, 0.259f) },
            MaterialOverride = ligado ? _telaLigada : TelaDesligada,
            Transform = new Transform3D(modelo.Transform.Basis, centro),
        };
        AddChild(tela);
        return tela;
    }

    static readonly StandardMaterial3D TelaDesligada = MontadorSala.Cor("#101213", 0.2f);

    void CriarBancadas()
    {
        // Três fileiras viradas para o quadro; cada bancada tem três lugares de 80 cm. Os alunos sentam do lado +z.
        var fileiras = new[] { -1.4f, 0.65f, 2.7f };
        var lugar = 0;
        for (var f = 0; f < fileiras.Length; f++)
        {
            var zb = fileiras[f];
            var bancada = _m.Colocar(Lab + "bancada_laboratorio.glb", new Vector3(-0.5f, 0, zb), 0);
            var tampo = MontadorSala.Topo(bancada);
            _m.Plaqueta(new Vector3(-1.55f, tampo - 0.05f, zb + 0.352f), 0, $"PATRIMÔNIO CI\n0{2210 + f}");
            for (var s = 0; s < 3; s++, lugar++)
            {
                var x = -1.3f + s * 0.8f;
                // O lugar 4 é o PC 05 (o do disco) e o 6 é o PC 07 (o do cabo), dos chamados do laboratório.
                var tela = Monitor(new Vector3(x + 0.08f, tampo, zb - 0.12f), (lugar * 7 % 9) - 4, ligado: lugar != 4);
                if (lugar == 4) (_telaPc05, _lugarPc05) = (tela, new Vector3(x, tampo, zb));
                if (lugar == 6) _lugarPc07 = new Vector3(x, tampo, zb);
                _m.Colocar(Lab + "gabinete_preto_antigo.glb", new Vector3(x - 0.24f, tampo, zb - 0.06f), 0, comColisao: false).AddToGroup(SonsEquipamentos.Gabinetes);
                _m.Colocar(Moveis + "teclado.glb", new Vector3(x + 0.08f, tampo, zb + 0.16f), (lugar * 5 % 7) - 3, comColisao: false);
                _m.Colocar(Moveis + "mouse.glb", new Vector3(x + 0.34f, tampo, zb + 0.18f), 0, comColisao: false);
                _m.Colocar(Lab + "estabilizador.glb", new Vector3(x - 0.05f, 0, zb - 0.2f), 0, comColisao: false);
                // Cadeiras do jeito que a turma deixou: quase todas encostadas, uma afastada e virada.
                var afastada = lugar == 5;
                _m.Colocar(Lab + "cadeira_polipropileno_azul.glb",
                    new Vector3(x + 0.05f + (lugar % 3 - 1) * 0.04f, 0, zb + (afastada ? 0.95f : 0.62f)), 180 + (afastada ? 35 : (lugar * 11 % 15) - 7));
                if (lugar % 4 == 1)
                    _m.Papel(new Vector3(x + 0.32f, tampo + 0.002f, zb + 0.02f), 80 + lugar * 13);
            }
        }
        // Mochilas no chão, perto de quem chegou cedo.
        _m.Colocar(Ia + "mochila.glb", new Vector3(-1.85f, 0, 1.3f), 120, comColisao: false);
        _m.Colocar(Ia + "mochila.glb", new Vector3(0.85f, 0, -0.75f), 250, comColisao: false);
    }

    void CriarMesaProfessor()
    {
        // Mesa do professor de frente para a turma, com o PC do laboratório e o estabilizador no chão.
        var mesa = _m.Colocar(Sede + "mesa_escritorio.glb", new Vector3(1.6f, 0, -3.0f), 180);
        var tampo = _tampoProfessor = MontadorSala.Topo(mesa);
        Monitor(new Vector3(1.75f, tampo, -2.85f), 190, ligado: true);
        _m.Colocar(Lab + "gabinete_preto_antigo.glb", new Vector3(1.15f, tampo, -2.9f), 180, comColisao: false).AddToGroup(SonsEquipamentos.Gabinetes);
        _m.Colocar(Moveis + "teclado.glb", new Vector3(1.75f, tampo, -3.15f), 180, comColisao: false);
        _m.Colocar(Moveis + "mouse.glb", new Vector3(2.05f, tampo, -3.15f), 180, comColisao: false);
        _m.Colocar(Lab + "estabilizador.glb", new Vector3(1.2f, 0, -2.85f), 180, comColisao: false);
        _m.Colocar(Lab + "samambaia_vaso.glb", new Vector3(2.15f, tampo, -2.85f), 30, 0.7f, comColisao: false);
        _m.Papel(new Vector3(1.4f, tampo + 0.002f, -3.1f), 175);
        _m.Papel(new Vector3(1.42f, tampo + 0.004f, -3.08f), 190);
        _m.Colocar(Sede + "cadeira_giratoria.glb", new Vector3(1.7f, 0, -3.6f), 10);
        _m.Plaqueta(new Vector3(1.2f, tampo - 0.06f, -2.62f), 0, "PATRIMÔNIO CI\n02201");
    }

    void CriarParedes()
    {
        // Dois quadros brancos lado a lado: o da esquerda com o diagrama da rede do laboratório desenhado pelo técnico
        // (na textura), o da direita quase apagado, com o recado da professora por cima.
        var parede = -MeiaProfundidade + 0.01f;
        _m.Colocar(Lab + "quadro_branco.glb", new Vector3(-1.15f, 1.55f, parede + 0.03f), 0, comColisao: false, naBase: false);
        _m.Colocar(Lab + "quadro_branco_apagado.glb", new Vector3(0.15f, 1.55f, parede + 0.03f), 0, comColisao: false, naBase: false);
        _m.Texto("Prova prática sexta\n\nNÃO salvar nada na\nárea de trabalho!\n(a máquina é formatada)", new Vector3(0.15f, 1.6f, parede + 0.065f), 0, 28, "#B3261E", largura: 1.0f);

        _m.Texto("LABORATÓRIO DE INFORMÁTICA\nColégio Imperial · Campus Centro", new Vector3(1.75f, 2.65f, parede), 0, 26, "#FFFFFF", fundo: "#1E3A8A", largura: 1.1f);
        _m.Texto("É proibido comer e beber\nno laboratório.", new Vector3(-2.55f, 1.65f, parede), 0, 18, "#2A2A2C", fundo: "#FFF7C2", largura: 0.42f);
        // O relógio fica no canto: o meio da parede, acima dos quadros, é da tela de projeção.
        _m.Colocar(Carioca + "relogio_parede.glb", new Vector3(-2.4f, 2.75f, parede + 0.03f), 0, comColisao: false, naBase: false);

        // Fundo da sala: horário do laboratório e avisos.
        var fundo = MeiaProfundidade - 0.01f;
        _m.Texto("HORÁRIO DO LAB. 2\n\nseg  3º A · 1º B\nter  2º C · técnico\nqua  3º B · 2º A\nqui  1º A · livre\nsex  prova prática",
            new Vector3(-1.2f, 1.75f, fundo), 180, 16, "#2A2A2C", fundo: "#FFFFFF", largura: 0.5f);
        _m.Texto("Ao sair: desligue o monitor\ne empurre a cadeira.", new Vector3(0.3f, 1.6f, fundo), 180, 18, "#2A2A2C", fundo: "#9FD3F0", largura: 0.45f);
        _m.Texto("FEIRA DE CIÊNCIAS\nColégio Imperial · 2027\n\ninscrições na\ncoordenação", new Vector3(1.4f, 1.7f, fundo), 180, 20, "#FFFFFF", fundo: "#2F7D5B", largura: 0.45f);
    }

    void CriarCantos()
    {
        var direita = MeiaLargura - 0.01f;
        // Infraestrutura na parede direita: rack com o switch do laboratório, nobreak e o aviso.
        _m.Colocar(Carioca + "rack_parede.glb", new Vector3(direita - 0.06f, 1.9f, 0.6f), -90, comColisao: false, naBase: false);
        _m.Colocar(Carioca + "nobreak.glb", new Vector3(2.95f, 0, 0.6f), -90, comColisao: false);
        _m.Texto("NÃO DESLIGAR\nswitch do laboratório", new Vector3(direita, 1.55f, 0.6f), -90, 18, "#FFFFFF", fundo: "#C23B33", largura: 0.34f);
        _m.Texto($"Wi-Fi: {LaboratorioColegio.SsidLab}\nsenha com o técnico", new Vector3(direita, 1.6f, 1.35f), -90, 14, "#2A2A2C", fundo: "#9FD3F0", largura: 0.26f);

        // Armário de aço com caixas de peças velhas em cima e ao lado.
        var armario = _m.Colocar(Carioca + "armario_aco.glb", new Vector3(2.9f, 0, -1.7f), -90);
        _m.Colocar(Moveis + "caixa_papelao.glb", new Vector3(2.9f, MontadorSala.Topo(armario), -1.7f), -80, comColisao: false);
        _m.Colocar(Moveis + "caixa_papelao.glb", new Vector3(2.8f, 0, -0.75f), 10, 1.5f);
        _m.Texto("TECLADOS\nCOM DEFEITO", new Vector3(2.35f, 0.28f, -0.68f), -80, 16, "#2A2A2C", fundo: "#D9C9A0", largura: 0.16f);

        // Clima: ar-condicionado de janela na parede direita e ventilador de coluna no canto do professor.
        _m.Colocar(Carioca + "ar_condicionado_janela.glb", new Vector3(direita - 0.1f, 2.5f, -0.5f), -90, comColisao: false, naBase: false);
        _m.Texto("Ar ligado só com\nas janelas fechadas", new Vector3(direita, 2.05f, -0.5f), -90, 14, "#1E3A8A", fundo: "#FFFFFF", largura: 0.28f);
        _m.Colocar(Ia + "ventilador_coluna.glb", new Vector3(2.75f, 0, -3.7f), -130);
        _m.Colocar(Carioca + "ventilador_parede.glb", new Vector3(-MeiaLargura + 0.08f, 2.7f, -3.9f), 90, comColisao: false, naBase: false);

        // Extintor com placa ao lado da porta e lixeira.
        _m.Colocar(Carioca + "extintor.glb", new Vector3(3.05f, 0.25f, 2.15f), -90, comColisao: false);
        _m.Texto("EXTINTOR", new Vector3(direita, 1.15f, 2.15f), -90, 18, "#FFFFFF", fundo: "#C8262B", largura: 0.24f);
        _m.Colocar(Sede + "lixeira_escritorio.glb", new Vector3(2.9f, 0, 3.85f), 0);
    }

    // ---------- Chamados do laboratório (M3) ----------

    /// <summary>
    /// Equipamentos dos chamados, com as peças da leva dos chamados (assets/modelos/ia/laboratorio/chamados/): tela de
    /// projeção e projetor, access point de teto, as ferramentas do técnico e o HD de reserva, mais o controle na mesa.
    /// </summary>
    void CriarEquipamentosDosChamados()
    {
        var parede = -MeiaProfundidade + 0.01f;
        // Tela retrátil baixada na frente dos quadros, com o estojo no alto da parede. A imagem do projetor vai por cima.
        _m.Colocar(Chamados + "tela_projecao.glb", new Vector3(-0.5f, 2.5f, parede + 0.05f), 0, comColisao: false, naBase: false);
        _projecao = new SubViewport { Size = new Vector2I(480, 300), RenderTargetUpdateMode = SubViewport.UpdateMode.Once };
        AddChild(_projecao);
        _fundoProjecao = new ColorRect { Size = new Vector2(480, 300) };
        _projecao.AddChild(_fundoProjecao);
        _textoProjecao = new Label
        {
            Size = new Vector2(480, 300),
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
            AutowrapMode = TextServer.AutowrapMode.WordSmart,
        };
        _textoProjecao.AddThemeFontOverride("font", Paleta.AdwaitaSans);
        _textoProjecao.AddThemeFontSizeOverride("font_size", 26);
        _projecao.AddChild(_textoProjecao);
        AddChild(new MeshInstance3D
        {
            Mesh = new QuadMesh { Size = new Vector2(1.66f, 1.12f) },
            MaterialOverride = new StandardMaterial3D { AlbedoTexture = _projecao.GetTexture(), ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded },
            Position = new Vector3(-0.5f, 2.5f, parede + 0.1f),
        });
        Alvo("tela", new Vector3(-0.5f, 2.5f, parede + 0.12f), new Vector3(1.66f, 1.12f, 0.05f));

        // Projetor bege no suporte do teto, apontado para a tela; o topo do suporte encosta no forro.
        _m.Colocar(Chamados + "projetor_teto.glb", new Vector3(-0.5f, PeDireito - 0.45f, -1.7f), 180, comColisao: false);

        // Access point de teto, com o LED de status por baixo, que apaga quando a porta dele cai no switch.
        _m.Colocar(Chamados + "ponto_acesso_teto.glb", new Vector3(0.6f, PeDireito - 0.04f, 0.6f), 0, comColisao: false);
        _ledAp = new StandardMaterial3D { EmissionEnabled = true, ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded };
        _m.Caixa(new Vector3(0.025f, 0.006f, 0.025f), new Vector3(0.6f, PeDireito - 0.043f, 0.6f), _ledAp, comColisao: false);

        // Ferramentas do técnico: a caixa no chão ao lado da bancada do PC 07 com o kit de crimpagem em cima, a caixa de
        // cabo e um patch cord perto do rack, e o HD de reserva na mesa do professor.
        var caixa = _m.Colocar(Chamados + "caixa_ferramentas.glb", new Vector3(-2.05f, 0, 2.95f), 75);
        _kitNaCaixa = _m.Colocar(Chamados + "kit_crimpagem.glb", new Vector3(-2.05f, MontadorSala.Topo(caixa), 2.95f), 70, comColisao: false);
        var bobina = _m.Colocar(Chamados + "caixa_cabo_rede.glb", new Vector3(2.8f, 0, 1.3f), -100);
        _m.Colocar(Chamados + "patch_cord_enrolado.glb", new Vector3(2.8f, MontadorSala.Topo(bobina), 1.3f), 20, comColisao: false);
        _hdReserva = _m.Colocar(Chamados + "hd_sata_avulso.glb", new Vector3(1.48f, _tampoProfessor, -2.72f), 160, comColisao: false);

        // Controle do projetor na mesa do professor.
        ControleProjetor(new Vector3(1.32f, _tampoProfessor, -3.2f), 14);
        Alvo("controle", new Vector3(1.32f, _tampoProfessor + 0.05f, -3.2f), new Vector3(0.2f, 0.12f, 0.25f));

        // Alvos dos PCs: o monitor abre a estação na máquina; o gabinete é a mão no equipamento.
        Alvo("pc05", _lugarPc05 + new Vector3(0.08f, 0.25f, -0.12f), new Vector3(0.45f, 0.45f, 0.25f));
        Alvo("gabinete05", _lugarPc05 + new Vector3(-0.24f, 0.21f, -0.06f), new Vector3(0.22f, 0.44f, 0.46f));
        Alvo("pc07", _lugarPc07 + new Vector3(0.08f, 0.25f, -0.12f), new Vector3(0.45f, 0.45f, 0.25f));
        Alvo("cabo07", _lugarPc07 + new Vector3(-0.24f, 0.21f, -0.06f), new Vector3(0.22f, 0.44f, 0.46f));
        Alvo("professor", new Vector3(1.75f, _tampoProfessor + 0.25f, -2.85f), new Vector3(0.45f, 0.45f, 0.3f));
        var direita = MeiaLargura - 0.01f;
        Alvo("switch", new Vector3(direita - 0.2f, 1.9f, 0.6f), new Vector3(0.4f, 0.5f, 0.6f));
        Alvo("wifi", new Vector3(direita - 0.03f, 1.6f, 1.35f), new Vector3(0.06f, 0.3f, 0.3f));

        // Aviso do simulado da segunda no fundo, perto da porta: a prova é na sala 204, no mesmo andar.
        var fundo = MeiaProfundidade - 0.01f;
        _m.Texto("SIMULADO PRÉ-VESTIBULAR\nsegunda · 8h · sala 204\nportões fecham 8h15", new Vector3(2.45f, 1.65f, fundo), 180, 16, "#FFFFFF", fundo: "#1E3A8A", largura: 0.42f);
        Alvo("simulado", new Vector3(2.45f, 1.65f, fundo - 0.03f), new Vector3(0.45f, 0.3f, 0.06f));
    }

    /// <summary>
    /// Marcas das ações físicas e dos chamados, que ficam na sala: o HD velho com a etiqueta ao lado do PC 05 (o de reserva
    /// sai da mesa do professor), o kit de crimpagem e a ponta cortada ao lado do PC 07, os recados colados nos monitores
    /// enquanto o problema existe, os agradecimentos depois de resolvido e as coisas da professora quando a turma dela chega.
    /// </summary>
    void CriarMarcas()
    {
        _hdVelho = _m.Grupo("HdVelho");
        var lugarHd = _lugarPc05 + new Vector3(0.36f, 0, -0.04f);
        var hd = _m.Colocar(Chamados + "hd_sata_avulso.glb", lugarHd, 25, comColisao: false, pai: _hdVelho);
        _m.Texto("DEFEITO\nPC 05", new Vector3(lugarHd.X, MontadorSala.Topo(hd) + 0.002f, lugarHd.Z), 25, 9, "#B3261E",
            fundo: "#FFE873", largura: 0.06f, pai: _hdVelho, inclinacao: -90);

        _kitNaBancada = _m.Grupo("KitNaBancada");
        var lugarKit = _lugarPc07 + new Vector3(0.38f, 0, -0.02f);
        _m.Colocar(Chamados + "kit_crimpagem.glb", lugarKit, -15, comColisao: false, pai: _kitNaBancada);
        // A ponta cortada: um pedaço de cabo azul com o RJ45 de trava quebrada.
        var ponta = _lugarPc07 + new Vector3(0.3f, 0.006f, 0.12f);
        _m.Caixa(new Vector3(0.09f, 0.006f, 0.006f), ponta, MontadorSala.Cor("#3B78C2", 0.6f), comColisao: false, _kitNaBancada).RotationDegrees = new Vector3(0, 30, 0);
        _m.Caixa(new Vector3(0.02f, 0.012f, 0.014f), ponta + new Vector3(0.05f, 0, -0.03f), MontadorSala.Cor("#DDE6E8", 0.2f), comColisao: false, _kitNaBancada).RotationDegrees = new Vector3(0, 30, 0);

        // Recados nos monitores, no canto da tela (a tela fica ~4 cm à frente do ponto do monitor).
        _recadoPc05 = _m.Grupo("RecadoPc05");
        _m.Bilhete("NÃO USAR\ntravando\n— Valdir", _lugarPc05 + new Vector3(-0.03f, 0.31f, -0.07f), 0, _recadoPc05);
        _recadoPc07 = _m.Grupo("RecadoPc07");
        _m.Bilhete("sem internet\nX X X\n3º A", _lugarPc07 + new Vector3(-0.03f, 0.31f, -0.07f), 0, _recadoPc07, fundo: "#FFB3C7");

        var parede = -MeiaProfundidade + 0.01f;
        _obrigadaRegina = _m.Grupo("ObrigadaRegina");
        _m.Texto("Valeu pela ajuda com o lab!\n— Regina", new Vector3(0.15f, 1.12f, parede + 0.065f), 0, 28, "#1E3A8A", largura: 1.0f, pai: _obrigadaRegina);
        _obrigadoValdir = _m.Grupo("ObrigadoValdir");
        _m.Bilhete("Rede do lab em dia.\nObrigado! — Valdir", new Vector3(MeiaLargura - 0.012f, 1.33f, 0.95f), -90, _obrigadoValdir, largura: 0.26f, tamanho: 14);

        // A professora chega para a turma das 13h: garrafa de café, caneca e o diário de classe na mesa.
        _coisasRegina = _m.Grupo("CoisasRegina");
        _m.Colocar(Carioca + "garrafa_termica.glb", new Vector3(1.1f, _tampoProfessor, -3.24f), 20, comColisao: false, pai: _coisasRegina);
        _m.Colocar(Carioca + "caneca_amarela.glb", new Vector3(1.92f, _tampoProfessor, -3.0f), -40, comColisao: false, pai: _coisasRegina);
        _m.Caixa(new Vector3(0.22f, 0.02f, 0.3f), new Vector3(1.42f, _tampoProfessor + 0.016f, -3.02f), MontadorSala.Cor("#2B5FA8", 0.6f), comColisao: false, _coisasRegina)
            .RotationDegrees = new Vector3(0, 8, 0);
        _m.Texto("DIÁRIO\n3º A", new Vector3(1.42f, _tampoProfessor + 0.027f, -3.02f), 188, 10, "#FFFFFF", largura: 0.12f, pai: _coisasRegina, inclinacao: -90);
    }

    void AtualizarMarcas()
    {
        var l = Partida.Atual.Mundo.Laboratorio;
        var rotina = Partida.Atual.Dia.Rotina;
        bool Resolvido(string id) => rotina.Chamados.Any(c => c.Id == id && c.Estado == EstadoChamado.Resolvido);
        bool Pendente(string id) => rotina.Chamados.Any(c => c.Id == id && c.Pendente);

        _hdReserva.Visible = !l.DiscoPc05Novo;
        _hdVelho.Visible = l.DiscoPc05Novo;
        var crimpou = l.Ocorridas.Contains(LaboratorioColegio.ChamadoCabo) && !l.PontaPc07Ruim;
        _kitNaCaixa.Visible = !crimpou;
        _kitNaBancada.Visible = crimpou;
        _recadoPc05.Visible = Pendente(LaboratorioColegio.ChamadoDisco) && !LaboratorioColegio.Pc05Funciona(l);
        _recadoPc07.Visible = Pendente(LaboratorioColegio.ChamadoCabo) && l.PontaPc07Ruim;
        _obrigadaRegina.Visible = Resolvido(LaboratorioColegio.ChamadoCabo) || Resolvido(LaboratorioColegio.ChamadoProjetor);
        _obrigadoValdir.Visible = Resolvido(LaboratorioColegio.ChamadoWifi) || Resolvido(LaboratorioColegio.ChamadoDisco);
        _coisasRegina.Visible = Calendario.HoraDoDia(rotina.Minuto) >= 13 * 60;
    }

    /// <summary>Controle remoto do projetor na mesa do professor: corpo grafite, visor IR, botão liga vermelho, SOURCE azul e teclas.</summary>
    void ControleProjetor(Vector3 posicao, float rotY)
    {
        var m = new MalhaColorida();
        var g = new Basis(Vector3.Up, Mathf.DegToRad(rotY));
        Vector3 P(float x, float y, float z) => posicao + g * new Vector3(x, y, z);
        m.Caixa(P(0, 0.007f, 0), new Vector3(0.048f, 0.014f, 0.145f), new Color("#26282B"), g);
        m.Caixa(P(0, 0.015f, 0), new Vector3(0.042f, 0.004f, 0.136f), new Color("#32353A"), g);
        m.Caixa(P(0, 0.009f, -0.073f), new Vector3(0.018f, 0.006f, 0.003f), new Color("#4A151B"), g);
        m.Caixa(P(-0.011f, 0.0185f, -0.052f), new Vector3(0.011f, 0.003f, 0.011f), new Color("#C8322B"), g);
        m.Caixa(P(0.010f, 0.0185f, -0.052f), new Vector3(0.015f, 0.003f, 0.011f), new Color("#2E73B8"), g);
        var tecla = new Color("#8E9399");
        var teclaEscura = new Color("#595E66");
        m.Caixa(P(0, 0.0185f, -0.016f), new Vector3(0.010f, 0.003f, 0.010f), tecla, g);
        foreach (var (dx, dz, tx, tz) in new[] { (0f, -0.030f, 0.014f, 0.007f), (0f, -0.002f, 0.014f, 0.007f), (-0.013f, -0.016f, 0.007f, 0.014f), (0.013f, -0.016f, 0.007f, 0.014f) })
            m.Caixa(P(dx, 0.0182f, dz), new Vector3(tx, 0.0025f, tz), teclaEscura, g);
        for (var r = 0; r < 3; r++)
            for (var c = -1; c <= 1; c++)
                m.Caixa(P(c * 0.012f, 0.018f, 0.020f + r * 0.016f), new Vector3(0.009f, 0.0025f, 0.008f), tecla, g);
        var no = m.Criar(0.45f);
        no.Name = "ControleProjetor";
        AddChild(no);
    }

    /// <summary>Corpo invisível com a meta "interacao", para o raio do jogador achar um equipamento.</summary>
    void Alvo(string interacao, Vector3 centro, Vector3 tamanho)
    {
        var corpo = new StaticBody3D { Name = "Alvo_" + interacao, Position = centro };
        corpo.SetMeta("interacao", interacao);
        corpo.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = tamanho } });
        AddChild(corpo);
    }

    void LigarInteracoes(Jogador jogador)
    {
        var partida = Partida.Atual;
        _estacao = new Estacao { Name = "Estacao", ComputadorInicial = MaquinaId.PcProfessorLab, Maquinas = LaboratorioColegio.Maquinas.Select(m => m.Id).ToArray() };
        AddChild(_estacao);
        MontarQuadroResultado();
        partida.BloquearCelular(this, () => _estacao.Aberta);
        jogador.Ocupado = () => _estacao.Aberta;
        jogador.TextoDoAlvo = TextoDoAlvo;
        jogador.Interagiu += Interagir;
    }

    static string? TextoDoAlvo(string alvo)
    {
        var l = Partida.Atual.Mundo.Laboratorio;
        return alvo switch
        {
            "pc05" => "[E] Usar o PC 05",
            "pc07" => "[E] Usar o PC 07",
            "professor" => "[E] Usar o PC do professor",
            "switch" => "Rack do laboratório · [E] Ligar o cabo de console no switch",
            "gabinete05" => l.DiscoPc05Novo
                ? "Gabinete do PC 05 · HD de reserva instalado"
                : "Gabinete do PC 05 · [E] Trocar o HD pelo de reserva do armário",
            "cabo07" => l.PontaPc07Ruim
                ? "Cabo de rede do PC 07 · trava quebrada · [E] Refazer a ponta com o kit"
                : "Cabo de rede do PC 07 · [E] Conferir com o testador",
            "controle" => $"Controle do projetor · entrada {NomeEntrada(l.Entrada)} · [E] Apertar SOURCE",
            "tela" => "Tela de projeção · [E] Olhar",
            "wifi" => $"Aviso do Wi-Fi · [E] Conectar o celular a {LaboratorioColegio.SsidLab}",
            "simulado" => Partida.Atual.Dia.Rotina.SimuladoFeito ? "Simulado · sala 204 · feito" : "Simulado · sala 204 · [E] Ir fazer a prova",
            _ => alvo,
        };
    }

    static string NomeEntrada(EntradaProjetor e) => e switch { EntradaProjetor.Hdmi1 => "HDMI 1", EntradaProjetor.Hdmi2 => "HDMI 2", _ => "VGA" };

    /// <summary>Mãos no equipamento: as ações físicas do motor, que só valem estando no colégio.</summary>
    void Interagir(string alvo)
    {
        if (alvo is not ("cabo07" or "pc05" or "pc07" or "professor" or "switch")) Sons.Atual?.TocarInteracao();
        var partida = Partida.Atual;
        switch (alvo)
        {
            case "pc05": _estacao.Abrir(MaquinaId.Pc05Lab); break;
            case "pc07": _estacao.Abrir(MaquinaId.Pc07Lab); break;
            case "professor": _estacao.Abrir(MaquinaId.PcProfessorLab); break;
            case "switch": _estacao.Abrir(MaquinaId.SwitchLab); break;
            case "gabinete05": Mostrar(partida.Aplicar(new Acao.TrocarDiscoPc05())); break;
            case "cabo07": Mostrar(partida.Aplicar(new Acao.CrimparCaboPc07())); break;
            case "controle": Mostrar(partida.Aplicar(new Acao.TrocarEntradaProjetor())); break;
            case "tela": Mostrar(partida.Aplicar(new Acao.OlharProjecao())); break;
            case "wifi": Mostrar(partida.Aplicar(new Acao.TestarWifiLab())); break;
            case "simulado":
                var r = partida.Dia.FazerSimulado();
                Mostrar(new Resultado(partida.Mundo, r.Saida, r.Aceita));
                break;
        }
    }

    /// <summary>LED do access point, imagem na tela de projeção e o monitor do PC 05, conforme o estado do laboratório.</summary>
    void AtualizarEquipamentos(Mundo m)
    {
        var l = m.Laboratorio;
        var led = LaboratorioColegio.ApNoAr(l) ? new Color("#59D97A") : new Color("#202020");
        _ledAp.AlbedoColor = _ledAp.Emission = led;
        _telaPc05.MaterialOverride = LaboratorioColegio.Pc05Funciona(l) ? _telaLigada : TelaDesligada;
        var imagem = LaboratorioColegio.ProjetorComImagem(l);
        _fundoProjecao.Color = imagem ? new Color("#F6F5F4") : new Color("#1C3FAA");
        _textoProjecao.Text = imagem ? "REDES · 3º ano\n\nEndereço IP, máscara e gateway" : $"SEM SINAL\n{NomeEntrada(l.Entrada)}";
        _textoProjecao.AddThemeColorOverride("font_color", imagem ? new Color("#1E3A8A") : Colors.White);
        _projecao.RenderTargetUpdateMode = SubViewport.UpdateMode.Once;
        AtualizarMarcas();
    }

    public override void _Process(double delta)
    {
        if (_quadroResultado.Visible && Time.GetTicksMsec() / 1000.0 > _resultadoAte) _quadroResultado.Visible = false;
    }

    /// <summary>Quadro no rodapé com o que aconteceu ao mexer no equipamento, como na gráfica.</summary>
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
        _resultado.Text = r.Saida;
        _resultado.AddThemeColorOverride("font_color", r.Aceita ? Paleta.RebocoGasto : Paleta.AmbarAlerta);
        _quadroResultado.Visible = true;
        _resultadoAte = Time.GetTicksMsec() / 1000.0 + SegundosResultado;
    }
}
