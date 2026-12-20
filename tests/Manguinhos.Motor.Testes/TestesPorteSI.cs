using Manguinhos.Motor;
using static Manguinhos.Motor.MaquinaId;

static class TestesPorteSI
{
    public static void Registrar(Action<string, Action> teste)
    {
        foreach (var item in AgendaHomelab.Itens.Where(i => i.Requisito is Requisito.PortalSeguro
            or Requisito.ImpressaoPeloPc or Requisito.FilaLiberada or Requisito.EspacoLivre or Requisito.InternetNoBalcao
            or Requisito.PortalSobeSozinho or Requisito.RedeNoPc07 or Requisito.ProjetorComImagem or Requisito.DiscoPc05))
            teste($"SI: {item.Id} só paga uma vez após comprovar, inclusive ao restaurar", () => Percorrer(item));
    }

    static void Percorrer(ItemAgenda item)
    {
        var m = Homelab.CriarMundo();
        void Aplicar(Acao acao)
        {
            var resultado = Homelab.Aplicar(m, acao);
            if (!resultado.Aceita) throw new Exception($"{acao}: {resultado.Saida}");
            m = resultado.Mundo;
        }
        void Comando(MaquinaId alvo, string texto, MaquinaId? origem = null) =>
            Aplicar(new Acao.Comando(alvo, texto, origem ?? alvo));

        if (item.Requisito is Requisito.PortalSobeSozinho or Requisito.PortalSeguro)
        {
            Aplicar(new Acao.Editar(Servidor, "/etc/portal.conf", "root=/srv/portal\n"));
            Aplicar(new Acao.Servico("start"));
            Comando(Pc, "curl http://portal.lab");
            Aplicar(new Acao.Verificar());
        }
        if (GraficaBairro.EhChamado(item.Id)) Aplicar(new Acao.IrPara(Local.Grafica));
        if (LaboratorioColegio.EhChamado(item.Id)) Aplicar(new Acao.IrPara(Local.Colegio));
        var minuto = item.Requisito == Requisito.PortalSobeSozinho ? Calendario.MinutoDe(Calendario.Domingo, 8)
            : m.Local == Local.Colegio ? Calendario.MinutoDe(Calendario.Segunda, 16) : 15 * 60;
        var rotina = Rotina.Nova([item], m).ConcluirTutorial(m);
        rotina = (rotina with { Minuto = minuto }).Observar(m);
        m = GraficaBairro.Sincronizar(m, rotina);
        m = LaboratorioColegio.Sincronizar(m, rotina);
        m = ServidorCasa.Sincronizar(m, rotina);
        rotina = rotina.Aceitar(item.Id).Rotina;
        if (rotina.Concluir(item.Id, m).Aceita) throw new Exception("Aceitou sem os controles de segurança.");

        switch (item.Requisito)
        {
            case Requisito.PortalSeguro:
                Comando(Servidor, "sha256sum /srv/portal/index.html", Pc);
                Comando(Pc, "curl https://portal.lab");
                break;
            case Requisito.ImpressaoPeloPc:
                var conf = m.Ler(PcGrafica, GraficaBairro.Printers)!;
                Aplicar(new Acao.Editar(PcGrafica, GraficaBairro.Printers, conf.Replace(GraficaBairro.IpImpressoraOriginal, m.Grafica.IpImpressora)));
                Comando(PcGrafica, "lpadmin -p multifuncional -u allow:balcao");
                Comando(PcGrafica, "lp " + GraficaBairro.PaginaTeste);
                break;
            case Requisito.FilaLiberada:
                Aplicar(new Acao.DesatolarImpressora());
                Comando(PcGrafica, "cancel " + m.Grafica.Fila.First(t => t.Travado).Id);
                Comando(PcGrafica, "lp " + GraficaBairro.PaginaTeste);
                break;
            case Requisito.EspacoLivre:
                Comando(PcGrafica, "du -sh /home/balcao/*");
                Comando(PcGrafica, "rm -r /home/balcao/Downloads");
                Comando(PcGrafica, "gio trash --empty");
                Comando(PcGrafica, "df -h /");
                break;
            case Requisito.InternetNoBalcao:
                Comando(RoteadorGrafica, "logread", PcGrafica);
                Comando(RoteadorGrafica, "reboot", PcGrafica);
                Comando(PcGrafica, "ping 8.8.8.8");
                break;
            case Requisito.PortalSobeSozinho:
                Comando(Servidor, "systemctl enable --now portal", Pc);
                Comando(Pc, "curl http://portal.lab");
                break;
            case Requisito.RedeNoPc07:
                Comando(Pc07Lab, "ip addr");
                Aplicar(new Acao.CrimparCaboPc07());
                Comando(Pc07Lab, "ping 192.168.10.1");
                break;
            case Requisito.ProjetorComImagem:
                Comando(PcProfessorLab, "incidente notebook");
                Aplicar(new Acao.TrocarEntradaProjetor());
                Aplicar(new Acao.TrocarEntradaProjetor());
                Comando(PcProfessorLab, "xrandr --output VGA-1 --auto");
                Aplicar(new Acao.OlharProjecao());
                break;
            case Requisito.DiscoPc05:
                Aplicar(new Acao.TrocarDiscoPc05());
                Comando(Pc05Lab, "mourisco-imagem restaurar lab-2026");
                Comando(Pc05Lab, "dmesg");
                Comando(Pc05Lab, "smartctl -A /dev/sda");
                break;
        }

        var estado = new EstadoJogo(m, rotina, PrimeirosPassos.Novo(m).Pular());
        var leitura = Save.Restaurar(Save.Serializar(estado));
        var salvo = leitura.Estado ?? throw new Exception(leitura.Mensagem);
        var fim = salvo.Rotina.Concluir(item.Id, salvo.Mundo);
        if (!fim.Aceita || fim.Rotina.Experiencia != item.Experiencia || fim.Rotina.Concluir(item.Id, salvo.Mundo).Aceita)
            throw new Exception(fim.Saida);
    }
}
