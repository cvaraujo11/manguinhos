using Godot;
using Manguinhos.Jogo;
using Manguinhos.Motor;
using System.Linq;
using System.Threading.Tasks;

public partial class TesteComputadores
{
    async Task VerificarSons()
    {
        var partida = Partida.Atual;
        var inicial = EstadoJogo.Novo();
        async Task<SonsEquipamentos> Entrar(Mundo mundo)
        {
            partida.Restaurar(inicial with { Mundo = mundo });
            await Cena(mundo.Local);
            for (var i = 0; i < 3; i++) await ToSignal(GetTree(), SceneTree.SignalName.PhysicsFrame);
            return GetTree().CurrentScene.GetNode<SonsEquipamentos>("SonsEquipamentos");
        }
        bool Efeito(string nome) => partida.Sons.GetChildren().OfType<AudioStreamPlayer>().Any(p =>
            p.Playing && p.Bus == Opcoes.BusEfeitos && p.Stream?.ResourcePath.EndsWith("/" + nome + ".wav") == true);
        void Silenciar()
        {
            foreach (var p in partida.Sons.GetChildren().OfType<AudioStreamPlayer>()) p.Stop();
        }
        var quarto = await Entrar(inicial.Mundo);
        var pc = quarto.GetNode<AudioStreamPlayer3D>("ventoinha");
        var servidor = quarto.GetNode<AudioStreamPlayer3D>("servidor");
        Exigir(pc.Playing && servidor.Playing && pc.Stream != servidor.Stream && pc.GlobalPosition != servidor.GlobalPosition,
            "gabinete e servidor em posições e faixas distintas");
        _e.Abrir();
        Exigir(Efeito("mourisco_inicio"), "vinheta na primeira abertura");
        _e.Fechar();
        Silenciar();
        _e.Abrir();
        Exigir(!Efeito("mourisco_inicio"), "retomar estação não reinicia a vinheta");
        var entrada = Campo<LineEdit>("_entrada");
        entrada.GrabFocus();
        partida.Sons._Input(new InputEventKey { Keycode = Key.A, Pressed = true });
        Exigir(Efeito("tecla"), "digitação com foco no terminal");
        Silenciar();
        partida.Sons._Input(new InputEventKey { Keycode = Key.Shift, Pressed = true });
        Exigir(!Efeito("tecla"), "modificador isolado não soa como digitação");
        Campo<Button>("_botaoLevantar").EmitSignal(BaseButton.SignalName.Pressed);
        Exigir(Efeito("clique") && !_e.Aberta, "clique no botão de sair da estação");
        partida.Aplicar(new Acao.Cabo(true));
        Exigir(Efeito("encaixe"), "conexão efetiva toca encaixe");
        Silenciar();
        partida.Aplicar(new Acao.Cabo(true));
        Exigir(!Efeito("encaixe"), "conexão repetida fica em silêncio");
        partida.Aplicar(new Acao.Cabo(false));
        Exigir(Efeito("desencaixe"), "desconexão tem som próprio");
        partida.Aplicar(new Acao.Verificar());
        Exigir(Efeito("mourisco_falha"), "verificação sem evidência toca recusa");
        partida.Aplicar(new Acao.Editar(MaquinaId.Pc, "/etc/hosts", "127.0.0.1 localhost\n"));
        Exigir(Efeito("mourisco_sucesso"), "edição aceita toca confirmação");

        var grafica = await Entrar(inicial.Mundo with { Local = Local.Grafica });
        var impressao = grafica.GetNode<AudioStreamPlayer3D>("impressao");
        var atolamento = grafica.GetNode<AudioStreamPlayer3D>("atolamento");
        partida.Aplicar(new Acao.PaginaConfiguracao());
        Exigir(impressao.Playing && !atolamento.Playing, "folha do painel inicia roletes");
        partida.Restaurar(partida.Estado);
        Exigir(!impressao.Playing, "restaurar não reproduz folhas anteriores");
        void Comando(string texto) => partida.Aplicar(new Acao.Comando(MaquinaId.PcGrafica, texto));
        Comando("lp " + GraficaBairro.CartaoCouche);
        Exigir(atolamento.Playing && !impressao.Playing, "papel preso interrompe o mecanismo");
        Comando("lp " + GraficaBairro.PaginaTeste);
        Exigir(!impressao.Playing, "página retida não toca saída");
        partida.Aplicar(new Acao.DesatolarImpressora());
        Exigir(!atolamento.Playing && !impressao.Playing, "desatolar mantém a fila bloqueada");
        Comando("cancel " + partida.Mundo.Grafica.Fila.First(t => t.Travado).Id);
        Exigir(impressao.Playing, "liberar fila toca o teste retido");

        var lab = await Entrar(inicial.Mundo with { Local = Local.Colegio,
            Laboratorio = new EstadoLaboratorio { DiscoPc05Falhando = true, PontaPc07Ruim = true } });
        var disco = lab.GetNode<AudioStreamPlayer3D>("disco_falhando");
        Exigir(disco.Playing && !IsInstanceValid(impressao), "troca de cena libera impressora e reproduz HD defeituoso");
        partida.Aplicar(new Acao.TrocarDiscoPc05());
        Exigir(!disco.Playing, "troca de disco encerra os estalos");
        Silenciar();
        partida.Aplicar(new Acao.CrimparCaboPc07());
        Exigir(Efeito("mourisco_falha") && !Efeito("encaixe"), "crimpagem recusada sem falso encaixe");
        partida.Aplicar(new Acao.Comando(MaquinaId.Pc07Lab, "ip addr"));
        partida.Aplicar(new Acao.CrimparCaboPc07());
        Exigir(Efeito("encaixe"), "crimpagem confirmada pelo motor");
        var sede = await Entrar(inicial.Mundo with { Local = Local.Telecentro });
        Exigir(sede.GetChildren().OfType<AudioStreamPlayer3D>().Count(a => a.Playing && a.Bus == Opcoes.BusEfeitos)
            == RedeTelecentro.Postos.Length, "ventoinhas dos postos do telecentro no canal de efeitos");
    }
}
