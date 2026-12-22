using System;
using System.Collections.Generic;
using Godot;
using Manguinhos.Motor;

namespace Manguinhos.Jogo;

/// <summary>
/// Efeitos sonoros de interação e som ambiente por cena (roadmap.md, M5). Todos os arquivos vêm de
/// <c>res://assets/sons/</c> (CC0, obra própria, ver LICENCAS.md) e tocam no bus
/// <see cref="Opcoes.BusEfeitos"/>. Cliques de botões e digitação em campos de texto são ligados automaticamente
/// pela árvore de nós.
/// </summary>
public partial class Sons : Node
{
    const string Pasta = "res://assets/sons/";
    const int CanaisEfeitos = 6;
    const float VolumeAmbienteDb = -18f;

    static readonly IReadOnlyDictionary<Local, string> Ambientes = new Dictionary<Local, string>
    {
        [Local.Quarto] = Pasta + "ambiente_quarto.wav",
        [Local.Grafica] = Pasta + "ambiente_grafica.wav",
        [Local.Colegio] = Pasta + "ambiente_laboratorio.wav",
        [Local.Telecentro] = Pasta + "ambiente_laboratorio.wav",
    };

    public static Sons? Atual { get; private set; }

    readonly AudioStreamPlayer[] _canais = new AudioStreamPlayer[CanaisEfeitos];
    readonly RandomNumberGenerator _sorte = new();
    AudioStreamPlayer _ambiente = null!, _ambienteSaindo = null!;
    Tween? _trocaAmbiente;
    AudioStream? _tecla, _clique, _porta, _vibracao, _chamado;
    AudioStream? _encaixe, _desencaixe, _inicio, _sucesso, _falha;
    Local? _localAmbiente;
    int _proximoCanal;
    bool _parado;
    public int AlertasVibracaoTocados { get; private set; }
    public int AlertasChamadoTocados { get; private set; }
    public void ReiniciarContadoresAlerta() { AlertasVibracaoTocados = 0; AlertasChamadoTocados = 0; }

    public override void _EnterTree() => Atual = this;

    public override void _Ready()
    {
        ProcessMode = ProcessModeEnum.Always;
        Opcoes.GarantirBuses();
        _sorte.Randomize();

        for (var i = 0; i < CanaisEfeitos; i++)
        {
            var p = new AudioStreamPlayer { Name = $"Efeito{i}", Bus = Opcoes.BusEfeitos };
            AddChild(p);
            _canais[i] = p;
        }

        _ambiente = CriarAmbiente("Ambiente");
        _ambienteSaindo = CriarAmbiente("AmbienteAnterior");

        _encaixe = Carregar(Pasta + "encaixe.wav");
        _desencaixe = Carregar(Pasta + "desencaixe.wav");
        _inicio = Carregar(Pasta + "mourisco_inicio.wav");
        _sucesso = Carregar(Pasta + "mourisco_sucesso.wav");
        _falha = Carregar(Pasta + "mourisco_falha.wav");
        _tecla = Carregar(Pasta + "tecla.wav");
        _clique = Carregar(Pasta + "clique.wav");
        _porta = Carregar(Pasta + "porta.wav");
        _vibracao = Carregar(Pasta + "vibracao.wav");
        _chamado = Carregar(Pasta + "chamado.wav");

        GetTree().NodeAdded += LigarControle;
        LigarArvore(GetTree().Root);
    }

    public override void _ExitTree()
    {
        Parar();
        if (GetTree() is { } arvore) arvore.NodeAdded -= LigarControle;
        if (Atual == this) Atual = null;
    }

    public override void _Input(InputEvent evento)
    {
        if (evento is not InputEventKey { Pressed: true, Echo: false } tecla) return;
        if (GetViewport()?.GuiGetFocusOwner() is not (LineEdit or TextEdit)) return;
        if (tecla.Keycode is Key.Escape or Key.Shift or Key.Ctrl or Key.Alt or Key.Meta or Key.Capslock or Key.Tab) return;
        if (tecla.Keycode is Key.Enter or Key.KpEnter)
            Tocar(_tecla, -2f, 0.84f);
        else
            TocarTecla();
    }

    public void TocarTecla() => Tocar(_tecla, -4f, _sorte.RandfRange(0.94f, 1.06f));

    public void TocarClique() => Tocar(_clique, -3f, _sorte.RandfRange(0.97f, 1.03f));

    public void TocarPorta() => Tocar(_porta, -1f, _sorte.RandfRange(0.96f, 1.04f));

    public void IniciarEstacao() => Tocar(_inicio, -13, 1);

    public void ResultadoOperacao(bool sucesso) => Tocar(sucesso ? _sucesso : _falha, -15, 1);

    public void AoAplicar(Mundo antes, Acao acao, Resultado resultado)
    {
        var depois = resultado.Mundo;
        if (antes.CaboPcConectado != depois.CaboPcConectado)
            Tocar(depois.CaboPcConectado ? _encaixe : _desencaixe, -5, 1);
        else if (antes.Laboratorio.PontaPc07Ruim && !depois.Laboratorio.PontaPc07Ruim)
            Tocar(_encaixe, -5, 1);
        else if (acao is Acao.Verificar or Acao.Inscrever or Acao.InstalarAcessoRemoto or Acao.RevogarAcessoRemoto
            or Acao.Editar or Acao.MoverArquivo or Acao.CopiarArquivo or Acao.ExcluirArquivo or Acao.TestarWifiLab
            || (!resultado.Aceita && acao is (Acao.Comando or Acao.CrimparCaboPc07 or Acao.PaginaConfiguracao)))
            ResultadoOperacao(resultado.Aceita);
    }

    public void TocarInteracao() => Tocar(_porta, -3f, 1.18f);

    public void TocarVibracao() { AlertasVibracaoTocados++; Tocar(_vibracao, -2f, 1.0f); }

    public void TocarChamado(bool vencido = false) { AlertasChamadoTocados++; Tocar(_chamado, -1f, vencido ? 0.76f : 1.0f); }

    /// <summary>Troca o som ambiente contínuo conforme o lugar da cena atual.</summary>
    public void DefinirAmbiente(Local? local)
    {
        // Sem janela e sem saída de áudio, o mixer Dummy pode encerrar antes
        // de liberar um loop iniciado no primeiro quadro. Preserve efeitos e áudio real.
        if (_parado || (DisplayServer.GetName() == "headless" && AudioServer.GetDriverName() == "Dummy")) return;
        if (local == _localAmbiente && _ambiente.Playing) return;
        _trocaAmbiente?.Kill();
        _localAmbiente = local;
        (_ambiente, _ambienteSaindo) = (_ambienteSaindo, _ambiente);
        _ambiente.Stop();
        _ambiente.Stream = local is { } l && Ambientes.TryGetValue(l, out var caminho) ? Carregar(caminho, loop: true) : null;
        _ambiente.VolumeDb = -60;
        if (_ambiente.Stream is not null) _ambiente.Play();
        var anterior = _ambienteSaindo;
        _trocaAmbiente = CreateTween().SetParallel();
        _trocaAmbiente.TweenProperty(anterior, "volume_db", -60f, 0.45);
        _trocaAmbiente.TweenProperty(_ambiente, "volume_db", VolumeAmbienteDb, 0.45);
        _trocaAmbiente.Chain().TweenCallback(Callable.From(() =>
        {
            anterior.Stop();
            anterior.Stream = null;
        }));
    }

    AudioStreamPlayer CriarAmbiente(string nome)
    {
        var player = new AudioStreamPlayer { Name = nome, Bus = Opcoes.BusEfeitos, VolumeDb = -60 };
        player.Finished += () => { if (player.Stream is not null) player.Play(); };
        AddChild(player);
        return player;
    }

    public void Parar()
    {
        if (_parado) return;
        _parado = true;
        _trocaAmbiente?.Kill();
        foreach (var filho in GetChildren())
        {
            if (filho is not AudioStreamPlayer canal) continue;
            canal.Stop();
            canal.Stream = null;
        }
    }

    void Tocar(AudioStream? som, float volumeDb, float pitch)
    {
        if (_parado || som is null) return;
        var canal = _canais[_proximoCanal];
        _proximoCanal = (_proximoCanal + 1) % _canais.Length;
        canal.Stream = som;
        canal.VolumeDb = volumeDb;
        canal.PitchScale = pitch;
        canal.Play();
    }

    void LigarArvore(Node raiz)
    {
        LigarControle(raiz);
        foreach (var filho in raiz.GetChildren()) LigarArvore(filho);
    }

    void LigarControle(Node no)
    {
        if (no.HasMeta("som_ligado")) return;
        switch (no)
        {
            case OptionButton op:
                no.SetMeta("som_ligado", true);
                op.Pressed += TocarClique;
                op.ItemSelected += _ => TocarClique();
                break;
            case BaseButton b:
                no.SetMeta("som_ligado", true);
                b.Pressed += TocarClique;
                break;
            case ItemList lista:
                no.SetMeta("som_ligado", true);
                lista.ItemSelected += _ => TocarClique();
                break;
        }
    }

    static AudioStream? Carregar(string caminho, bool loop = false)
    {
        if (!ResourceLoader.Exists(caminho)) return null;
        var s = GD.Load<AudioStream>(caminho);
        if (loop && s is AudioStreamWav wav)
        {
            wav.LoopMode = AudioStreamWav.LoopModeEnum.Forward;
            wav.LoopBegin = 0;
            var bytesPorAmostra = (wav.Format == AudioStreamWav.FormatEnum.Format16Bits ? 2 : 1) * (wav.Stereo ? 2 : 1);
            wav.LoopEnd = Math.Max(0, wav.Data.Length / Math.Max(1, bytesPorAmostra));
        }
        return s;
    }
}
