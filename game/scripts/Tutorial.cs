using Godot;
using Manguinhos.Motor;

namespace Manguinhos.Jogo;

/// <summary>
/// Liga o tutorial de abertura (<see cref="PrimeirosPassos"/>, no motor) ao quarto: tela inicial, faixa de
/// instrução no topo, cabo de rede e textos dos objetos. As regras ficam no motor e o estado, na <see cref="Partida"/>;
/// aqui só há entrada, saída e montagem da interface provisória. A tela inicial só aparece ao abrir o jogo: ao voltar
/// ao quarto pelo Mapa, o tutorial retoma de onde estava.
/// </summary>
public partial class Tutorial : CanvasLayer
{
    const double SegundosMensagemFinal = 10;

    Partida _partida = null!;
    Estacao _estacao = null!;
    Celular _celular = null!;
    TelaInicial? _telaInicial;
    CaboRede _cabo = null!;
    Quarto? _quarto;

    PanelContainer _faixa = null!;
    Label _contagem = null!;
    Label _instrucao = null!;
    bool _faixaAtiva;

    PrimeirosPassos Estado => _partida.Passos;

    /// <summary>A tela inicial ainda está aberta.</summary>
    public bool TelaInicialAberta => _telaInicial?.Aberta == true;

    /// <summary>Monta o tutorial. O quarto precisa ter os nós "Gabinete", "Roteador" e "ParedeFundo".</summary>
    public void Montar(Node3D quarto, Estacao estacao, Jogador jogador)
    {
        _quarto = quarto as Quarto;
        _partida = Partida.Atual;
        _estacao = estacao;
        _celular = _partida.Celular;
        // A Cobra dá a dica do passo do tutorial enquanto ele não termina; depois, a do mundo.
        _estacao.PassoTutorial = () => Estado.Concluido ? null : Estado.Atual;

        _cabo = new CaboRede { Name = "CaboRede" };
        quarto.AddChild(_cabo);
        _cabo.Montar(quarto.GetNode<Node3D>("Gabinete"), quarto.GetNode<Node3D>("Roteador"), quarto.GetNode<Node3D>("ParedeFundo"));
        _cabo.Atualizar(_partida.Mundo);

        if (!_partida.Iniciada) MontarTelaInicial(quarto);
        else Mostrar(jaEstavaConcluido: true);

        _partida.BloquearCelular(this, () => _estacao.Aberta || TelaInicialAberta);
        jogador.Ocupado = () => _estacao.Aberta || _celular.Aberto || TelaInicialAberta;
        jogador.TextoDoAlvo = TextoDoAlvo;
        jogador.Olhou += rad => { if (!Estado.Concluido) Mudar(Estado.Olhar(rad)); };
        jogador.Andou += m => { if (!Estado.Concluido) Mudar(Estado.Andar(m)); };
        jogador.Interagiu += Interagir;

        estacao.Abriu += () => Mudar(Estado.SentarAoComputador());
        _partida.Ouvir(this, mundo: _cabo.Atualizar, passos: AoMudarPassos, restaurou: _cabo.Restaurar);
    }

    void MontarTelaInicial(Node3D quarto)
    {
        var tela = new TelaInicial { Name = "TelaInicial" };
        _telaInicial = tela;
        quarto.AddChild(tela);
        tela.Comecou += () =>
        {
            _partida.Iniciar();
            AoMudarPassos(Estado, Estado);
        };
        tela.Pulou += () =>
        {
            _partida.Iniciar();
            Mudar(Estado.Pular());
            _estacao.Aplicar(new Acao.Cabo(true));
        };
        tela.OferecerSaves();
        // Continuar: a partida troca tudo pelo save e, se ele é de outro lugar, leva até lá.
        tela.Continuou += e =>
        {
            _partida.Restaurar(e);
            _estacao.Redesenhar();
            Mostrar(jaEstavaConcluido: true);
        };
    }

    public override void _Ready()
    {
        Layer = 5;
        _faixa = new PanelContainer { Theme = Paleta.Tema(), MouseFilter = Control.MouseFilterEnum.Ignore, Visible = false };
        _faixa.AddThemeStyleboxOverride("panel", Paleta.Caixa(new Color(Paleta.FundoEstacao, 0.9f), Paleta.FosforoApagado, 16, 8));
        _faixa.SetAnchorsPreset(Control.LayoutPreset.CenterTop);
        _faixa.OffsetLeft = -300;
        _faixa.OffsetRight = 300;
        _faixa.OffsetTop = 20;
        void AjustarFaixa()
        {
            var largura = GetViewport().GetVisibleRect().Size.X;
            var estreito = largura < 1270;
            var larguraFaixa = estreito ? Mathf.Max(220, largura / 2 - 14) : 600;
            _faixa.CustomMinimumSize = new Vector2(larguraFaixa, 0);
            _faixa.OffsetLeft = estreito ? 6 : -300;
            _faixa.OffsetRight = estreito ? largura / 2 - 8 : 300;
            _faixa.OffsetTop = estreito ? 6 : 20;
            _instrucao.AddThemeFontSizeOverride("font_size", estreito ? 16 : 24);
            _faixa.ResetSize();
        }
        _faixa.MinimumSizeChanged += _faixa.ResetSize;
        void AtualizarInstrucoes()
        {
            if (_partida is not null && _partida.Iniciada && !Estado.Concluido) Mostrar(false);
        }
        Opcoes.Mudou += AtualizarInstrucoes;
        TreeExiting += () => Opcoes.Mudou -= AtualizarInstrucoes;
        AddChild(_faixa);

        var coluna = new VBoxContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
        coluna.AddThemeConstantOverride("separation", 6);
        _faixa.AddChild(coluna);
        _contagem = Paleta.Rotulo("", Paleta.Fosforo, 16);
        coluna.AddChild(_contagem);
        // O IT usa letra pequena no topo; aqui a instrução é grande para ler de longe em 1080p.
        _instrucao = Paleta.Rotulo("", Paleta.RebocoGasto, 24);
        coluna.AddChild(_instrucao);
        AjustarFaixa();
        GetViewport().SizeChanged += AjustarFaixa;
        TreeExiting += () => GetViewport().SizeChanged -= AjustarFaixa;
    }

    // A faixa sai da frente quando a estação ou o celular estão abertos; os dois já mostram a instrução.
    public override void _Process(double delta) =>
        _faixa.Visible = Opcoes.Atual.Orientacoes && _faixaAtiva && !_estacao.Aberta && !_celular.Aberto && !TelaInicialAberta && !_partida.Carregando && !_partida.OpcoesAberta;

    string? TextoDoAlvo(string alvo) => alvo switch
    {
        "computador" when _quarto?.PcLigado == false => _quarto.AcaoFisica(alvo),
        "gabinete" or "energia_pc" or "energia_rede" or "baia" or "ventilador" => _quarto?.AcaoFisica(alvo),
        "computador" => "[E] Usar o computador",
        "roteador" => _estacao.Mundo.CaboPcConectado
            ? "[E] Soltar o cabo do computador"
            : "[E] Encaixar o cabo do computador",
        "servidor" => "Servidor · 192.168.10.20",
        "cama" when _partida.Dia.Rotina.PodeEncerrar() => "Cama · [E] Encerrar a demo e ver o balanço",
        "cama" => Calendario.HoraDoDia(_partida.Dia.Rotina.Minuto) is >= Calendario.HoraDeDormir or < 5 * 60
            ? "Cama · [E] Dormir até amanhã"
            : "Cama · dá para dormir depois das 18h",
        "porta_casa" => (_quarto?.PortaAberta == true) ? "Porta · [E] Fechar porta · [W] Sair para a casa" : "Porta · [E] Abrir porta para a casa",
        "passagem_casa" => "Corredor da casa · [E] Sair para a casa",
        _ => alvo,
    };

    void Interagir(string alvo)
    {
        if (alvo == "gabinete" && _quarto?.PcLigado == true) alvo = "computador";
        if (alvo is "gabinete" or "energia_pc" or "energia_rede" or "baia" or "ventilador"
            || alvo == "computador" && _quarto?.PcLigado == false)
        {
            _quarto?.InteragirEquipamento(alvo);
            return;
        }
        if (alvo is not ("computador" or "roteador" or "porta_casa" or "passagem_casa")) Sons.Atual?.TocarInteracao();
        switch (alvo)
        {
            case "computador":
                _estacao.Abrir();
                break;
            case "roteador":
                _estacao.Aplicar(new Acao.Cabo(!_estacao.Mundo.CaboPcConectado), "cabo");
                var conectado = _estacao.Mundo.CaboPcConectado;
                _partida.Avisar("PC de casa", conectado ? "Cabo de rede conectado." : "Cabo de rede desconectado.",
                    conectado ? Paleta.AzulEstacao : Paleta.AmbarAlerta);
                break;
            case "cama":
                _partida.PrepararSono();
                break;
            case "porta_casa":
                _quarto?.AlternarPorta();
                break;
            case "passagem_casa":
                _quarto?.IrParaCasa();
                break;
        }
    }

    void Mudar(PrimeirosPassos novo) => _partida.MudarPassos(novo);

    void AoMudarPassos(PrimeirosPassos antes, PrimeirosPassos novo)
    {
        var mudouPasso = antes.Atual != novo.Atual || antes.Resposta != novo.Resposta;
        if (mudouPasso || !_faixaAtiva && !novo.Concluido) Mostrar(antes.Concluido);
    }

    void Mostrar(bool jaEstavaConcluido)
    {
        var texto = PrimeirosPassos.TextoDe(Estado.Atual);
        texto = texto with { Instrucao = Entradas.Instrucao(texto.Instrucao) };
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
        _faixaAtiva = !TelaInicialAberta;
        _estacao.Aviso = $"Primeiros passos · {texto.Titulo}: {texto.Instrucao}";
    }
}
