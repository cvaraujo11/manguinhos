using System;
using System.Globalization;
using System.Linq;
using Godot;

namespace Manguinhos.Jogo;

/// <summary>POC independente da campanha. Planta e argumentos controlam toda a montagem.</summary>
public partial class RuaManguinhos : Node3D
{
    Node? _partida;
    ProcessModeEnum _processamentoAnterior;
    public override void _Ready()
    {
        try
        {
            // O autoload reposiciona a jogadora e reaplica SSAO ao detectar uma cena. Isolar esta POC.
            _partida = GetNodeOrNull<Node>("/root/Partida");
            if (_partida is not null)
            {
                _processamentoAnterior = _partida.ProcessMode;
                _partida.ProcessMode = ProcessModeEnum.Disabled;
            }
            Entradas.Registrar();
            var argumentos = OS.GetCmdlineUserArgs();
            string Opcao(string nome, string padrao = "")
            {
                foreach (var a in argumentos) if (a.StartsWith(nome + "=")) return a[(nome.Length + 1)..];
                return padrao;
            }
            bool Tem(string nome) => Array.IndexOf(argumentos, nome) >= 0;
            var planta = new PlantaRua();
            var qualidade = new QualidadeRua(Opcao("--qualidade", "alta"));
            qualidade.Aplicar(this, planta, Opcao("--tonemap") == "filmic", Tem("--sem-ssao"));
            var agrupar = !Tem("--sem-lotes");
            var lotes = new LotesRua(this, agrupar);
            var montagem = new MontagemRua(this, planta, lotes, agrupar, !Tem("--sem-variacao-casas"));
            montagem.Montar();
            lotes.Concluir();
            FundoRua.Montar(this, planta);
            CabosRua.Montar(this, planta);
            if (Tem("--sem-sombras")) GetNode<DirectionalLight3D>("Sol").ShadowEnabled = false;
            if (Tem("--sem-msaa")) GetViewport().Msaa3D = Viewport.Msaa.Disabled;
            var spawn = planta.Dados["spawn"].AsGodotDictionary();
            var jogador = new MontadorSala(this).CriarJogador(PlantaRua.Vetor(spawn, "posicao"), PlantaRua.Numero(spawn, "rot_y_graus"));
            jogador.FloorSnapLength = 0.3f;
            jogador.FloorMaxAngle = Mathf.DegToRad(48);
            jogador.MaxSlides = 8;
            jogador.GetChildren().OfType<Camera3D>().First().Far = 1600;
            var inspecao = Opcao("--verificar", Opcao("--verificar-c"));
            if (inspecao.Length > 0)
            {
                var verificador = new InspecaoRua(); AddChild(verificador);
                verificador.Iniciar(this, planta, inspecao);
            }
            var capturas = Opcao("--capturas");
            var segundos = double.Parse(Opcao("--medir", "0"), CultureInfo.InvariantCulture);
            if (capturas.Length > 0 || segundos > 0 || Tem("--diagnostico-render"))
            {
                GetWindow().Size = new Vector2I(1920, 1080);
                GetTree().Root.ContentScaleSize = new Vector2I(1920, 1080);
                GetTree().Root.ContentScaleMode = Window.ContentScaleModeEnum.Viewport;
                GetTree().Root.ContentScaleAspect = Window.ContentScaleAspectEnum.Ignore;
                OcultarCamadas(GetTree().Root);
                Input.MouseMode = Input.MouseModeEnum.Visible;
                if (segundos > 0 || Tem("--diagnostico-render"))
                {
                    DisplayServer.WindowSetVsyncMode(DisplayServer.VSyncMode.Disabled);
                    Engine.MaxFps = 0;
                }
                if (capturas.Length > 0 || segundos > 0)
                {
                    var avaliacao = new AvaliacaoRua();
                    AddChild(avaliacao);
                    avaliacao.Iniciar(planta, jogador, qualidade, capturas, segundos, agrupar, montagem.Modelos, montagem.Bloqueios);
                }
            }
            else Input.MouseMode = Input.MouseModeEnum.Captured;
            GD.Print($"RUA_PRONTA qualidade={qualidade.Nome} tonemap={Opcao("--tonemap", "agx")} GPU={RenderingServer.GetVideoAdapterName()}");
        }
        catch (Exception erro)
        {
            GD.PushError($"RUA_FALHA {erro}");
            GetTree().Quit(1);
        }
    }
    static void OcultarCamadas(Node no)
    {
        if (no is CanvasLayer camada) camada.Visible = false;
        foreach (var filho in no.GetChildren()) OcultarCamadas(filho);
    }
    public override void _ExitTree()
    {
        if (IsInstanceValid(_partida)) _partida!.ProcessMode = _processamentoAnterior;
    }
    public override void _UnhandledInput(InputEvent evento)
    {
        if (evento is InputEventKey { Pressed: true, Keycode: Key.Escape }) Input.MouseMode = Input.MouseModeEnum.Visible;
    }
}
