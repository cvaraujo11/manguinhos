using System.Collections.Immutable;

namespace Manguinhos.Motor;

public enum NivelMentoria
{
    Orientacao = 1,
    Conceito = 2,
    Investigacao = 3,
    ResolucaoGuiada = 4,
}

public sealed record TentativaCobra(string Topico, string CodigoErro, int Vezes, long UltimaGeracao);

public sealed record GuiaMentoria(
    string Topico,
    string Objetivo,
    string Equipamento,
    string ConceitoChave,
    NivelMentoria Nivel,
    string TituloNivel,
    string Mensagem,
    bool SolucaoReconhecida,
    bool ErroRecorrente,
    int TentativasNoTopico,
    string? UltimoErro,
    bool Offline = true);

/// <summary>
/// Mentoria contextual offline da Cobra: identifica objetivo, equipamento em uso, tentativas anteriores,
/// erros recorrentes, quatro níveis graduais de assistência e reconhecimento de soluções comprovadas.
/// Pura, determinística e independente de Godot, disco, rede ou relógio real.
/// </summary>
public static class MentoriaCobra
{
    sealed record Roteiro(
        string ConceitoChave,
        string Orientacao,
        string Conceito,
        string Investigacao,
        string ResolucaoGuiada,
        string Reconhecimento);

    static readonly string[] Aberturas =
    {
        "Bora pensar juntas:",
        "Boa pergunta — vamos por partes:",
        "Calma que dá para destrinchar:",
    };

    static readonly string[] AberturasRecorrencia =
    {
        "Repare: esse mesmo bloqueio já apareceu antes.",
        "De novo o mesmo tropeço — vale olhar com calma outro detalhe:",
        "Notei que o mesmo erro voltou. Vamos mudar o ângulo:",
    };

    static readonly ImmutableDictionary<string, string> RotulosErro = new Dictionary<string, string>
    {
        ["SemTeste"] = "sem teste registrado",
        ["Antiga"] = "evidência desatualizada",
        ["OutraMaquina"] = "teste fora do computador",
        ["PeloIp"] = "teste pelo IP em vez do nome",
        ["Falhou"] = "último teste falhou",
        ["PaginaErrada"] = "página incorreta",
        ["PortalSeguro"] = "integridade ou TLS pendente",
        ["ImpressaoPeloPc"] = "impressão não comprovada pelo PC",
        ["FilaLiberada"] = "fila ou papel pendente",
        ["EspacoLivre"] = "espaço insuficiente ou disco errado",
        ["InternetNoBalcao"] = "saída externa sem comprovação",
        ["PortalSobeSozinho"] = "serviço sem partida automática",
        ["PortalPeloFirewall"] = "regra de firewall não permanente",
        ["PedidosNoAr"] = "página de pedidos indisponível",
        ["RedeNoPc07"] = "PC 07 sem enlace ou teste",
        ["ProjetorComImagem"] = "projeção ou incidente pendente",
        ["WifiDoLab"] = "Wi-Fi do laboratório fora do ar",
        ["DiscoPc05"] = "correlação de disco pendente",
    }.ToImmutableDictionary();

    static string DescricaoErro(string codigo) => RotulosErro.TryGetValue(codigo, out var r) ? r : codigo;

    static string LimparCrases(string texto) => texto.Replace("`", "");

    static readonly string[] FechosGuiados =
    {
        "Depois que testar, confirma aqui ou tenta comprovar de novo para eu conferir o resultado.",
        "Me avisa quando aplicar esse passo e repetir a verificação na geração atual.",
        "Quando terminar, rode o teste real e confirme aqui antes de seguirmos.",
    };

    static readonly ImmutableDictionary<string, Roteiro> Roteiros = new Dictionary<string, Roteiro>
    {
        ["passo:Diagnosticar"] = new(
            "Camada física e status da interface",
            "O problema está no cabo, no roteador ou no próprio sistema? O que a placa de rede diz agora?",
            "Antes de trocar configuração, confirme se a interface física recebeu sinal elétrico (`NO-CARRIER` indica enlace ausente).",
            "No terminal do computador, rode `ip addr` e observe o estado da interface `eth0`.",
            "1) Rode `ip addr`. 2) Confirme se aparece `NO-CARRIER` em `eth0`. 3) Me diga o que viu antes de mexer no cabo.",
            "Diagnóstico feito! Você olhou a camada física antes de sair alterando configuração."),

        ["passo:Cabo"] = new(
            "Ligação ponto a ponto (camada 1)",
            "Se a `eth0` está sem sinal, quais pontas do caminho entre este equipamento e o roteador podem estar soltas?",
            "Sem enlace na camada física (OSI 1), nenhum endereço IP ou rota consegue trafegar pacotes.",
            "Acompanhe o cabo saindo do gabinete até a porta do roteador na prateleira.",
            "1) Levante com [Esc]. 2) Mire no roteador na prateleira. 3) Aperte [E] para encaixar o cabo e depois confirme se o sinal voltou.",
            "Boa! O cabo está firme no roteador e o enlace físico foi restabelecido."),

        ["passo:Comprovar"] = new(
            "Evidência ativa de conectividade",
            "O cabo estar encaixado já prova que o pacote chega ao roteador?",
            "A comprovação exige testar comunicação real com outra máquina; testar `localhost` não atravessa a rede.",
            "Use `ping 192.168.10.1` no terminal do computador para consultar o roteador.",
            "1) Volte ao computador. 2) Execute `ping 192.168.10.1`. 3) Confirme aqui quando aparecer resposta do gateway.",
            "Excelente! O ping respondeu do roteador — conexão comprovada na geração atual."),

        ["grafica:ImpressoraForaDaRede"] = new(
            "Impressão em rede e controle de acesso (CUPS · T26/T28)",
            "O problema aparece em todos os equipamentos ou só no PC do balcão? A impressora está ligada com IP novo?",
            "Uma impressora pode responder na rede e ainda recusar ou direcionar mal os trabalhos por IP antigo ou permissão aberta demais.",
            "Imprima a página de configuração no painel da multifuncional e confira o destino cadastrado no CUPS do balcão.",
            "1) Confira o IP atual da multifuncional. 2) Atualize o destino da fila no PC do balcão. 3) Restrinja com `lpadmin -p multifuncional -u allow:balcao`. 4) Imprima uma página de teste pelo PC e confirme o resultado.",
            "Mandou bem! Fila apontando para o IP certo, acesso restrito ao balcão e teste impresso pelo PC."),

        ["grafica:FilaParada"] = new(
            "Contenção de artefato suspeito (NIST SP 800-61 · T38/T45)",
            "O que está impedindo os três pedidos legítimos de sair: o papel, um trabalho específico ou a fila inteira?",
            "Limpar tudo com `cancel -a` destrói pedidos válidos. Em incidente, contenha apenas o artefato suspeito.",
            "Examine a impressora da gráfica e liste a fila de impressão (`lpstat`) antes de cancelar qualquer job.",
            "1) Remova o papel atolado na multifuncional. 2) No balcão, identifique o PDF suspeito na fila. 3) Cancele somente esse trabalho individual (nunca `cancel -a`). 4) Preserve os 3 pedidos e confirme o teste.",
            "Contenção limpa! Papel removido, PDF suspeito isolado e os três pedidos preservados."),

        ["grafica:DiscoCheio"] = new(
            "Minimização de dados e espaço livre (LGPD · T13/T53)",
            "O erro de espaço ocorre no pendrive do cliente ou na partição raiz `/` do PC do balcão?",
            "Espaço cheio bloqueia gravações. Na LGPD, cópias antigas com CPFs em Downloads/Lixeira devem ser eliminadas preservando pedidos ativos.",
            "Use `df -h` para checar o disco afetado e `du -sh /home/balcao/*` para localizar o que mais ocupa espaço.",
            "1) Rode `du -sh /home/balcao/*`. 2) Localize as planilhas antigas com CPFs em Downloads e na Lixeira. 3) Remova sem tocar em `/home/balcao/pedidos`. 4) Confirme ≥ 20% livres com `df -h`.",
            "Perfeito! Dados desnecessários removidos, pedidos intactos e disco com folga comprovada."),

        ["grafica:SemInternet"] = new(
            "Exaustão de estado / NAT (T39/T37/T31)",
            "Os clientes conseguem se conectar ao Wi-Fi? O bloqueio está dentro da gráfica ou do roteador para fora?",
            "Quando a tabela de conexões (`nf_conntrack`) lota, a rede local pode parecer viva enquanto o tráfego externo cai.",
            "Leia o log do roteador (`logread`) antes de reiniciar para preservar o diagnóstico da causa.",
            "1) Execute `logread` no roteador para registrar `nf_conntrack`. 2) Reinicie o roteador da gráfica. 3) Teste `ping 8.8.8.8` a partir do PC do balcão e confirme a saída externa.",
            "Isso aí! Log coletado antes do reinício e saída externa comprovada pelo PC do balcão."),

        ["servidor:NaoSobeSozinho"] = new(
            "Continuidade de negócios e boot (ISO 22301 · T52/T53)",
            "O serviço caiu apenas agora ou também não voltou sozinho depois da queda de energia?",
            "Iniciar um serviço manualmente resolve o momento, mas sem habilitá-lo no boot (`enable`) ele volta a cair após reinício.",
            "Confira o status do serviço `portal` e se ele está habilitado no systemd (`systemctl status portal`).",
            "1) Rode `systemctl enable --now portal` no servidor. 2) Teste `curl http://portal.lab` pelo PC de casa. 3) Confirme aqui quando responder na geração atual.",
            "Serviço recuperado com inicialização automática e comprovado pelo PC!"),

        ["servidor:FirewallFechado"] = new(
            "Regras permanentes de firewall (T32)",
            "A página responde dentro do próprio servidor mas não chega pelo PC de casa?",
            "Regras adicionadas apenas em execução somem no `firewall-cmd --reload`. Mudança durável exige `--permanent`.",
            "Compare as regras ativas com as permanentes usando `firewall-cmd --list-all` e `--permanent`.",
            "1) Libere a porta 80 de forma permanente (`--permanent`). 2) Recarregue o firewall. 3) Teste `curl http://portal.lab` pelo PC e confirme o acesso.",
            "Firewall configurado de forma permanente e acesso validado pelo computador!"),

        ["servidor:PedidosForaDoAr"] = new(
            "Controle obrigatório de acesso SELinux (T48)",
            "O arquivo existe em `/srv/portal` mas o servidor devolve `403 Forbidden`?",
            "Mover arquivos de `/root` preserva o contexto SELinux antigo. Desligar o SELinux (`setenforce 0`) oculta o problema e enfraquece a defesa.",
            "Consulte os rótulos com `ls -Z` e o registro de negações em `audit.log`.",
            "1) Mantenha o SELinux em `enforcing`. 2) Corrija o contexto em `/srv/portal` com `restorecon`. 3) Teste a página de pedidos pelo PC de casa e confirme o 200 válido.",
            "SELinux ativo, contexto restaurado e página de pedidos no ar!"),

        ["lab:CaboPc07"] = new(
            "Camada física / OSI 1 (T53/T31)",
            "O problema atinge todo o laboratório ou apenas o PC 07? O ícone mostra ausência de enlace?",
            "Sem enlace físico (`NO-CARRIER`/`notconnect`), nenhum ajuste lógico de IP resolve a queda.",
            "Execute `ip addr` no PC 07 (ou `show interfaces` no switch) antes de refazer o conector.",
            "1) Confirme `NO-CARRIER` com `ip addr` no PC 07. 2) Use o kit de crimpagem no cabo do PC 07. 3) Teste `ping 192.168.10.1` e confirme o retorno.",
            "Camada física diagnosticada, cabo crimpado e gateway alcançado pelo PC 07!"),

        ["lab:ProjetorSemSinal"] = new(
            "Ativos não inventariados (T02/T04)",
            "O projetor está desligado ou apenas selecionou outra entrada por causa de um equipamento externo?",
            "Conectar dispositivos sem inventário altera configurações e introduz risco; registre o incidente antes de encerrar.",
            "Verifique qual entrada HDMI/VGA está ativa no projetor e registre o notebook externo no PC do professor.",
            "1) Execute `incidente notebook` no PC do professor. 2) Troque a entrada do projetor (botão SOURCE). 3) Olhe a tela de projeção para confirmar a imagem.",
            "Incidente registrado e imagem do PC do professor confirmada na tela!"),

        ["lab:WifiFora"] = new(
            "Segmentação e portas de switch (T35)",
            "A luz do ponto de acesso no teto está apagada? Qual porta do switch alimenta o aparelho?",
            "Quando uma porta de switch é desligada ou alterada, o ponto de acesso perde comunicação mesmo com o resto da rede ativa.",
            "Use o cabo de console na bancada do técnico para conferir o status das portas do switch.",
            "1) Consulte as interfaces do switch via console. 2) Mexa apenas na porta do ponto de acesso. 3) Teste a navegação pelo Wi-Fi com o celular no laboratório.",
            "Ponto de acesso de volta e navegação Wi-Fi confirmada no laboratório!"),

        ["lab:DiscoPc05"] = new(
            "Preservação de evidências e SMART (RFC 3227 · T44/T47/T53)",
            "O travamento do PC 05 vem do sistema ou de falha física crescente no disco?",
            "Somente `smartctl -H` pode parecer saudável mesmo com setores realocados. Correlacione `dmesg` e `smartctl -A`.",
            "Inspecione `dmesg` em busca de erros de I/O e leia os atributos detalhados com `smartctl -A`.",
            "1) Troque pelo HD de reserva do armário. 2) Restaure a imagem `lab-2026`. 3) Correlacione `dmesg` e `smartctl -A` no disco novo. 4) Confirme aqui o estado saudável.",
            "Troca concluída, `lab-2026` restaurada e evidências de kernel + SMART correlacionadas!"),

        ["seguranca:PortalSeguro"] = new(
            "Integridade (SHA-256) e HTTPS/TLS local (T21/T22/T23)",
            "O portal responde por HTTP simples ou já validou integridade do arquivo e confiança do certificado?",
            "HTTP não autentica o servidor e `curl -k` ignora a validação TLS. Integrity + TLS garantem que o conteúdo não foi adulterado.",
            "Confira `/srv/portal/index.html` com `sha256sum` (ou app **Integridade**) e teste `curl https://portal.lab` pelo PC.",
            "1) Registre o SHA-256 de `/srv/portal/index.html` no servidor. 2) Garanta confiança no certificado local no PC. 3) Rode `curl https://portal.lab` (sem `-k`) na mesma geração.",
            "Integridade conferida e HTTPS válido pelo certificado local na geração atual!"),

        ["etapa:Implantacao"] = new(
            "Publicação de serviço HTTP e evidência atual",
            "O servidor já está servindo `/srv/portal` ou ainda entrega a página padrão?",
            "Um HTTP 200 só confirma resposta; o teste precisa vir do cliente (PC) usando o nome `portal.lab` e o conteúdo correto.",
            "Inspecione `/etc/portal.conf` no servidor e teste `curl http://portal.lab` a partir do computador.",
            "1) Ajuste `root=/srv/portal` em `/etc/portal.conf`. 2) Suba/reinicie o serviço. 3) Teste `curl http://portal.lab` pelo PC e confirme na janela Objetivos.",
            "Portal publicado e evidência atual validada pelo computador!"),

        ["etapa:Incidente"] = new(
            "Resolução de nomes (DNS vs /etc/hosts · T39/T31)",
            "O navegador abriu outra página: o servidor mudou ou o nome `portal.lab` está apontando para o IP errado?",
            "`/etc/hosts` tem prioridade sobre o DNS do roteador. Se apontar para `192.168.10.1`, você cai na página de manutenção com HTTP 200.",
            "Compare `cat /etc/hosts` no computador com a resposta de DNS do roteador.",
            "1) Confira `/etc/hosts` no PC e remova ou corrija a entrada falsa de `portal.lab`. 2) Teste `curl http://portal.lab` pelo PC. 3) Confirme se o corpo pertence ao portal.",
            "Incidente resolvido! O nome `portal.lab` aponta novamente para o servidor correto."),

        ["roteador"] = new(
            "Disponibilidade do gateway / roteador",
            "A falha está em um único computador ou todas as máquinas e o Wi-Fi caíram juntos?",
            "Quando o roteador desliga, toda comunicação entre máquinas e Wi-Fi é interrompida simultaneamente.",
            "Observe a energia e as luzes do roteador na prateleira.",
            "1) Vá até o roteador na prateleira. 2) Religue o equipamento. 3) Repita o teste de conexão pelo PC.",
            "Roteador ligado novamente e rede restabelecida!"),

        ["cabo"] = new(
            "Enlace físico do computador",
            "A interface `eth0` deste computador está recebendo sinal do roteador?",
            "Sem o cabo conectado nas duas pontas, a interface entra em `NO-CARRIER` e não trafega dados.",
            "Use `ip addr` no terminal para confirmar o status da `eth0`.",
            "1) Encaixe o cabo do computador no roteador na prateleira. 2) Execute `ping 192.168.10.1`. 3) Confirme o retorno.",
            "Cabo conectado e comunicação confirmada!"),
    }.ToImmutableDictionary();

    public static string TituloNivel(NivelMentoria nivel) => nivel switch
    {
        NivelMentoria.Orientacao => "Nível 1 · Orientação",
        NivelMentoria.Conceito => "Nível 2 · Conceito",
        NivelMentoria.Investigacao => "Nível 3 · Investigação",
        _ => "Nível 4 · Resolução guiada",
    };

    public static string NomeEquipamento(Mundo m, MaquinaId? maquina = null)
    {
        if (maquina is { } id) return Homelab.DaMaquina(id).Nome;
        if (m.Cobra.MaquinaAtiva is { } salva) return Homelab.DaMaquina(salva).Nome;
        return m.Local switch
        {
            Local.Grafica => "PC do balcão (Gráfica)",
            Local.Colegio => "Laboratório (Colégio Imperial)",
            Local.Telecentro => "Telecentro (Fundação Manguinhos)",
            _ => "Computador de casa",
        };
    }

    public static string ResolverTopico(Mundo m, Passo? passo = null, string? chamadoId = null)
    {
        if (chamadoId is not null)
        {
            var req = AgendaHomelab.Itens.FirstOrDefault(i => i.Id == chamadoId)?.Requisito;
            if (req is { } r) return TopicoDeRequisito(r);
        }
        if (passo is { } p && p != Passo.Concluido && Roteiros.ContainsKey($"passo:{p}")) return $"passo:{p}";
        if (m.Local == Local.Grafica && GraficaBairro.Problemas(m) is [var pg, ..]) return $"grafica:{pg}";
        if (m.Local == Local.Colegio && LaboratorioColegio.Problemas(m) is [var pl, ..]) return $"lab:{pl}";
        if (!m.RoteadorLigado) return "roteador";
        if (!m.CaboPcConectado) return "cabo";
        if (m.Local == Local.Quarto && ServidorCasa.Problemas(m) is [var ps, ..]) return $"servidor:{ps}";
        if (m.Etapa == Etapa.Incidente) return "etapa:Incidente";
        if (m.Etapa == Etapa.Implantacao) return "etapa:Implantacao";
        return $"etapa:{m.Etapa}";
    }

    public static string TopicoDeRequisito(Requisito r) => r switch
    {
        Requisito.PortalSeguro => "seguranca:PortalSeguro",
        Requisito.PortalComprovado => "etapa:Incidente",
        Requisito.ImpressaoPeloPc => "grafica:ImpressoraForaDaRede",
        Requisito.FilaLiberada => "grafica:FilaParada",
        Requisito.EspacoLivre => "grafica:DiscoCheio",
        Requisito.InternetNoBalcao => "grafica:SemInternet",
        Requisito.PortalSobeSozinho => "servidor:NaoSobeSozinho",
        Requisito.PortalPeloFirewall => "servidor:FirewallFechado",
        Requisito.PedidosNoAr => "servidor:PedidosForaDoAr",
        Requisito.RedeNoPc07 => "lab:CaboPc07",
        Requisito.ProjetorComImagem => "lab:ProjetorSemSinal",
        Requisito.WifiDoLab => "lab:WifiFora",
        Requisito.DiscoPc05 => "lab:DiscoPc05",
        _ => "etapa:Implantacao",
    };

    public static bool SolucaoAtualValida(Mundo m, string topico, Passo? passo = null)
    {
        if (topico == "seguranca:PortalSeguro") return Rotina.Atende(Requisito.PortalSeguro, m);
        if (topico == "passo:Diagnosticar") return passo is > Passo.Diagnosticar or Passo.Concluido || m.CaboPcConectado;
        if (topico == "passo:Cabo" || topico == "cabo") return m.CaboPcConectado;
        if (topico == "roteador") return m.RoteadorLigado;
        if (topico == "passo:Comprovar") return passo == Passo.Concluido;
        if (topico == "etapa:Implantacao") return m.Etapa >= Etapa.Operacao || Homelab.EvidenciaAtual(m);
        if (topico == "etapa:Incidente") return m.Etapa == Etapa.Concluido || Homelab.EvidenciaAtual(m);
        if (topico == "grafica:ImpressoraForaDaRede") return Rotina.Atende(Requisito.ImpressaoPeloPc, m);
        if (topico == "grafica:FilaParada") return Rotina.Atende(Requisito.FilaLiberada, m);
        if (topico == "grafica:DiscoCheio") return Rotina.Atende(Requisito.EspacoLivre, m);
        if (topico == "grafica:SemInternet") return Rotina.Atende(Requisito.InternetNoBalcao, m);
        if (topico == "servidor:NaoSobeSozinho") return Rotina.Atende(Requisito.PortalSobeSozinho, m);
        if (topico == "servidor:FirewallFechado") return Rotina.Atende(Requisito.PortalPeloFirewall, m);
        if (topico == "servidor:PedidosForaDoAr") return Rotina.Atende(Requisito.PedidosNoAr, m);
        if (topico == "lab:CaboPc07") return Rotina.Atende(Requisito.RedeNoPc07, m);
        if (topico == "lab:ProjetorSemSinal") return Rotina.Atende(Requisito.ProjetorComImagem, m);
        if (topico == "lab:WifiFora") return Rotina.Atende(Requisito.WifiDoLab, m);
        if (topico == "lab:DiscoPc05") return Rotina.Atende(Requisito.DiscoPc05, m);
        return false;
    }

    public static int ContarTentativas(EstadoCobra cobra, string topico) =>
        (cobra.Tentativas ?? ImmutableList<TentativaCobra>.Empty)
            .Where(t => t.Topico == topico)
            .Sum(t => t.Vezes);

    public static TentativaCobra? ErroMaisRecorrente(EstadoCobra cobra, string topico) =>
        (cobra.Tentativas ?? ImmutableList<TentativaCobra>.Empty)
            .Where(t => t.Topico == topico && t.Vezes >= 2)
            .OrderByDescending(t => t.Vezes)
            .ThenByDescending(t => t.UltimaGeracao)
            .FirstOrDefault();

    internal static EstadoCobra RegistrarTentativa(EstadoCobra cobra, string topico, string codigoErro, long geracao)
    {
        var lista = cobra.Tentativas ?? ImmutableList<TentativaCobra>.Empty;
        var idx = lista.FindIndex(t => t.Topico == topico && t.CodigoErro == codigoErro);
        if (idx >= 0)
        {
            var atual = lista[idx];
            lista = lista.SetItem(idx, atual with { Vezes = atual.Vezes + 1, UltimaGeracao = geracao });
        }
        else
        {
            lista = lista.Add(new TentativaCobra(topico, codigoErro, 1, geracao));
            if (lista.Count > 32) lista = lista.RemoveAt(0);
        }
        return cobra with { Tentativas = lista, UltimoTopico = topico };
    }

    public static NivelMentoria? DetectarNivelPedido(string texto)
    {
        var t = texto.Trim();
        if (t.Contains("guiad", StringComparison.OrdinalIgnoreCase) ||
            t.Contains("passo a passo", StringComparison.OrdinalIgnoreCase) ||
            t.Contains("como faço", StringComparison.OrdinalIgnoreCase) ||
            t.Contains("como faco", StringComparison.OrdinalIgnoreCase))
            return NivelMentoria.ResolucaoGuiada;
        if (t.Contains("investig", StringComparison.OrdinalIgnoreCase) ||
            t.Contains("comando", StringComparison.OrdinalIgnoreCase) ||
            t.Contains("qual teste", StringComparison.OrdinalIgnoreCase))
            return NivelMentoria.Investigacao;
        if (t.Contains("conceito", StringComparison.OrdinalIgnoreCase) ||
            t.Contains("por quê", StringComparison.OrdinalIgnoreCase) ||
            t.Contains("por que", StringComparison.OrdinalIgnoreCase) ||
            t.Contains("explica", StringComparison.OrdinalIgnoreCase))
            return NivelMentoria.Conceito;
        if (t.Contains("orienta", StringComparison.OrdinalIgnoreCase) ||
            t.Contains("por onde começo", StringComparison.OrdinalIgnoreCase) ||
            t.Contains("por onde comeco", StringComparison.OrdinalIgnoreCase))
            return NivelMentoria.Orientacao;
        return null;
    }

    public static bool ParecePedidoConfirmacao(string texto) =>
        texto.Contains("resolvi", StringComparison.OrdinalIgnoreCase) ||
        texto.Contains("deu certo", StringComparison.OrdinalIgnoreCase) ||
        texto.Contains("consegui", StringComparison.OrdinalIgnoreCase) ||
        texto.Contains("funcionou", StringComparison.OrdinalIgnoreCase) ||
        texto.Contains("terminei", StringComparison.OrdinalIgnoreCase);

    public static GuiaMentoria Montar(
        Mundo m,
        NivelMentoria? nivelPedido = null,
        Passo? passo = null,
        MaquinaId? maquina = null,
        string? chamadoId = null)
    {
        var topico = ResolverTopico(m, passo, chamadoId);
        var equipamento = NomeEquipamento(m, maquina);
        var objetivo = Cobra.ObjetivoPublico(m, passo);
        var tentativas = ContarTentativas(m.Cobra, topico);
        var recorrente = ErroMaisRecorrente(m.Cobra, topico);
        var reconhecida = SolucaoAtualValida(m, topico, passo);

        var nivel = nivelPedido ?? ProximoNivel(m.Cobra, topico);
        var variacao = m.Cobra.VariacaoIndice;

        if (!Roteiros.TryGetValue(topico, out var roteiro))
        {
            var msgGeral = reconhecida
                ? "Tudo verificado por aqui! Se mexer em alguma configuração, basta testar novamente na geração atual."
                : $"{Aberturas[variacao % Aberturas.Length]} Em {equipamento}, o foco agora é: {objetivo}";
            return new GuiaMentoria(topico, objetivo, equipamento, "Diagnóstico baseado em evidência",
                nivel, TituloNivel(nivel), msgGeral, reconhecida, recorrente is not null, tentativas, recorrente?.CodigoErro);
        }

        if (reconhecida)
        {
            return new GuiaMentoria(topico, objetivo, equipamento, roteiro.ConceitoChave,
                nivel, "Solução reconhecida", $"{roteiro.Reconhecimento} ({equipamento}.)",
                SolucaoReconhecida: true, ErroRecorrente: false, tentativas, null);
        }

        var prefixo = recorrente is not null
            ? $"{AberturasRecorrencia[variacao % AberturasRecorrencia.Length]} ({recorrente.Vezes}× {DescricaoErro(recorrente.CodigoErro)}). "
            : tentativas > 0
                ? $"Vi sua tentativa anterior ({tentativas}). "
                : $"{Aberturas[variacao % Aberturas.Length]} ";

        var corpo = nivel switch
        {
            NivelMentoria.Orientacao => roteiro.Orientacao,
            NivelMentoria.Conceito => $"{roteiro.ConceitoChave}: {roteiro.Conceito}",
            NivelMentoria.Investigacao => $"Em {equipamento}: {roteiro.Investigacao}",
            _ => $"Em {equipamento}: {roteiro.ResolucaoGuiada} {FechosGuiados[variacao % FechosGuiados.Length]}",
        };

        return new GuiaMentoria(
            topico,
            objetivo,
            equipamento,
            roteiro.ConceitoChave,
            nivel,
            TituloNivel(nivel),
            LimparCrases(prefixo + corpo),
            SolucaoReconhecida: false,
            ErroRecorrente: recorrente is not null,
            tentativas,
            recorrente?.CodigoErro);
    }

    static NivelMentoria ProximoNivel(EstadoCobra cobra, string topico)
    {
        if (cobra.UltimoTopico != topico || cobra.NivelMentoriaAtual <= 0) return NivelMentoria.Orientacao;
        return (NivelMentoria)Math.Min(4, cobra.NivelMentoriaAtual + 1);
    }
}
