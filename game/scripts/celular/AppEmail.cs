using System.Linq;
using Godot;
using Manguinhos.Motor;

namespace Manguinhos.Jogo;

/// <summary>E-mail: a caixa de entrada da <see cref="Rotina"/>. As mensagens da mãe vão para o Papo.</summary>
public sealed class AppEmail : AppCelular
{
    string? _aberta;
    string? _abertaInvalida;
    int _versaoMontagem;
    bool _copiado;

    public override string Id => "email";
    public override string Nome => "E-mail";
    public override string Icone => "mail-unread";
    public override Color Cor => TemaCelular.Destaque;
    public override Color CorSelo => TemaCelular.Destaque;
    public override string DescricaoSelo(int qtd) => qtd == 1 ? "1 não lida" : $"{qtd} não lidas";

    static bool EhEmail(Mensagem m) => m.De != AppPapo.RemetenteMae;

    public override int Selo(ContextoCelular c) => c.Dia?.Rotina.Caixa.Count(m => EhEmail(m) && !m.Lida) ?? 0;

    public override bool EmDetalhe => _aberta is not null;

    public override string? DetalheSessao() => _aberta;

    public override string? ResumoSessao(ContextoCelular c)
    {
        if (_aberta is null || c.Dia?.Rotina.Caixa.FirstOrDefault(m => EhEmail(m) && m.Id == _aberta) is not { } m)
            return "Caixa de entrada";
        return m.Assunto;
    }

    public override void AoOcultar() => _versaoMontagem++;

    public override void LimparSessao()
    {
        _versaoMontagem++;
        _aberta = null;
        _abertaInvalida = null;
        _copiado = false;
    }

    public override bool Voltar()
    {
        if (_aberta is null && _abertaInvalida is null) return false;
        _versaoMontagem++;
        _aberta = null;
        _abertaInvalida = null;
        _copiado = false;
        return true;
    }

    public override void Focar(string? detalhe)
    {
        _versaoMontagem++;
        _aberta = string.IsNullOrEmpty(detalhe) ? null : detalhe;
        _abertaInvalida = null;
        _copiado = false;
    }

    public override void Montar(VBoxContainer corpo, ContextoCelular c)
    {
        var versao = ++_versaoMontagem;
        if (c.Dia is not { } dia) return;
        var caixa = dia.Rotina.Caixa.Where(EhEmail).ToList();
        if (_aberta is not null && caixa.FirstOrDefault(m => m.Id == _aberta) is { } aberta)
        {
            if (c.TemOrigem?.Invoke() == true)
                corpo.AddChild(TemaCelular.Botao($"‹ Voltar para {c.RotuloOrigem?.Invoke() ?? "anterior"}", () => c.VoltarOrigem?.Invoke(), quebrar: false));
            corpo.AddChild(TemaCelular.Rotulo(aberta.Assunto, 20));
            corpo.AddChild(TemaCelular.Rotulo($"{aberta.De} · {TemaCelular.Hora(aberta.Minuto)}", 13, TemaCelular.TextoSuave));
            corpo.AddChild(TemaCelular.EmCartao(TemaCelular.Rotulo(aberta.Corpo, 15)));
            if (aberta.Link is { } link)
            {
                var boxLink = new VBoxContainer();
                boxLink.AddThemeConstantOverride("separation", 6);
                boxLink.AddChild(TemaCelular.Rotulo(link.Rotulo, 14, TemaCelular.Destaque));
                boxLink.AddChild(TemaCelular.Rotulo(link.Url, 13, TemaCelular.Texto));
                boxLink.AddChild(TemaCelular.Rotulo("Abra este endereço no navegador de uma estação.", 12, TemaCelular.TextoSuave));
                var url = link.Url;
                boxLink.AddChild(TemaCelular.Botao(_copiado ? "Endereço copiado" : "Copiar endereço", () =>
                {
                    DisplayServer.ClipboardSet(url);
                    _copiado = true;
                    c.Redesenhar();
                }, quebrar: false));
                corpo.AddChild(TemaCelular.EmCartao(boxLink, TemaCelular.DestaqueClaro));
            }
            if (!aberta.Lida && (c.CelularVisivel?.Invoke() ?? true))
            {
                var id = aberta.Id;
                Callable.From(() =>
                {
                    if (versao != _versaoMontagem || _aberta != id || !(c.CelularVisivel?.Invoke() ?? true)) return;
                    dia.Ler(id);
                }).CallDeferred();
            }
            return;
        }
        if (_aberta is not null)
        {
            _abertaInvalida = _aberta;
            _aberta = null;
        }
        var naoLidas = caixa.Count(m => !m.Lida);
        corpo.AddChild(TemaCelular.Rotulo("Caixa de entrada", 22));
        corpo.AddChild(TemaCelular.Rotulo(naoLidas == 0 ? "Tudo lido." : $"{naoLidas} não lida{(naoLidas == 1 ? "" : "s")}", 14, TemaCelular.TextoSuave));
        if (_abertaInvalida is not null)
        {
            var aviso = new VBoxContainer();
            aviso.AddThemeConstantOverride("separation", 4);
            aviso.AddChild(TemaCelular.Rotulo("E-mail indisponível.", 14, TemaCelular.Texto));
            aviso.AddChild(TemaCelular.Rotulo("A mensagem solicitada não está mais na caixa de entrada.", 13, TemaCelular.TextoSuave));
            aviso.AddChild(TemaCelular.Botao("Voltar à caixa de entrada", () => { _abertaInvalida = null; c.Redesenhar(); }, quebrar: false));
            corpo.AddChild(TemaCelular.EmCartao(aviso, TemaCelular.AvisoClaro));
        }
        if (caixa.Count == 0) corpo.AddChild(TemaCelular.Rotulo("Nenhum e-mail por enquanto.", 15, TemaCelular.TextoSuave));
        foreach (var m in Enumerable.Reverse(caixa))
        {
            var id = m.Id;
            var b = TemaCelular.Botao($"{m.De} · {TemaCelular.Hora(m.Minuto)}\n{m.Assunto}", () => { _aberta = id; _abertaInvalida = null; _copiado = false; c.Redesenhar(); });
            b.Name = "Email_" + id;
            b.TooltipText = m.Lida ? m.Assunto : $"Não lida · {m.Assunto}";
            if (!m.Lida)
            {
                b.AddThemeColorOverride("font_color", TemaCelular.Destaque.Darkened(0.2f));
                var estilo = TemaCelular.Caixa(TemaCelular.Cartao, 12, 10, TemaCelular.Linha);
                estilo.ContentMarginRight = 76;
                b.AddThemeStyleboxOverride("normal", estilo);
                var estiloHover = TemaCelular.Caixa(TemaCelular.DestaqueClaro, 12, 10, TemaCelular.Linha);
                estiloHover.ContentMarginRight = 76;
                b.AddThemeStyleboxOverride("hover", estiloHover);
                var pilula = TemaCelular.Pilula("Não lida", TemaCelular.Destaque, TemaCelular.Branco, 11);
                pilula.SetAnchorsPreset(Control.LayoutPreset.TopRight);
                pilula.GrowHorizontal = Control.GrowDirection.Begin;
                pilula.OffsetRight = -8;
                pilula.OffsetTop = 8;
                b.AddChild(pilula);
            }
            corpo.AddChild(b);
        }
    }
}
