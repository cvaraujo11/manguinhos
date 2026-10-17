using Godot;
using Manguinhos.Motor;

namespace Manguinhos.Jogo;

/// <summary>
/// Liga o tutorial de abertura (<see cref="PrimeirosPassos"/>, no motor) ao quarto: tela inicial, faixa de
/// instrução no topo, celular, cabo de rede e textos dos objetos. As regras ficam no motor; aqui só há
/// entrada, saída e montagem da interface provisória.
/// </summary>
public partial class Tutorial : CanvasLayer
{
    const double SegundosMensagemFinal = 10;

    Estacao _estacao = null!;
    Celular _celular = null!;
    TelaInicial _telaInicial = null!;
    CaboRede _cabo = null!;

    PanelContainer _faixa = null!;
    Label _contagem = null!;
    Label _instrucao = null!;
    bool _faixaAtiva;

    public PrimeirosPassos Estado { get; private set; } = null!;

    /// <summary>A tela inicial ainda está aberta: o relógio do jogo não anda.</summary>
    public bool TelaInicialAberta => _telaInicial.Aberta;

    /// <summary>Monta o tutorial. O quarto precisa ter os nós "Gabinete", "Roteador" e "ParedeFundo".</summary>
    public void Montar(Node3D quarto, Estacao estacao, Jogador jogador, Dia dia)
    {
        _estacao = estacao;
        // A Cobra dá a dica do passo do tutorial enquanto ele não termina; depois, a do mundo.
        _estacao.PassoTutorial = () => Estado.Concluido ? null : Estado.Atual;
        Estado = PrimeirosPassos.Novo(estacao.Mundo);

        _cabo = new CaboRede { Name = "CaboRede" };
        quarto.AddChild(_cabo);
        _cabo.Montar(quarto.GetNode<Node3D>("Gabinete"), quarto.GetNode<Node3D>("Roteador"), quarto.GetNode<Node3D>("ParedeFundo"));
        _cabo.Atualizar(estacao.Mundo);

        _celular = new Celular();
        quarto.AddChild(_celular);
        _celular.Configurar(() => Estado, () => _estacao.Mundo, id => Mudar(Estado.Responder(id)), () => _estacao.Aberta || _telaInicial.Aberta, dia);

        _telaInicial = new TelaInicial();
        quarto.AddChild(_telaInicial);
        _telaInicial.Comecou += () => Mudar(Estado);
        _telaInicial.Pulou += () =>
        {
            Mudar(Estado.Pular());
            _estacao.Aplicar(new Acao.Cabo(true));
        };
        // Continuar: a rotina volta antes do mundo, para o dia não receber de novo o que já tinha chegado.
        _telaInicial.OferecerSave(SaveJogo.Ler());
        _telaInicial.Continuou += e =>
        {
            dia.Restaurar(e.Rotina);
            _estacao.Restaurar(e.Mundo);
            Estado = e.PrimeirosPassos;
            Mostrar(jaEstavaConcluido: true);
            _celular.Atualizar();
        };
        var save = new SaveJogo { Name = "SaveJogo" };
        quarto.AddChild(save);
        save.Configurar(() => new EstadoJogo(_estacao.Mundo, dia.Rotina, Estado), () => !_telaInicial.Aberta);

        jogador.Ocupado = () => _estacao.Aberta || _celular.Aberto || _telaInicial.Aberta;
        jogador.TextoDoAlvo = TextoDoAlvo;
        jogador.Olhou += rad => { if (!Estado.Concluido) Mudar(Estado.Olhar(rad)); };
        jogador.Andou += m => { if (!Estado.Concluido) Mudar(Estado.Andar(m)); };
        jogador.Interagiu += Interagir;

        estacao.Abriu += () => Mudar(Estado.SentarAoComputador());
        estacao.AcaoAplicada += (acao, r) => Mudar(Estado.Observar(acao, r));
        estacao.MundoMudou += m => { _cabo.Atualizar(m); _celular.Atualizar(); };
    }

    public override void _Ready()
    {
        Layer = 5;
        _faixa = new PanelContainer { Theme = Paleta.Tema(), MouseFilter = Control.MouseFilterEnum.Ignore, Visible = false };
        _faixa.AddThemeStyleboxOverride("panel", Paleta.Caixa(new Color(Paleta.FundoEstacao, 0.9f), Paleta.FosforoApagado, 16, 8));
        _faixa.SetAnchorsPreset(Control.LayoutPreset.CenterTop);
        _faixa.OffsetLeft = -380;
        _faixa.OffsetRight = 380;
        _faixa.OffsetTop = 20;
        AddChild(_faixa);

        var coluna = new VBoxContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
        coluna.AddThemeConstantOverride("separation", 6);
        _faixa.AddChild(coluna);
        _contagem = Paleta.Rotulo("", Paleta.Fosforo, 16);
        coluna.AddChild(_contagem);
        // O IT usa letra pequena no topo; aqui a instrução é grande para ler de longe em 1080p.
        _instrucao = Paleta.Rotulo("", Paleta.RebocoGasto, 24);
        coluna.AddChild(_instrucao);
    }

    // A faixa sai da frente quando a estação ou o celular estão abertos; os dois já mostram a instrução.
    public override void _Process(double delta) =>
        _faixa.Visible = _faixaAtiva && !_estacao.Aberta && !_celular.Aberto && !_telaInicial.Aberta;

    string? TextoDoAlvo(string alvo) => alvo switch
    {
        "computador" => "[E] Usar o computador",
        "roteador" => _estacao.Mundo.CaboPcConectado
            ? "Roteador · 192.168.10.1 · [E] Soltar o cabo do computador"
            : "Roteador · 192.168.10.1 · [E] Encaixar o cabo do computador",
        "servidor" => "Servidor · 192.168.10.20",
        _ => alvo,
    };

    void Interagir(string alvo)
    {
        switch (alvo)
        {
            case "computador":
                _estacao.Abrir();
                break;
            case "roteador":
                _estacao.Aplicar(new Acao.Cabo(!_estacao.Mundo.CaboPcConectado), "cabo");
                break;
        }
    }

    void Mudar(PrimeirosPassos novo)
    {
        var antes = Estado;
        Estado = novo;
        var mudouPasso = antes.Atual != novo.Atual || antes.Resposta != novo.Resposta;
        if (mudouPasso || !_faixaAtiva && !novo.Concluido) Mostrar(antes.Concluido);
        if (mudouPasso) _celular.Atualizar();
    }

    void Mostrar(bool jaEstavaConcluido)
    {
        var texto = PrimeirosPassos.TextoDe(Estado.Atual);
        if (Estado.Concluido)
        {
            _estacao.Aviso = null;
            if (Estado.Pulado || jaEstavaConcluido) { _faixaAtiva = false; return; }
            _contagem.Text = $"Primeiros passos concluídos · {texto.Titulo}";
            _instrucao.Text = texto.Instrucao;
            _faixaAtiva = true;
            GetTree().CreateTimer(SegundosMensagemFinal).Timeout += () => _faixaAtiva = false;
            return;
        }
        _contagem.Text = $"Primeiros passos · {Estado.Numero}/{PrimeirosPassos.Ordem.Count} · {texto.Titulo}";
        _instrucao.Text = texto.Instrucao;
        _faixaAtiva = !_telaInicial.Aberta;
        _estacao.Aviso = $"Primeiros passos · {texto.Titulo}: {texto.Instrucao}";
    }
}
