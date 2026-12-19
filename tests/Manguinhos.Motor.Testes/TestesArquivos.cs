using System.Collections.Immutable;
using System.Text.Json.Nodes;
using Manguinhos.Motor;
using static Manguinhos.Motor.MaquinaId;

static class TestesArquivos
{
    static void Igual<T>(T esperado, T obtido, string msg)
    {
        if (!EqualityComparer<T>.Default.Equals(esperado, obtido))
            throw new Exception($"{msg}: esperado <{esperado}>, obtido <{obtido}>");
    }

    static void Verdade(bool cond, string msg)
    {
        if (!cond) throw new Exception(msg);
    }

    public static void Registrar(Action<string, Action> teste)
    {
        teste("arquivos: normalização e validação de caminhos e nomes", () =>
        {
            Igual("/", SistemaArquivos.NormalizarCaminho(""), "vazio");
            Igual("/etc/hosts", SistemaArquivos.NormalizarCaminho("/etc//./hosts"), "dupla barra e ponto");
            Igual("/var/www", SistemaArquivos.NormalizarCaminho("../www", "/var/log"), "subir diretório");
            Igual("/", SistemaArquivos.NormalizarCaminho("../../..", "/etc"), "não sobe acima da raiz");
            Igual("/home/balcao/Downloads", SistemaArquivos.NormalizarCaminho("~/Downloads", "/", "/home/balcao"), "til");
            Igual("/etc", SistemaArquivos.DiretorioPai("/etc/hosts"), "pai de arquivo");
            Igual("/", SistemaArquivos.DiretorioPai("/etc"), "pai de primeiro nível");
            Igual("/", SistemaArquivos.DiretorioPai("/"), "pai da raiz");

            Verdade(SistemaArquivos.NomeValido("portal-novo.conf"), "nome válido");
            Verdade(!SistemaArquivos.NomeValido(""), "nome vazio");
            Verdade(!SistemaArquivos.NomeValido("."), "ponto");
            Verdade(!SistemaArquivos.NomeValido(".."), "dois pontos");
            Verdade(!SistemaArquivos.NomeValido("a/b"), "barra no nome");
            Verdade(!SistemaArquivos.NomeValido("a\\b"), "barra invertida no nome");
            Verdade(!SistemaArquivos.CaminhoValido("/etc/.."), "caminho com ..");
            Verdade(!SistemaArquivos.CaminhoValido("/etc/"), "barra final");
            Verdade(!SistemaArquivos.CaminhoValido("etc/hosts"), "relativo");
            Verdade(SistemaArquivos.CaminhoValido("/"), "raiz válida");
        });

        teste("arquivos: listagem hierárquica, breadcrumbs e diretórios inexistentes", () =>
        {
            var m = Homelab.CriarMundo();
            Verdade(SistemaArquivos.DiretorioExiste(m, Pc, "/etc"), "/etc existe no PC");
            Verdade(!SistemaArquivos.DiretorioExiste(m, Pc, "/nao-existe"), "inexistente");
            var raiz = SistemaArquivos.ListarDiretorio(m, Pc, "/");
            Verdade(raiz.Count == 1 && raiz[0].Diretorio && raiz[0].Nome == "etc", "raiz do PC tem /etc");

            var etc = SistemaArquivos.ListarDiretorio(m, Pc, "/etc");
            Verdade(etc.Any(i => i.Caminho == "/etc/hosts" && !i.SomenteLeitura), "hosts editável");
            Verdade(etc.Any(i => i.Caminho == "/etc/os-release" && i.SomenteLeitura), "os-release somente leitura");

            var crumbs = SistemaArquivos.Breadcrumbs("/var/www/html");
            Igual(4, crumbs.Count, "breadcrumbs");
            Igual("/", crumbs[0].Caminho, "crumb 0");
            Igual("/var/www", crumbs[2].Caminho, "crumb 2");
        });

        teste("arquivos: pesquisa por nome e caminho ignora acentos, caixa e máquinas inacessíveis", () =>
        {
            var m = Homelab.CriarMundo();
            var achados = SistemaArquivos.Pesquisar(m, Pc, Servidor, "INDEX");
            Verdade(achados.Count >= 2 && achados.All(i => i.Maquina == Servidor), "pesquisa por nome no servidor");

            var porCaminho = SistemaArquivos.Pesquisar(m, Pc, Servidor, "srv/portal");
            Verdade(porCaminho.Any(i => i.Caminho == "/srv/portal/index.html"), "pesquisa por caminho");

            var mAcento = Homelab.Aplicar(m, new Acao.CopiarArquivo(Pc, "/etc/hosts", "/etc/anotações.txt")).Mundo;
            var semAcento = SistemaArquivos.Pesquisar(mAcento, Pc, Pc, "ANOTACOES");
            Verdade(semAcento.Any(i => i.Caminho == "/etc/anotações.txt"), "busca sem acento encontra com acento");

            var semRede = Homelab.Aplicar(m, new Acao.Roteador(false)).Mundo;
            var bloqueado = SistemaArquivos.Pesquisar(semRede, Pc, Servidor, "portal");
            Igual(0, bloqueado.Count, "máquina inacessível não revela arquivos");
        });

        teste("arquivos: propriedades e permissões derivadas do estado real", () =>
        {
            var m = Homelab.CriarMundo();
            var hosts = SistemaArquivos.Propriedades(m, Pc, "/etc/hosts")!;
            Igual("Tabela de nomes", hosts.Tipo, "tipo de hosts");
            Igual("root", hosts.Proprietario, "proprietário");
            Igual("0644", hosts.PermissoesOctal, "octal editável");
            Igual("-rw-r--r--", hosts.PermissoesTexto, "permissões editáveis");
            Verdade(!hosts.SomenteLeitura && hosts.TamanhoBytes > 0 && hosts.ContextoSelinux is null, "metadados do PC");

            var osRelease = SistemaArquivos.Propriedades(m, Pc, "/etc/os-release")!;
            Igual("0444", osRelease.PermissoesOctal, "octal somente leitura");
            Igual("-r--r--r--", osRelease.PermissoesTexto, "permissões somente leitura");
            Verdade(osRelease.SomenteLeitura, "protegido");

            var portal = SistemaArquivos.Propriedades(m, Servidor, "/srv/portal/index.html")!;
            Igual(ServidorCasa.ContextoWeb, portal.ContextoSelinux, "contexto SELinux no servidor");
            Verdade(SistemaArquivos.Propriedades(m, Pc, "/etc/inexistente") is null, "inexistente retorna null");
        });

        teste("arquivos: copiar, conflito, sugestão de nome e preservação de leitura/escrita", () =>
        {
            var m = Homelab.CriarMundo();
            var g0 = m.Geracao;

            // Copiar somente leitura para novo caminho editável é permitido
            var rCopia = SistemaArquivos.Copiar(m, Pc, "/etc/os-release", "/etc/os-release-copia", estacao: Pc);
            Verdade(rCopia.Aceita && rCopia.Mundo.Ler(Pc, "/etc/os-release-copia") == m.Ler(Pc, "/etc/os-release"), "cópia de somente leitura");
            Verdade(rCopia.Mundo.Geracao == g0 + 1, "cópia avança geração");

            // Conflito sem sobrescrever não altera o mundo
            var rConflito = SistemaArquivos.Copiar(rCopia.Mundo, Pc, "/etc/hosts", "/etc/os-release-copia", sobrescrever: false, estacao: Pc);
            Verdade(!rConflito.Aceita && rConflito.Conflito, "detecta conflito");
            Igual(rCopia.Mundo.Geracao, rConflito.Mundo.Geracao, "conflito não avança geração");

            // Sugestão sem conflito preserva extensão
            var sug = SistemaArquivos.SugerirNomeSemConflito(m, Servidor, "/srv/portal/index.html");
            Igual("/srv/portal/index (cópia).html", sug, "sugestão com extensão");

            // Não sobrescreve destino protegido
            var rProt = SistemaArquivos.Copiar(m, Pc, "/etc/hosts", "/etc/os-release", sobrescrever: true, estacao: Pc);
            Verdade(!rProt.Aceita && rProt.Protegido, "bloqueia sobrescrita de protegido");
            Igual(g0, rProt.Mundo.Geracao, "bloqueado não altera geração");
        });

        teste("arquivos: mover, renomear, excluir, pasta para dentro de si e contexto SELinux", () =>
        {
            var m = Homelab.CriarMundo();
            // Move /etc/hosts para /etc/hosts.bak
            var rMove = SistemaArquivos.Mover(m, Pc, "/etc/hosts", "/etc/hosts.bak", estacao: Pc);
            Verdade(rMove.Aceita && rMove.Mundo.Ler(Pc, "/etc/hosts") is null && rMove.Mundo.Ler(Pc, "/etc/hosts.bak") is not null, "moveu/renomeou");
            Verdade(m.Ler(Pc, "/etc/hosts") is not null, "mundo original imutável");

            // Excluir hosts.bak
            var rExcl = SistemaArquivos.Excluir(rMove.Mundo, Pc, "/etc/hosts.bak", estacao: Pc);
            Verdade(rExcl.Aceita && rExcl.Mundo.Ler(Pc, "/etc/hosts.bak") is null, "excluiu");

            // Recusa excluir e mover arquivo protegido
            var rExclProt = SistemaArquivos.Excluir(m, Pc, "/etc/os-release", estacao: Pc);
            Verdade(!rExclProt.Aceita && rExclProt.Protegido && rExclProt.Mundo == m, "não exclui protegido");
            var rMoveProt = SistemaArquivos.Mover(m, Pc, "/etc/os-release", "/etc/outro", estacao: Pc);
            Verdade(!rMoveProt.Aceita && rMoveProt.Protegido && rMoveProt.Mundo == m, "não move protegido");

            // Recusa mover/copiar pasta para dentro de si
            var rDentro = SistemaArquivos.Copiar(m, Servidor, "/srv/portal", "/srv/portal/sub", estacao: Pc);
            Verdade(!rDentro.Aceita && rDentro.Mundo == m, "não copia pasta para dentro de si");

            // Arquivo inexistente
            var rInex = SistemaArquivos.Excluir(m, Pc, "/etc/nao-existe", estacao: Pc);
            Verdade(!rInex.Aceita && rInex.NaoEncontrado && rInex.Mundo == m, "arquivo inexistente");

            // No servidor, mover preserva contexto SELinux customizado
            var mSrv = m with { Servidor = m.Servidor with { Contextos = m.Servidor.Contextos.SetItem("/srv/portal/index.html", "admin_home_t") } };
            var rCtx = SistemaArquivos.Mover(mSrv, Servidor, "/srv/portal/index.html", "/srv/portal/antigo.html", estacao: Pc);
            Verdade(rCtx.Aceita && ServidorCasa.ContextoDe(rCtx.Mundo, "/srv/portal/antigo.html") == "admin_home_t", "mover preserva SELinux");

            var rCpCtx = SistemaArquivos.Copiar(mSrv, Servidor, "/srv/portal/index.html", "/srv/portal/novo.html", estacao: Pc);
            Verdade(rCpCtx.Aceita && ServidorCasa.ContextoDe(rCpCtx.Mundo, "/srv/portal/novo.html") == ServidorCasa.ContextoWeb, "copiar usa contexto padrão");
        });

        teste("arquivos: invalidação de evidências em mutação e preservação em consultas", () =>
        {
            var m = Homelab.CriarMundo();
            m = Homelab.Aplicar(m, new Acao.Editar(Servidor, "/etc/portal.conf", "root=/srv/portal\n")).Mundo;
            m = Homelab.Aplicar(m, new Acao.Servico("start")).Mundo;
            m = Homelab.Aplicar(m, new Acao.Comando(Pc, "curl http://portal.lab")).Mundo;
            var ev = m.UltimaEvidencia!;
            Igual(m.Geracao, ev.Geracao, "evidência atual");

            // Consultas visuais não alteram geração
            _ = SistemaArquivos.ListarDiretorio(m, Pc, "/");
            _ = SistemaArquivos.Pesquisar(m, Pc, Servidor, "portal");
            _ = SistemaArquivos.Propriedades(m, Servidor, "/srv/portal/index.html");
            Igual(ev.Geracao, m.Geracao, "consultas preservam geração");

            // Guardar estado visual (diretório/abas/modo) não invalida evidência
            var est = Computadores.Estado(m, Pc) with
            {
                DiretorioAtual = "/etc",
                ModoArquivos = "icones",
                HistoricoArquivos = ImmutableList.Create("/", "/etc"),
                IndiceHistoricoArquivos = 1,
                DocumentosAbertos = ImmutableList.Create(new DocumentoAbertoEstacao(Pc, "/etc/hosts", 1, 2, 10)),
                DocumentoAtivo = "Pc:/etc/hosts",
            };
            var rGuardar = Homelab.Aplicar(m, new Acao.GuardarEstacao(Pc, est));
            Verdade(rGuardar.Aceita && rGuardar.Mundo.Geracao == ev.Geracao, "salvar navegação não invalida evidência");

            // Mutação real invalida evidência
            var rMut = Homelab.Aplicar(rGuardar.Mundo, new Acao.CopiarArquivo(Pc, "/etc/hosts", "/etc/hosts.copia", OrigemEstacao: Pc));
            Verdade(rMut.Aceita && rMut.Mundo.Geracao == ev.Geracao + 1, "mutação invalida evidência");
            Verdade(!Homelab.Aplicar(rMut.Mundo, new Acao.Verificar()).Aceita, "verificar recusa evidência antiga");
        });

        teste("arquivos: isolamento por computador e acesso remoto bloqueado", () =>
        {
            var m = Homelab.CriarMundo();
            var rCopiaPc = Homelab.Aplicar(m, new Acao.CopiarArquivo(Pc, "/etc/hosts", "/etc/hosts-pc", OrigemEstacao: Pc));
            Verdade(rCopiaPc.Aceita, "cópia no PC");
            Verdade(rCopiaPc.Mundo.Ler(Servidor, "/etc/hosts-pc") is null, "não vaza para servidor");

            // Tentar operar em máquina da gráfica sem acesso remoto
            var rBlq = Homelab.Aplicar(m, new Acao.CopiarArquivo(PcGrafica, "/etc/hosts", "/etc/hosts-x", OrigemEstacao: Pc));
            Verdade(!rBlq.Aceita && rBlq.Mundo == m, "bloqueia máquina sem acesso remoto");

            // Sem roteador, não altera servidor
            var semRede = Homelab.Aplicar(m, new Acao.Roteador(false)).Mundo;
            var rSemRede = Homelab.Aplicar(semRede, new Acao.ExcluirArquivo(Servidor, "/etc/portal.conf", OrigemEstacao: Pc));
            Verdade(!rSemRede.Aceita && rSemRede.Mundo == semRede, "bloqueia servidor sem rede");
        });

        teste("arquivos: serialização e compatibilidade com saves antigos sem novos campos", () =>
        {
            var estado = EstadoJogo.Novo();
            var m = estado.Mundo with
            {
                Estacoes = estado.Mundo.Estacoes.SetItem(Pc, Computadores.Estado(estado.Mundo, Pc) with
                {
                    DiretorioAtual = "/etc",
                    ModoArquivos = "icones",
                    HistoricoArquivos = ImmutableList.Create("/", "/etc"),
                    IndiceHistoricoArquivos = 1,
                    DocumentosAbertos = ImmutableList.Create(new DocumentoAbertoEstacao(Pc, "/etc/hosts", 2, 4, 12.5)),
                    DocumentoAtivo = "Pc:/etc/hosts",
                })
            };
            var json = Save.Serializar(estado with { Mundo = m });
            var lido = Save.Restaurar(json);
            Verdade(lido.Aceito, lido.Mensagem);
            var est = Computadores.Estado(lido.Estado!.Mundo, Pc);
            Igual("/etc", est.DiretorioAtual, "diretório restaurado");
            Igual("icones", est.ModoArquivos, "modo restaurado");
            Igual(1, est.IndiceHistoricoArquivos, "índice restaurado");
            Igual(1, est.DocumentosAbertos!.Count, "documentos abertos restaurados");
            Igual("Pc:/etc/hosts", est.DocumentoAtivo, "documento ativo restaurado");

            // Remove campos novos para simular save legado
            var node = JsonNode.Parse(json)!.AsObject();
            var pcNode = node["mundo"]!["estacoes"]!["Pc"]!.AsObject();
            pcNode.Remove("diretorioAtual");
            pcNode.Remove("modoArquivos");
            pcNode.Remove("historicoArquivos");
            pcNode.Remove("indiceHistoricoArquivos");
            pcNode.Remove("documentosAbertos");
            pcNode.Remove("documentoAtivo");
            var lidoLegado = Save.Restaurar(node.ToJsonString());
            Verdade(lidoLegado.Aceito, "save legado continua compatível: " + lidoLegado.Mensagem);
            var estLegado = Computadores.Estado(lidoLegado.Estado!.Mundo, Pc);
            Verdade(estLegado.DiretorioAtual is null && estLegado.DocumentosAbertos is null && estLegado.IndiceHistoricoArquivos == -1, "padrões limpos no legado");

            // Validação recusa modo inválido
            var estInvalido = est with { ModoArquivos = "grade-inexistente" };
            Verdade(Computadores.Problema(estInvalido) is not null, "recusa modo inválido");
            var estHistInvalido = est with { IndiceHistoricoArquivos = 99 };
            Verdade(Computadores.Problema(estHistInvalido) is not null, "recusa índice fora da faixa");
        });
    }
}
