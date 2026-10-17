using System.Linq;
using Godot;
using Manguinhos.Motor;

namespace Manguinhos.Jogo;

/// <summary>
/// Painel do canto superior esquerdo (relógio, nível, experiência, reputação) e avisos no canto superior direito,
/// como no IT Specialist Simulator. Só mostra o estado da <see cref="Rotina"/>; não decide nada.
/// </summary>
public partial class Hud : CanvasLayer
{
    const double SegundosAviso = 6;

    Label _relogio = null!;
    Label _nivel = null!;
    ProgressBar _experiencia = null!;
    Label _reputacao = null!;
    VBoxContainer _avisos = null!;

    public override void _Ready()
    {
        Layer = 4;
        var painel = new PanelContainer { Theme = Paleta.Tema(16), MouseFilter = Control.MouseFilterEnum.Ignore, Position = new Vector2(16, 16) };
        painel.AddThemeStyleboxOverride("panel", Paleta.Caixa(new Color(Paleta.FundoEstacao, 0.85f), Paleta.FosforoApagado, 12, 8));
        AddChild(painel);
        var coluna = new VBoxContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
        coluna.AddThemeConstantOverride("separation", 4);
        painel.AddChild(coluna);

        _relogio = Paleta.Rotulo("", Paleta.Fosforo, 20, Paleta.Mono);
        coluna.AddChild(_relogio);
        _nivel = Paleta.Rotulo("", Paleta.RebocoGasto, 15);
        coluna.AddChild(_nivel);
        _experiencia = new ProgressBar { MaxValue = Rotina.ExperienciaPorNivel, ShowPercentage = false, CustomMinimumSize = new Vector2(220, 8), MouseFilter = Control.MouseFilterEnum.Ignore };
        _experiencia.AddThemeStyleboxOverride("background", Paleta.Caixa(new Color(Paleta.RebocoGasto, 0.15f), null, 0, 3));
        _experiencia.AddThemeStyleboxOverride("fill", Paleta.Caixa(Paleta.AmbarAlerta, null, 0, 3));
        coluna.AddChild(_experiencia);
        _reputacao = Paleta.Rotulo("", Paleta.RebocoGasto, 15);
        coluna.AddChild(_reputacao);

        _avisos = new VBoxContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
        _avisos.AddThemeConstantOverride("separation", 8);
        _avisos.SetAnchorsPreset(Control.LayoutPreset.TopRight);
        _avisos.OffsetLeft = -380;
        _avisos.OffsetRight = -16;
        _avisos.OffsetTop = 16;
        AddChild(_avisos);
    }

    public void Mostrar(Rotina r)
    {
        _relogio.Text = r.Relogio;
        _nivel.Text = $"Nível {r.Nivel} · {r.Experiencia % Rotina.ExperienciaPorNivel}/{Rotina.ExperienciaPorNivel} exp.";
        _experiencia.Value = r.Experiencia % Rotina.ExperienciaPorNivel;
        var pendentes = r.Chamados.Count(c => c.Pendente);
        _reputacao.Text = $"Reputação {r.Reputacao}%"
            + (pendentes > 0 ? $" · {pendentes} chamado{(pendentes > 1 ? "s" : "")}" : "")
            + (r.NaoLidas > 0 ? $" · {r.NaoLidas} não lida{(r.NaoLidas > 1 ? "s" : "")}" : "");
    }

    /// <summary>Aviso que some sozinho, como a notificação "Nova oferta de emprego" do IT.</summary>
    public void Avisar(string titulo, string texto, Color cor)
    {
        var caixa = new PanelContainer { Theme = Paleta.Tema(15), MouseFilter = Control.MouseFilterEnum.Ignore };
        caixa.AddThemeStyleboxOverride("panel", Paleta.Caixa(new Color(Paleta.FundoEstacao, 0.92f), cor, 12, 8));
        var coluna = new VBoxContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
        coluna.AddChild(Paleta.Rotulo(titulo, cor, 16));
        coluna.AddChild(Paleta.Rotulo(texto, Paleta.RebocoGasto, 15));
        caixa.AddChild(coluna);
        _avisos.AddChild(caixa);
        GetTree().CreateTimer(SegundosAviso).Timeout += () => { if (IsInstanceValid(caixa)) caixa.QueueFree(); };
    }
}
