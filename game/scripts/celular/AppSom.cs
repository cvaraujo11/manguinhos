using Godot;

namespace Manguinhos.Jogo;

/// <summary>
/// Som: player de música do celular e configurações independentes de som e vibração dos alertas.
/// A música segue tocando com o celular guardado e na troca de cena.
/// </summary>
public sealed class AppSom : AppCelular
{
    public override string Id => "som";
    public override string Nome => "Som";
    public override string Icone => "speaker-max";
    public override Color Cor => Color.FromHtml("#8A5CB8");

    public override string? ResumoSessao(ContextoCelular c)
    {
        if (c.Musica is { Faixas.Count: > 0 } m)
            return $"{(m.Tocando ? "Tocando" : "Pausado")} · {m.Faixas[m.Atual].Titulo}";
        return "Alertas e som";
    }

    public override void Montar(VBoxContainer corpo, ContextoCelular c)
    {
        corpo.AddChild(TemaCelular.Rotulo("Som", 22));

        // Preferências independentes dos alertas do celular (mesma fonte de verdade de Opcoes).
        var alertas = new VBoxContainer { Name = "AlertasCelular" };
        alertas.AddThemeConstantOverride("separation", 6);
        alertas.AddChild(TemaCelular.Rotulo("Alertas do celular", 17));

        var chkSom = new CheckButton
        {
            Name = "ToggleSomCelular",
            Text = "Som de alerta",
            ButtonPressed = Opcoes.Atual.SomCelular,
            FocusMode = Control.FocusModeEnum.All,
            TooltipText = "Ativa ou silencia o som dos novos avisos do celular (não afeta a música).",
        };
        chkSom.Toggled += ligado =>
        {
            Opcoes.Atual.SomCelular = ligado;
            Opcoes.Salvar();
            c.Redesenhar();
        };
        alertas.AddChild(chkSom);

        var chkVibracao = new CheckButton
        {
            Name = "ToggleVibracaoCelular",
            Text = "Vibração",
            ButtonPressed = Opcoes.Atual.VibracaoCelular,
            FocusMode = Control.FocusModeEnum.All,
            TooltipText = "Ativa ou desativa a vibração e o pulso visual de novos avisos.",
        };
        chkVibracao.Toggled += ligado =>
        {
            Opcoes.Atual.VibracaoCelular = ligado;
            Opcoes.Salvar();
            c.Redesenhar();
        };
        alertas.AddChild(chkVibracao);

        alertas.AddChild(TemaCelular.Rotulo(VibracaoCelular.StatusPlataforma(), 12, TemaCelular.TextoSuave));
        var resumoEstado = $"Som: {(Opcoes.Atual.SomCelular ? "ativo" : "silenciado")} · Vibração: {(Opcoes.Atual.VibracaoCelular ? "ativa" : "desativada")}";
        alertas.AddChild(TemaCelular.Rotulo(resumoEstado, 12, TemaCelular.Texto));
        alertas.AddChild(TemaCelular.Botao("Testar alerta", () =>
        {
            c.SolicitarPulsoAlerta?.Invoke();
            c.Redesenhar();
        }, quebrar: false));
        corpo.AddChild(TemaCelular.EmCartao(alertas));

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
            if (!GodotObject.IsInstanceValid(barra) || !GodotObject.IsInstanceValid(tempo)) return;
            var (p, d) = m.Progresso();
            barra.MaxValue = d > 0 ? d : 1;
            barra.Value = p;
            tempo.Text = $"{Tempo(p)} / {Tempo(d)}";
        };
        capa.AddChild(relogio);

        var controles = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center };
        controles.AddThemeConstantOverride("separation", 10);
        var btnAnt = TemaCelular.Botao("", () => { m.Anterior(); c.Redesenhar(); }, quebrar: false);
        btnAnt.Name = "MusicaAnterior";
        btnAnt.Icon = Paleta.Icone("arrow-left");
        btnAnt.IconAlignment = HorizontalAlignment.Center;
        btnAnt.CustomMinimumSize = new Vector2(44, 40);
        btnAnt.TooltipText = "Faixa anterior";
        btnAnt.AddThemeConstantOverride("icon_max_width", 18);
        btnAnt.AddThemeColorOverride("icon_normal_color", TemaCelular.Texto);
        btnAnt.AddThemeColorOverride("icon_hover_color", TemaCelular.Destaque);
        btnAnt.AddThemeColorOverride("icon_pressed_color", TemaCelular.Destaque);
        controles.AddChild(btnAnt);
        controles.AddChild(TemaCelular.BotaoPrincipal(m.Tocando ? "Pausar" : "Tocar", () => { m.Alternar(); c.Redesenhar(); }));
        var btnProx = TemaCelular.Botao("", () => { m.Proxima(); c.Redesenhar(); }, quebrar: false);
        btnProx.Name = "MusicaProxima";
        btnProx.Icon = Paleta.Icone("arrow-right");
        btnProx.IconAlignment = HorizontalAlignment.Center;
        btnProx.CustomMinimumSize = new Vector2(44, 40);
        btnProx.TooltipText = "Próxima faixa";
        btnProx.AddThemeConstantOverride("icon_max_width", 18);
        btnProx.AddThemeColorOverride("icon_normal_color", TemaCelular.Texto);
        btnProx.AddThemeColorOverride("icon_hover_color", TemaCelular.Destaque);
        btnProx.AddThemeColorOverride("icon_pressed_color", TemaCelular.Destaque);
        controles.AddChild(btnProx);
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
