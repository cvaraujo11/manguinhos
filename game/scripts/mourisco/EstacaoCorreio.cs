using System;
using System.Linq;
using Godot;
using Manguinhos.Motor;

namespace Manguinhos.Jogo;

public partial class Estacao
{
    Janela _janCorreio = null!;
    TabBar _abasCorreio = null!;
    VBoxContainer _listaCorreio = null!;
    VBoxContainer _detalheCorreio = null!;
    OptionButton _filtroCorreio = null!;
    Label _resumoCorreio = null!, _seloCorreio = null!;
    string? _emailSelecionado, _chamadoSelecionado, _assinaturaCorreio;
    ResultadoRotina? _resultadoChamado;

    static bool EmailDoDesktop(Mensagem m) => m.De != AppPapo.RemetenteMae;
    static string HoraDesktop(int minuto) => $"dia {minuto / 1440 + 1} · {minuto % 1440 / 60:00}:{minuto % 60:00}";
    static string SituacaoDesktop(EstadoChamado estado) => estado switch
    {
        EstadoChamado.Aberto => "Novo", EstadoChamado.EmAndamento => "Com você",
        EstadoChamado.Resolvido => "Resolvido", EstadoChamado.Recusado => "Recusado", _ => "Vencido",
    };

    void MontarCorreioDesktop()
    {
        _janCorreio = NovaJanela("Correio e chamados", new Vector2(170, 8), new Vector2(900, 475));
        var c = _janCorreio.Conteudo;
        _abasCorreio = new TabBar { Name = "AbasCorreio" };
        _abasCorreio.AddTab("Caixa de entrada");
        _abasCorreio.AddTab("Chamados");
        _abasCorreio.TabChanged += _ => { _resultadoChamado = null; AtualizarCorreioDesktop(forcar: true); };
        c.AddChild(_abasCorreio);
        var linha = new HSplitContainer { SizeFlagsVertical = Control.SizeFlags.ExpandFill, SplitOffsets = new[] { 270 } };
        c.AddChild(linha);
        var esquerda = new VBoxContainer { CustomMinimumSize = new Vector2(240, 0) };
        linha.AddChild(esquerda);
        _resumoCorreio = TextoDesktop("");
        esquerda.AddChild(_resumoCorreio);
        _filtroCorreio = new OptionButton();
        foreach (var nome in new[] { "Todos os chamados", "Novos", "Com você", "Resolvidos", "Vencidos", "Recusados" }) _filtroCorreio.AddItem(nome);
        _filtroCorreio.ItemSelected += _ => AtualizarCorreioDesktop(forcar: true);
        esquerda.AddChild(_filtroCorreio);
        var rolagemLista = new ScrollContainer { HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled, SizeFlagsVertical = Control.SizeFlags.ExpandFill };
        esquerda.AddChild(rolagemLista);
        _listaCorreio = new VBoxContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        _listaCorreio.AddThemeConstantOverride("separation", 6);
        rolagemLista.AddChild(_listaCorreio);
        var rolagem = new ScrollContainer { HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled, SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        linha.AddChild(rolagem);
        _detalheCorreio = new VBoxContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        _detalheCorreio.AddThemeConstantOverride("separation", 14);
        rolagem.AddChild(_detalheCorreio);
        _janCorreio.Visible = false;
        var botao = AppNoDash("mail-unread", _janCorreio, () => AtualizarCorreioDesktop(forcar: true));
        _seloCorreio = new Label { HorizontalAlignment = HorizontalAlignment.Center, MouseFilter = Control.MouseFilterEnum.Ignore };
        _seloCorreio.AddThemeFontSizeOverride("font_size", 11);
        _seloCorreio.AddThemeColorOverride("font_color", Colors.White);
        _seloCorreio.AddThemeStyleboxOverride("normal", TemaMourisco.Caixa(Color.FromHtml("#a3452e"), 8, 4, 1));
        botao.AddChild(_seloCorreio);
        _seloCorreio.SetAnchorsPreset(Control.LayoutPreset.TopRight);
        _seloCorreio.OffsetLeft = -20;
        _seloCorreio.OffsetRight = 3;
        _seloCorreio.OffsetTop = -4;
    }

    bool FiltrarChamado(Chamado c) => _filtroCorreio.Selected switch
    {
        1 => c.Estado == EstadoChamado.Aberto, 2 => c.Estado == EstadoChamado.EmAndamento,
        3 => c.Estado == EstadoChamado.Resolvido, 4 => c.Estado == EstadoChamado.Expirado,
        5 => c.Estado == EstadoChamado.Recusado, _ => true,
    };

    void AtualizarCorreioDesktop(bool forcar = false)
    {
        if (_listaCorreio is null) return;
        var dia = Partida.Atual.Dia;
        var r = dia.Rotina;
        if (!ContaConectada)
        {
            _seloCorreio.Visible = false;
            _assinaturaCorreio = null;
            _resumoCorreio.Text = "Sessão visitante";
            LimparDesktop(_listaCorreio);
            LimparDesktop(_detalheCorreio);
            _detalheCorreio.AddChild(TextoDesktop("Entre com sua conta no painel superior para consultar suas mensagens e chamados.", true));
            return;
        }
        var naoLidas = r.Caixa.Count(m => EmailDoDesktop(m) && !m.Lida);
        _seloCorreio.Text = naoLidas > 99 ? "99+" : naoLidas.ToString();
        _seloCorreio.Visible = naoLidas > 0;
        var assinatura = $"{r.ChamadoFixado}:{_abasCorreio.CurrentTab}:{_filtroCorreio.Selected}:{_emailSelecionado}:{_chamadoSelecionado}:{_resultadoChamado?.Saida}:" +
            string.Join(';', r.Caixa.Select(m => $"{m.Id}:{m.Lida}")) + string.Join(';', r.Chamados.Select(c => $"{c.Id}:{c.Estado}"));
        if (!forcar && assinatura == _assinaturaCorreio) return;
        _assinaturaCorreio = assinatura;
        _filtroCorreio.Visible = _abasCorreio.CurrentTab == 1;
        LimparDesktop(_listaCorreio);
        LimparDesktop(_detalheCorreio);
        if (_abasCorreio.CurrentTab == 0)
        {
            var mensagens = r.Caixa.Where(EmailDoDesktop).Reverse().ToList();
            _resumoCorreio.Text = $"{mensagens.Count} e-mail(s) · {naoLidas} não lido(s)";
            foreach (var m in mensagens)
            {
                var id = m.Id;
                var b = LinhaCorreioDesktop($"{(m.Lida ? "" : "● ")}{m.De}\n{m.Assunto}", m.Id == _emailSelecionado, () => { _emailSelecionado = id; AtualizarCorreioDesktop(forcar: true); });
                b.TooltipText = $"{m.Assunto}\n{HoraDesktop(m.Minuto)}";
            }
            var aberta = mensagens.FirstOrDefault(m => m.Id == _emailSelecionado);
            if (aberta is null) { _detalheCorreio.AddChild(TextoDesktop(mensagens.Count == 0 ? "Nenhum e-mail por enquanto." : "Selecione uma mensagem para ler.", true)); return; }
            _detalheCorreio.AddChild(TextoDesktop(aberta.Assunto));
            _detalheCorreio.AddChild(TextoDesktop($"{aberta.De}\n{HoraDesktop(aberta.Minuto)}", true));
            _detalheCorreio.AddChild(TextoDesktop(aberta.Corpo));
            AdicionarReferenciasInterativas(_detalheCorreio, aberta.Corpo, _janCorreio);
            if (aberta.Link is { } link && WebSimulada.Endereco(link.Url, out _))
            {
                var botao = Botao(_detalheCorreio, link.Rotulo, () =>
                {
                    RegistrarOrigemIntegracao(_janCorreio);
                    AbrirAplicativo(_janNavegador, null);
                    NavegarWeb(link.Url);
                }, sugerido: true);
                botao.TooltipText = link.Url;
                botao.SizeFlagsHorizontal = Control.SizeFlags.ShrinkBegin;
            }
            if (!aberta.Lida)
            {
                var id = aberta.Id;
                Callable.From(() => dia.Ler(id)).CallDeferred();
            }
        }
        else
        {
            var chamados = r.Chamados.Where(FiltrarChamado).Reverse().ToList();
            _resumoCorreio.Text = $"{r.Chamados.Count(c => c.Pendente)} pendente(s) · {r.Chamados.Count(c => c.Estado == EstadoChamado.Resolvido)} resolvido(s)";
            foreach (var chamado in chamados)
            {
                var id = chamado.Id;
                var marca = r.ChamadoFixado == id ? "Fixado · " : "";
                var b = LinhaCorreioDesktop($"{marca}{SituacaoDesktop(chamado.Estado)} · {chamado.Cliente}\n{chamado.Titulo}", chamado.Id == _chamadoSelecionado, () => { _chamadoSelecionado = id; _resultadoChamado = null; AtualizarCorreioDesktop(forcar: true); });
                b.TooltipText = $"{chamado.Titulo}\nPrazo: {HoraDesktop(chamado.Prazo)}";
            }
            var aberto = chamados.FirstOrDefault(c => c.Id == _chamadoSelecionado);
            if (aberto is null) { _detalheCorreio.AddChild(TextoDesktop(chamados.Count == 0 ? "Nenhum chamado neste filtro." : "Selecione um chamado para ver os detalhes.", true)); return; }
            MontarChamadoDesktop(aberto);
        }
    }

    Button LinhaCorreioDesktop(string texto, bool selecionada, Action aoSelecionar)
    {
        var b = new Button
        {
            Text = texto, Alignment = HorizontalAlignment.Left, AutowrapMode = TextServer.AutowrapMode.WordSmart,
            SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
        };
        var caixa = TemaMourisco.Caixa(selecionada ? new Color(_cores.Destaque, .18f) : _cores.FundoVista, 7, 10, 12);
        caixa.BorderColor = selecionada ? _cores.TextoDestaque : _cores.Borda;
        caixa.SetBorderWidthAll(1);
        b.AddThemeStyleboxOverride("normal", caixa);
        b.Pressed += aoSelecionar;
        _listaCorreio.AddChild(b);
        return b;
    }

    void MontarChamadoDesktop(Chamado c)
    {
        var detalhe = _detalheCorreio;
        detalhe.AddChild(TextoDesktop(c.Cliente, true));
        detalhe.AddChild(TextoDesktop(c.Titulo));
        detalhe.AddChild(TextoDesktop($"{SituacaoDesktop(c.Estado)}\nPrazo: {HoraDesktop(c.Prazo)}" + (c.Pendente ? $" · +{c.Experiencia} XP" : ""), true));
        detalhe.AddChild(TextoDesktop(c.Descricao));
        AdicionarReferenciasInterativas(detalhe, c.Descricao, _janCorreio);
        if (c.Estado == EstadoChamado.Aberto)
        {
            detalhe.AddChild(TextoDesktop(Dia.AvisoOferta, true));
            Botao(detalhe, "Assumir chamado", () => { _resultadoChamado = Partida.Atual.Dia.Aceitar(c.Id); AtualizarCorreioDesktop(forcar: true); }, sugerido: true);
            detalhe.AddChild(Menu.BotaoRecusar(() =>
            {
                _filtroCorreio.Select(5);
                _resultadoChamado = Partida.Atual.Dia.Recusar(c.Id);
                AtualizarCorreioDesktop(forcar: true);
            }));
        }
        if (c.Estado == EstadoChamado.EmAndamento)
        {
            var dia = Partida.Atual.Dia;
            var fixado = dia.Rotina.ChamadoFixado == c.Id;
            Botao(detalhe, fixado ? "Desafixar da tela" : "Fixar na tela", () => dia.Fixar(fixado ? null : c.Id));
            Botao(detalhe, "Comprovar solução", () =>
            {
                _resultadoChamado = Partida.Atual.Dia.Concluir(c.Id);
                if (!_resultadoChamado.Aceita) Aplicar(new Acao.ComentarRecusa(c.Requisito));
                AtualizarCorreioDesktop(forcar: true);
            }, sugerido: true);
        }
        if (c.Estado != EstadoChamado.Expirado && _resultadoChamado is { } resultado)
        {
            var retorno = TextoDesktop(resultado.Saida);
            retorno.AddThemeColorOverride("font_color", resultado.Aceita ? _cores.Sucesso : _cores.Alerta);
            detalhe.AddChild(retorno);
        }
        var acoesCobra = new HFlowContainer();
        acoesCobra.AddThemeConstantOverride("h_separation", 6);
        detalhe.AddChild(acoesCobra);
        Botao(acoesCobra, "Conversar com a Cobra", () => { RegistrarOrigemIntegracao(_janCorreio); AbrirPapo(AppPapo.Cobra); });
        Botao(acoesCobra, "Compartilhar com a Cobra", () => AbrirModalCompartilharCobra(new ContextoDiagnostico(
            "Chamado", Computador, null, $"{c.Cliente} · {c.Titulo} ({SituacaoDesktop(c.Estado)}): {c.Descricao}", c.Id, ValidadeDiagnosticoAtual()), _janCorreio));
    }
}
