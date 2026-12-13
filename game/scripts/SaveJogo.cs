using System;
using System.IO;
using System.Linq;
using System.Text;
using Godot;
using Manguinhos.Motor;

namespace Manguinhos.Jogo;

public enum VersaoPartida { Atual, Manual, AntesDeAvancar, Anterior }

/// <summary>Os espaços são independentes. O primeiro mantém o caminho das versões anteriores da demo.</summary>
public partial class SaveJogo : Node
{
    public const int Espacos = 3;
    public int Espaco { get; private set; } = 1;
    public string Situacao { get; private set; } = "Ainda sem gravação nesta sessão";
    public event Action<bool>? Gravacao;
    Func<EstadoJogo> _estado = null!;
    Func<bool> _ativo = () => false;
    EstadoJogo? _gravado;
    double _checagem, _desdeGravacao;
    bool _falhou;

    static string Caminho(int espaco, VersaoPartida versao)
    {
        var nome = espaco == 1 ? "save" : $"save{espaco}";
        var sufixo = versao switch
        {
            VersaoPartida.Atual => "",
            VersaoPartida.Manual => ".manual",
            VersaoPartida.AntesDeAvancar => ".retorno",
            VersaoPartida.Anterior => ".anterior",
            _ => throw new ArgumentOutOfRangeException(nameof(versao)),
        };
        return ProjectSettings.GlobalizePath($"user://{nome}{sufixo}.json");
    }

    public static bool Ocupado(int espaco) => Enum.GetValues<VersaoPartida>().Any(v => File.Exists(Caminho(espaco, v)));

    public static int MaisRecente()
    {
        try
        {
            return Enumerable.Range(1, Espacos)
                .OrderByDescending(i => File.GetLastWriteTimeUtc(Caminho(i, VersaoPartida.Atual))).First();
        }
        catch (Exception erro) when (erro is IOException or UnauthorizedAccessException) { return 1; }
    }

    public void Selecionar(int espaco)
    {
        if (_ativo() || espaco < 1 || espaco > Espacos) return;
        Espaco = espaco;
    }

    public static LeituraSave? Ler(int espaco = 1, VersaoPartida versao = VersaoPartida.Atual)
    {
        var caminho = Caminho(espaco, versao);
        try
        {
            using var arquivo = File.OpenRead(caminho);
            if (arquivo.Length > 4L * Save.TamanhoMaximo) return new(null, "Arquivo grande demais.");
            using var leitor = new StreamReader(arquivo);
            return Save.Restaurar(leitor.ReadToEnd());
        }
        catch (FileNotFoundException) { return null; }
        catch (Exception erro) when (erro is IOException or UnauthorizedAccessException)
        {
            return new(null, "Não foi possível ler o arquivo.");
        }
    }

    public void Configurar(Func<EstadoJogo> estado, Func<bool> ativo)
    {
        _estado = estado;
        _ativo = ativo;
    }

    public override void _Process(double delta)
    {
        if (!_ativo()) return;
        _desdeGravacao += delta;
        _checagem += delta;
        if (_checagem < (_falhou ? 5 : 0.5)) return;
        _checagem = 0;
        var atual = _estado();
        if (_falhou || _gravado is null || Save.PontoSeguro(_gravado, atual) || _desdeGravacao >= 60) Gravar(atual);
    }

    public override void _Notification(int what)
    {
        if (what == NotificationWMCloseRequest && _ativo()) Gravar(_estado());
    }

    public bool Gravar(EstadoJogo estado, VersaoPartida versao = VersaoPartida.Atual)
    {
        try
        {
            var texto = Save.Serializar(estado);
            if (!Save.Restaurar(texto).Aceito) throw new InvalidDataException("Estado inválido.");
            var mudou = Escrever(texto, VersaoPartida.Atual);
            if (versao != VersaoPartida.Atual) Escrever(texto, versao);
            _desdeGravacao = 0;
            _gravado = estado;
            Situacao = $"Salvo às {DateTime.Now:HH:mm:ss}";
            if (mudou || _falhou) Gravacao?.Invoke(true);
            _falhou = false;
            return true;
        }
        catch (Exception erro) when (erro is IOException or UnauthorizedAccessException or InvalidDataException)
        {
            GD.PushWarning($"Falha ao salvar no espaço {Espaco}: {erro.Message}");
            Situacao = "Falha ao salvar · confira o espaço livre";
            if (!_falhou) Gravacao?.Invoke(false);
            _falhou = true;
            return false;
        }
    }

    bool PreservarRecusado(VersaoPartida versao)
    {
        var caminho = Caminho(Espaco, versao);
        if (Ler(Espaco, versao) is not { Aceito: false }) return false;
        File.Copy(caminho, Path.ChangeExtension(caminho, $"recusado-{Guid.NewGuid():N}.json"));
        return true;
    }

    bool Escrever(string texto, VersaoPartida versao)
    {
        var destino = Caminho(Espaco, versao);
        var existe = File.Exists(destino);
        if (existe && new FileInfo(destino).Length <= 4L * Save.TamanhoMaximo && File.ReadAllText(destino) == texto)
            return false;

        // O arquivo publicado só muda depois de concluir a escrita no mesmo diretório.
        var temporario = destino + ".tmp";
        using (var arquivo = File.Create(temporario))
        {
            arquivo.Write(Encoding.UTF8.GetBytes(texto));
            arquivo.Flush(flushToDisk: true);
        }
        if (existe && !PreservarRecusado(versao) && versao == VersaoPartida.Atual)
        {
            var anterior = Caminho(Espaco, VersaoPartida.Anterior);
            PreservarRecusado(VersaoPartida.Anterior);
            File.Copy(destino, anterior + ".tmp", true);
            File.Move(anterior + ".tmp", anterior, true);
        }
        File.Move(temporario, destino, true);
        return true;
    }
}
