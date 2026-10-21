using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Text.Json;
using Godot;
using Dicionario = Godot.Collections.Dictionary;

namespace Manguinhos.Jogo;

/// <summary>Capturas estabilizadas e medição de render com percurso feito pelo controle real da jogadora.</summary>
public partial class AvaliacaoRua : Node
{
    PlantaRua _planta = null!;
    Jogador _jogador = null!;
    QualidadeRua _qualidade = null!;
    string _pasta = "";
    double _duracao, _tempo;
    bool _lotes, _iniciou, _terminou;
    int _modelos, _bloqueios, _quadro, _camera, _destino;
    Camera3D? _cameraCaptura;
    Dicionario[] _cameras = [];
    readonly List<double> _quadros = [], _draws = [], _primitivas = [], _objetos = [], _video = [], _texturas = [];
    readonly List<object> _marcos = [];
    readonly Stopwatch _relogio = new();
    double _anterior;
    float _distancia, _minX = float.MaxValue, _maxX = float.MinValue, _minY = float.MaxValue, _maxY = float.MinValue;
    bool _viuPista, _viuCalcada;
    // Ida inteira, retorno, duas travessias em rampas e chegada à calçada norte.
    readonly Vector3[] _trajeto = [new(79, 0, 3.9f), new(65, 0, 3.9f), new(65, 0, -3.9f),
        new(1, 0, -3.9f), new(15, 0, -3.9f), new(15, 0, 3.9f)];

    public void Iniciar(PlantaRua planta, Jogador jogador, QualidadeRua qualidade, string pasta, double duracao, bool lotes, int modelos, int bloqueios)
    {
        _planta = planta; _jogador = jogador; _qualidade = qualidade; _pasta = pasta; _duracao = duracao;
        _relogio.Start();
        _lotes = lotes; _modelos = modelos; _bloqueios = bloqueios;
        ProcessPhysicsPriority = -10;
        _jogador.Ocupado = () => !_iniciou || _pasta.Length > 0 || _terminou;
        _jogador.Andou += d => { if (_iniciou) _distancia += (float)d; };
        if (_pasta.Length > 0)
        {
            var erro = DirAccess.MakeDirRecursiveAbsolute(ProjectSettings.GlobalizePath(_pasta));
            if (erro != Error.Ok) throw new InvalidOperationException($"Não criou capturas: {erro}");
            _cameras = OS.GetCmdlineUserArgs().Contains("--detalhes") ? CamerasDetalhesRua.Criar() : planta.Lista("cameras").ToArray();
            _cameraCaptura = new Camera3D { Name = "CameraAvaliacao", Far = 1600, Near = 0.06f };
            GetParent().AddChild(_cameraCaptura);
            MudarCamera();
            _jogador.SetPhysicsProcess(false);
        }
        else
        {
            _jogador.Position = new Vector3(1, 0.2f, 3.9f);
            _jogador.RotationDegrees = new Vector3(0, -90, 0);
        }
    }

    void MudarCamera()
    {
        var c = _cameras[_camera];
        _cameraCaptura!.Position = PlantaRua.Vetor(c, "posicao");
        _cameraCaptura.Fov = PlantaRua.Numero(c, "fov", 70);
        _cameraCaptura.LookAt(PlantaRua.Vetor(c, "alvo"));
        _cameraCaptura.MakeCurrent();
        _quadro = 0;
    }

    public override async void _Process(double delta)
    {
        if (_terminou) return;
        var agora = _relogio.Elapsed.TotalSeconds;
        var quadroReal = agora - _anterior;
        _anterior = agora;
        if (_pasta.Length > 0)
        {
            if (++_quadro != 36) return;
            await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
            var caminho = _pasta.TrimEnd('/') + "/" + PlantaRua.Texto(_cameras[_camera], "nome") + ".png";
            using var imagem = GetViewport().GetTexture().GetImage();
            var erro = imagem.SavePng(caminho);
            GD.Print($"RUA_CAPTURA {caminho} {imagem.GetWidth()}x{imagem.GetHeight()} {erro}");
            if (erro != Error.Ok) { _terminou = true; GetTree().Quit(1); return; }
            if (++_camera == _cameras.Length) { _terminou = true; GetTree().Quit(); }
            else MudarCamera();
            return;
        }
        // Dois segundos de aquecimento excluídos da estatística; não usar FPS suavizado do editor.
        if (!_iniciou)
        {
            _tempo += quadroReal;
            if (_tempo < 2) return;
            _tempo = 0; _iniciou = true;
        }
        _tempo += quadroReal;
        _quadros.Add(quadroReal * 1000);
        _draws.Add(Performance.GetMonitor(Performance.Monitor.RenderTotalDrawCallsInFrame));
        _primitivas.Add(Performance.GetMonitor(Performance.Monitor.RenderTotalPrimitivesInFrame));
        _objetos.Add(Performance.GetMonitor(Performance.Monitor.RenderTotalObjectsInFrame));
        _video.Add(Performance.GetMonitor(Performance.Monitor.RenderVideoMemUsed));
        _texturas.Add(Performance.GetMonitor(Performance.Monitor.RenderTextureMemUsed));
        if (_tempo >= _duracao) Concluir();
    }

    public override void _PhysicsProcess(double delta)
    {
        if (!_iniciou || _terminou || _pasta.Length > 0) return;
        var p = _jogador.Position;
        _minX = Math.Min(_minX, p.X); _maxX = Math.Max(_maxX, p.X);
        _minY = Math.Min(_minY, p.Y); _maxY = Math.Max(_maxY, p.Y);
        if (_jogador.IsOnFloor())
        {
            _viuPista |= Math.Abs(p.Z) < 2 && Math.Abs(p.Y) < 0.04;
            _viuCalcada |= Math.Abs(p.Z) > 3.5 && Math.Abs(p.Y - 0.15) < 0.04;
        }
        if (_destino >= _trajeto.Length) { Input.ActionRelease("frente"); return; }
        var diferenca = _trajeto[_destino] - p; diferenca.Y = 0;
        if (diferenca.Length() < 0.09f)
        {
            _marcos.Add(new { alvo = _destino, segundos = Math.Round(_tempo, 3), posicao = Vetor(p), no_chao = _jogador.IsOnFloor() });
            GD.Print($"RUA_PERCURSO marco={_destino} t={_tempo:F2} pos={p} chao={_jogador.IsOnFloor()}");
            _destino++;
            return;
        }
        _jogador.Rotation = new Vector3(0, Mathf.Atan2(-diferenca.X, -diferenca.Z), 0);
        Input.ActionPress("frente");
    }
    static float[] Vetor(Vector3 p) => [p.X, p.Y, p.Z];
    void Concluir()
    {
        _terminou = true; Input.ActionRelease("frente");
        var ordenados = _quadros.OrderDescending().ToArray();
        var p99 = ordenados.Take(Math.Max(1, (int)Math.Ceiling(ordenados.Length * 0.01))).Average();
        var resultado = new
        {
            origem = "Medição da VM; não medida na RX 580", data_utc = DateTime.UtcNow.ToString("O"),
            gpu = RenderingServer.GetVideoAdapterName(), renderizador = RenderingServer.GetCurrentRenderingMethod(),
            qualidade = _qualidade.Nome, resolucao = new[] { GetViewport().GetTexture().GetWidth(), GetViewport().GetTexture().GetHeight() }, escala_3d = _qualidade.Escala,
            lotes = _lotes, glb = _modelos, bloqueios = _bloqueios, duracao_s = _tempo, quadros = _quadros.Count,
            fps_medio = _quadros.Count / _tempo, fps_minimo = 1000 / ordenados[0], fps_1_porcento_baixo = 1000 / p99,
            quadro_ms_medio = _quadros.Average(), quadro_ms_1porcento = p99,
            quadro_ms_p99 = ordenados[Math.Min(ordenados.Length - 1, (int)(ordenados.Length * 0.01))], quadro_ms_maximo = ordenados[0],
            draw_calls_media = _draws.Average(), draw_calls_maximo = _draws.Max(), primitivas_media = _primitivas.Average(),
            objetos_media = _objetos.Average(), video_mib_pico = _video.Max() / 1048576, textura_mib_pico = _texturas.Max() / 1048576,
            percurso = new { distancia_m = _distancia, posicao_final = Vetor(_jogador.Position), x_min = _minX, x_max = _maxX,
                y_min = _minY, y_max = _maxY, completo = _destino == _trajeto.Length,
                pista_e_calcada_com_apoio = _viuPista && _viuCalcada, marcos = _marcos },
        };
        var json = JsonSerializer.Serialize(resultado, new JsonSerializerOptions { WriteIndented = true });
        using var arquivo = FileAccess.Open("user://rua_desempenho.json", FileAccess.ModeFlags.Write);
        if (arquivo is null) { GD.PushError("Não foi possível salvar a medição"); GetTree().Quit(1); return; }
        arquivo.StoreString(json);
        GD.Print("RUA_MEDICAO " + json);
        GD.Print("RUA_MEDICAO_ARQUIVO " + ProjectSettings.GlobalizePath("user://rua_desempenho.json"));
        GetTree().Quit();
    }
}
