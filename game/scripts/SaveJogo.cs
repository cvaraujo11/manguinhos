using System;
using Godot;
using Manguinhos.Motor;

namespace Manguinhos.Jogo;

/// <summary>
/// Grava e lê o save em user://. O texto vem do motor (<see cref="Save"/>); aqui só há disco. Grava ao fechar a
/// janela, nos pontos seguros (<see cref="Save.PontoSeguro"/>) e, se algo mudou, a cada minuto real.
/// Um save recusado nunca é apagado: antes de gravar por cima, ele é guardado em <see cref="CaminhoRecusado"/>.
/// </summary>
public partial class SaveJogo : Node
{
    public const string Caminho = "user://save.json";
    public const string CaminhoRecusado = "user://save.recusado.json";
    const string CaminhoTemporario = "user://save.json.tmp";
    const double SegundosEntreChecagens = 0.5;
    const double SegundosEntreGravacoes = 60;

    Func<EstadoJogo> _estado = null!;
    Func<bool> _ativo = () => true;
    EstadoJogo? _gravado;
    string? _textoGravado;
    double _checagem, _desdeGravacao;
    bool _recusadoGuardado;

    /// <summary>
    /// Lê o save do disco. Sem arquivo, devolve null; com arquivo ilegível ou de versão desconhecida, uma
    /// leitura recusada com a mensagem para o jogador.
    /// </summary>
    public static LeituraSave? Ler()
    {
        if (!FileAccess.FileExists(Caminho)) return null;
        using var arquivo = FileAccess.Open(Caminho, FileAccess.ModeFlags.Read);
        if (arquivo is null) return new LeituraSave(null, $"Não foi possível carregar o save: o arquivo não abriu ({FileAccess.GetOpenError()}).");
        return Save.Restaurar(arquivo.GetAsText());
    }

    /// <summary>
    /// Começa a gravar. <paramref name="ativo"/> falso (tela inicial aberta) segura a gravação para não
    /// sobrescrever o save antes de o jogador escolher entre continuar e começar de novo.
    /// </summary>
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
        if (_checagem < SegundosEntreChecagens) return;
        _checagem = 0;
        var atual = _estado();
        if (_gravado is null || Save.PontoSeguro(_gravado, atual) || _desdeGravacao >= SegundosEntreGravacoes) Gravar(atual);
    }

    public override void _Notification(int what)
    {
        if (what == NotificationWMCloseRequest && _ativo()) Gravar(_estado());
    }

    /// <summary>Grava agora. Escreve num temporário e renomeia, para um fechamento no meio não corromper o save.</summary>
    public bool Gravar(EstadoJogo estado)
    {
        _desdeGravacao = 0;
        _gravado = estado;
        var texto = Save.Serializar(estado);
        if (texto == _textoGravado) return true;
        GuardarRecusado();
        using (var arquivo = FileAccess.Open(CaminhoTemporario, FileAccess.ModeFlags.Write))
        {
            if (arquivo is null)
            {
                GD.PushWarning($"Save: não deu para gravar {CaminhoTemporario} ({FileAccess.GetOpenError()}).");
                return false;
            }
            arquivo.StoreString(texto);
        }
        var erro = DirAccess.RenameAbsolute(ProjectSettings.GlobalizePath(CaminhoTemporario), ProjectSettings.GlobalizePath(Caminho));
        if (erro != Error.Ok)
        {
            GD.PushWarning($"Save: não deu para trocar o save ({erro}).");
            return false;
        }
        _textoGravado = texto;
        return true;
    }

    /// <summary>Antes da primeira gravação, um save que o jogo recusou vai para o lado em vez de ser perdido.</summary>
    void GuardarRecusado()
    {
        if (_recusadoGuardado) return;
        _recusadoGuardado = true;
        if (Ler() is not { Aceito: false }) return;
        var erro = DirAccess.RenameAbsolute(ProjectSettings.GlobalizePath(Caminho), ProjectSettings.GlobalizePath(CaminhoRecusado));
        if (erro != Error.Ok) GD.PushWarning($"Save: não deu para guardar o save recusado ({erro}).");
    }
}
