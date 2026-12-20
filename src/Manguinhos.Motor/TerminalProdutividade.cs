using System.Collections.Immutable;
using System.Text;

namespace Manguinhos.Motor;

public enum TipoLinhaTerminal
{
    Prompt,
    Comando,
    Saida,
    Sucesso,
    Aviso,
    Erro,
    Sistema,
}

public sealed record SugestaoAutocompletar(
    ImmutableArray<string> Opcoes,
    string PrefixoComum,
    string LinhaCompleta,
    int NovoCursor,
    bool Unica,
    bool Bloqueado = false);

/// <summary>
/// Regras puras de produtividade do terminal do MouriscoOS: histórico por estação,
/// pesquisa reversa, autocompletar seguro, identidade da sessão e classificação visual.
/// </summary>
public static class TerminalProdutividade
{
    public const int LimiteHistorico = 200;
    public const int LimiteTamanhoComando = 1024;

    /// <summary>Adiciona um comando ao histórico, ignorando vazios e duplicatas consecutivas.</summary>
    public static ImmutableList<string> RegistrarComando(ImmutableList<string>? historico, string comando)
    {
        var lista = historico ?? ImmutableList<string>.Empty;
        var limpo = comando.Trim();
        if (limpo.Length == 0 || limpo.Length > LimiteTamanhoComando) return lista;
        if (lista.Count > 0 && lista[^1] == limpo) return lista;
        lista = lista.Add(limpo);
        if (lista.Count > LimiteHistorico) lista = lista.RemoveRange(0, lista.Count - LimiteHistorico);
        return lista;
    }

    /// <summary>Busca incremental reversa no histórico. Retorna (-1, null) quando não há correspondência.</summary>
    public static (int Indice, string? Comando) PesquisarReverso(
        IReadOnlyList<string> historico, string termo, int partirDeIndice)
    {
        if (historico.Count == 0) return (-1, null);
        var inicio = Math.Clamp(partirDeIndice, -1, historico.Count - 1);
        if (inicio < 0) return (-1, null);
        for (var i = inicio; i >= 0; i--)
        {
            if (termo.Length == 0 || historico[i].Contains(termo, StringComparison.OrdinalIgnoreCase))
                return (i, historico[i]);
        }
        return (-1, null);
    }

    public static string UsuarioSessao(Mundo m, MaquinaId estacao, MaquinaId alvo)
    {
        var estado = Computadores.Estado(m, estacao);
        if (alvo == MaquinaId.Pc) return estado.Usuario ?? "visitante";
        if (alvo == MaquinaId.Servidor || alvo == MaquinaId.Roteador || alvo == MaquinaId.RoteadorGrafica) return "root";
        if (alvo == MaquinaId.PcGrafica) return "balcao";
        if (alvo == MaquinaId.PcProfessorLab) return "professor";
        if (alvo == MaquinaId.SwitchLab) return "admin";
        if (LaboratorioColegio.EhDoLaboratorio(alvo)) return "aluno";
        if (RedeTelecentro.Contem(alvo)) return estado.Usuario ?? "visitante";
        return estado.Usuario ?? "tecnico";
    }

    public static string HostMaquina(MaquinaId alvo) => alvo switch
    {
        MaquinaId.Pc => "pc-casa",
        MaquinaId.Roteador => "roteador",
        MaquinaId.Servidor => "servidor",
        MaquinaId.PcGrafica => "pc-grafica",
        MaquinaId.RoteadorGrafica => "roteador-grafica",
        MaquinaId.ImpressoraGrafica => "impressora",
        MaquinaId.PcProfessorLab => "pc-professor",
        MaquinaId.Pc05Lab => "pc-05",
        MaquinaId.SwitchLab => "switch-lab",
        _ => Homelab.DaMaquina(alvo).Nome.ToLowerInvariant().Replace(' ', '-').Replace('·', '-'),
    };

    public static string DiretorioInicial(MaquinaId alvo) => alvo switch
    {
        MaquinaId.PcGrafica => "/home/balcao",
        MaquinaId.PcProfessorLab => "/home/professor",
        _ when LaboratorioColegio.EhDoLaboratorio(alvo) && alvo != MaquinaId.SwitchLab => "/home/aluno",
        _ => "/root",
    };

    public static bool EhRemota(MaquinaId estacao, MaquinaId alvo) => estacao != alvo;

    public static string FormatarDiretorio(string diretorio, string home)
    {
        if (diretorio == home) return "~";
        if (home != "/" && diretorio.StartsWith(home + "/", StringComparison.Ordinal))
            return "~" + diretorio[home.Length..];
        return diretorio.Length == 0 ? "/" : diretorio;
    }

    public static string Prompt(Mundo m, MaquinaId estacao, MaquinaId alvo, string? diretorio = null)
    {
        var user = UsuarioSessao(m, estacao, alvo);
        var host = HostMaquina(alvo);
        var home = DiretorioInicial(alvo);
        var dir = FormatarDiretorio(diretorio ?? home, home);
        var simbolo = user == "root" ? "#" : "$";
        return $"{user}@{host}:{dir}{simbolo}";
    }

    public static string? ResolverDiretorio(Mundo m, MaquinaId estacao, MaquinaId alvo, string atual, string destino)
    {
        if (!Computadores.Acessivel(m, estacao, alvo)) return null;
        var home = DiretorioInicial(alvo);
        var bruto = destino.Trim();
        if (bruto.Length == 0 || bruto == "~") return home;
        if (bruto.StartsWith("~/", StringComparison.Ordinal)) bruto = home + bruto[1..];
        var caminho = bruto.StartsWith('/') ? bruto : $"{atual.TrimEnd('/')}/{bruto}";
        var partes = new List<string>();
        foreach (var seg in caminho.Split('/', StringSplitOptions.RemoveEmptyEntries))
        {
            if (seg == ".") continue;
            if (seg == "..") { if (partes.Count > 0) partes.RemoveAt(partes.Count - 1); continue; }
            partes.Add(seg);
        }
        var normalizado = "/" + string.Join('/', partes);
        if (normalizado == "/" || normalizado == home) return normalizado;
        var prefixo = $"{alvo}:{normalizado}/";
        return m.Arquivos.Keys.Any(k => k.StartsWith(prefixo, StringComparison.Ordinal)) ? normalizado : null;
    }

    public static ImmutableArray<string> ComandosDisponiveis(Mundo m, MaquinaId alvo)
    {
        var lista = new SortedSet<string>(StringComparer.Ordinal) { "help", "clear", "cd", "pwd", "ls", "cat" };
        if (GraficaBairro.EhDaGrafica(alvo))
        {
            lista.UnionWith(["ip", "ping", "curl", "host", "dig", "getent"]);
            if (alvo == MaquinaId.PcGrafica)
                lista.UnionWith(["lpstat", "lpadmin", "lp", "cancel", "df", "du", "rm", "gio", "echo"]);
            else
                lista.UnionWith(["logread", "uptime", "reboot"]);
        }
        else if (LaboratorioColegio.EhDoLaboratorio(alvo))
        {
            if (alvo == MaquinaId.SwitchLab)
            {
                lista.Clear();
                lista.UnionWith(["help", "clear", "show", "interface", "ping"]);
            }
            else
            {
                lista.UnionWith(["ip", "ethtool", "ping", "curl", "host", "dig", "getent"]);
                if (alvo == MaquinaId.Pc05Lab) lista.UnionWith(["dmesg", "smartctl", "mourisco-imagem"]);
                if (alvo == MaquinaId.PcProfessorLab) lista.UnionWith(["xrandr", "incidente"]);
            }
        }
        else if (RedeTelecentro.Contem(alvo))
        {
            lista.UnionWith(["ip", "ping", "curl", "host", "dig", "getent"]);
        }
        else
        {
            lista.UnionWith(["ip", "getent", "host", "dig", "ping", "curl", "echo"]);
            if (alvo == MaquinaId.Servidor)
                lista.UnionWith(["sha256sum", "systemctl", "journalctl", "reboot", "firewall-cmd", "getenforce", "setenforce", "ausearch", "restorecon", "mv", "cp"]);
        }
        return lista.ToImmutableArray();
    }

    static ImmutableArray<string> ArgumentosComuns(Mundo m, MaquinaId alvo, string cmd, int indiceToken)
    {
        if (indiceToken == 1)
        {
            return cmd switch
            {
                "ip" => ["addr"],
                "getent" => ["hosts"],
                "systemctl" when alvo == MaquinaId.Servidor => ["status", "start", "stop", "restart", "enable", "disable", "is-enabled"],
                "journalctl" when alvo == MaquinaId.Servidor => ["-u"],
                "setenforce" when alvo == MaquinaId.Servidor => ["0", "1", "Enforcing", "Permissive"],
                "ausearch" when alvo == MaquinaId.Servidor => ["-m"],
                "restorecon" when alvo == MaquinaId.Servidor => ["-R", "-Rv", "-v"],
                "firewall-cmd" when alvo == MaquinaId.Servidor => ["--state", "--list-all", "--permanent", "--reload"],
                "lpstat" when alvo == MaquinaId.PcGrafica => ["-p", "-o", "-v"],
                "incidente" when alvo == MaquinaId.PcProfessorLab => ["notebook"],
                "df" when alvo == MaquinaId.PcGrafica => ["-h"],
                "du" when alvo == MaquinaId.PcGrafica => ["-sh"],
                "rm" when alvo == MaquinaId.PcGrafica => ["-r"],
                "gio" when alvo == MaquinaId.PcGrafica => ["trash"],
                "show" when alvo == MaquinaId.SwitchLab => ["interfaces", "logging", "running-config"],
                "smartctl" when alvo == MaquinaId.Pc05Lab => ["-H", "-A"],
                "mourisco-imagem" when alvo == MaquinaId.Pc05Lab => ["restaurar"],
                "xrandr" when alvo == MaquinaId.PcProfessorLab => ["--output"],
                _ => ImmutableArray<string>.Empty,
            };
        }
        if (indiceToken == 2)
        {
            return cmd switch
            {
                "systemctl" when alvo == MaquinaId.Servidor => ["portal", "--now"],
                "journalctl" when alvo == MaquinaId.Servidor => ["portal"],
                "ausearch" when alvo == MaquinaId.Servidor => ["avc"],
                "gio" when alvo == MaquinaId.PcGrafica => ["--empty"],
                "smartctl" when alvo == MaquinaId.Pc05Lab => ["/dev/sda"],
                "xrandr" when alvo == MaquinaId.PcProfessorLab => ["VGA-1"],
                _ => ImmutableArray<string>.Empty,
            };
        }
        return ImmutableArray<string>.Empty;
    }

    static bool EhComandoDeCaminho(string cmd) =>
        cmd is "cat" or "ls" or "cd" or "mv" or "cp" or "rm" or "du" or "df" or "lp" or "restorecon";

    /// <summary>
    /// Lista apenas caminhos acessíveis no alvo atual. Nunca revela arquivos ou diretórios
    /// de máquinas inacessíveis segundo <see cref="Computadores.Acessivel"/>.
    /// </summary>
    public static ImmutableArray<string> CaminhosDisponiveis(
        Mundo m, MaquinaId estacao, MaquinaId alvo, string diretorioAtual, string prefixo)
    {
        if (!Computadores.Acessivel(m, estacao, alvo)) return ImmutableArray<string>.Empty;
        string dirBase;
        string filtro;
        string prefixoSaida;
        if (prefixo.Contains('/'))
        {
            var barra = prefixo.LastIndexOf('/');
            var parteDir = prefixo[..(barra + 1)];
            filtro = prefixo[(barra + 1)..];
            dirBase = parteDir.StartsWith('/') ? parteDir : $"{diretorioAtual.TrimEnd('/')}/{parteDir}";
            prefixoSaida = parteDir;
        }
        else
        {
            dirBase = diretorioAtual;
            filtro = prefixo;
            prefixoSaida = "";
        }
        if (!dirBase.EndsWith('/')) dirBase += "/";
        var chaveBase = $"{alvo}:{dirBase}";
        var opcoes = new SortedSet<string>(StringComparer.Ordinal);
        foreach (var chave in m.Arquivos.Keys)
        {
            if (!chave.StartsWith(chaveBase, StringComparison.Ordinal)) continue;
            var resto = chave[chaveBase.Length..];
            var proxBarra = resto.IndexOf('/');
            var nome = proxBarra >= 0 ? resto[..(proxBarra + 1)] : resto;
            if (nome.StartsWith(filtro, StringComparison.Ordinal))
                opcoes.Add(prefixoSaida + nome);
        }
        // Fallback: se o jogador digitar um caminho absoluto sem ter arquivos em diretorioAtual, tenta a raiz.
        if (opcoes.Count == 0 && !prefixo.Contains('/') && dirBase != "/")
        {
            var raizBase = $"{alvo}:/";
            foreach (var chave in m.Arquivos.Keys)
            {
                if (!chave.StartsWith(raizBase, StringComparison.Ordinal)) continue;
                var resto = chave[raizBase.Length..];
                var proxBarra = resto.IndexOf('/');
                var nome = proxBarra >= 0 ? resto[..(proxBarra + 1)] : resto;
                if (nome.StartsWith(filtro, StringComparison.Ordinal))
                    opcoes.Add("/" + nome);
            }
        }
        return opcoes.ToImmutableArray();
    }

    public static SugestaoAutocompletar Autocompletar(
        Mundo m, MaquinaId estacao, MaquinaId alvo, string diretorioAtual, string linha, int cursor)
    {
        var pos = Math.Clamp(cursor, 0, linha.Length);
        var antes = linha[..pos];
        var depois = linha[pos..];
        var ultimoEspaco = antes.LastIndexOf(' ');
        var token = ultimoEspaco < 0 ? antes : antes[(ultimoEspaco + 1)..];
        var prefixoAntes = ultimoEspaco < 0 ? "" : antes[..(ultimoEspaco + 1)];
        var tokensAntes = antes.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        var emNovoToken = antes.EndsWith(' ') || token.Length == 0;
        var indiceToken = ultimoEspaco < 0 ? 0 : tokensAntes.Length - (emNovoToken ? 0 : 1);

        ImmutableArray<string> candidatos;
        var bloqueado = false;
        if (indiceToken == 0)
        {
            candidatos = ComandosDisponiveis(m, alvo)
                .Where(c => c.StartsWith(token, StringComparison.Ordinal))
                .ToImmutableArray();
        }
        else
        {
            var cmd = tokensAntes[0];
            var args = ArgumentosComuns(m, alvo, cmd, indiceToken)
                .Where(a => a.StartsWith(token, StringComparison.Ordinal))
                .ToImmutableArray();
            if (args.Length > 0)
            {
                candidatos = args;
            }
            else if (EhComandoDeCaminho(cmd))
            {
                if (!Computadores.Acessivel(m, estacao, alvo))
                {
                    candidatos = ImmutableArray<string>.Empty;
                    bloqueado = true;
                }
                else
                {
                    candidatos = CaminhosDisponiveis(m, estacao, alvo, diretorioAtual, token);
                }
            }
            else
            {
                candidatos = ImmutableArray<string>.Empty;
            }
        }

        if (candidatos.Length == 0)
            return new SugestaoAutocompletar(candidatos, token, linha, pos, Unica: false, Bloqueado: bloqueado);

        var comum = PrefixoComum(candidatos);
        var unica = candidatos.Length == 1;
        var insercao = unica ? candidatos[0] : comum;
        // Adiciona espaço ao completar comando ou argumento completo (exceto diretórios terminando em '/').
        if (unica && !insercao.EndsWith('/') && (depois.Length == 0 || !depois.StartsWith(' ')))
            insercao += " ";
        var novaAntes = prefixoAntes + insercao;
        return new SugestaoAutocompletar(candidatos, comum, novaAntes + depois, novaAntes.Length, unica, bloqueado);
    }

    static string PrefixoComum(IReadOnlyList<string> itens)
    {
        if (itens.Count == 0) return "";
        var sb = new StringBuilder(itens[0]);
        for (var i = 1; i < itens.Count; i++)
        {
            var s = itens[i];
            var max = Math.Min(sb.Length, s.Length);
            var j = 0;
            while (j < max && sb[j] == s[j]) j++;
            sb.Length = j;
            if (sb.Length == 0) break;
        }
        return sb.ToString();
    }

    public static TipoLinhaTerminal ClassificarSaida(string saida, bool aceita, string? entrada = null)
    {
        if (!aceita)
        {
            if (saida.Contains("Use ", StringComparison.Ordinal) ||
                saida.Contains("não disponível", StringComparison.OrdinalIgnoreCase) ||
                saida.Contains("Sem conexão", StringComparison.OrdinalIgnoreCase))
                return TipoLinhaTerminal.Aviso;
            return TipoLinhaTerminal.Erro;
        }
        if (saida.Contains("HTTP 200", StringComparison.Ordinal) ||
            saida.Contains("active (running)", StringComparison.OrdinalIgnoreCase) ||
            saida.Contains("64 bytes from", StringComparison.OrdinalIgnoreCase) ||
            saida == "enabled" ||
            saida.Contains("restaurada", StringComparison.OrdinalIgnoreCase))
            return TipoLinhaTerminal.Sucesso;
        if (saida.Contains("inactive", StringComparison.OrdinalIgnoreCase) ||
            saida.Contains("DOWN", StringComparison.Ordinal) ||
            saida.Contains("vazio", StringComparison.OrdinalIgnoreCase))
            return TipoLinhaTerminal.Aviso;
        return TipoLinhaTerminal.Saida;
    }
}
