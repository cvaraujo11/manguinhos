using System.Text.Json.Nodes;
using Manguinhos.Motor;
using static Manguinhos.Motor.MaquinaId;

/// <summary>Testes do laboratório do Colégio Imperial (LaboratorioColegio.cs, TerminalLaboratorio.cs, M3). Registrados pelo Program.cs.</summary>
static class TestesLaboratorio
{
    static void Igual<T>(T esperado, T obtido, string? msg = null)
    {
        if (!EqualityComparer<T>.Default.Equals(esperado, obtido))
            throw new Exception($"{msg ?? "valor"}: esperado <{esperado}>, obtido <{obtido}>");
    }

    static void Verdade(bool cond, string msg) { if (!cond) throw new Exception(msg); }

    static Mundo A(Mundo m, Acao a) => Homelab.Aplicar(m, a).Mundo;
    static Resultado R(Mundo m, Acao a) => Homelab.Aplicar(m, a);
    static Mundo Cmd(Mundo m, MaquinaId maq, string t) => A(m, new Acao.Comando(maq, t));
    static Resultado RCmd(Mundo m, MaquinaId maq, string t) => R(m, new Acao.Comando(maq, t));

    static RecusaLab? Recusa(Mundo m, Requisito r) => LaboratorioColegio.Recusar(r, m);

    /// <summary>Rotina com os chamados pedidos já chegados: segunda, 16h, ela no colégio.</summary>
    static Rotina RotinaCom(Mundo m, params string[] ids) =>
        (Rotina.Nova(AgendaHomelab.Itens.Where(i => ids.Contains(i.Id)), m) with { Minuto = Calendario.MinutoDe(Calendario.Segunda, 16) }).Observar(m);

    /// <summary>Mundo no colégio com as falhas dos chamados pedidos já aplicadas.</summary>
    static Mundo NoColegio(params string[] ids)
    {
        var m = A(Homelab.CriarMundo(), new Acao.IrPara(Local.Colegio));
        return LaboratorioColegio.Sincronizar(m, RotinaCom(m, ids));
    }

    static Mundo DiscoTrocadoComImagem(Mundo m)
    {
        m = A(m, new Acao.TrocarDiscoPc05());
        return Cmd(m, Pc05Lab, "mourisco-imagem restaurar " + LaboratorioColegio.Imagem);
    }

    public static void Registrar(Action<string, Action> teste)
    {
        teste("lab cabo: sem link no PC 07; crimpar e pingar o gateway pelo PC 07 comprova", () =>
        {
            var m = NoColegio(LaboratorioColegio.ChamadoCabo);
            Verdade(RCmd(m, Pc07Lab, "ip addr").Saida.Contains("NO-CARRIER"), "ip addr devia mostrar NO-CARRIER");
            Verdade(RCmd(m, Pc07Lab, "ethtool eth0").Saida.Contains("Link detected: no"), "ethtool devia mostrar sem link");
            m = Cmd(m, Pc07Lab, "ping " + LaboratorioColegio.IpGateway);
            Igual(RecusaLab.Falhou, Recusa(m, Requisito.RedeNoPc07));
            m = A(Cmd(m, Pc07Lab, "ip addr"), new Acao.CrimparCaboPc07());
            Igual(RecusaLab.Antiga, Recusa(m, Requisito.RedeNoPc07), "teste de antes da crimpagem");
            m = Cmd(m, Pc07Lab, "ping " + LaboratorioColegio.IpGateway);
            Igual<RecusaLab?>(null, Recusa(m, Requisito.RedeNoPc07));
            Verdade(!LaboratorioColegio.Problemas(m).Contains(ProblemaLab.CaboPc07), "problema do cabo continua");
        });

        teste("lab cabo: ping do PC ao lado ou do próprio PC 07 não comprova a rede dele", () =>
        {
            var m = A(Cmd(NoColegio(LaboratorioColegio.ChamadoCabo), SwitchLab, "show interfaces"), new Acao.CrimparCaboPc07());
            Igual(RecusaLab.OutraMaquina, Recusa(Cmd(m, PcProfessorLab, "ping " + LaboratorioColegio.IpGateway), Requisito.RedeNoPc07));
            Igual(RecusaLab.OutroDestino, Recusa(Cmd(m, Pc07Lab, "ping 127.0.0.1"), Requisito.RedeNoPc07));
            Igual(RecusaLab.OutroDestino, Recusa(Cmd(m, Pc07Lab, "ping " + LaboratorioColegio.IpPc07), Requisito.RedeNoPc07));
            var antes = NoColegio(LaboratorioColegio.ChamadoCabo);
            Verdade(RCmd(antes, Pc07Lab, "ping 127.0.0.1").Aceita, "loopback responde mesmo sem cabo");
        });

        teste("lab Wi-Fi: err-disabled só volta com shutdown e no shutdown; ping do AP pelo cabo não comprova", () =>
        {
            var m = NoColegio(LaboratorioColegio.ChamadoWifi);
            Verdade(RCmd(m, SwitchLab, "show interfaces").Saida.Contains("err-disabled"), "porta do AP devia estar err-disabled");
            Verdade(RCmd(m, SwitchLab, "show logging").Saida.Contains("PSECURE_VIOLATION"), "log devia mostrar a violação");
            Verdade(!R(m, new Acao.TestarWifiLab()).Aceita, "Wi-Fi com AP apagado");
            var r = RCmd(m, SwitchLab, "interface 3 no shutdown");
            Verdade(r.Saida.Contains("err-disabled"), "no shutdown sozinho não devia religar");
            Verdade(!RCmd(m, SwitchLab, "interface 7 shutdown").Aceita, "mexer em outra porta devia ser recusado");
            m = Cmd(Cmd(m, SwitchLab, "interface 3 shutdown"), SwitchLab, "interface 3 no shutdown");
            Verdade(LaboratorioColegio.ApNoAr(m.Laboratorio), "AP não voltou");
            m = Cmd(m, Pc07Lab, "ping " + LaboratorioColegio.IpAp);
            Igual(RecusaLab.PeloCabo, Recusa(m, Requisito.WifiDoLab));
            m = A(m, new Acao.TestarWifiLab());
            Igual<RecusaLab?>(null, Recusa(m, Requisito.WifiDoLab));
            Verdade(Rede.WifiConectado(m), "celular sem Wi-Fi com o AP no ar");
        });

        teste("lab projetor: ligado com fundo azul não comprova; precisa da entrada VGA e da saída VGA do PC", () =>
        {
            var m = A(NoColegio(LaboratorioColegio.ChamadoProjetor), new Acao.OlharProjecao());
            Igual(RecusaLab.SemImagem, Recusa(m, Requisito.ProjetorComImagem));
            m = A(A(m, new Acao.TrocarEntradaProjetor()), new Acao.TrocarEntradaProjetor());
            Igual(EntradaProjetor.Vga, m.Laboratorio.Entrada);
            Igual(RecusaLab.Antiga, Recusa(m, Requisito.ProjetorComImagem), "olhada de antes da troca de entrada");
            m = A(m, new Acao.OlharProjecao());
            Igual(RecusaLab.SemImagem, Recusa(m, Requisito.ProjetorComImagem), "sem a saída VGA do PC");
            Verdade(!RCmd(m, PcProfessorLab, "xrandr").Saida.Contains("VGA-1 connected 1024x768+0+0"), "xrandr devia mostrar VGA inativa");
            m = A(Cmd(m, PcProfessorLab, "xrandr --output VGA-1 --auto"), new Acao.OlharProjecao());
            Verdade(!Rotina.Atende(Requisito.ProjetorComImagem, m), "faltou o registro do incidente");
            m = Cmd(m, PcProfessorLab, "incidente notebook");
            Verdade(Rotina.Atende(Requisito.ProjetorComImagem, m), "projeção e registro");
        });

        teste("lab disco: PASSED do -H engana; só o -A do disco novo, com imagem, comprova", () =>
        {
            var m = NoColegio(LaboratorioColegio.ChamadoDisco);
            Verdade(RCmd(m, Pc05Lab, "dmesg").Saida.Contains("I/O error"), "dmesg devia mostrar erro de leitura");
            var h = RCmd(m, Pc05Lab, "smartctl -H /dev/sda");
            Verdade(h.Saida.Contains("PASSED"), "o -H do disco velho ainda diz PASSED");
            Igual(RecusaLab.DiscoAntigo, Recusa(h.Mundo, Requisito.DiscoPc05));
            Verdade(RCmd(m, Pc05Lab, "smartctl -A /dev/sda").Saida.Contains("1832"), "-A devia mostrar os setores realocados");
            Verdade(!RCmd(m, Pc05Lab, "mourisco-imagem restaurar " + LaboratorioColegio.Imagem).Aceita, "imagem no disco velho devia falhar");

            m = A(m, new Acao.TrocarDiscoPc05());
            Verdade(!RCmd(m, Pc05Lab, "ls /").Aceita, "sem sistema, ls não devia funcionar");
            m = Cmd(m, Pc05Lab, "smartctl -A /dev/sda");
            Igual(RecusaLab.SemSistema, Recusa(m, Requisito.DiscoPc05));
            m = Cmd(m, Pc05Lab, "mourisco-imagem restaurar " + LaboratorioColegio.Imagem);
            Igual(RecusaLab.Antiga, Recusa(m, Requisito.DiscoPc05), "teste de antes da imagem");
            Igual(RecusaLab.DiscoDoente, Recusa(Cmd(m, Pc05Lab, "smartctl -H /dev/sda"), Requisito.DiscoPc05), "o -H não basta");
            m = Cmd(m, Pc05Lab, "smartctl -A /dev/sda");
            Verdade(!Rotina.Atende(Requisito.DiscoPc05, m), "faltou dmesg");
            m = Cmd(m, Pc05Lab, "dmesg");
            Verdade(Rotina.Atende(Requisito.DiscoPc05, m), "correlação SMART e kernel");
            Igual(0, LaboratorioColegio.Problemas(m).Count);
        });

        teste("lab: tudo é presencial; de casa, comando, crimpagem, projetor e Wi-Fi são recusados", () =>
        {
            var m = A(NoColegio(LaboratorioColegio.ChamadoCabo, LaboratorioColegio.ChamadoProjetor), new Acao.IrPara(Local.Quarto));
            Verdade(!RCmd(m, Pc07Lab, "ip addr").Aceita, "comando de casa");
            Verdade(!R(m, new Acao.CrimparCaboPc07()).Aceita, "crimpar de casa");
            Verdade(!R(m, new Acao.TrocarEntradaProjetor()).Aceita, "projetor de casa");
            Verdade(!R(m, new Acao.TestarWifiLab()).Aceita, "Wi-Fi do lab de casa");
            Verdade(!R(m, new Acao.TrocarDiscoPc05()).Aceita, "disco de casa");
            Verdade(!R(m, new Acao.Editar(Pc07Lab, "/etc/hosts", "x\n")).Aceita, "edição de casa");
        });

        teste("lab gerações: mexer no laboratório não muda a geração de casa nem a da gráfica", () =>
        {
            var m = NoColegio(LaboratorioColegio.ChamadoCabo);
            var (casa, grafica, lab) = (m.Geracao, m.Grafica.Geracao, m.Laboratorio.Geracao);
            m = A(Cmd(m, Pc07Lab, "ip addr"), new Acao.CrimparCaboPc07());
            Igual(casa, m.Geracao, "geração de casa");
            Igual(grafica, m.Grafica.Geracao, "geração da gráfica");
            Igual(lab + 1, m.Laboratorio.Geracao, "geração do lab");
            var olhar = A(m, new Acao.OlharProjecao());
            Igual(m.Laboratorio.Geracao, olhar.Laboratorio.Geracao, "olhar a projeção não é alteração");
        });

        teste("lab agenda: os chamados chegam com ela no colégio, na tarde da segunda, e a falha vem uma vez só", () =>
        {
            var m = Homelab.CriarMundo();
            var r = Rotina.Nova(AgendaHomelab.Itens, m).ConcluirTutorial(m);
            int Lab(Rotina x) => x.Chamados.Count(c => LaboratorioColegio.EhChamado(c.Id));
            var cedo = r.Observar(A(m, new Acao.IrPara(Local.Colegio)));
            Igual(0, Lab(cedo), "chamado do lab no sábado");
            r = r.Avancar(Calendario.MinutoDe(Calendario.Segunda, 14) - r.Minuto, m);
            Igual(0, Lab(r), "chamado do lab com ela em casa");
            m = A(m, new Acao.IrPara(Local.Colegio));
            r = r.Observar(m);
            Igual(2, Lab(r), "às 14h chegam o cabo e o projetor");
            r = r.Avancar(2 * 60, m);
            Igual(4, Lab(r), "chamados do lab às 16h");
            m = LaboratorioColegio.Sincronizar(m, r);
            Igual(4, LaboratorioColegio.Problemas(m).Count, "falhas aplicadas");
            var conserto = A(Cmd(m, Pc07Lab, "ip addr"), new Acao.CrimparCaboPc07());
            Verdade(ReferenceEquals(conserto, LaboratorioColegio.Sincronizar(conserto, r)), "sincronizar de novo reaplicou a falha");
        });

        teste("lab chamado: fecha com evidência atual; sem ela, recusa com o motivo e a Cobra comenta", () =>
        {
            var m = NoColegio(LaboratorioColegio.ChamadoCabo);
            var r = RotinaCom(m, LaboratorioColegio.ChamadoCabo).Aceitar(LaboratorioColegio.ChamadoCabo).Rotina;
            var recusa = r.Concluir(LaboratorioColegio.ChamadoCabo, m);
            Verdade(!recusa.Aceita && recusa.Saida.Contains("PC 07"), $"recusa sem motivo do lab: {recusa.Saida}");
            var comentario = R(Cmd(A(Cmd(m, Pc07Lab, "ip addr"), new Acao.CrimparCaboPc07()), PcProfessorLab, "ping " + LaboratorioColegio.IpGateway),
                new Acao.ComentarRecusa(Requisito.RedeNoPc07));
            Verdade(comentario.Saida.Contains("PC ao lado"), $"comentário da Cobra: {comentario.Saida}");
            m = Cmd(A(Cmd(m, Pc07Lab, "ip addr"), new Acao.CrimparCaboPc07()), Pc07Lab, "ping " + LaboratorioColegio.IpGateway);
            var ok = r.Concluir(LaboratorioColegio.ChamadoCabo, m);
            Verdade(ok.Aceita, ok.Saida);
            Igual(EstadoChamado.Resolvido, ok.Rotina.Chamados.Single().Estado);
        });

        teste("lab Cobra: no colégio, dica e objetivo do primeiro problema do laboratório", () =>
        {
            var m = NoColegio(LaboratorioColegio.ChamadoWifi, LaboratorioColegio.ChamadoDisco);
            var dica = R(m, new Acao.PedirDicaCobra(CanalCobra.Celular));
            Verdade(dica.Saida.Contains("access point"), $"dica: {dica.Saida}");
            Igual(m.Laboratorio.Geracao, dica.Mundo.Laboratorio.Geracao, "dica mudou a geração");
            Verdade(Cobra.DicaAtual(dica.Mundo).Contains("show interfaces"), "segunda dica do mesmo tópico");
        });

        teste("save lab: ida e volta guarda o laboratório e as evidências", () =>
        {
            var m = NoColegio(LaboratorioColegio.ChamadoCabo, LaboratorioColegio.ChamadoDisco);
            m = Cmd(A(Cmd(m, Pc07Lab, "ip addr"), new Acao.CrimparCaboPc07()), Pc07Lab, "ping " + LaboratorioColegio.IpGateway);
            m = DiscoTrocadoComImagem(m);
            var e = new EstadoJogo(m, RotinaCom(m, LaboratorioColegio.ChamadoCabo, LaboratorioColegio.ChamadoDisco), PrimeirosPassos.Novo(m).Pular());
            var texto = Save.Serializar(e);
            var l = Save.Restaurar(texto);
            Verdade(l.Aceito, l.Mensagem);
            Igual(texto, Save.Serializar(l.Estado!), "texto mudou na ida e volta");
            Igual(m.Laboratorio, l.Estado!.Mundo.Laboratorio with { Ocorridas = m.Laboratorio.Ocorridas }, "laboratório");
            Verdade(l.Estado.Mundo.Laboratorio.Ocorridas.SetEquals(m.Laboratorio.Ocorridas), "ocorridas");
            Igual(Local.Colegio, l.Estado.Mundo.Local);
        });

        teste("save lab: save da gráfica ganha a agenda e os arquivos do laboratório", () =>
        {
            var raiz = JsonNode.Parse(Save.Serializar(EstadoJogo.Novo()))!.AsObject();
            raiz["versaoConteudo"] = "grafica-1";
            var mundo = raiz["mundo"]!.AsObject();
            mundo.Remove("laboratorio");
            var arquivos = mundo["arquivos"]!.AsObject();
            foreach (var k in arquivos.Select(p => p.Key).Where(k => k.Contains("Lab:")).ToList()) arquivos.Remove(k);
            var agenda = raiz["rotina"]!["agenda"]!.AsArray();
            foreach (var item in agenda.Where(i => LaboratorioColegio.EhChamado(i!["id"]!.GetValue<string>())).ToList()) agenda.Remove(item);

            var l = Save.Restaurar(raiz.ToJsonString());
            Verdade(l.Aceito, l.Mensagem);
            Igual(AgendaHomelab.Itens.Count, l.Estado!.Rotina.Agenda.Count, "agenda migrada");
            Verdade(l.Estado.Mundo.ArquivosDe(SwitchLab).Contains(LaboratorioColegio.RunningConfig), "arquivos do lab");
            Igual(1L, l.Estado.Mundo.Laboratorio.Geracao, "geração do lab");
        });

        teste("save lab: evidência do laboratório de geração futura é recusada; falha nova é ponto seguro", () =>
        {
            var m = A(NoColegio(), new Acao.OlharProjecao());
            var futuro = m with { Laboratorio = m.Laboratorio with { UltimaProjecao = new EvidenciaProjecao(true, 99) } };
            var e = new EstadoJogo(futuro, RotinaCom(futuro), PrimeirosPassos.Novo(futuro).Pular());
            Verdade(!Save.Restaurar(Save.Serializar(e)).Aceito, "evidência futura aceita");
            var antes = new EstadoJogo(m, RotinaCom(m), PrimeirosPassos.Novo(m).Pular());
            var comFalha = LaboratorioColegio.Sincronizar(m, RotinaCom(m, LaboratorioColegio.ChamadoDisco));
            Verdade(Save.PontoSeguro(antes, antes with { Mundo = comFalha }), "falha nova no lab não é ponto seguro");
        });
    }
}
