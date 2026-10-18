using System.Text.Json.Nodes;
using Manguinhos.Motor;
using static Manguinhos.Motor.MaquinaId;

static class TestesCorreioInstitucional
{
    static void Exigir(bool ok, string motivo) { if (!ok) throw new Exception(motivo); }
    static Mundo A(Mundo m, Acao a) => Homelab.Aplicar(m, a).Mundo;
    static EstadoJogo Reabrir(EstadoJogo e)
    {
        var leitura = Save.Restaurar(Save.Serializar(e));
        Exigir(leitura.Aceito, leitura.Mensagem);
        return leitura.Estado!;
    }

    public static void Registrar(Action<string, Action> teste)
    {
        teste("correio: divulgação da extensão chega uma vez na segunda ao meio-dia, com ou sem simulado", () =>
        {
            var m = Homelab.CriarMundo();
            var horario = Calendario.MinutoDe(Calendario.Segunda, 12);
            var antes = Rotina.Nova(AgendaHomelab.Itens, m).Avancar(horario - Rotina.Inicio - 1, m);
            Exigir(antes.Caixa.All(x => x.Id != CorreioInstitucional.IdDivulgacaoExtensao), "edital chegou antes do horário");
            foreach (var r in new[] { antes, antes with { SimuladoFeito = true, SimuladoPerdido = false } })
            {
                var entregue = r.Avancar(1, m);
                var aviso = entregue.Caixa.Single(x => x.Id == CorreioInstitucional.IdDivulgacaoExtensao);
                Exigir(aviso.Link == new AtalhoWeb("Ler edital", CorreioInstitucional.UrlExtensao)
                    && aviso.Corpo.Contains("12h semanais") && aviso.Corpo.Contains("3º ano") && !aviso.Lida,
                    "divulgação não apresenta requisitos, link ou estado não lido");
                entregue = entregue.Ler(aviso.Id).Observar(m).Avancar(1440, m);
                Exigir(entregue.Caixa.Count(x => x.Id == aviso.Id) == 1 && entregue.Caixa.Single(x => x.Id == aviso.Id).Lida, "divulgação duplicou ou perdeu leitura");
                Exigir(m.Web.Servicos[InstituicaoWeb.Colegio].Inscricoes.Count == 0, "ler divulgação inscreveu candidata");
            }
        });
        teste("correio: falha não confirma; inscrição aceita confirma com protocolo uma única vez", () =>
        {
            const string url = CorreioInstitucional.UrlExtensao + "/revisao";
            var m = Homelab.CriarMundo();
            var r = Rotina.Nova(AgendaHomelab.Itens, m);
            var semRede = A(m, new Acao.Cabo(false));
            var falha = Homelab.Aplicar(semRede, new Acao.Inscrever(Pc, url));
            Exigir(!falha.Aceita && r.Observar(falha.Mundo).Caixa.All(x => x.Id != CorreioInstitucional.IdConfirmacaoExtensao), "falha enviou confirmação");
            var preparada = A(m, new Acao.Navegar(Pc, url));
            Exigir(r.Observar(preparada).Caixa.All(x => x.Id != CorreioInstitucional.IdConfirmacaoExtensao), "revisão enviou confirmação");
            var aceita = Homelab.Aplicar(preparada, new Acao.Inscrever(Pc, url));
            Exigir(aceita.Aceita, aceita.Saida);
            var depois = r.Observar(aceita.Mundo);
            var inscricao = aceita.Mundo.Web.Servicos[InstituicaoWeb.Colegio].Inscricoes.Values.Single();
            var confirmacao = depois.Caixa.Single(x => x.Id == CorreioInstitucional.IdConfirmacaoExtensao);
            Exigir(confirmacao.Corpo.Contains(inscricao.Protocolo) && confirmacao.Link == new AtalhoWeb("Consultar comprovante", CorreioInstitucional.UrlExtensao), "confirmação sem protocolo ou link");
            Exigir(!confirmacao.Lida && confirmacao.Minuto == depois.Minuto && depois.Entregues.Contains(confirmacao.Id), "confirmação não persiste entrega e estado não lido");
            var lida = depois.Ler(confirmacao.Id);
            var repetida = Homelab.Aplicar(aceita.Mundo, new Acao.Inscrever(Pc, url));
            Exigir(ReferenceEquals(lida.Observar(repetida.Mundo), lida), "reenvio recriou mensagem");
            Exigir(aceita.Mundo.Geracao == preparada.Geracao && aceita.Mundo.Laboratorio.Geracao == preparada.Laboratorio.Geracao
                && aceita.Mundo.Web.Vinculos.SetEquals(preparada.Web.Vinculos), "mensagem ou inscrição concedeu vínculo ou alterou geração técnica");
        });
        teste("correio: inscrição, protocolo, links e leitura permanecem juntos após save e troca de estação", () =>
        {
            var m = A(Homelab.CriarMundo(), new Acao.Inscrever(Pc, CorreioInstitucional.UrlExtensao));
            var r = Rotina.Nova(AgendaHomelab.Itens, m).Avancar(Calendario.MinutoDe(Calendario.Segunda, 12) - Rotina.Inicio, m);
            var e = EstadoJogo.Novo() with { Mundo = m, Rotina = r.Ler(CorreioInstitucional.IdConfirmacaoExtensao) };
            var lido = Reabrir(e);
            Exigir(Save.Serializar(lido) == Save.Serializar(e), "save alterou mensagens, links ou leitura");
            var outro = A(lido.Mundo, new Acao.IrPara(Local.Colegio));
            outro = A(outro, new Acao.GuardarEstacao(Pc05Lab, Computadores.Estado(outro, Pc05Lab) with { Usuario = Computadores.Protagonista }));
            var observado = lido.Rotina.Observar(outro);
            Exigir(observado.Caixa.Count(x => x.Id == CorreioInstitucional.IdConfirmacaoExtensao) == 1
                && observado.Caixa.Single(x => x.Id == CorreioInstitucional.IdConfirmacaoExtensao).Lida, "troca de estação duplicou confirmação");
            var confirmacao = observado.Caixa.Single(x => x.Id == CorreioInstitucional.IdConfirmacaoExtensao);
            Exigir(WebSimulada.Consultar(outro, Pc05Lab, confirmacao.Link!.Url).Corpo.Contains(m.Web.Servicos[InstituicaoWeb.Colegio].Inscricoes.Values.Single().Protocolo), "link não consulta o mesmo comprovante");
            Exigir(Save.PontoSeguro(EstadoJogo.Novo(), e), "inscrição e mensagem não geram ponto seguro");
        });
        teste("correio: save anterior ganha divulgação e recupera uma confirmação sem perder mensagens lidas", () =>
        {
            var m = A(Homelab.CriarMundo(), new Acao.Inscrever(Pc, CorreioInstitucional.UrlExtensao));
            var e = EstadoJogo.Novo() with { Mundo = m };
            e = e with { Rotina = e.Rotina.Ler("colegio-simulado") };
            var json = JsonNode.Parse(Save.Serializar(e))!;
            json["versaoConteudo"] = "inscricoes-1";
            var agenda = json["rotina"]!["agenda"]!.AsArray();
            var item = agenda.Single(x => x!["id"]!.GetValue<string>() == CorreioInstitucional.IdDivulgacaoExtensao);
            agenda.Remove(item);
            var leitura = Save.Restaurar(json.ToJsonString());
            Exigir(leitura.Aceito, leitura.Mensagem);
            var restaurado = leitura.Estado!;
            Exigir(restaurado.Mundo.Web.Servicos[InstituicaoWeb.Colegio].Inscricoes.Values.Single() == m.Web.Servicos[InstituicaoWeb.Colegio].Inscricoes.Values.Single(), "migração mudou comprovante");
            Exigir(restaurado.Rotina.Caixa.Single(x => x.Id == "colegio-simulado").Lida
                && restaurado.Rotina.Agenda.Count(x => x.Id == CorreioInstitucional.IdDivulgacaoExtensao) == 1, "migração perdeu leitura ou agenda");
            var observada = restaurado.Rotina.Observar(restaurado.Mundo);
            var reaberta = Reabrir(restaurado with { Rotina = observada.Ler(CorreioInstitucional.IdConfirmacaoExtensao) });
            Exigir(reaberta.Rotina.Observar(reaberta.Mundo).Caixa.Count(x => x.Id == CorreioInstitucional.IdConfirmacaoExtensao) == 1, "migração repetiu confirmação");
            var meioDia = reaberta.Rotina.Avancar(Calendario.MinutoDe(Calendario.Segunda, 12) - reaberta.Rotina.Minuto, reaberta.Mundo);
            Exigir(meioDia.Caixa.Count(x => x.Id == CorreioInstitucional.IdDivulgacaoExtensao) == 1, "agenda migrada não divulgou edital");
        });
    }
}
