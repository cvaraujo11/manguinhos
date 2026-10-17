using System;
using System.Collections.Generic;
using Godot;

namespace Manguinhos.Jogo;

/// <summary>Uma faixa do player, lida de assets/musica/faixas.json (licenças em assets/musica/LICENCAS.md).</summary>
public sealed record Faixa(string Arquivo, string Titulo, string Artista, string Licenca, string Credito);

/// <summary>
/// O tocador do celular. Fica dentro do <see cref="Celular"/>, que anda com a partida, então a música continua de uma
/// cena para outra. Ao fim de uma faixa, passa para a próxima, e da última volta à primeira.
/// </summary>
public partial class Musica : Node
{
    public const string Manifesto = "res://assets/musica/faixas.json";
    /// <summary>Volume do player: fundo, abaixo dos sons da cena.</summary>
    const float VolumeDb = -10;

    readonly List<Faixa> _faixas = new();
    AudioStreamPlayer _tocador = null!;

    public IReadOnlyList<Faixa> Faixas => _faixas;
    public int Atual { get; private set; }
    public bool Tocando => _tocador.Playing && !_tocador.StreamPaused;

    /// <summary>Faixa trocada, play ou pausa.</summary>
    public event Action? Mudou;

    public override void _Ready()
    {
        ProcessMode = ProcessModeEnum.Always;
        Opcoes.GarantirBuses();
        _tocador = new AudioStreamPlayer { Name = "Tocador", VolumeDb = VolumeDb, Bus = Opcoes.BusMusica };
        AddChild(_tocador);
        _tocador.Finished += () => Tocar((Atual + 1) % Math.Max(1, _faixas.Count));
        Carregar();
    }

    void Carregar()
    {
        using var arquivo = FileAccess.Open(Manifesto, FileAccess.ModeFlags.Read);
        if (arquivo is null || Json.ParseString(arquivo.GetAsText()).AsGodotArray() is not { } lista)
        {
            GD.PushWarning($"Musica: não deu para ler {Manifesto}; o player fica vazio.");
            return;
        }
        foreach (var item in lista)
        {
            var d = item.AsGodotDictionary();
            string Campo(string k) => d.TryGetValue(k, out var v) ? v.AsString() : "";
            if (Campo("arquivo").Length > 0 && ResourceLoader.Exists(Campo("arquivo")))
                _faixas.Add(new Faixa(Campo("arquivo"), Campo("titulo"), Campo("artista"), Campo("licenca"), Campo("credito")));
        }
    }

    /// <summary>Segundos tocados e duração da faixa atual (zero sem faixa carregada).</summary>
    public (double Posicao, double Duracao) Progresso() =>
        _tocador.Stream is { } s ? (_tocador.GetPlaybackPosition(), s.GetLength()) : (0, 0);

    public void Tocar(int indice)
    {
        if (_faixas.Count == 0) return;
        Atual = (indice % _faixas.Count + _faixas.Count) % _faixas.Count;
        _tocador.Stream = GD.Load<AudioStream>(_faixas[Atual].Arquivo);
        _tocador.StreamPaused = false;
        _tocador.Play();
        Mudou?.Invoke();
    }

    /// <summary>Play e pausa. Sem nada carregado, começa pela faixa atual.</summary>
    public void Alternar()
    {
        if (_tocador.Stream is null) { Tocar(Atual); return; }
        if (!_tocador.Playing) _tocador.Play();
        else _tocador.StreamPaused = !_tocador.StreamPaused;
        Mudou?.Invoke();
    }

    public void Proxima() => Tocar(Atual + 1);

    /// <summary>Como nos players de celular: depois de 3 s volta ao começo da faixa; antes disso, vai para a anterior.</summary>
    public void Anterior()
    {
        if (Progresso().Posicao > 3) { _tocador.Seek(0); Mudou?.Invoke(); }
        else Tocar(Atual - 1);
    }
}
