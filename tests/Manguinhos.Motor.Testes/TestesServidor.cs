using Manguinhos.Motor;
using static Manguinhos.Motor.MaquinaId;

/// <summary>Testes do domingo do homelab (ServidorCasa.cs, M4): queda de luz, firewalld e SELinux. Registrados pelo Program.cs.</summary>
static class TestesServidor
{
    static void Igual<T>(T esperado, T obtido, string? msg = null)
    {
        if (!EqualityComparer<T>.Default.Equals(esperado, obtido))
            throw new Exception($"{msg ?? "valor"}: esperado <{esperado}>, obtido <{obtido}>");
    }

    static void Verdade(bool cond, string msg) { if (!cond) throw new Exception(msg); }

    static Mundo A(Mundo m, Acao a) => Homelab.Aplicar(m, a).Mundo;
    static Mundo Cmd(Mundo m, MaquinaId maq, string t) => A(m, new Acao.Comando(maq, t));
    static Resultado RCmd(Mundo m, MaquinaId maq, string t) => Homelab.Aplicar(m, new Acao.Comando(maq, t));

    static RecusaServidor? Recusa(Mundo m, Requisito r) => ServidorCasa.Recusar(r, m);

    const string Curl = "curl http://portal.lab";

    /// <summary>O sábado bem feito: portal publicado, no ar e comprovado (iniciado à mão, sem enable).</summary>
    static Mundo SabadoFeito()
    {
        var m = Homelab.CriarMundo();
        m = A(m, new Acao.Editar(Servidor, "/etc/portal.conf", "root=/srv/portal\n"));
        m = A(m, new Acao.Servico("start"));
        return A(Cmd(m, Pc, Curl), new Acao.Verificar());
    }

    /// <summary>Domingo com as falhas dos chamados pedidos já aplicadas.</summary>
    static Mundo Domingo(params string[] ids)
    {
        var m = SabadoFeito();
        var r = (Rotina.Nova(AgendaHomelab.Itens.Where(i => ids.Contains(i.Id)), m) with { Minuto = Calendario.MinutoDe(Calendario.Domingo, 16) }).Observar(m);
        return ServidorCasa.Sincronizar(m, r);
    }

    static Mundo Conserta(Mundo m) => Cmd(m, Servidor, "systemctl enable --now portal");

    public static void Registrar(Action<string, Action> teste)
    {
        teste("queda de luz: o portal iniciado à mão não volta; enable --now e curl pelo computador comprovam", () =>
        {
            var m = Domingo(ServidorCasa.ChamadoQueda);
            Verdade(!m.ServicoAtivo, "o portal voltou sozinho sem enable");
            Verdade(RCmd(m, Servidor, "journalctl -u portal").Saida.Contains("queda de energia"), "journal sem o boot");
            Igual("disabled", RCmd(m, Servidor, "systemctl is-enabled portal").Saida);
            Verdade(!Rotina.Atende(Requisito.PortalSobeSozinho, Conserta(m)), "sem curl após recuperar");
            m = Cmd(Conserta(m), Pc, Curl);
            Igual<RecusaServidor?>(null, Recusa(m, Requisito.PortalSobeSozinho));
            Verdade(ServidorCasa.Problemas(m).Count == 0, "problema continua");
        });

        teste("queda de luz: só start não basta; reboot depois de enable traz o portal de volta sozinho", () =>
        {
            var m = Cmd(A(Domingo(ServidorCasa.ChamadoQueda), new Acao.Servico("start")), Pc, Curl);
            Igual(RecusaServidor.NaoHabilitado, Recusa(m, Requisito.PortalSobeSozinho));
            m = Cmd(Cmd(m, Servidor, "systemctl enable portal"), Servidor, "reboot");
            Verdade(m.ServicoAtivo && m.RaizAtiva == "/srv/portal", "não voltou depois do reboot");
            Igual<RecusaServidor?>(RecusaServidor.Antiga, Recusa(m, Requisito.PortalSobeSozinho), "teste de antes do reboot");
            Igual<RecusaServidor?>(null, Recusa(Cmd(m, Pc, Curl), Requisito.PortalSobeSozinho));
        });

        teste("firewall: a atualização troca a zona; localhost no servidor responde, o computador não chega", () =>
        {
            var m = Conserta(Domingo(ServidorCasa.ChamadoFirewall));
            Igual("public", RCmd(m, Servidor, "firewall-cmd --get-default-zone").Saida);
            Verdade(RCmd(m, Servidor, "cat /var/log/dnf.log").Saida.Contains("zona padrão"), "dnf.log sem a pista");
            var pc = RCmd(m, Pc, Curl);
            Verdade(!pc.Aceita && pc.Saida.Contains("No route to host"), $"computador: {pc.Saida}");
            var local = Cmd(m, Servidor, "curl http://localhost");
            Igual(200, local.UltimaEvidencia!.Status, "localhost no servidor");
            Igual(RecusaServidor.OutraMaquina, Recusa(local, Requisito.PortalPeloFirewall));
        });

        teste("firewall: regra só em runtime é recusada e some no reload; --permanent e reload comprovam", () =>
        {
            var m = Conserta(Domingo(ServidorCasa.ChamadoFirewall));
            m = Cmd(Cmd(m, Servidor, "firewall-cmd --add-service=http"), Pc, Curl);
            Igual(RecusaServidor.SoRuntime, Recusa(m, Requisito.PortalPeloFirewall));
            m = Cmd(m, Servidor, "firewall-cmd --reload");
            Verdade(!ServidorCasa.HttpLiberado(m.Servidor), "a regra de runtime sobreviveu ao reload");
            m = Cmd(Cmd(Cmd(m, Servidor, "firewall-cmd --permanent --add-service=http"), Servidor, "firewall-cmd --reload"), Pc, Curl);
            Igual<RecusaServidor?>(null, Recusa(m, Requisito.PortalPeloFirewall));
            var zona = Cmd(Cmd(Conserta(Domingo(ServidorCasa.ChamadoFirewall)), Servidor, "firewall-cmd --set-default-zone=home"), Pc, Curl);
            Igual<RecusaServidor?>(null, Recusa(zona, Requisito.PortalPeloFirewall), "voltar a zona home também resolve");
        });

        teste("pedidos: mv leva o contexto de /root e dá 403 com AVC; restorecon resolve", () =>
        {
            var m = Conserta(Domingo(ServidorCasa.ChamadoPedidos));
            m = Cmd(m, Servidor, "mv /root/pedidos /srv/pedidos");
            Verdade(RCmd(m, Servidor, "ls -Z /srv/pedidos").Saida.Contains("admin_home_t"), "o mv não levou o contexto");
            m = A(m, new Acao.Editar(Servidor, "/etc/portal.conf", "root=/srv/pedidos\n"));
            m = Cmd(Cmd(m, Servidor, "systemctl restart portal"), Pc, Curl);
            Igual(403, m.UltimaEvidencia!.Status, "status com contexto errado");
            Verdade(RCmd(m, Servidor, "ausearch -m avc").Saida.Contains("denied"), "sem AVC no audit.log");
            m = Cmd(Cmd(m, Servidor, "restorecon -R /srv/pedidos"), Pc, Curl);
            Igual<RecusaServidor?>(null, Recusa(m, Requisito.PedidosNoAr));
        });

        teste("pedidos: setenforce 0 abre a página, mas é recusado; cp -r já chega com o contexto certo", () =>
        {
            var m = Conserta(Domingo(ServidorCasa.ChamadoPedidos));
            m = A(Cmd(m, Servidor, "mv /root/pedidos /srv/pedidos"), new Acao.Editar(Servidor, "/etc/portal.conf", "root=/srv/pedidos\n"));
            m = Cmd(Cmd(Cmd(m, Servidor, "systemctl restart portal"), Servidor, "setenforce 0"), Pc, Curl);
            Igual(200, m.UltimaEvidencia!.Status, "permissive devia servir");
            Igual(RecusaServidor.Permissivo, Recusa(m, Requisito.PedidosNoAr));
            Verdade(Cmd(m, Servidor, "reboot").Servidor.Enforcing, "o reboot não voltou a enforcing");

            var c = Conserta(Domingo(ServidorCasa.ChamadoPedidos));
            Verdade(!RCmd(c, Servidor, "cp /root/pedidos /srv/pedidos").Aceita, "cp de diretório sem -r");
            c = A(Cmd(c, Servidor, "cp -r /root/pedidos /srv/pedidos"), new Acao.Editar(Servidor, "/etc/portal.conf", "root=/srv/pedidos\n"));
            c = Cmd(Cmd(c, Servidor, "systemctl restart portal"), Pc, Curl);
            Igual<RecusaServidor?>(null, Recusa(c, Requisito.PedidosNoAr));
            Igual(RecusaServidor.PaginaErrada, Recusa(Cmd(Conserta(Domingo(ServidorCasa.ChamadoPedidos)), Pc, Curl), Requisito.PedidosNoAr), "portal antigo");
        });

        teste("domingo: mv e cp só para /srv; a falha vem uma vez; o episódio do sábado não reabre", () =>
        {
            var m = Domingo(ServidorCasa.ChamadoQueda, ServidorCasa.ChamadoFirewall);
            Verdade(!RCmd(m, Servidor, "mv /etc/portal.conf /tmp/x").Aceita, "mv fora de /srv");
            Igual(SabadoFeito().Etapa, m.Etapa, "a etapa do episódio do sábado mudou");
            var r = (Rotina.Nova(AgendaHomelab.Itens.Where(i => ServidorCasa.EhChamado(i.Id)), m) with { Minuto = Calendario.MinutoDe(Calendario.Domingo, 16) }).Observar(m);
            var conserto = Conserta(m);
            Verdade(ReferenceEquals(ServidorCasa.Sincronizar(conserto, r), ServidorCasa.Sincronizar(ServidorCasa.Sincronizar(conserto, r), r))
                || ServidorCasa.Sincronizar(conserto, r).Servidor.Ocorridas.Count == 3, "sincronizar não é idempotente");
            Verdade(ServidorCasa.Sincronizar(conserto, r).ServicoAtivo, "a queda de luz aconteceu de novo");
        });

        teste("domingo: os chamados chegam às 8h, 11h e 15h; a Cobra dá a dica do servidor em casa", () =>
        {
            var m = SabadoFeito();
            var r = Rotina.Nova(AgendaHomelab.Itens, m).ConcluirTutorial(m);
            r = r.Avancar(Calendario.MinutoDe(Calendario.Domingo, 9) - r.Minuto, m);
            Verdade(r.Chamados.Any(c => c.Id == ServidorCasa.ChamadoQueda) && r.Chamados.All(c => c.Id != ServidorCasa.ChamadoFirewall), "chamados às 9h");
            var as9 = ServidorCasa.Sincronizar(m, r);
            var fecha = r.Aceitar(ServidorCasa.ChamadoQueda).Rotina.Concluir(ServidorCasa.ChamadoQueda, Cmd(Conserta(as9), Pc, Curl));
            Verdade(fecha.Aceita, fecha.Saida);
            r = r.Avancar(7 * 60, m);
            Igual(3, r.Chamados.Count(c => ServidorCasa.EhChamado(c.Id)), "chamados às 16h");
            var d = ServidorCasa.Sincronizar(m, r);
            var dica = Homelab.Aplicar(d, new Acao.PedirDicaCobra(CanalCobra.Pc));
            Verdade(dica.Saida.Contains("systemctl status portal"), $"dica: {dica.Saida}");
        });

        teste("save do domingo: enable, zona, SELinux e contextos voltam como estavam", () =>
        {
            var m = Cmd(Conserta(Domingo(ServidorCasa.ChamadoFirewall, ServidorCasa.ChamadoPedidos)), Servidor, "mv /root/pedidos /srv/pedidos");
            m = Cmd(m, Servidor, "setenforce 0");
            var e = new EstadoJogo(m, Rotina.Nova(AgendaHomelab.Itens, m), PrimeirosPassos.Novo(m).Pular());
            var texto = Save.Serializar(e);
            var l = Save.Restaurar(texto);
            Verdade(l.Aceito, l.Mensagem);
            Igual(texto, Save.Serializar(l.Estado!), "texto mudou na ida e volta");
            var s = l.Estado!.Mundo.Servidor;
            Verdade(s.Habilitado && !s.Enforcing && s.ZonaPadrao == "public", "estado do servidor");
            Igual("admin_home_t", ServidorCasa.ContextoDe(l.Estado.Mundo, "/srv/pedidos/index.html"), "contexto do mv");
        });
    }
}
