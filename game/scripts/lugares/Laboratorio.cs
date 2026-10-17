using System.Collections.Generic;
using Godot;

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

    /// <summary>As janelas da parede esquerda: centro em z, meia largura, peitoril e verga.</summary>
    static readonly float[] Janelas = { -2.6f, 0f, 2.6f };
    const float MeiaJanela = 0.6f, Peitoril = 0.95f, Verga = 2.95f;

    /// <summary>Camada do que fica do lado de fora: só ela recebe o sol (veja <see cref="CriarLuz"/>).</summary>
    const uint CamadaFora = 2;

    MontadorSala _m = null!;
    StandardMaterial3D _telaLigada = null!;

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
        // Na porta, olhando para as bancadas e as janelas.
        _m.CriarJogador(new Vector3(2.5f, 0, 3.0f), 50);
    }

    // ---------- Luz ----------

    void CriarLuz()
    {
        // Tarde no Centro: o sol vem por trás do prédio do colégio e bate de frente no casario. Ele só ilumina a camada
        // de fora: assim a sombra cobre a rua e as fachadas e não gasta o mapa de sombra com o interior, que é fechado.
        var sol = _m.Ambiente(new Vector3(-48, 78, 0), energiaSol: 1.7f, sombraMaxima: 40, neblinaFim: 450);
        sol.LightCullMask = CamadaFora;

        // Sem GI: seis calhas de fluorescente acesas e a claridade das janelas como luzes sem sombra.
        foreach (var x in new[] { -1.4f, 1.2f })
            foreach (var z in new[] { -2.6f, 0f, 2.6f })
                _m.Calha(new Vector3(x, PeDireito, z), energia: 0.75f, alcance: 4.2f);
        foreach (var z in Janelas)
            AddChild(new OmniLight3D { Name = "Claridade", Position = new Vector3(-2.4f, 2.1f, z), OmniRange = 3.2f, LightEnergy = 0.45f, LightColor = Paleta.CeuMeioDia.Lerp(Colors.White, 0.5f) });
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
        for (var z = -48f; z < 48;)
        {
            var largura = 5f + (float)sorte.NextDouble() * 2.5f;
            var letreiro = Sobrado(fora, sorte, -16.3f, z + largura / 2, largura);
            if (letreiro is { } l && proximaLoja < lojas.Length && Mathf.Abs(z) < 20)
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
    void Monitor(Vector3 posicao, float rotY, bool ligado)
    {
        var modelo = _m.Colocar(Lab + "monitor_lcd_17.glb", posicao, rotY, comColisao: false);
        var centro = modelo.Transform * new Vector3(0, 0.23046f, 0.0378f);
        AddChild(new MeshInstance3D
        {
            Mesh = new QuadMesh { Size = new Vector2(0.345f, 0.259f) },
            MaterialOverride = ligado ? _telaLigada : MontadorSala.Cor("#101213", 0.2f),
            Transform = new Transform3D(modelo.Transform.Basis, centro),
        });
    }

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
                Monitor(new Vector3(x + 0.08f, tampo, zb - 0.12f), (lugar * 7 % 9) - 4, ligado: lugar != 4);
                _m.Colocar(Lab + "gabinete_preto_antigo.glb", new Vector3(x - 0.24f, tampo, zb - 0.06f), 0, comColisao: false);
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
        var tampo = MontadorSala.Topo(mesa);
        Monitor(new Vector3(1.75f, tampo, -2.85f), 190, ligado: true);
        _m.Colocar(Lab + "gabinete_preto_antigo.glb", new Vector3(1.15f, tampo, -2.9f), 180, comColisao: false);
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
        // Dois quadros brancos lado a lado, com a aula de hoje e o recado do técnico.
        var parede = -MeiaProfundidade + 0.01f;
        _m.Colocar(Lab + "quadro_branco.glb", new Vector3(-1.15f, 1.55f, parede + 0.03f), 0, comColisao: false, naBase: false);
        _m.Colocar(Lab + "quadro_branco.glb", new Vector3(0.15f, 1.55f, parede + 0.03f), 0, comColisao: false, naBase: false);
        _m.Texto("REDES — 3º ano\n\nIP: 192.168.10.23\nmáscara: 255.255.255.0\ngateway: 192.168.10.1\nDNS: ?", new Vector3(-1.15f, 1.6f, parede + 0.065f), 0, 30, "#1E3A8A", largura: 1.0f);
        _m.Texto("Prova prática sexta\n\nNÃO salvar nada na\nárea de trabalho!\n(a máquina é formatada)", new Vector3(0.15f, 1.6f, parede + 0.065f), 0, 28, "#B3261E", largura: 1.0f);

        _m.Texto("LABORATÓRIO DE INFORMÁTICA\nColégio Imperial · Campus Centro", new Vector3(1.75f, 2.65f, parede), 0, 26, "#FFFFFF", fundo: "#1E3A8A", largura: 1.1f);
        _m.Texto("É proibido comer e beber\nno laboratório.", new Vector3(-2.55f, 1.65f, parede), 0, 18, "#2A2A2C", fundo: "#FFF7C2", largura: 0.42f);
        _m.Colocar(Carioca + "relogio_parede.glb", new Vector3(-0.5f, 2.75f, parede + 0.03f), 0, comColisao: false, naBase: false);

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
        _m.Texto("Wi-Fi: CI-ALUNOS\nsenha com o técnico", new Vector3(direita, 1.6f, 1.35f), -90, 14, "#2A2A2C", fundo: "#9FD3F0", largura: 0.26f);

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
}
