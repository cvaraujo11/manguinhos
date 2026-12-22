using Godot;
using Manguinhos.Motor;

namespace Manguinhos.Jogo;

public partial class Quarto
{
    // A manutenção é local à cena. Os serviços do notebook continuam independentes.
    public bool PcLigado { get; private set; } = true;
    public bool TampaAberta { get; private set; }
    public bool DiscoFora { get; private set; }
    public bool VentiladorLigado { get; private set; } = true;
    readonly MovimentoFisico _tampa = new(), _baia = new(), _botao = new(), _porta = new();
    Node3D _cooler = null!, _helice = null!;
    float _rpmPc, _rpmSala;

    void MontarEquipamentos()
    {
        _cooler = GetNode<Node3D>("Gabinete/Cooler");
        _helice = GetNode<Node3D>("Ventilador/Helice");
        Partida.Atual.Ouvir(this, mundo: AtualizarIndicadores, restaurou: RestaurarEquipamentos);
        RestaurarEquipamentos();
    }

    void RestaurarEquipamentos()
    {
        PcLigado = VentiladorLigado = true;
        TampaAberta = DiscoFora = false;
        PosicionarPecas(0);
        AtualizarIndicadores(Partida.Atual.Mundo);
    }

    void PosicionarPecas(double duracao)
    {
        _tampa.Mover(GetNode<Node3D>("Gabinete/Tampa"), new(0,0,TampaAberta ? -103 : 0), duracao, true);
        _baia.Mover(GetNode<Node3D>("Gabinete/Baia"), new(0,.13f,DiscoFora ? .382f : .22f), duracao);
        _botao.Mover(GetNode<Node3D>("Gabinete/Botao"), new(0,.02f,PcLigado ? .223f : .232f), duracao / 3);
        GetNode<Node3D>("Ventilador/Chave/Tecla").RotationDegrees = new(VentiladorLigado ? 16 : -16,0,0);
        GetNode<Node3D>("TelaPc").Visible = PcLigado;
        GetNode<Node3D>("BrilhoMonitor").Visible = PcLigado;
        GetNodeOrNull<SonsEquipamentos>("SonsEquipamentos")?.VentilarPc(PcLigado);
    }

    void AtualizarIndicadores(Mundo m)
    {
        GetNode<Node3D>("Gabinete/LedPc").Visible = PcLigado;
        GetNode<Node3D>("Servidor/LedPortal").Visible = m.ServicoAtivo;
        GetNode<Node3D>("Roteador/Chave/Tecla").RotationDegrees = new(m.RoteadorLigado ? 16 : -16,0,0);
        for (int i = 0; i < 4; i++)
            GetNode<Node3D>($"Roteador/Led{i}").Visible = m.RoteadorLigado && (i != 3 || PcLigado && m.CaboPcConectado);
    }

    internal string AcaoFisica(string alvo) => alvo switch
    {
        "energia_rede" => Partida.Atual.Mundo.RoteadorLigado ? "[E] Desligar roteador" : "[E] Ligar roteador",
        "ventilador" => VentiladorLigado ? "[E] Desligar ventilador" : "[E] Ligar ventilador",
        "energia_pc" when TampaAberta => "Feche o gabinete antes de ligar",
        "energia_pc" => PcLigado ? "[E] Desligar PC para manutenção" : "[E] Ligar PC",
        "gabinete" when PcLigado => "[E] Usar o PC · Botão frontal para manutenção",
        "gabinete" when DiscoFora => "Recoloque a gaveta do disco",
        "gabinete" => TampaAberta ? "[E] Fechar gabinete" : "[E] Abrir gabinete",
        "baia" when !TampaAberta => "Desligue o PC e abra a tampa lateral",
        "baia" => DiscoFora ? "[E] Recolocar gaveta do disco" : "[E] Extrair gaveta do disco",
        _ => "PC desligado · Use o botão frontal"
    };

    internal void InteragirEquipamento(string alvo)
    {
        switch (alvo)
        {
            case "energia_rede":
                Partida.Atual.Aplicar(new Acao.Roteador(!Partida.Atual.Mundo.RoteadorLigado));
                Sons.Atual?.TocarClique();
                return;
            case "ventilador": VentiladorLigado = !VentiladorLigado; break;
            case "energia_pc" when !TampaAberta:
                PcLigado = !PcLigado;
                if (PcLigado) GetNode<Estacao>("Estacao").InicializarPc();
                break;
            case "gabinete" when !PcLigado && !DiscoFora: TampaAberta = !TampaAberta; break;
            case "baia" when TampaAberta: DiscoFora = !DiscoFora; break;
            default:
                Partida.Atual.Avisar("Manutenção", AcaoFisica(alvo), Paleta.AmbarAlerta);
                return;
        }
        Sons.Atual?.TocarClique();
        PosicionarPecas(.38);
        AtualizarIndicadores(Partida.Atual.Mundo);
    }

    public override void _Process(double delta)
    {
        if (Opcoes.Atual.ReduzirMovimento) return;
        var dt = (float)delta;
        _rpmPc = Mathf.MoveToward(_rpmPc, PcLigado ? 145 : 0, dt * 320);
        _rpmSala = Mathf.MoveToward(_rpmSala, VentiladorLigado ? 170 : 0, dt * 150);
        _cooler.RotateX(_rpmPc * Mathf.Tau * dt / 60);
        _helice.RotateZ(-_rpmSala * Mathf.Tau * dt / 60);
    }
}
