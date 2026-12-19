using System.Collections.Generic;
using System.Linq;
using Godot;
using Manguinhos.Motor;

namespace Manguinhos.Jogo;

/// <summary>
/// A luz da cena segue o relógio do jogo (<see cref="Rotina.Minuto"/>): sol baixo e alaranjado de manhã cedo, alto ao
/// meio-dia, dourado no fim da tarde e apagado à noite, com o céu, a luz ambiente e a névoa acompanhando. Cada cena
/// mantém o giro do sol que desenhou para o meio-dia; aqui só mudam altura, um pouco de giro, cor e energia.
/// Luzes "do dia" (claridade da janela ou da porta) acompanham o sol; luzes "da noite" (a lâmpada do quarto) acendem
/// quando escurece. Só troca propriedades: nenhum custo novo de sombra ou GI, e à noite a sombra do sol desliga.
/// </summary>
public partial class LuzDoDia : Node
{
    /// <summary>Um ponto do dia. <c>Altura</c> e <c>Energia</c> multiplicam o que a cena definiu para o meio-dia; <c>Giro</c> soma graus.</summary>
    readonly record struct Quadro(float Hora, float Altura, float Giro, Color Sol, float Energia, Color Ceu, float Ambiente, float Noite);

    static readonly Color CeuNoite = new("#0B1626");
    static readonly Color SolBaixo = new("#FFB37A");
    static readonly Color SolPoente = new("#E2735A");

    static readonly Quadro[] Quadros =
    {
        new(0f, 0f, -25, SolBaixo, 0f, CeuNoite, 0.35f, 1f),
        new(5f, 0f, -25, SolBaixo, 0f, CeuNoite, 0.35f, 1f),
        new(6f, 0.15f, -25, SolBaixo, 0.45f, new Color("#E9B892"), 0.6f, 0.4f),
        new(6.5f, 0.27f, -22, new Color("#FFC591"), 0.59f, new Color("#D1BBA5"), 0.72f, 0.24f),
        new(7.5f, 0.45f, -18, new Color("#FFD9AE"), 0.85f, new Color("#B4D6EC"), 0.9f, 0f),
        new(12f, 1f, 0, Paleta.SolDia, 1f, Paleta.CeuMeioDia, 1f, 0f),
        new(16f, 0.6f, 15, new Color("#FFDDB0"), 0.95f, new Color("#A9CFE8"), 0.95f, 0f),
        new(17.5f, 0.30f, 22, new Color("#FF9E5E"), 0.6f, new Color("#EEA77A"), 0.75f, 0.2f),
        new(18f, 0.19f, 24, new Color("#FF9369"), 0.42f, new Color("#998A92"), 0.63f, 0.43f),
        new(18.5f, 0.05f, 25, SolPoente, 0.15f, new Color("#4A4870"), 0.45f, 0.75f),
        new(19.5f, 0f, 25, SolPoente, 0f, CeuNoite, 0.35f, 1f),
        new(24f, 0f, -25, SolBaixo, 0f, CeuNoite, 0.35f, 1f),
    };

    Godot.Environment _ambiente = null!;
    DirectionalLight3D _sol = null!;
    Vector3 _giroSol;
    float _energiaSol, _energiaAmbiente, _angulo;
    (Light3D Luz, float Energia)[] _doDia = [];
    (Light3D Luz, float Energia)[] _daNoite = [];
    System.Action<float>? _aoEscurecer;
    LuzJanela? _janela;
    int _minutoAplicado = -1;

    /// <summary>
    /// Liga a luz da cena ao relógio. Usa o <c>WorldEnvironment</c> "Ambiente" de <paramref name="cena"/> e o giro e a
    /// energia atuais do <paramref name="sol"/> como os do meio-dia. <paramref name="aoEscurecer"/> recebe de 0 (dia) a 1 (noite).
    /// </summary>
    public static LuzDoDia Ligar(Node3D cena, DirectionalLight3D sol, IEnumerable<Light3D>? doDia = null,
        IEnumerable<Light3D>? daNoite = null, System.Action<float>? aoEscurecer = null, LuzJanela? janela = null)
    {
        var ambiente = cena.GetNode<WorldEnvironment>("Ambiente").Environment;
        var luz = new LuzDoDia
        {
            Name = "LuzDoDia",
            _ambiente = ambiente,
            _sol = sol,
            _janela = janela,
            _giroSol = sol.RotationDegrees,
            _energiaSol = sol.LightEnergy,
            _energiaAmbiente = ambiente.AmbientLightEnergy,
            _doDia = (doDia ?? []).Select(l => (l, l.LightEnergy)).ToArray(),
            _daNoite = (daNoite ?? []).Select(l => (l, l.LightEnergy)).ToArray(),
            _aoEscurecer = aoEscurecer,
        };
        cena.AddChild(luz);
        return luz;
    }

    public override void _Ready()
    {
        _angulo = _sol.LightAngularDistance;
        AtualizarPerfil();
        Partida.Atual.Ouvir(this, rotina: r => Aplicar(r.Minuto));
        Aplicar(Partida.Atual.Dia.Rotina.Minuto);
    }

    public void AtualizarPerfil()
    {
        _sol.LightAngularDistance = Opcoes.Atual.Leve ? 0f : _angulo;
        foreach (var (luz, _) in _daNoite)
            luz.ShadowEnabled = luz.Visible && luz.ShadowOpacity > 0 && !Opcoes.Atual.Leve;
        _janela?.AtualizarPerfil();
    }

    public void Aplicar(int minuto)
    {
        var doDia = Calendario.HoraDoDia(minuto);
        if (doDia == _minutoAplicado) return;
        _minutoAplicado = doDia;
        var q = Em(doDia / 60f);

        // Altura: do horizonte (−4°) até a do meio-dia da cena; o giro anda com o sol de leste para oeste.
        // Com o vão 2 m à esquerda, 25° de desvio leva o centro da luz de z=-0,3 até z=-1,23.
        var giro = _janela is null ? q.Giro : Mathf.Lerp(11f, 0f, Mathf.SmoothStep(8, 12, doDia / 60f))
            + Mathf.Max(0, q.Giro);
        _sol.RotationDegrees = new Vector3(Mathf.Lerp(-4f, _giroSol.X, q.Altura), _giroSol.Y + giro, _giroSol.Z);
        _sol.LightColor = q.Sol;
        _sol.LightEnergy = _energiaSol * q.Energia;
        _sol.Visible = q.Energia > 0.02f;

        _ambiente.BackgroundColor = q.Ceu;
        _ambiente.AmbientLightColor = q.Ceu.Lerp(Paleta.RebocoGasto, 0.5f);
        _ambiente.AmbientLightEnergy = _energiaAmbiente * q.Ambiente;
        if (_ambiente.FogEnabled) _ambiente.FogLightColor = q.Ceu;

        foreach (var (luz, energia) in _doDia) luz.LightEnergy = energia * q.Energia;
        foreach (var (luz, energia) in _daNoite)
        {
            luz.LightEnergy = energia * q.Noite;
            luz.Visible = q.Noite > 0.02f;
            // A penumbra acompanha a lâmpada para não saltar ao sumir o último raio de sol.
            luz.ShadowOpacity = 0.68f * Mathf.SmoothStep(.72f, 1f, q.Noite);
            luz.ShadowEnabled = luz.Visible && luz.ShadowOpacity > 0 && !Opcoes.Atual.Leve;
        }
        _janela?.Projetar(-_sol.Basis.Z, q.Sol, q.Energia);
        _aoEscurecer?.Invoke(q.Noite);
    }

    /// <summary>Interpola os quadros vizinhos de <paramref name="hora"/> (0 a 24).</summary>
    static Quadro Em(float hora)
    {
        for (var i = 1; i < Quadros.Length; i++)
        {
            var (a, b) = (Quadros[i - 1], Quadros[i]);
            if (hora > b.Hora) continue;
            var t = (hora - a.Hora) / (b.Hora - a.Hora);
            return new Quadro(hora, Mathf.Lerp(a.Altura, b.Altura, t), Mathf.Lerp(a.Giro, b.Giro, t), a.Sol.Lerp(b.Sol, t),
                Mathf.Lerp(a.Energia, b.Energia, t), a.Ceu.Lerp(b.Ceu, t), Mathf.Lerp(a.Ambiente, b.Ambiente, t), Mathf.Lerp(a.Noite, b.Noite, t));
        }
        return Quadros[^1];
    }
}
