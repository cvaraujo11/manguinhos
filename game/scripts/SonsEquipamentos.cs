using System.Collections.Generic;
using Godot;
using Manguinhos.Motor;

namespace Manguinhos.Jogo;

/// <summary>Fontes locais da sala atual. As ações remotas não transportam ruídos mecânicos.</summary>
public partial class SonsEquipamentos : Node3D
{
    public const string Gabinetes = "gabinetes_com_ventoinha";
    readonly List<AudioStreamPlayer3D> _ventoinhas = new();
    AudioStreamPlayer3D? _disco, _impressora, _atolamento;
    int _pendentes;
    bool _iniciado;

    public override void _Ready()
    {
        var cena = GetParent();
        if (cena is Quarto)
        {
            Ventoinha(cena.GetNode<Node3D>("Gabinete").GlobalPosition);
            Ventoinha(cena.GetNode<Node3D>("Servidor").GlobalPosition, servidor: true);
        }
        foreach (Node3D gabinete in GetTree().GetNodesInGroup(Gabinetes))
            if (cena.IsAncestorOf(gabinete)) Ventoinha(gabinete.GlobalPosition + Vector3.Up * .2f);

        if (cena is Laboratorio)
            _disco = Fonte("disco_falhando", cena.GetNode<Node3D>("Alvo_gabinete05").GlobalPosition, -9);
        if (cena is Grafica)
        {
            var posicao = cena.GetNode<Node3D>("Alvo_impressora").GlobalPosition;
            _impressora = Fonte("impressao", posicao, -6);
            _atolamento = Fonte("atolamento", posicao, -5);
            _impressora.Finished += ProximaFolha;
        }
        Partida.Atual.Ouvir(this, mundo: AtualizarDisco, restaurou: LimparFila);
    }

    AudioStreamPlayer3D Fonte(string nome, Vector3 posicao, float db)
    {
        var audio = new AudioStreamPlayer3D
        {
            Name = nome, Bus = Opcoes.BusEfeitos, VolumeDb = db, MaxDb = db + 3,
            UnitSize = 1.6f, Stream = GD.Load<AudioStreamWav>($"res://assets/sons/{nome}.wav")
        };
        AddChild(audio, true);
        audio.GlobalPosition = posicao;
        return audio;
    }

    void Ventoinha(Vector3 posicao, bool servidor = false)
    {
        var audio = Fonte(servidor ? "servidor" : "ventoinha", posicao, servidor ? -19 : -22);
        audio.MaxDistance = 5;
        audio.PitchScale = .96f + (_ventoinhas.Count * 7 % 11) * .009f;
        _ventoinhas.Add(audio);
    }

    public override void _PhysicsProcess(double delta)
    {
        // A cena e o ouvinte precisam estar prontos antes de iniciar os loops.
        if (GetViewport().GetCamera3D() is null) return;
        SetPhysicsProcess(false);
        _iniciado = true;
        for (int i = 0; i < _ventoinhas.Count; i++)
            _ventoinhas[i].Play((i * .73f) % (float)_ventoinhas[i].Stream.GetLength());
        if (GetParent() is Quarto quarto) VentilarPc(quarto.PcLigado);
        AtualizarDisco(Partida.Atual.Mundo);
    }

    public void VentilarPc(bool ligado)
    {
        if (_iniciado && GetParent() is Quarto) _ventoinhas[0].StreamPaused = !ligado;
    }

    void AtualizarDisco(Mundo mundo)
    {
        if (!_iniciado || _disco is null) return;
        var falha = mundo.Laboratorio is { DiscoPc05Falhando: true, DiscoPc05Novo: false };
        if (falha && !_disco.Playing) _disco.Play();
        else if (!falha && _disco.Playing) _disco.Stop();
    }

    // Só transições em jogo chegam aqui. Abrir a cena ou carregar um save não repete impressões.
    public void Imprimir(EstadoGrafica antes, EstadoGrafica depois)
    {
        if (_impressora is null || _atolamento is null) return;
        if (!antes.PapelAtolado && depois.PapelAtolado)
        {
            LimparFila();
            _atolamento.Play();
            return;
        }
        if (antes.PapelAtolado && !depois.PapelAtolado) _atolamento.Stop();
        var folhas = depois.FolhasEmitidas - antes.FolhasEmitidas;
        if (folhas <= 0) return;
        // Limita o atraso sonoro quando um lote grande sai de uma só vez.
        _pendentes = (int)System.Math.Min(4, _pendentes + folhas);
        if (!_impressora.Playing) ProximaFolha();
    }

    void ProximaFolha()
    {
        if (_pendentes == 0) return;
        _pendentes--;
        _impressora!.Play();
        GetParent<Grafica>().IniciarFolha(_impressora.Stream.GetLength());
    }

    void LimparFila()
    {
        _pendentes = 0;
        _impressora?.Stop();
        if (GetParent() is Grafica grafica) grafica.CancelarFolha();
        _atolamento?.Stop();
    }

    public void Parar()
    {
        _iniciado = false;
        SetPhysicsProcess(false);
        LimparFila();
        _disco?.Stop();
        foreach (var audio in _ventoinhas) audio.Stop();
    }
}
