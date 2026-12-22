using Godot;
using System.Collections.Generic;

namespace Manguinhos.Jogo;

/// <summary>Fontes do bairro em metros, relativas à cena. O ambiente interno continua em Sons.</summary>
public partial class PaisagemSonora : Node3D
{
    sealed class Fonte(AudioStreamPlayer3D audio, float ganho)
    {
        public readonly AudioStreamPlayer3D Audio = audio;
        public readonly float Ganho = ganho;
        public float Intensidade;
        public float Oclusao;
    }

    readonly Dictionary<string, Fonte> _fontes = new();
    readonly RandomNumberGenerator _sorte = new();
    PhysicsRayQueryParameters3D _raio = null!;
    double _ateConsulta;

    public override void _Ready()
    {
        _sorte.Randomize();
        var cena = GetParent();
        // Eixo da rua junto à janela, à fachada aberta ou à galeria.
        (Vector3 rua, Vector3 lado, Vector3 tv) = cena switch
        {
            Quarto => (new Vector3(-6, 1.5f, -.3f), Vector3.Back, new Vector3(-1, 1.4f, 2.7f)),
            Casa => (new Vector3(2, 1.5f, -7), Vector3.Right, new Vector3(1.3f, 1.36f, -2.45f)),
            Grafica => (new Vector3(0, 1, 7), Vector3.Right, new Vector3(-4, 2, 12)),
            Laboratorio => (new Vector3(-9, -3.5f, 0), Vector3.Back, new Vector3(-12, 2, 3)),
            Telecentro => (new Vector3(0, 1, 12), Vector3.Right, new Vector3(11, 2, 5)),
            _ => throw new System.InvalidOperationException("Cena sem mapa sonoro.")
        };
        var perto = rua * .7f;
        Adicionar("transito", rua, -10);
        Adicionar("conversas", perto + lado * 1.4f + Vector3.Up * .6f, -14);
        Adicionar("passaros", perto - lado * 2 + Vector3.Up * 2, -20);
        Adicionar("comercio", perto - lado, cena is Grafica ? -11 : -15);
        Adicionar("radio", rua + lado * 3, -17);
        Adicionar("tv", tv, -18);
        Adicionar("grilos", perto + lado * 2, -22);

        _raio = new PhysicsRayQueryParameters3D();
        if (cena.FindChild("Jogador", true, false) is Jogador jogador)
            _raio.Exclude = new Godot.Collections.Array<Rid> { jogador.GetRid() };
        Partida.Atual.Ouvir(this, rotina: r => Aplicar(r.Minuto));
        Aplicar(Partida.Atual.Dia.Rotina.Minuto);
    }

    void Adicionar(string nome, Vector3 posicao, float db)
    {
        var audio = new AudioStreamPlayer3D
        {
            Name = nome, Position = posicao, Bus = Opcoes.BusEfeitos,
            Stream = GD.Load<AudioStreamWav>($"res://assets/sons/bairro_{nome}.wav"),
            UnitSize = 4, MaxDb = db + 2, VolumeDb = -80,
            AttenuationFilterCutoffHz = 8000
        };
        AddChild(audio);
        _fontes.Add(nome, new Fonte(audio, Mathf.DbToLinear(db)));
    }

    public void Aplicar(int minuto)
    {
        var h = minuto % 1440 / 60f;
        float Faixa(float inicio, float fim) =>
            Mathf.SmoothStep(inicio, inicio + 1, h) * (1 - Mathf.SmoothStep(fim - 1, fim, h));
        var dia = Faixa(5, 19.5f);
        _fontes["transito"].Intensidade = .24f + .76f * dia;
        _fontes["passaros"].Intensidade = Faixa(5, 11);
        _fontes["conversas"].Intensidade = Faixa(6, 22);
        _fontes["comercio"].Intensidade = Faixa(7, 18.5f);
        _fontes["radio"].Intensidade = Faixa(8, 20);
        _fontes["tv"].Intensidade = .38f * Faixa(6, 24) + .62f * Faixa(17, 24);
        _fontes["grilos"].Intensidade = 1 - dia;
    }

    public override void _PhysicsProcess(double delta)
    {
        if (GetViewport().GetCamera3D() is not { } camera) return;
        _ateConsulta -= delta;
        var consultar = _ateConsulta <= 0;
        if (consultar)
        {
            _ateConsulta = .15;
            _raio.From = camera.GlobalPosition;
        }

        foreach (var fonte in _fontes.Values)
        {
            var audio = fonte.Audio;
            if (fonte.Intensidade == 0 && !audio.Playing) continue;
            if (consultar)
            {
                _raio.To = audio.GlobalPosition;
                fonte.Oclusao = GetWorld3D().DirectSpaceState.IntersectRay(_raio).Count > 0 ? 1 : 0;
            }
            if (!audio.Playing)
            {
                if (!consultar) continue;
                audio.PitchScale = _sorte.RandfRange(.97f, 1.03f);
                audio.Play(_sorte.RandfRange(0, (float)audio.Stream.GetLength()));
            }
            // Parede ou folha fechada corta agudos e reduz a pressão sonora em cerca de 12 dB.
            var alvo = fonte.Ganho * fonte.Intensidade * Mathf.Lerp(1, .25f, fonte.Oclusao);
            var peso = 1 - Mathf.Exp(-5 * (float)delta);
            audio.VolumeLinear = Mathf.Lerp(audio.VolumeLinear, alvo, peso);
            audio.AttenuationFilterCutoffHz = Mathf.Lerp(audio.AttenuationFilterCutoffHz,
                Mathf.Lerp(8000, 1100, fonte.Oclusao), peso);
            if (alvo == 0 && audio.VolumeLinear < .0001f) audio.Stop();
        }
    }

    public void Parar()
    {
        SetPhysicsProcess(false);
        foreach (var fonte in _fontes.Values) fonte.Audio.Stop();
    }
}
