using System.Collections.Generic;
using System.Linq;
using Godot;
using Manguinhos.Motor;

namespace Manguinhos.Jogo;

public partial class Estacao
{
    Label _contextoEstacao = null!;
    PanelContainer _painelContextoEstacao = null!;
    PanelContainer _painelSuperiorDesktop = null!;
    readonly Dictionary<Janela, Control> _focosJanelas = new();
    readonly List<Janela> _ordemFoco = new();

    void MontarContextoEstacao(Container pai)
    {
        _painelContextoEstacao = new PanelContainer();
        pai.AddChild(_painelContextoEstacao);
        _contextoEstacao = TextoDesktop("");
        _contextoEstacao.Name = "ContextoEstacao";
        _painelContextoEstacao.AddChild(_contextoEstacao);
    }

    string RotuloAlvo(Maquina m) => $"{(m.Id == Computador ? "Local" : "Remoto")}: {m.Nome} ({m.Ip})";

    void AtualizarPilula(OptionButton seletor, MaquinaId alvo)
    {
        var maquina = Homelab.DaMaquina(alvo);
        var nome = (alvo == Computador ? "" : "Remoto · ") + maquina.Nome;
        var completo = nome + " · " + maquina.Ip;
        var fonte = seletor.GetThemeFont("font");
        var disponivel = seletor.Size.X - 52;
        // Um IP cortado pode parecer um endereço válido de outra máquina.
        seletor.Text = fonte.GetStringSize(completo, fontSize: TemaMourisco.Corpo).X <= disponivel
            ? completo : nome;
        seletor.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;
        seletor.TooltipText = ContextoAlvo(alvo);
    }

    string ContextoAlvo(MaquinaId alvo)
    {
        var m = Homelab.DaMaquina(alvo);
        if (alvo == Computador) return $"Alvo local · {m.Nome} · {m.Ip}";
        var acesso = Computadores.Acessivel(Mundo, Computador, alvo) ? "acessível" : "sem acesso a partir desta estação";
        return $"Alvo remoto · {m.Nome} · {m.Ip} · {Computadores.Perfil(alvo).Instituicao} · {acesso}\nOrigem: {Homelab.DaMaquina(Computador).Nome}";
    }

    void AtualizarContextoEstacao()
    {
        if (_contextoEstacao is null) return;
        var perfil = Computadores.Perfil(Computador);
        var (link, rede) = RedeDesktop();
        var sessao = ContaConectada ? "Sua conta conectada" : "Sessão visitante";
        var estadoRede = rede ? "rede local disponível" : link ? "enlace com sinal; rede indisponível" : "sem sinal no cabo";
        _contextoEstacao.Text = $"Estação: {Homelab.DaMaquina(Computador).Nome} · {perfil.Instituicao} · {sessao} · Rede: {perfil.Rede} · {estadoRede}";
        _contextoEstacao.TooltipText = "Este é o computador físico em uso. Selecionar um alvo remoto no Terminal ou em Arquivos não muda a estação.";
        _painelContextoEstacao.AddThemeStyleboxOverride("panel", _cores.Lateral());
        foreach (var seletor in _seletores)
        {
            var alvo = seletor == _seletorMaquinaTerminal ? _maquina : _maquinaArquivos;
            AtualizarPilula(seletor, alvo);
        }
    }

    static IEnumerable<Control> Controles(Node raiz)
    {
        foreach (var filho in raiz.GetChildren())
        {
            if (filho is Control controle) yield return controle;
            foreach (var descendente in Controles(filho)) yield return descendente;
        }
    }

    static bool PodeFocar(Control c) => GodotObject.IsInstanceValid(c) && !c.IsQueuedForDeletion()
        && c.IsVisibleInTree() && c.FocusMode == Control.FocusModeEnum.All && c is not BaseButton { Disabled: true };

    void RestaurarFocoJanela(Janela j)
    {
        if (!Aberta || !j.IsVisibleInTree()) return;
        if (_focosJanelas.TryGetValue(j, out var anterior) && PodeFocar(anterior) && j.IsAncestorOf(anterior))
        {
            anterior.GrabFocus();
            return;
        }
        Control? preferido = j == _janTerminal ? _entrada : j == _janArquivos ? (_modoEditorArquivos ? _editor : _lista)
            : j == _janNavegador ? _enderecoWeb : null;
        if (preferido is not null && PodeFocar(preferido)) preferido.GrabFocus();
        else Controles(j.Conteudo).FirstOrDefault(PodeFocar)?.GrabFocus();
    }

    void MostrarPreviaEncaixe(Janela origem, ModoJanela? alvo)
    {
        if (alvo is null || !origem.Visible)
        {
            _previaEncaixe.Visible = false;
            return;
        }
        var destino = Janela.EspacoDeEncaixe(alvo.Value, _area.Size, origem.GetCombinedMinimumSize())
            ?? new Rect2(Vector2.Zero, _area.Size);
        _previaEncaixe.Position = destino.Position;
        _previaEncaixe.Size = destino.Size;
        _previaEncaixe.Visible = true;
    }

    void OrganizarLadoALado(Janela? origem = null)
    {
        var visiveis = _janelas.Where(j => j.Visible).ToList();
        if (visiveis.Count < 2) return;
        var principal = origem is not null && origem.Visible ? origem
            : _ordemFoco.FirstOrDefault(j => j.Visible) ?? visiveis.Last();
        var outra = _ordemFoco.FirstOrDefault(j => j.Visible && j != principal)
            ?? visiveis.LastOrDefault(j => j != principal);
        if (outra is null) return;
        var minimo = principal.GetCombinedMinimumSize().Max(outra.GetCombinedMinimumSize());
        if (Janela.EspacoDeEncaixe(ModoJanela.Esquerda, _area.Size, minimo) is null) return;
        principal.Encaixar(false);
        outra.Encaixar(true);
        principal.Focar();
    }

    void AoFocarJanela(Janela j, bool registrar = true)
    {
        var foco = GetViewport().GuiGetFocusOwner();
        if (foco is not null)
        {
            var anterior = _janelas.FirstOrDefault(outra => outra.IsAncestorOf(foco));
            if (anterior is not null) _focosJanelas[anterior] = foco;
        }
        foreach (var outra in _janelas) outra.MarcarAtiva(outra == j);
        if (registrar)
        {
            _ordemFoco.Remove(j);
            _ordemFoco.Insert(0, j);
        }
        if (!_restaurandoDesktop && (foco is null || !j.IsAncestorOf(foco))) RestaurarFocoJanela(j);
        AtualizarIndicadoresDash();
        GuardarDesktop();
    }

    void AoMudarVisibilidadeJanela(Janela j)
    {
        if (_restaurandoDesktop) return;
        if (j.Visible) _emExecucao.Add(j.IdAplicativo);
        AtualizarIndicadoresDash();
        if (!j.Visible)
        {
            _ordemFoco.Remove(j);
            if (j.Ativa)
            {
                j.MarcarAtiva(false);
                var proxima = ConsumirRetornoIntegracao(j)
                    ?? _ordemFoco.FirstOrDefault(outra => outra.Visible)
                    ?? _area.GetChildren().OfType<Janela>().LastOrDefault(outra => outra.Visible);
                if (proxima is not null) proxima.Focar();
                else
                {
                    GetViewport().GuiGetFocusOwner()?.ReleaseFocus();
                    if (Aberta) Controles(_dash).FirstOrDefault(PodeFocar)?.GrabFocus();
                }
            }
        }
        GuardarDesktop();
    }

    void RetomarFocoDesktop()
    {
        _previaEncaixe.Visible = false;
        var j = _ordemFoco.FirstOrDefault(j => j.Visible && j.Ativa)
            ?? _ordemFoco.FirstOrDefault(j => j.Visible)
            ?? _janelas.FirstOrDefault(j => j.Visible && j.Ativa)
            ?? _area.GetChildren().OfType<Janela>().LastOrDefault(j => j.Visible);
        if (j is null) return;
        j.Focar();
        if (GetViewport().GuiGetFocusOwner() is not { } foco || !j.IsAncestorOf(foco)) RestaurarFocoJanela(j);
    }

    bool TratarTecladoDesktop(InputEvent evento)
    {
        if (evento is not InputEventKey { Pressed: true, Echo: false } t) return false;
        var j = _janelas.FirstOrDefault(j => j.Visible && j.Ativa);
        if (t.Keycode == Key.Escape && ModalIntegracaoVisivel)
        {
            FecharModalIntegracao();
        }
        else if (ModalIntegracaoVisivel) return false;
        else if (t.Keycode == Key.Escape && _atalhoEmInteracao?.EmInteracao == true)
        {
            _atalhoEmInteracao.CancelarInteracao();
        }
        else if (t.Keycode == Key.Escape && _menuContextoDesktop.Visible)
        {
            FecharMenuContextoDesktop(devolverFoco: true);
        }
        else if (_menuContextoDesktop.Visible) return false;
        else if (t.Keycode == Key.Escape && _menuAplicativos.Visible)
        {
            FecharMenuAplicativos();
        }
        else if (!_menuAplicativos.Visible && !_menuContextoDesktop.Visible && TratarTecladoTerminal(t, j))
        {
        }
        else if (!_menuAplicativos.Visible && !_menuContextoDesktop.Visible && TratarTecladoArquivos(t, j))
        {
        }
        else if (t.CtrlPressed && !t.AltPressed && !t.MetaPressed && t.Keycode == Key.K)
        {
            AlternarMenuAplicativos();
        }
        else if (_menuAplicativos.Visible && _buscaAplicativos.HasFocus() && t.Keycode is Key.Down or Key.Up)
        {
            SelecionarResultadoPesquisa(_indiceResultado + (t.Keycode == Key.Down ? 1 : -1));
        }
        else if (_menuAplicativos.Visible && _buscaAplicativos.HasFocus() && t.Keycode is Key.Enter or Key.KpEnter)
        {
            if (_indiceResultado >= 0 && _indiceResultado < _resultadosNavegaveis.Count)
                _resultadosNavegaveis[_indiceResultado].EmitSignal(Button.SignalName.Pressed);
        }
        else if (_menuAplicativos.Visible) return false;
        else if (t.Keycode == Key.Escape && (_painelEstado.Visible || _notificacaoDesktop.Visible))
        {
            _painelEstado.Visible = _notificacaoDesktop.Visible = false;
            RetomarFocoDesktop();
        }
        else if ((t.CtrlPressed || t.AltPressed) && t.Keycode == Key.Tab)
        {
            var abertas = _ordemFoco.Where(j => j.Visible).ToList();
            if (abertas.Count == 0) abertas = _janelas.Where(j => j.Visible).ToList();
            if (abertas.Count == 0) return false;
            var indice = j is not null ? abertas.IndexOf(j) : -1;
            var passo = t.ShiftPressed ? -1 : 1;
            var proxima = abertas[((indice + passo) % abertas.Count + abertas.Count) % abertas.Count];
            proxima.Focar(registrar: false);
        }
        else if (j is not null && (t.CtrlPressed && t.Keycode == Key.W || t.AltPressed && t.Keycode == Key.F4)) j.Fechar();
        else if (j is not null && t.CtrlPressed && t.ShiftPressed && !t.AltPressed && t.Keycode == Key.L) OrganizarLadoALado(j);
        else if (t.CtrlPressed && t.Keycode == Key.L && j == _janNavegador)
        {
            _enderecoWeb.GrabFocus();
            _enderecoWeb.SelectAll();
        }
        else if (t.Keycode == Key.F5 && j == _janNavegador)
        {
            if (!string.IsNullOrWhiteSpace(_enderecoWeb.Text)) NavegarWeb(_enderecoWeb.Text);
        }
        else if (t.Keycode == Key.F6 && !t.AltPressed && !t.CtrlPressed && !t.MetaPressed)
        {
            var regioes = new List<Control> { _painelSuperiorDesktop, _dash };
            if (j is not null) regioes.Add(j.Conteudo);
            regioes = regioes.Where(r => r.IsVisibleInTree()).ToList();
            var foco = GetViewport().GuiGetFocusOwner();
            var indice = regioes.FindIndex(r => foco is not null && r.IsAncestorOf(foco));
            if (j is not null && foco is not null && j.IsAncestorOf(foco)) _focosJanelas[j] = foco;
            var proxima = regioes[(indice + (t.ShiftPressed ? regioes.Count - 1 : 1)) % regioes.Count];
            if (j is not null && proxima == j.Conteudo) RestaurarFocoJanela(j);
            else Controles(proxima).FirstOrDefault(PodeFocar)?.GrabFocus();
        }
        else if (!t.AltPressed && !t.CtrlPressed && !t.MetaPressed && t.Keycode == Key.Tab
            && GetViewport().GuiGetFocusOwner() is not TextEdit)
        {
            // Tab no editor continua inserindo tabulação. Fora dele, respeita a região de trabalho.
            var foco = GetViewport().GuiGetFocusOwner();
            Control? regiao = _painelEstado.Visible ? _painelEstado
                : foco is not null && _painelSuperiorDesktop.IsAncestorOf(foco) ? _painelSuperiorDesktop
                : foco is not null && _dash.IsAncestorOf(foco) ? _dash
                : foco is not null && _iconesDesktop.IsAncestorOf(foco) ? _iconesDesktop : j;
            if (regiao is null) return false;
            var controles = Controles(regiao).Where(PodeFocar).ToList();
            if (controles.Count == 0) return false;
            var indice = controles.IndexOf(GetViewport().GuiGetFocusOwner()!);
            controles[(indice + (t.ShiftPressed ? controles.Count - 1 : 1)) % controles.Count].GrabFocus();
        }
        else return false;
        GetViewport().SetInputAsHandled();
        return true;
    }
}
