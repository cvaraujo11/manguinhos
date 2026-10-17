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
        var t = TemaMourisco.EscuroPadrao;
        var painel = new PanelContainer { Theme = t.Montar(15), MouseFilter = Control.MouseFilterEnum.Ignore, Position = new Vector2(16, 16) };
        painel.AddThemeStyleboxOverride("panel", CaixaHud(t.FundoJanela, t.Borda));
        AddChild(painel);
        var coluna = new VBoxContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
        coluna.AddThemeConstantOverride("separation", 4);
        painel.AddChild(coluna);

        _relogio = Paleta.Rotulo("", t.Texto, 19, Paleta.AdwaitaMono);
        coluna.AddChild(_relogio);
        _nivel = Paleta.Rotulo("", new Color(1, 1, 1, 0.78f), 14, Paleta.AdwaitaSans);
        coluna.AddChild(_nivel);
        _experiencia = new ProgressBar { MaxValue = Rotina.ExperienciaPorNivel, ShowPercentage = false, CustomMinimumSize = new Vector2(220, 6), MouseFilter = Control.MouseFilterEnum.Ignore };
        _experiencia.AddThemeStyleboxOverride("background", TemaMourisco.Caixa(t.Botao, 3));
        _experiencia.AddThemeStyleboxOverride("fill", TemaMourisco.Caixa(t.Destaque, 3));
        coluna.AddChild(_experiencia);
        _reputacao = Paleta.Rotulo("", new Color(1, 1, 1, 0.78f), 14, Paleta.AdwaitaSans);
        coluna.AddChild(_reputacao);

        _avisos = new VBoxContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
        _avisos.AddThemeConstantOverride("separation", 8);
        _avisos.SetAnchorsPreset(Control.LayoutPreset.TopRight);
        _avisos.OffsetLeft = -380;
        _avisos.OffsetRight = -16;
        _avisos.OffsetTop = 16;
        AddChild(_avisos);
    }

    static StyleBoxFlat CaixaHud(Color fundo, Color borda, int espessuraBorda = 1)
    {
        var s = TemaMourisco.Caixa(new Color(fundo, 0.9f), TemaMourisco.RaioJanela, 14, 10);
        s.BorderColor = borda;
        s.SetBorderWidthAll(espessuraBorda);
        s.ShadowColor = new Color(0, 0, 0, 0.35f);
        s.ShadowSize = 8;
        s.ShadowOffset = new Vector2(0, 2);
        return s;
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
        var t = TemaMourisco.EscuroPadrao;
        var caixa = new PanelContainer { Theme = t.Montar(15), MouseFilter = Control.MouseFilterEnum.Ignore };
        caixa.AddThemeStyleboxOverride("panel", CaixaHud(t.FundoJanela, cor, 2));
        var coluna = new VBoxContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
        coluna.AddThemeConstantOverride("separation", 3);
        coluna.AddChild(Paleta.Rotulo(titulo, cor, 15, Paleta.AdwaitaSansNegrito));
        coluna.AddChild(Paleta.Rotulo(texto, t.Texto, 14, Paleta.AdwaitaSans));
        caixa.AddChild(coluna);
        _avisos.AddChild(caixa);
        GetTree().CreateTimer(SegundosAviso).Timeout += () => { if (IsInstanceValid(caixa)) caixa.QueueFree(); };
    }
}
