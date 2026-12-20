namespace Manguinhos.Motor;

/// <summary>Próximo passo calculado a partir da mesma evidência usada em Rotina.Concluir.</summary>
public sealed record Orientacao(Chamado Chamado, Local Destino, bool NoLocal, bool Pronto,
    string Instrucao, int MinutosRestantes)
{
    public string Tempo => MinutosRestantes switch
    {
        0 => "Último minuto",
        < 60 => $"Prazo em {MinutosRestantes} min",
        _ => $"Prazo em {MinutosRestantes / 60}h{MinutosRestantes % 60:00}",
    };

    public int Passo => Pronto ? 3 : NoLocal ? 2 : 1;

    public static Orientacao Criar(Chamado chamado, Rotina rotina, Mundo mundo)
    {
        var r = chamado.Requisito;
        var destino = Rotina.EhDoLaboratorio(r) ? Local.Colegio
            : Rotina.EhDoServidor(r) || r is Requisito.PortalComprovado or Requisito.PortalSeguro ? Local.Quarto : Local.Grafica;
        var remoto = destino == Local.Grafica && mundo.Local == Local.Quarto &&
            GraficaBairro.RemotoDisponivel(mundo) && !(r == Requisito.FilaLiberada && mundo.Grafica.PapelAtolado);
        var local = mundo.Local == destino || remoto;
        var pronto = Rotina.Atende(r, mundo);
        var instrucao = pronto ? "Teste válido. Abra o chamado e escolha Comprovar."
            : !local ? rotina.MotivoFechado(destino) ?? $"Abra o Mapa no celular e vá para {Homelab.NomeDe(destino)}."
            : (remoto ? "Acesso remoto · " : "") + (Seguranca.Pendencia(r, mundo) ?? Investigar(r, mundo));
        return new(chamado, destino, local, pronto, instrucao, Math.Max(0, chamado.Prazo - rotina.Minuto));
    }

    static string Investigar(Requisito r, Mundo m) => r switch
    {
        Requisito.PortalComprovado => "No PC de casa, confira se portal.lab exibe o portal correto.",
        Requisito.ImpressaoPeloPc => "Investigue a impressora no PC do balcão e imprima uma página de teste por ele.",
        Requisito.FilaLiberada when m.Grafica.PapelAtolado => "Examine a impressora da gráfica. Preserve os pedidos da fila.",
        Requisito.FilaLiberada => "Confira a fila no PC do balcão. Verifique os pedidos e imprima uma página de teste.",
        Requisito.EspacoLivre => "Confira o espaço livre na partição raiz do PC do balcão.",
        Requisito.InternetNoBalcao => "Teste a conexão do PC do balcão com um endereço fora da rede local.",
        Requisito.RedeNoPc07 => "No laboratório, teste a conexão do PC 07 com o gateway.",
        Requisito.WifiDoLab => "No laboratório, teste a navegação pelo Wi-Fi com o celular.",
        Requisito.ProjetorComImagem => "Confira se a tela do laboratório mostra a imagem do PC do professor.",
        Requisito.DiscoPc05 when m.Laboratorio.DiscoPc05Novo => "Confira o sistema instalado e a saúde do disco novo no PC 05.",
        Requisito.DiscoPc05 => "No laboratório, investigue a saúde do disco do PC 05.",
        Requisito.PortalSobeSozinho => "Confira a inicialização do serviço e teste portal.lab pelo PC de casa.",
        Requisito.PortalPeloFirewall => "Confira as regras permanentes do servidor e teste portal.lab pelo PC de casa.",
        Requisito.PedidosNoAr => "Confira a página de pedidos em portal.lab pelo PC de casa, com o SELinux ativo.",
        _ => throw new ArgumentOutOfRangeException(nameof(r)),
    };
}
