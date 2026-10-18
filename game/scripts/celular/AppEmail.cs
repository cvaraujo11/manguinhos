using System.Linq;
using Godot;
using Manguinhos.Motor;

namespace Manguinhos.Jogo;

/// <summary>E-mail: a caixa de entrada da <see cref="Rotina"/>. As mensagens da mãe vão para o Papo.</summary>
public sealed class AppEmail : AppCelular
{
    string? _aberta;

    public override string Id => "email";
    public override string Nome => "E-mail";
    public override string Icone => "mail-unread";
    public override Color Cor => TemaCelular.Destaque;

    static bool EhEmail(Mensagem m) => m.De != AppPapo.RemetenteMae;

    public override int Selo(ContextoCelular c) => c.Dia?.Rotina.Caixa.Count(m => EhEmail(m) && !m.Lida) ?? 0;

    public override bool Voltar()
    {
        if (_aberta is null) return false;
        _aberta = null;
        return true;
    }

    public override void Focar(string? detalhe) => _aberta = detalhe;

    public override void Montar(VBoxContainer corpo, ContextoCelular c)
    {
        if (c.Dia is not { } dia) return;
        var caixa = dia.Rotina.Caixa.Where(EhEmail).ToList();
        if (_aberta is not null && caixa.FirstOrDefault(m => m.Id == _aberta) is { } aberta)
        {
            corpo.AddChild(TemaCelular.Rotulo(aberta.Assunto, 21));
            corpo.AddChild(TemaCelular.Rotulo($"{aberta.De} · {TemaCelular.Hora(aberta.Minuto)}", 14, TemaCelular.TextoSuave));
            corpo.AddChild(TemaCelular.EmCartao(TemaCelular.Rotulo(aberta.Corpo, 15)));
            if (aberta.Link is { } link)
                corpo.AddChild(TemaCelular.EmCartao(TemaCelular.Rotulo($"{link.Rotulo}: {link.Url}\nAbra este endereço no navegador de uma estação.", 15)));
            if (!aberta.Lida)
            {
                var id = aberta.Id;
                Callable.From(() => dia.Ler(id)).CallDeferred();
            }
            return;
        }
        _aberta = null;
        var naoLidas = caixa.Count(m => !m.Lida);
        corpo.AddChild(TemaCelular.Rotulo("Caixa de entrada", 22));
        corpo.AddChild(TemaCelular.Rotulo(naoLidas == 0 ? "Tudo lido." : $"{naoLidas} não lida{(naoLidas == 1 ? "" : "s")}", 14, TemaCelular.TextoSuave));
        if (caixa.Count == 0) corpo.AddChild(TemaCelular.Rotulo("Nenhum e-mail por enquanto.", 15, TemaCelular.TextoSuave));
        foreach (var m in Enumerable.Reverse(caixa))
        {
            var id = m.Id;
            var b = TemaCelular.Botao($"{(m.Lida ? "" : "● ")}{m.De} · {TemaCelular.Hora(m.Minuto)}\n{m.Assunto}", () => { _aberta = id; c.Redesenhar(); });
            if (!m.Lida) b.AddThemeColorOverride("font_color", TemaCelular.Destaque.Darkened(0.3f));
            corpo.AddChild(b);
        }
    }
}
