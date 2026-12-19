using System.Text.Json.Nodes;
using Manguinhos.Motor;
using static Manguinhos.Motor.MaquinaId;

static class TestesIntegracao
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
        teste("integracao: associação de arquivos resolve app padrão e alternativas sem executar scripts", () =>
        {
            var pasta = IntegracaoApps.AssociarArquivo("/etc", diretorio: true);
            Igual(IntegracaoApps.AppArquivos, pasta.AplicativoPadrao, "pasta abre em arquivos");
            Verdade(pasta.Alternativas.Contains(IntegracaoApps.AppTerminal), "pasta permite abrir terminal");

            var html = IntegracaoApps.AssociarArquivo("/srv/portal/index.html", diretorio: false);
            Igual(IntegracaoApps.AppEditor, html.AplicativoPadrao, "html abre no editor");
            Verdade(html.Alternativas.Contains(IntegracaoApps.AppArquivos), "alternativa arquivos");
            Verdade(html.Alternativas.Contains(IntegracaoApps.AppTerminal), "alternativa terminal");

            var script = IntegracaoApps.AssociarArquivo("/root/teste.sh", diretorio: false);
            Igual(IntegracaoApps.AppEditor, script.AplicativoPadrao, "script abre no editor, nunca executa");
            Verdade(!script.Alternativas.Contains(IntegracaoApps.AppTerminal), "script não sugere execução automática");

            var log = IntegracaoApps.AssociarArquivo("/var/log/audit/audit.log", diretorio: false, somenteLeitura: true);
            Igual(IntegracaoApps.AppEditor, log.AplicativoPadrao, "log abre no editor");
            Verdade(log.SomenteLeitura, "preserva somente leitura");
        });

        teste("integracao: validação e extração segura de URLs simuladas e caminhos", () =>
        {
            Verdade(IntegracaoApps.UrlSimuladaValida("http://portal.lab"), "portal.lab válido");
            Verdade(IntegracaoApps.UrlSimuladaValida("http://colegio.sistemas/extensao"), "colegio válido");
            Verdade(!IntegracaoApps.UrlSimuladaValida("https://exemplo.com"), "https externo recusado");
            Verdade(!IntegracaoApps.UrlSimuladaValida("file:///etc/passwd"), "file:// recusado");
            Verdade(!IntegracaoApps.UrlSimuladaValida("javascript:alert(1)"), "javascript: recusado");

            var texto = "Confira http://colegio.sistemas/extensao e o arquivo /etc/portal.conf ou /srv/portal/index.html. Ignore file:///etc/hosts.";
            var refs = IntegracaoApps.ExtrairReferencias(texto);
            Igual(3, refs.Count, "três referências seguras");
            Verdade(refs.Any(r => r.Tipo == TipoReferencia.UrlWeb && r.Valor == "http://colegio.sistemas/extensao"), "url extraída");
            Verdade(refs.Any(r => r.Tipo == TipoReferencia.CaminhoArquivo && r.Valor == "/etc/portal.conf"), "portal.conf extraído");
            Verdade(refs.Any(r => r.Tipo == TipoReferencia.CaminhoArquivo && r.Valor == "/srv/portal/index.html"), "index.html extraído");
            Verdade(!refs.Any(r => r.Valor.Contains("file:")), "file:// ignorado");
        });

        teste("integracao: formatação de diagnóstico respeita limite e não vira evidência verificada", () =>
        {
            var m = Homelab.CriarMundo();
            var gAntes = m.Geracao;
            var ctx = new ContextoDiagnostico(
                Origem: "Terminal",
                Maquina: Pc,
                Comando: "ip addr",
                Texto: "2: eth0: <NO-CARRIER> state DOWN",
                ChamadoId: "grafica-impressora",
                Validade: "sem evidência verificada");
            var msg = IntegracaoApps.FormatarDiagnostico(ctx);
            Verdade(msg.Contains("Terminal") && msg.Contains("Computador") && msg.Contains("ip addr"), "metadados preservados");
            Verdade(msg.Contains("não verificado automaticamente"), "deixa claro que não virou evidência");
            Verdade(msg.Length <= Cobra.LimiteTexto, "respeita limite da Cobra");

            // Enviar diagnóstico à Cobra não avança geração nem cria evidência
            var r = Homelab.Aplicar(m, new Acao.FalarComCobra(msg, CanalCobra.Pc));
            Verdade(r.Aceita && r.Mundo.Geracao == gAntes && r.Mundo.UltimaEvidencia is null, "diagnóstico não fabrica evidência");

            // Texto muito longo é truncado com segurança
            var longo = IntegracaoApps.FormatarDiagnostico(ctx with { Texto = new string('x', 900) });
            Verdade(longo.Length <= Cobra.LimiteTexto, "texto longo respeita limite");
        });

        teste("integracao: avisos com destino são retrocompatíveis e não revelam destinos indisponíveis", () =>
        {
            var estado = EstadoJogo.Novo();
            var r1 = estado.Rotina.ConcluirTutorial(estado.Mundo).Avancar(65, estado.Mundo);
            var mudancas = Diario.Mudancas(estado.Rotina, r1);
            var oferta = mudancas.FirstOrDefault(a => a.Tipo == TipoAviso.Oferta);
            Verdade(oferta is not null && oferta.DestinoApp == "correio" && !string.IsNullOrEmpty(oferta.DestinoId), "oferta tem destino tipado");
            Verdade(IntegracaoApps.DestinoDisponivel(oferta!, r1), "destino existente disponível");
            var fantasma = new Aviso(r1.Minuto, TipoAviso.Oferta, "Inexistente", DestinoApp: "correio", DestinoId: "chamado-fantasma");
            Verdade(!IntegracaoApps.DestinoDisponivel(fantasma, r1), "destino inexistente bloqueado");

            // Compatibilidade com save antigo sem DestinoApp/DestinoId
            var diario = r1.Diario;
            foreach (var a in mudancas) diario = diario.Adicionar(a);
            var json = Save.Serializar(estado with { Rotina = r1 with { Diario = diario } });
            var node = JsonNode.Parse(json)!.AsObject();
            foreach (var item in node["rotina"]!["diario"]!["itens"]!.AsArray())
            {
                item!.AsObject().Remove("destinoApp");
                item.AsObject().Remove("destinoId");
            }
            var lido = Save.Restaurar(node.ToJsonString());
            Verdade(lido.Aceito, "save antigo sem destinoApp/destinoId continua válido: " + lido.Mensagem);
        });

        teste("integracao: chamados mantêm transições válidas entre estados na fonte única de verdade", () =>
        {
            var e = EstadoJogo.Novo();
            var r = e.Rotina.ConcluirTutorial(e.Mundo).Avancar(65, e.Mundo);
            var c = r.Chamados.First(x => x.Estado == EstadoChamado.Aberto);
            var aceito = r.Aceitar(c.Id);
            Verdade(aceito.Aceita && aceito.Rotina.Chamados.First(x => x.Id == c.Id).Estado == EstadoChamado.EmAndamento, "assumir válido");
            var repetir = aceito.Rotina.Aceitar(c.Id);
            Verdade(!repetir.Aceita, "não aceita duas vezes");
            var semEv = aceito.Rotina.Concluir(c.Id, e.Mundo);
            Verdade(!semEv.Aceita, "não conclui sem evidência");
        });
    }
}
