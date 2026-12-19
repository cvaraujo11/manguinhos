using System.Text.Json.Nodes;
using Manguinhos.Motor;
using static Manguinhos.Motor.MaquinaId;

static class TestesComputadores
{
    static void Exigir(bool ok, string motivo) { if (!ok) throw new Exception(motivo); }
    static Mundo A(Mundo m, Acao a) => Homelab.Aplicar(m, a).Mundo;
    static Mundo Entrar(Mundo m, MaquinaId pc) => A(m, new Acao.GuardarEstacao(pc, Computadores.Estado(m, pc) with { Usuario = Computadores.Protagonista }));
    static Mundo Ida(Mundo m)
    {
        var e = EstadoJogo.Novo() with { Mundo = m };
        var leitura = Save.Restaurar(Save.Serializar(e));
        Exigir(leitura.Aceito, leitura.Mensagem);
        return leitura.Estado!.Mundo;
    }

    public static void Registrar(Action<string, Action> teste)
    {
        teste("estações: arquivos, desktop, rascunhos e sessão isolados sobrevivem a cenas e save", () =>
        {
            var m = A(Homelab.CriarMundo(), new Acao.IrPara(Local.Colegio));
            var e = Computadores.Estado(m, Pc07Lab) with { Escuro = true, Fundo = "bairro", Usuario = Computadores.Protagonista };
            e = e with { Janelas = e.Janelas.Add("Terminal", new(40, 20, 600, 400, 3, true)), Edicoes = e.Edicoes.Add("Pc07Lab:/etc/hosts", new("rascunho", "base")) };
            m = A(m, new Acao.GuardarEstacao(Pc07Lab, e));
            m = A(m, new Acao.Editar(Pc07Lab, "/etc/hosts", "127.0.0.1 localhost\n# PC 07\n", Pc07Lab));
            m = Ida(A(A(m, new Acao.IrPara(Local.Quarto)), new Acao.IrPara(Local.Colegio)));
            var voltou = Computadores.Estado(m, Pc07Lab);
            var geometria = voltou.Janelas["Terminal"];
            Exigir(voltou.Escuro && voltou.Fundo == "bairro" && voltou.Usuario == Computadores.Protagonista && voltou.Edicoes.Count == 1
                && geometria.Modo == 3 && geometria.X == 40 && geometria.Y == 20 && geometria.Largura == 600 && geometria.Altura == 400 && geometria.Visivel, "estado local ou geometria das janelas perdidos");
            Exigir(m.Ler(Pc07Lab, "/etc/hosts")!.Contains("PC 07"), "arquivo perdido");
            Exigir(!Computadores.Estado(m, Pc05Lab).Escuro && Computadores.Estado(m, Pc05Lab).Usuario is null && Computadores.Estado(m, Pc05Lab).Janelas.IsEmpty
                && m.Ler(Pc05Lab, "/etc/hosts") == "127.0.0.1 localhost\n", "estado ou janelas vazaram para PC 05");
        });
        teste("estações: aplicativos nulos migram legado e conjunto vazio sobrevive ao save", () =>
        {
            var m = Homelab.CriarMundo();
            var legado = Computadores.Estado(m, Pc) with { AplicativosEmExecucao = null };
            var lido = Ida(A(m, new Acao.GuardarEstacao(Pc, legado)));
            Exigir(Computadores.Estado(lido, Pc).AplicativosEmExecucao is null, "campo legado deixou de ser anulável");
            var vazio = Computadores.Estado(m, Pc) with { AplicativosEmExecucao = System.Collections.Immutable.ImmutableSortedSet<string>.Empty };
            lido = Ida(A(m, new Acao.GuardarEstacao(Pc, vazio)));
            Exigir(Computadores.Estado(lido, Pc).AplicativosEmExecucao is { IsEmpty: true }, "conjunto vazio virou legado ou nulo");
        });
        teste("estações: escala, atalhos vazios e grade sobrevivem ao save e rejeitam duplicações", () =>
        {
            var m = Homelab.CriarMundo();
            var e = Computadores.Estado(m, Pc) with
            {
                Escala = 125,
                AtalhosDesktop = System.Collections.Immutable.ImmutableList<string>.Empty,
                PosicoesAtalhos = System.Collections.Immutable.ImmutableSortedDictionary<string, PosicaoAtalho>.Empty.Add("terminal", new(2, 1)),
            };
            var lido = Computadores.Estado(Ida(A(m, new Acao.GuardarEstacao(Pc, e))), Pc);
            Exigir(lido.Escala == 125 && lido.AtalhosDesktop is { IsEmpty: true } && lido.PosicoesAtalhos!["terminal"] == new PosicaoAtalho(2, 1), "personalização não sobreviveu ao save");
            Exigir(Computadores.Estado(Ida(m), Pc).Escala == 100 && Computadores.Estado(Ida(m), Pc).AtalhosDesktop is null, "save antigo não recebeu valores compatíveis");
            Exigir(!Homelab.Aplicar(m, new Acao.GuardarEstacao(Pc, e with { AtalhosDesktop = System.Collections.Immutable.ImmutableList.Create("terminal", "terminal") })).Aceita, "atalho duplicado aceito");
            Exigir(!Homelab.Aplicar(m, new Acao.GuardarEstacao(Pc, e with { Escala = 110 })).Aceita, "escala inválida aceita");
        });
        teste("estações: ações fora do local e comandos de outra rede são recusados", () =>
        {
            var m = Homelab.CriarMundo();
            Exigir(!Homelab.Aplicar(m, new Acao.GuardarEstacao(Pc07Lab, Computadores.Estado(m, Pc07Lab) with { Escuro = true })).Aceita, "desktop alterado de longe");
            Exigir(!Homelab.Aplicar(m, new Acao.Comando(Pc07Lab, "cat /etc/hosts", Pc)).Aceita, "terminal cruzou rede sem acesso remoto");
        });
        teste("estações: arquivo próprio funciona sem cabo; edição remota exige conexão", () =>
        {
            var m = A(Homelab.CriarMundo(), new Acao.Cabo(false));
            Exigir(Homelab.Aplicar(m, new Acao.Editar(Pc, "/etc/hosts", "127.0.0.1 localhost\n# local\n", Pc)).Aceita, "edição local exige rede");
            Exigir(!Homelab.Aplicar(m, new Acao.Editar(Servidor, "/etc/portal.conf", "root=/srv/portal\n", Pc)).Aceita, "edição remota sem rede");
            var colegio = A(Homelab.CriarMundo(), new Acao.IrPara(Local.Colegio));
            colegio = colegio with { Laboratorio = colegio.Laboratorio with { PontaPc07Ruim = true } };
            Exigir(Homelab.Aplicar(colegio, new Acao.Comando(Pc07Lab, "cat /etc/hosts", Pc07Lab)).Aceita, "terminal local com cabo ruim");
            Exigir(!Homelab.Aplicar(colegio, new Acao.Comando(PcProfessorLab, "cat /etc/hosts", Pc07Lab)).Aceita, "terminal remoto com cabo ruim");
        });
        teste("estações: aparência não invalida evidência e comando identifica estação e alvo", () =>
        {
            var m = Homelab.CriarMundo();
            var n = A(m, new Acao.GuardarEstacao(Pc, Computadores.Estado(m, Pc) with { Escuro = true }));
            Exigir(n.Geracao == m.Geracao && !m.Estacoes[Pc].Escuro, "aparência alterou rede ou mundo original");
            n = A(n, new Acao.Comando(Servidor, "pwd", Pc));
            Exigir(n.Historico.Last().Estacao == Pc && n.Historico.Last().Maquina == Servidor, "origem e alvo confundidos");
        });
        teste("web: inscrição fica no serviço e pode ser consultada de outro computador autorizado", () =>
        {
            var m = A(Homelab.CriarMundo(), new Acao.IrPara(Local.Colegio));
            const string url = "http://colegio.sistemas/extensao";
            Exigir(WebSimulada.Consultar(m, Pc07Lab, url).Status == 200 && WebSimulada.Consultar(m, Pc07Lab, url).Operacao is null, "edital público deve permitir leitura sem expor inscrição");
            m = Entrar(m, Pc07Lab);
            m = A(m, new Acao.Navegar(Pc07Lab, url));
            m = A(m, new Acao.Inscrever(Pc07Lab, url));
            Exigir(m.Web.Servicos[InstituicaoWeb.Colegio].Inscricoes.Count == 1, "inscrição ausente");
            m = Entrar(m, Pc05Lab);
            Exigir(WebSimulada.Consultar(m, Pc05Lab, url).Corpo.Contains("Inscrição registrada"), "outro PC não viu o mesmo registro");
            Exigir(Computadores.Estado(m, Pc05Lab).Navegacao.Count == 0, "histórico de navegação vazou");
            m = Ida(A(m, new Acao.IrPara(Local.Quarto)));
            Exigir(WebSimulada.Consultar(m, Pc, url).Corpo.Contains("Inscrição registrada"), "inscrição não persistiu");
            Exigir(Computadores.Estado(m, Pc07Lab).Navegacao.Single() == url, "histórico não persistiu");
        });
        teste("estações: comandos de outra máquina não apagam o histórico local", () =>
        {
            var m = A(Homelab.CriarMundo(), new Acao.IrPara(Local.Colegio));
            m = A(m, new Acao.Comando(Pc07Lab, "pwd", Pc07Lab));
            for (var i = 0; i < 40; i++) m = A(m, new Acao.Comando(Pc05Lab, "pwd", Pc05Lab));
            Exigir(m.Historico.Count(e => e.Estacao == Pc07Lab) == 1 && m.Historico.Count(e => e.Estacao == Pc05Lab) == Mundo.LimiteHistorico, "limite global apagou outra estação");
        });
        teste("web: visitante, falta de vínculo, rede caída e serviço parado impedem inscrição", () =>
        {
            var m = Homelab.CriarMundo();
            Exigir(!Homelab.Aplicar(m, new Acao.Inscrever(Pc, "http://universidade.sistemas/pesquisa")).Aceita, "pesquisa sem ingresso");
            var fora = A(m, new Acao.Cabo(false));
            Exigir(!Homelab.Aplicar(fora, new Acao.Inscrever(Pc, "http://colegio.sistemas/extensao")).Aceita, "inscrição sem rede");
            var servico = m.Web.Servicos[InstituicaoWeb.Colegio] with { Ativo = false };
            var parado = m with { Web = m.Web with { Servicos = m.Web.Servicos.SetItem(InstituicaoWeb.Colegio, servico) } };
            Exigir(WebSimulada.Consultar(parado, Pc, "http://colegio.sistemas/extensao").Status == 503 && !Homelab.Aplicar(parado, new Acao.Inscrever(Pc, "http://colegio.sistemas/extensao")).Aceita, "serviço parado aceitou inscrição");
            var visitante = A(m, new Acao.GuardarEstacao(Pc, Computadores.Estado(m, Pc) with { Usuario = null }));
            Exigir(!Homelab.Aplicar(visitante, new Acao.Inscrever(Pc, "http://colegio.sistemas/extensao")).Aceita, "visitante inscrito");
        });
        teste("extensão: edital público, revisão sem envio e confirmação revalidada", () =>
        {
            const string edital = "http://colegio.sistemas/extensao";
            const string revisao = edital + "/revisao";
            var m = Homelab.CriarMundo();
            var visitante = A(m, new Acao.GuardarEstacao(Pc, Computadores.Estado(m, Pc) with { Usuario = null }));
            var pagina = WebSimulada.Consultar(visitante, Pc, edital);
            Exigir(pagina.Status == 200 && pagina.Corpo.Contains("12h semanais") && pagina.Corpo.Contains("3º ano") && pagina.Operacao is null, "edital incompleto para visitante");
            Exigir(WebSimulada.Consultar(visitante, Pc, revisao).Status == 401, "visitante acessou revisão");
            var semVinculo = m with { Web = m.Web with { Vinculos = m.Web.Vinculos.Clear() } };
            Exigir(WebSimulada.Consultar(semVinculo, Pc, edital).Status == 200 && WebSimulada.Consultar(semVinculo, Pc, edital).Operacao is null, "sem vínculo perdeu acesso ao edital");
            Exigir(WebSimulada.Consultar(semVinculo, Pc, revisao).Status == 403, "revisão sem vínculo");
            m = A(m, new Acao.Navegar(Pc, edital));
            Exigir(WebSimulada.Consultar(m, Pc, edital).Operacao == "/extensao/revisao", "edital envia diretamente");
            m = A(m, new Acao.Navegar(Pc, revisao));
            Exigir(WebSimulada.Consultar(m, Pc, revisao).Operacao == "inscrever" && m.Web.Servicos[InstituicaoWeb.Colegio].Inscricoes.Count == 0, "revisão registrou candidatura");
            m = A(m, new Acao.Navegar(Pc, edital));
            Exigir(m.Web.Servicos[InstituicaoWeb.Colegio].Inscricoes.Count == 0, "voltar registrou candidatura");
            m = A(m, new Acao.Navegar(Pc, revisao));
            var parado = m with { Web = m.Web with { Servicos = m.Web.Servicos.SetItem(InstituicaoWeb.Colegio, m.Web.Servicos[InstituicaoWeb.Colegio] with { Ativo = false }) } };
            foreach (var falha in new[] { visitante, semVinculo, A(m, new Acao.Cabo(false)), parado })
            {
                var resultado = Homelab.Aplicar(falha, new Acao.Inscrever(Pc, revisao));
                Exigir(!resultado.Aceita && ReferenceEquals(resultado.Mundo, falha) && resultado.Mundo.Web.Servicos[InstituicaoWeb.Colegio].Inscricoes.Count == 0, "confirmação ignorou perda de conta, vínculo ou conexão");
            }
            var inscrita = Homelab.Aplicar(m, new Acao.Inscrever(Pc, revisao));
            Exigir(inscrita.Aceita && WebSimulada.Consultar(inscrita.Mundo, Pc, edital).Corpo.Contains("Inscrição registrada"), "confirmação não registrou inscrição");
            var repetida = Homelab.Aplicar(inscrita.Mundo, new Acao.Inscrever(Pc, revisao));
            Exigir(repetida.Aceita && ReferenceEquals(repetida.Mundo, inscrita.Mundo), "confirmação repetida alterou registro");
            Exigir(WebSimulada.Consultar(A(inscrita.Mundo, new Acao.Cabo(false)), Pc, edital).Status == 0, "consulta offline mostrou sucesso antigo");
            Exigir(WebSimulada.Consultar(Ida(inscrita.Mundo), Pc, revisao).Operacao is null, "reabrir revisão de inscrita ofereceu novo envio");
        });
        teste("web: vínculo universitário habilita pesquisa, repetir inscrição não duplica", () =>
        {
            var m = Homelab.CriarMundo();
            m = m with { Web = m.Web with { Vinculos = m.Web.Vinculos.Add(InstituicaoWeb.Universidade) } };
            const string url = "http://universidade.sistemas/pesquisa";
            var a = Homelab.Aplicar(m, new Acao.Inscrever(Pc, url));
            Exigir(a.Aceita, a.Saida);
            var b = Homelab.Aplicar(a.Mundo, new Acao.Inscrever(Pc, url));
            Exigir(b.Aceita && ReferenceEquals(a.Mundo, b.Mundo) && a.Mundo.Web.Servicos[InstituicaoWeb.Universidade].Inscricoes.Count == 1, "inscrição duplicada");
        });
        teste("web: DNS local, rede de origem e rotas são observados pelo navegador e curl", () =>
        {
            var m = Homelab.CriarMundo();
            var a = WebSimulada.Consultar(m, Pc, "http://colegio.sistemas");
            var b = Homelab.Aplicar(m, new Acao.Comando(Pc, "curl http://colegio.sistemas"));
            Exigir(a.Status == 200 && b.Aceita && b.Saida.Contains(a.Corpo), "navegador/curl divergiram");
            m = A(m, new Acao.Editar(Pc, "/etc/hosts", "127.0.0.1 localhost\n198.51.100.20 colegio.sistemas\n"));
            Exigir(WebSimulada.Consultar(m, Pc, "http://colegio.sistemas").Instituicao == InstituicaoWeb.Universidade, "sobrescrita local ignorada");
            m = A(m, new Acao.IrPara(Local.Colegio));
            Exigir(WebSimulada.Consultar(m, Pc07Lab, "http://192.168.10.1").Status != 200, "IP privado trouxe roteador de casa");
            Exigir(WebSimulada.Consultar(m, Pc07Lab, "http://colegio.sistemas/inexistente").Status == 404, "rota inexistente aceita");
            Exigir(Homelab.Aplicar(m, new Acao.Comando(Pc07Lab, "curl http://colegio.sistemas")).Aceita, "curl do colégio não acessou serviço");
        });
        teste("web: histórico por máquina permite voltar, avançar e bifurcar", () =>
        {
            var m = Homelab.CriarMundo();
            m = A(m, new Acao.Navegar(Pc, "http://colegio.sistemas"));
            m = A(m, new Acao.Navegar(Pc, "http://universidade.sistemas"));
            m = A(m, new Acao.HistoricoNavegador(Pc, -1));
            Exigir(Computadores.Estado(m, Pc).Pagina == 0, "voltar");
            m = A(m, new Acao.HistoricoNavegador(Pc, 1));
            Exigir(Computadores.Estado(m, Pc).Pagina == 1, "avançar");
            m = A(m, new Acao.HistoricoNavegador(Pc, -1));
            m = A(m, new Acao.Navegar(Pc, "http://telecentro.sistemas"));
            Exigir(Computadores.Estado(m, Pc).Navegacao.Count == 2 && !Homelab.Aplicar(m, new Acao.HistoricoNavegador(Pc, 1)).Aceita, "ramo anterior sobreviveu");
        });
        teste("web: área interna exige rede e conta corretas; endereços inválidos não navegam", () =>
        {
            var m = Homelab.CriarMundo();
            Exigir(WebSimulada.Consultar(m, Pc, "http://colegio.sistemas/gestao").Status == 403, "gestão fora da rede");
            Exigir(WebSimulada.Consultar(m, Pc, "http://colegio.sistemas/laboratorio").Secoes.Length >= 3, "rota /laboratorio sem seções estruturadas");
            Exigir(WebSimulada.Consultar(m, Pc, "http://universidade.sistemas/cursos").Secoes.Length >= 3, "rota /cursos sem seções estruturadas");
            Exigir(WebSimulada.Consultar(m, Pc, "http://telecentro.sistemas/oficinas").Secoes.Length >= 3, "rota /oficinas sem seções estruturadas");
            Exigir(WebSimulada.Consultar(m, Pc, "http://telecentro.sistemas/rede").Corpo.Contains("10.42.10.0/24"), "rota /rede sem topologia do telecentro");
            m = Entrar(A(m, new Acao.IrPara(Local.Colegio)), Pc07Lab);
            var gestao = WebSimulada.Consultar(m, Pc07Lab, "http://colegio.sistemas/gestao");
            Exigir(gestao.Status == 200 && gestao.Secoes.Length >= 2 && gestao.Corpo.Contains("LAB-INFO-CI"), "gestão na rede negada ou incompleta");
            foreach (var url in new[] { "https://colegio.sistemas", "file:///etc/passwd", "http://colegio.sistemas:3000", "http://user:pass@colegio.sistemas" })
                Exigir(!Homelab.Aplicar(m, new Acao.Navegar(Pc07Lab, url)).Aceita, "endereço inválido aceito: " + url);
        });
        teste("inscrição: protocolo independe de revisão, estação e reenvio e volta no save", () =>
        {
            const string url = "http://colegio.sistemas/extensao";
            var m = A(Homelab.CriarMundo(), new Acao.Inscrever(Pc, url));
            var original = m.Web.Servicos[InstituicaoWeb.Colegio].Inscricoes.Values.Single();
            Exigir(original.Protocolo.StartsWith("CI-EXT-2026-") && original.Protocolo.Length == 24, "protocolo de extensão ausente");
            var servico = m.Web.Servicos[InstituicaoWeb.Colegio];
            m = m with { Web = m.Web with { Servicos = m.Web.Servicos.SetItem(InstituicaoWeb.Colegio, servico with { Revisao = servico.Revisao + 10 }) } };
            m = Entrar(A(m, new Acao.IrPara(Local.Colegio)), Pc05Lab);
            var comprovante = WebSimulada.Consultar(m, Pc05Lab, url);
            Exigir(comprovante.Corpo.Contains(original.Protocolo) && !comprovante.Corpo.Contains("Revisão no serviço institucional"), "comprovante usa revisão global");
            var curl = Homelab.Aplicar(m, new Acao.Comando(Pc05Lab, "curl " + url, Pc05Lab));
            Exigir(curl.Aceita && curl.Saida.Contains(original.Protocolo), "curl não vê o mesmo protocolo");
            var repetida = Homelab.Aplicar(m, new Acao.Inscrever(Pc05Lab, url + "/revisao"));
            Exigir(repetida.Aceita && ReferenceEquals(m, repetida.Mundo) && repetida.Saida.Contains(original.Protocolo), "reenvio alterou protocolo, revisão ou estação original");
            m = Ida(m);
            Exigir(m.Web.Servicos[InstituicaoWeb.Colegio].Inscricoes.Values.Single() == original, "save mudou comprovante");
            var visitante = A(m, new Acao.GuardarEstacao(Pc05Lab, Computadores.Estado(m, Pc05Lab) with { Usuario = null }));
            Exigir(!WebSimulada.Consultar(visitante, Pc05Lab, url).Corpo.Contains(original.Protocolo), "logout expôs protocolo");
            var semVinculo = m with { Web = m.Web with { Vinculos = m.Web.Vinculos.Clear() } };
            Exigir(!WebSimulada.Consultar(semVinculo, Pc05Lab, url).Corpo.Contains(original.Protocolo), "consulta sem vínculo expôs protocolo");
        });
        teste("save: migra protocolos antigos de forma determinística sem alterar o restante do jogo", () =>
        {
            var m = A(Homelab.CriarMundo(), new Acao.Inscrever(Pc, "http://colegio.sistemas/extensao"));
            m = m with { Web = m.Web with { Vinculos = m.Web.Vinculos.Add(InstituicaoWeb.Universidade) } };
            m = A(m, new Acao.Inscrever(Pc, "http://universidade.sistemas/pesquisa"));
            m = A(m, new Acao.GuardarEstacao(Pc, Computadores.Estado(m, Pc) with { Escuro = true, Fundo = "bairro" }));
            var e = EstadoJogo.Novo() with { Mundo = m };
            var protocolos = m.Web.Servicos.Values.SelectMany(s => s.Inscricoes.Values).Select(i => i.Protocolo).ToArray();
            Exigir(protocolos.Distinct().Count() == 2 && protocolos.Any(p => p.StartsWith("UFGB-IC-2026-")), "processos compartilham protocolo");
            foreach (var versao in new[] { "telecentro-1", "estacoes-1" })
            {
                var raiz = JsonNode.Parse(Save.Serializar(e))!;
                raiz["versaoConteudo"] = versao;
                foreach (var servico in raiz["mundo"]!["web"]!["servicos"]!.AsObject())
                    foreach (var inscricao in servico.Value!["inscricoes"]!.AsObject())
                        inscricao.Value!.AsObject().Remove("protocolo");
                var texto = raiz.ToJsonString();
                var primeira = Save.Restaurar(texto);
                var segunda = Save.Restaurar(texto);
                Exigir(primeira.Aceito && segunda.Aceito, primeira.Mensagem);
                Exigir(Save.Serializar(primeira.Estado!) == Save.Serializar(segunda.Estado!), "migração gerou protocolos diferentes");
                Exigir(Save.Serializar(primeira.Estado!) == Save.Serializar(e), "migração alterou progresso, preferências, revisão ou origem");
                Exigir(Save.Serializar(primeira.Estado! with { Mundo = Ida(primeira.Estado!.Mundo) }) == Save.Serializar(e), "protocolo migrado mudou na gravação seguinte");
            }
        });
        teste("save: protocolo ausente ou inconsistente no conteúdo novo é recusado", () =>
        {
            var m = A(Homelab.CriarMundo(), new Acao.Inscrever(Pc, "http://colegio.sistemas/extensao"));
            var e = EstadoJogo.Novo() with { Mundo = m };
            foreach (var protocolo in new string?[] { null, "", "CI-EXT-2026-INVALIDO" })
            {
                var raiz = JsonNode.Parse(Save.Serializar(e))!;
                raiz["mundo"]!["web"]!["servicos"]!["Colegio"]!["inscricoes"]![$"{Computadores.Protagonista}:extensao"]!["protocolo"] = protocolo;
                Exigir(!Save.Restaurar(raiz.ToJsonString()).Aceito, "protocolo inválido aceito");
            }
            var semCampo = JsonNode.Parse(Save.Serializar(e))!;
            semCampo["mundo"]!["web"]!["servicos"]!["Colegio"]!["inscricoes"]![$"{Computadores.Protagonista}:extensao"]!.AsObject().Remove("protocolo");
            Exigir(!Save.Restaurar(semCampo.ToJsonString()).Aceito, "conteúdo novo recebeu migração silenciosa");
        });
        teste("estações: save antigo recebe defaults e indicação de migração só na máquina pessoal", () =>
        {
            var e = EstadoJogo.Novo();
            var raiz = JsonNode.Parse(Save.Serializar(e))!.AsObject();
            raiz["versaoConteudo"] = "colegio-1";
            raiz["mundo"]!.AsObject().Remove("estacoes");
            raiz["mundo"]!.AsObject().Remove("web");
            var r = Save.Restaurar(raiz.ToJsonString());
            Exigir(r.Aceito && r.Estado!.Mundo.Estacoes.Count == Computadores.Perfis.Length, r.Mensagem);
            Exigir(r.Estado!.Mundo.Estacoes[Pc].ImportarPreferenciasLegadas && !r.Estado.Mundo.Estacoes[Pc07Lab].ImportarPreferenciasLegadas, "migração espalhou preferências");
            Exigir(r.Estado.Mundo.Ler(Servidor, "/etc/portal.conf") == e.Mundo.Ler(Servidor, "/etc/portal.conf") && r.Estado.Mundo.Geracao == e.Mundo.Geracao, "migração alterou progresso");
        });
        teste("estações: save inválido é recusado e ações de UI/inscrição geram ponto seguro", () =>
        {
            var e = EstadoJogo.Novo();
            var raiz = JsonNode.Parse(Save.Serializar(e))!.AsObject();
            raiz["mundo"]!["estacoes"]!["Pc"]!["pagina"] = 9;
            Exigir(!Save.Restaurar(raiz.ToJsonString()).Aceito, "histórico inválido aceito");
            var m = A(e.Mundo, new Acao.GuardarEstacao(Pc, e.Mundo.Estacoes[Pc] with { Fundo = "bairro" }));
            Exigir(Save.PontoSeguro(e, e with { Mundo = m }), "desktop não é salvo");
            m = A(A(e.Mundo, new Acao.Cabo(true)), new Acao.Inscrever(Pc, "http://colegio.sistemas/extensao"));
            Exigir(Save.PontoSeguro(e, e with { Mundo = m }), "inscrição não é salva");
        });
    }
}
