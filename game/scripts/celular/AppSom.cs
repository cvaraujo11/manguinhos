using Godot;

namespace Manguinhos.Jogo;

/// <summary>
/// Som: o player de música do celular. Toca as faixas de assets/musica/faixas.json, que só entram com licença de uso
/// comercial (assets/musica/LICENCAS.md). A música segue tocando com o celular guardado e na troca de cena.
/// </summary>
public sealed class AppSom : AppCelular
{
    public override string Id => "som";
    public override string Nome => "Som";
    public override string Icone => "speaker-max";
    public override Color Cor => Color.FromHtml("#8A5CB8");

    public override void Montar(VBoxContainer corpo, ContextoCelular c)
    {
        corpo.AddChild(TemaCelular.Rotulo("Som", 22));
        if (c.Musica is not { } m || m.Faixas.Count == 0)
        {
            corpo.AddChild(TemaCelular.Rotulo("Nenhuma música no celular ainda.", 15, TemaCelular.TextoSuave));
            return;
        }

        var faixa = m.Faixas[m.Atual];
        var capa = new VBoxContainer();
        capa.AddThemeConstantOverride("separation", 6);
        capa.AddChild(TemaCelular.Rotulo(faixa.Titulo, 19));
        capa.AddChild(TemaCelular.Rotulo(faixa.Artista, 15, TemaCelular.TextoSuave));
        var (pos, dur) = m.Progresso();
        var barra = new ProgressBar { MinValue = 0, MaxValue = dur > 0 ? dur : 1, Value = pos, ShowPercentage = false, CustomMinimumSize = new Vector2(0, 6) };
        capa.AddChild(barra);
        var tempo = TemaCelular.Rotulo($"{Tempo(pos)} / {Tempo(dur)}", 13, TemaCelular.TextoSuave);
        capa.AddChild(tempo);
        var relogio = new Timer { WaitTime = 0.25, Autostart = true };
        relogio.Timeout += () =>
        {
            var (p, d) = m.Progresso();
            barra.MaxValue = d > 0 ? d : 1;
            barra.Value = p;
            tempo.Text = $"{Tempo(p)} / {Tempo(d)}";
        };
        capa.AddChild(relogio);

        var controles = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center };
        controles.AddThemeConstantOverride("separation", 10);
        controles.AddChild(TemaCelular.Botao("⏮", () => { m.Anterior(); c.Redesenhar(); }, quebrar: false));
        controles.AddChild(TemaCelular.BotaoPrincipal(m.Tocando ? "Pausar" : "Tocar", () => { m.Alternar(); c.Redesenhar(); }));
        controles.AddChild(TemaCelular.Botao("⏭", () => { m.Proxima(); c.Redesenhar(); }, quebrar: false));
        capa.AddChild(controles);
        corpo.AddChild(TemaCelular.EmCartao(capa));

        corpo.AddChild(TemaCelular.Rotulo("Faixas", 17));
        for (var i = 0; i < m.Faixas.Count; i++)
        {
            var f = m.Faixas[i];
            var indice = i;
            var atual = i == m.Atual;
            corpo.AddChild(TemaCelular.Botao($"{(atual && m.Tocando ? "♪ " : "")}{f.Titulo} · {f.Artista}", () => { m.Tocar(indice); c.Redesenhar(); }));
        }

        corpo.AddChild(TemaCelular.Rotulo("Créditos", 15));
        foreach (var f in m.Faixas)
            corpo.AddChild(TemaCelular.Rotulo($"{f.Titulo} · {f.Artista} · {f.Licenca}. {f.Credito}", 12, TemaCelular.TextoSuave));
    }

    static string Tempo(double s) => $"{(int)s / 60}:{(int)s % 60:00}";
}
