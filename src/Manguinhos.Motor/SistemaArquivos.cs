using System.Collections.Immutable;
using System.Globalization;
using System.Text;

namespace Manguinhos.Motor;

public sealed record LocalArquivo(string Nome, string Caminho, string Icone);

public sealed record SegmentoCaminho(string Rotulo, string Caminho);

public sealed record ItemArquivo(
    string Nome,
    string Caminho,
    bool Diretorio,
    string Tipo,
    long TamanhoBytes,
    MaquinaId Maquina,
    string Proprietario,
    string Grupo,
    string PermissoesOctal,
    string PermissoesTexto,
    bool SomenteLeitura,
    string? ContextoSelinux = null,
    int QuantidadeItens = 0,
    int QuantidadeLinhas = 0);

public sealed record ResultadoOperacaoArquivo(
    Mundo Mundo,
    string Saida,
    bool Aceita,
    bool Conflito = false,
    bool Protegido = false,
    bool NaoEncontrado = false);

/// <summary>
/// Regras puras do gerenciador de arquivos e do editor do MouriscoOS:
/// navegação, resolução de caminhos, pesquisa sem acentuação/caixa,
/// metadados e permissões determinísticos, e operações simuladas seguras.
/// </summary>
public static class SistemaArquivos
{
    public const int LimiteHistorico = 50;
    public const int LimiteDocumentosAbertos = 16;
    public const int LimiteTamanhoNome = 128;
    public const int LimiteTamanhoCaminho = 512;

    public static string NormalizarTextoBusca(string texto)
    {
        if (string.IsNullOrEmpty(texto)) return "";
        var decomposto = texto.Normalize(NormalizationForm.FormD);
        var sb = new StringBuilder(decomposto.Length);
        foreach (var c in decomposto)
            if (CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark)
                sb.Append(char.ToLowerInvariant(c));
        return sb.ToString().Normalize(NormalizationForm.FormC);
    }

    public static string DiretorioInicial(MaquinaId maquina) => TerminalProdutividade.DiretorioInicial(maquina);

    public static string DiretorioPai(string caminho)
    {
        var limpo = NormalizarCaminho(caminho);
        if (limpo == "/") return "/";
        var i = limpo.LastIndexOf('/');
        return i <= 0 ? "/" : limpo[..i];
    }

    public static string NomeDe(string caminho)
    {
        var limpo = NormalizarCaminho(caminho);
        if (limpo == "/") return "/";
        var i = limpo.LastIndexOf('/');
        return i < 0 ? limpo : limpo[(i + 1)..];
    }

    public static string Combinar(string diretorio, string nome)
    {
        var dir = NormalizarCaminho(diretorio);
        var n = nome.Trim().Trim('/');
        return dir == "/" ? "/" + n : $"{dir}/{n}";
    }

    public static string NormalizarCaminho(string caminho, string diretorioBase = "/", string? home = null)
    {
        var bruto = (caminho ?? "").Trim().Replace('\\', '/');
        if (bruto.Length == 0) return NormalizarCaminho(diretorioBase);
        if (bruto == "~") return home is not null ? NormalizarCaminho(home) : "/";
        if (bruto.StartsWith("~/", StringComparison.Ordinal))
            bruto = (home ?? "/root").TrimEnd('/') + bruto[1..];
        if (!bruto.StartsWith('/'))
            bruto = (diretorioBase.Length == 0 ? "/" : diretorioBase).TrimEnd('/') + "/" + bruto;

        var partes = new List<string>();
        foreach (var seg in bruto.Split('/', StringSplitOptions.RemoveEmptyEntries))
        {
            if (seg == ".") continue;
            if (seg == "..")
            {
                if (partes.Count > 0) partes.RemoveAt(partes.Count - 1);
                continue;
            }
            partes.Add(seg);
        }
        return partes.Count == 0 ? "/" : "/" + string.Join('/', partes);
    }

    public static bool NomeValido(string? nome)
    {
        if (string.IsNullOrWhiteSpace(nome)) return false;
        var limpo = nome.Trim();
        if (limpo is "." or "..") return false;
        if (limpo.Length > LimiteTamanhoNome) return false;
        if (limpo.Contains('/') || limpo.Contains('\\') || limpo.Contains('\0') || limpo.Contains('\n') || limpo.Contains('\r'))
            return false;
        return true;
    }

    public static bool CaminhoValido(string? caminho)
    {
        if (string.IsNullOrWhiteSpace(caminho)) return false;
        if (caminho.Length > LimiteTamanhoCaminho) return false;
        if (!caminho.StartsWith('/')) return false;
        if (caminho.Contains('\0') || caminho.Contains('\\') || caminho.Contains('\n') || caminho.Contains('\r'))
            return false;
        if (caminho != "/" && caminho.EndsWith('/')) return false;
        if (caminho.Contains("//", StringComparison.Ordinal)) return false;
        foreach (var seg in caminho.Split('/', StringSplitOptions.RemoveEmptyEntries))
            if (seg is "." or ".." || seg.Length > LimiteTamanhoNome) return false;
        return true;
    }

    public static ImmutableList<SegmentoCaminho> Breadcrumbs(string caminho)
    {
        var norm = NormalizarCaminho(caminho);
        var builder = ImmutableList.CreateBuilder<SegmentoCaminho>();
        builder.Add(new SegmentoCaminho("/", "/"));
        if (norm == "/") return builder.ToImmutable();
        var acumulado = "";
        foreach (var parte in norm.Split('/', StringSplitOptions.RemoveEmptyEntries))
        {
            acumulado += "/" + parte;
            builder.Add(new SegmentoCaminho(parte, acumulado));
        }
        return builder.ToImmutable();
    }

    public static bool DiretorioExiste(Mundo m, MaquinaId maquina, string diretorio)
    {
        var norm = NormalizarCaminho(diretorio);
        if (norm == "/") return true;
        var prefixo = $"{maquina}:{norm}/";
        return m.Arquivos.Keys.Any(k => k.StartsWith(prefixo, StringComparison.Ordinal));
    }

    public static bool ArquivoExiste(Mundo m, MaquinaId maquina, string caminho) =>
        m.Arquivos.ContainsKey(Mundo.Chave(maquina, NormalizarCaminho(caminho)));

    public static bool EhSomenteLeitura(MaquinaId maquina, string caminho) =>
        Homelab.SomenteLeitura.Contains(Mundo.Chave(maquina, NormalizarCaminho(caminho)));

    public static (string Proprietario, string Grupo) ProprietarioDe(MaquinaId maquina, string caminho)
    {
        var norm = NormalizarCaminho(caminho);
        if (norm.StartsWith("/home/balcao", StringComparison.Ordinal)) return ("balcao", "balcao");
        if (norm.StartsWith("/home/professor", StringComparison.Ordinal)) return ("professor", "professor");
        if (norm.StartsWith("/home/aluno", StringComparison.Ordinal)) return ("aluno", "aluno");
        if (norm.StartsWith("/home/telecentro", StringComparison.Ordinal)) return ("telecentro", "telecentro");
        if (maquina == MaquinaId.PcGrafica && norm.StartsWith("/etc/cups", StringComparison.Ordinal)) return ("root", "lp");
        if (maquina == MaquinaId.SwitchLab) return ("admin", "admin");
        return ("root", "root");
    }

    public static string TipoDe(string caminho, bool diretorio)
    {
        if (diretorio) return "Pasta";
        var nome = NomeDe(caminho).ToLowerInvariant();
        if (nome == "hosts") return "Tabela de nomes";
        if (nome == "os-release") return "Identificação do sistema";
        if (nome.EndsWith(".html", StringComparison.Ordinal) || nome.EndsWith(".htm", StringComparison.Ordinal)) return "Página HTML";
        if (nome.EndsWith(".conf", StringComparison.Ordinal) || nome.EndsWith(".cfg", StringComparison.Ordinal) || nome.EndsWith(".config", StringComparison.Ordinal)) return "Configuração";
        if (nome.EndsWith(".leases", StringComparison.Ordinal)) return "Concessões DHCP";
        if (nome.EndsWith(".log", StringComparison.Ordinal)) return "Registro de eventos";
        if (nome.EndsWith(".pdf", StringComparison.Ordinal)) return "Documento PDF";
        if (nome.EndsWith(".zip", StringComparison.Ordinal) || nome.EndsWith(".tar", StringComparison.Ordinal) || nome.EndsWith(".gz", StringComparison.Ordinal)) return "Arquivo compactado";
        if (nome.EndsWith(".json", StringComparison.Ordinal)) return "Dados JSON";
        if (nome.EndsWith(".sh", StringComparison.Ordinal)) return "Script de shell";
        if (nome.EndsWith(".txt", StringComparison.Ordinal) || nome.EndsWith(".md", StringComparison.Ordinal)) return "Documento de texto";
        if (nome.StartsWith("running-config", StringComparison.Ordinal)) return "Configuração de rede";
        return "Arquivo de texto";
    }

    public static string FormatarTamanho(long bytes)
    {
        if (bytes < 1024) return $"{bytes} B";
        if (bytes < 1024 * 1024) return $"{bytes / 1024.0:0.#} KB".Replace('.', ',');
        return $"{bytes / (1024.0 * 1024.0):0.#} MB".Replace('.', ',');
    }

    public static ItemArquivo? Propriedades(Mundo m, MaquinaId maquina, string caminho)
    {
        var norm = NormalizarCaminho(caminho);
        var chave = Mundo.Chave(maquina, norm);
        var (dono, grupo) = ProprietarioDe(maquina, norm);
        if (m.Arquivos.TryGetValue(chave, out var conteudo))
        {
            var somenteLeitura = Homelab.SomenteLeitura.Contains(chave);
            var bytes = Encoding.UTF8.GetByteCount(conteudo);
            var linhas = conteudo.Length == 0 ? 0 : conteudo.Count(c => c == '\n') + (conteudo.EndsWith('\n') ? 0 : 1);
            var selinux = maquina == MaquinaId.Servidor ? ServidorCasa.ContextoDe(m, norm) : null;
            return new ItemArquivo(
                NomeDe(norm),
                norm,
                Diretorio: false,
                TipoDe(norm, false),
                bytes,
                maquina,
                dono,
                grupo,
                somenteLeitura ? "0444" : "0644",
                somenteLeitura ? "-r--r--r--" : "-rw-r--r--",
                somenteLeitura,
                selinux,
                QuantidadeItens: 0,
                QuantidadeLinhas: linhas);
        }

        if (DiretorioExiste(m, maquina, norm))
        {
            var filhos = ListarDiretorio(m, maquina, norm);
            var prefixo = norm == "/" ? $"{maquina}:/" : $"{maquina}:{norm}/";
            long totalBytes = 0;
            var contemProtegido = false;
            foreach (var (k, v) in m.Arquivos)
            {
                if (!k.StartsWith(prefixo, StringComparison.Ordinal)) continue;
                totalBytes += Encoding.UTF8.GetByteCount(v);
                if (Homelab.SomenteLeitura.Contains(k)) contemProtegido = true;
            }
            var selinux = maquina == MaquinaId.Servidor && norm != "/" ? ServidorCasa.ContextoDe(m, norm) : null;
            return new ItemArquivo(
                NomeDe(norm),
                norm,
                Diretorio: true,
                "Pasta",
                totalBytes,
                maquina,
                dono,
                grupo,
                contemProtegido ? "0555" : "0755",
                contemProtegido ? "dr-xr-xr-x" : "drwxr-xr-x",
                SomenteLeitura: contemProtegido,
                ContextoSelinux: selinux,
                QuantidadeItens: filhos.Count);
        }

        return null;
    }

    public static ImmutableList<LocalArquivo> LocaisDe(Mundo m, MaquinaId maquina)
    {
        var caminhos = m.ArquivosDe(maquina);
        var builder = ImmutableList.CreateBuilder<LocalArquivo>();
        void Tentar(string nome, string dir, string icone)
        {
            if (dir == "/" || caminhos.Any(c => c.StartsWith(dir + "/", StringComparison.Ordinal)))
                if (builder.All(l => l.Caminho != dir))
                    builder.Add(new LocalArquivo(nome, dir, icone));
        }

        var home = DiretorioInicial(maquina);
        if (home != "/") Tentar("Início", home, "folder");
        Tentar("Downloads", home + "/Downloads", "folder");
        Tentar("Configurações (/etc)", "/etc", "wrench");
        Tentar("Serviços (/srv)", "/srv", "folder");
        Tentar("Web (/var/www)", "/var/www", "globo");
        Tentar("Registros (/var/log)", "/var/log", "calendar");
        Tentar("Painel (/www)", "/www", "globo");
        Tentar("Dados (/var)", "/var", "folder");
        Tentar("Pastas (/home)", "/home", "folder");
        Tentar("Raiz (/)", "/", "folder");
        return builder.ToImmutable();
    }

    public static ImmutableList<ItemArquivo> ListarDiretorio(Mundo m, MaquinaId maquina, string diretorio)
    {
        var norm = NormalizarCaminho(diretorio);
        var prefixo = norm == "/" ? "/" : norm + "/";
        var pastas = new HashSet<string>(StringComparer.Ordinal);
        var arquivos = new List<ItemArquivo>();

        foreach (var caminho in m.ArquivosDe(maquina))
        {
            if (!caminho.StartsWith(prefixo, StringComparison.Ordinal)) continue;
            var resto = caminho[prefixo.Length..];
            if (resto.Length == 0) continue;
            var barra = resto.IndexOf('/');
            if (barra >= 0)
            {
                var subpasta = resto[..barra];
                pastas.Add(norm == "/" ? "/" + subpasta : $"{norm}/{subpasta}");
            }
            else if (Propriedades(m, maquina, caminho) is { } item)
            {
                arquivos.Add(item);
            }
        }

        var resultado = new List<ItemArquivo>(pastas.Count + arquivos.Count);
        foreach (var pasta in pastas.OrderBy(p => p, StringComparer.OrdinalIgnoreCase))
            if (Propriedades(m, maquina, pasta) is { } itemPasta)
                resultado.Add(itemPasta);
        resultado.AddRange(arquivos.OrderBy(a => a.Nome, StringComparer.OrdinalIgnoreCase));
        return resultado.ToImmutableList();
    }

    public static ImmutableList<ItemArquivo> Pesquisar(Mundo m, MaquinaId estacao, MaquinaId maquina, string consulta, string? sobDiretorio = null)
    {
        if (!Computadores.Acessivel(m, estacao, maquina)) return ImmutableList<ItemArquivo>.Empty;
        var termo = NormalizarTextoBusca((consulta ?? "").Trim());
        if (termo.Length == 0)
            return ListarDiretorio(m, maquina, sobDiretorio ?? "/");

        var baseDir = sobDiretorio is null ? "/" : NormalizarCaminho(sobDiretorio);
        var prefixoBase = baseDir == "/" ? "/" : baseDir + "/";
        var pastasEncontradas = new HashSet<string>(StringComparer.Ordinal);
        var itens = new List<ItemArquivo>();

        foreach (var caminho in m.ArquivosDe(maquina))
        {
            if (!caminho.StartsWith(prefixoBase, StringComparison.Ordinal)) continue;
            var pai = DiretorioPai(caminho);
            while (pai != "/" && pai.StartsWith(prefixoBase.TrimEnd('/'), StringComparison.Ordinal))
            {
                if (pastasEncontradas.Add(pai) &&
                    (NormalizarTextoBusca(NomeDe(pai)).Contains(termo, StringComparison.Ordinal) ||
                     NormalizarTextoBusca(pai).Contains(termo, StringComparison.Ordinal)))
                {
                    if (Propriedades(m, maquina, pai) is { } itemPasta) itens.Add(itemPasta);
                }
                pai = DiretorioPai(pai);
            }
            var nome = NomeDe(caminho);
            if (NormalizarTextoBusca(nome).Contains(termo, StringComparison.Ordinal) ||
                NormalizarTextoBusca(caminho).Contains(termo, StringComparison.Ordinal))
            {
                if (Propriedades(m, maquina, caminho) is { } item) itens.Add(item);
            }
        }

        return itens
            .OrderByDescending(i => i.Diretorio)
            .ThenByDescending(i => NormalizarTextoBusca(i.Nome).Contains(termo, StringComparison.Ordinal))
            .ThenBy(i => i.Nome, StringComparer.OrdinalIgnoreCase)
            .ThenBy(i => i.Caminho, StringComparer.OrdinalIgnoreCase)
            .ToImmutableList();
    }

    public static string SugerirNomeSemConflito(Mundo m, MaquinaId maquina, string destino)
    {
        var norm = NormalizarCaminho(destino);
        if (!ExisteQualquer(m, maquina, norm)) return norm;
        var dir = DiretorioPai(norm);
        var nome = NomeDe(norm);
        var ponto = nome.LastIndexOf('.');
        var temExt = ponto > 0;
        var baseNome = temExt ? nome[..ponto] : nome;
        var ext = temExt ? nome[ponto..] : "";

        for (var i = 1; i <= 99; i++)
        {
            var sufixo = i == 1 ? " (cópia)" : $" (cópia {i})";
            var candidato = Combinar(dir, baseNome + sufixo + ext);
            if (!ExisteQualquer(m, maquina, candidato)) return candidato;
        }
        return Combinar(dir, baseNome + " (nova)" + ext);
    }

    static bool ExisteQualquer(Mundo m, MaquinaId maquina, string caminho) =>
        ArquivoExiste(m, maquina, caminho) || DiretorioExiste(m, maquina, caminho);

    static IEnumerable<string> ArquivosSob(Mundo m, MaquinaId maquina, string caminho)
    {
        var norm = NormalizarCaminho(caminho);
        var prefixoDir = norm == "/" ? "/" : norm + "/";
        return m.ArquivosDe(maquina)
            .Where(p => p == norm || p.StartsWith(prefixoDir, StringComparison.Ordinal))
            .ToList();
    }

    static Mundo Alterado(Mundo m, MaquinaId maquina) =>
        GraficaBairro.EhDaGrafica(maquina) ? GraficaBairro.Alterado(m)
        : LaboratorioColegio.EhDoLaboratorio(maquina) ? LaboratorioColegio.Alterado(m)
        : RedeTelecentro.Contem(maquina) ? m
        : Homelab.Alterado(m);

    public static ResultadoOperacaoArquivo Copiar(Mundo m, MaquinaId maquina, string origem, string destino, bool sobrescrever = false, MaquinaId? estacao = null)
    {
        if (estacao is { } o && !Computadores.Acessivel(m, o, maquina))
            return new(m, Homelab.SemAcesso(m, maquina).Saida, false);
        if (!Homelab.Alcanca(m, maquina))
            return new(m, Homelab.SemAcesso(m, maquina).Saida, false);
        if (!CaminhoValido(origem) || !CaminhoValido(destino))
            return new(m, "Caminho inválido para cópia.", false);

        var orig = NormalizarCaminho(origem);
        var dest = NormalizarCaminho(destino);
        if (orig == "/" || dest == "/")
            return new(m, "Não é possível copiar para ou a partir da raiz (/).", false);

        var fontes = ArquivosSob(m, maquina, orig).ToList();
        if (fontes.Count == 0)
            return new(m, $"{orig}: arquivo ou pasta não encontrado.", false, NaoEncontrado: true);

        var ehDir = !(fontes.Count == 1 && fontes[0] == orig);
        if (ehDir && (dest == orig || dest.StartsWith(orig + "/", StringComparison.Ordinal)))
            return new(m, "Não é possível copiar uma pasta para dentro dela mesma.", false);

        if (orig == dest)
            return new(m, $"Conflito: '{dest}' já existe.", false, Conflito: true);

        var arquivos = m.Arquivos;
        var contextos = m.Servidor.Contextos;
        foreach (var fonte in fontes)
        {
            var novoCaminho = dest + fonte[orig.Length..];
            var chaveDest = Mundo.Chave(maquina, novoCaminho);
            if (Homelab.SomenteLeitura.Contains(chaveDest))
                return new(m, $"{novoCaminho}: destino protegido (somente leitura).", false, Protegido: true);
            if (arquivos.ContainsKey(chaveDest) && !sobrescrever)
                return new(m, $"Conflito: '{novoCaminho}' já existe.", false, Conflito: true);
            arquivos = arquivos.SetItem(chaveDest, m.Ler(maquina, fonte)!);
            if (maquina == MaquinaId.Servidor)
                contextos = contextos.Remove(novoCaminho);
        }

        if (arquivos.Count == m.Arquivos.Count && arquivos.All(kv => m.Arquivos.TryGetValue(kv.Key, out var ant) && ant == kv.Value))
            return new(m, "Nada mudou.", true);

        var novo = maquina == MaquinaId.Servidor
            ? m with { Arquivos = arquivos, Servidor = m.Servidor with { Contextos = contextos } }
            : m with { Arquivos = arquivos };
        return new(Alterado(novo, maquina), $"{orig} copiado para {dest}.", true);
    }

    public static ResultadoOperacaoArquivo Mover(Mundo m, MaquinaId maquina, string origem, string destino, bool sobrescrever = false, MaquinaId? estacao = null)
    {
        if (estacao is { } o && !Computadores.Acessivel(m, o, maquina))
            return new(m, Homelab.SemAcesso(m, maquina).Saida, false);
        if (!Homelab.Alcanca(m, maquina))
            return new(m, Homelab.SemAcesso(m, maquina).Saida, false);
        if (!CaminhoValido(origem) || !CaminhoValido(destino))
            return new(m, "Caminho inválido para movimentação ou renomeação.", false);

        var orig = NormalizarCaminho(origem);
        var dest = NormalizarCaminho(destino);
        if (orig == "/" || dest == "/")
            return new(m, "Não é possível mover ou renomear a raiz (/).", false);

        var fontes = ArquivosSob(m, maquina, orig).ToList();
        if (fontes.Count == 0)
            return new(m, $"{orig}: arquivo ou pasta não encontrado.", false, NaoEncontrado: true);

        var ehDir = !(fontes.Count == 1 && fontes[0] == orig);
        if (orig == dest) return new(m, "Nada mudou.", true);
        if (ehDir && dest.StartsWith(orig + "/", StringComparison.Ordinal))
            return new(m, "Não é possível mover uma pasta para dentro dela mesma.", false);

        // Valida toda a operação antes de alterar o mundo (atomicidade).
        foreach (var fonte in fontes)
        {
            var chaveOrig = Mundo.Chave(maquina, fonte);
            if (Homelab.SomenteLeitura.Contains(chaveOrig))
                return new(m, $"{fonte}: somente leitura. Não é possível mover ou renomear.", false, Protegido: true);

            var novoCaminho = dest + fonte[orig.Length..];
            var chaveDest = Mundo.Chave(maquina, novoCaminho);
            if (Homelab.SomenteLeitura.Contains(chaveDest))
                return new(m, $"{novoCaminho}: destino protegido (somente leitura).", false, Protegido: true);
            if (m.Arquivos.ContainsKey(chaveDest) && !fontes.Contains(novoCaminho) && !sobrescrever)
                return new(m, $"Conflito: '{novoCaminho}' já existe.", false, Conflito: true);
        }

        var arquivos = m.Arquivos;
        var contextos = m.Servidor.Contextos;
        var copias = fontes.Select(f => (Origem: f, Destino: dest + f[orig.Length..], Conteudo: m.Ler(maquina, f)!,
            Contexto: maquina == MaquinaId.Servidor ? ServidorCasa.ContextoDe(m, f) : null)).ToList();

        foreach (var item in copias)
        {
            arquivos = arquivos.Remove(Mundo.Chave(maquina, item.Origem));
            if (maquina == MaquinaId.Servidor) contextos = contextos.Remove(item.Origem);
        }
        foreach (var item in copias)
        {
            arquivos = arquivos.SetItem(Mundo.Chave(maquina, item.Destino), item.Conteudo);
            if (maquina == MaquinaId.Servidor && item.Contexto is { } ctx && ctx != ServidorCasa.ContextoPadrao(item.Destino))
                contextos = contextos.SetItem(item.Destino, ctx);
        }

        var novo = maquina == MaquinaId.Servidor
            ? m with { Arquivos = arquivos, Servidor = m.Servidor with { Contextos = contextos } }
            : m with { Arquivos = arquivos };
        return new(Alterado(novo, maquina), $"{orig} movido para {dest}.", true);
    }

    public static ResultadoOperacaoArquivo Excluir(Mundo m, MaquinaId maquina, string caminho, MaquinaId? estacao = null)
    {
        if (estacao is { } o && !Computadores.Acessivel(m, o, maquina))
            return new(m, Homelab.SemAcesso(m, maquina).Saida, false);
        if (!Homelab.Alcanca(m, maquina))
            return new(m, Homelab.SemAcesso(m, maquina).Saida, false);
        if (!CaminhoValido(caminho))
            return new(m, "Caminho inválido para exclusão.", false);

        var norm = NormalizarCaminho(caminho);
        if (norm == "/") return new(m, "Não é possível excluir a raiz (/).", false);

        var alvos = ArquivosSob(m, maquina, norm).ToList();
        if (alvos.Count == 0)
            return new(m, $"{norm}: arquivo ou pasta não encontrado.", false, NaoEncontrado: true);

        foreach (var alvo in alvos)
        {
            if (Homelab.SomenteLeitura.Contains(Mundo.Chave(maquina, alvo)))
                return new(m, $"{alvo}: somente leitura. Exclusão recusada.", false, Protegido: true);
        }

        var arquivos = m.Arquivos;
        var contextos = m.Servidor.Contextos;
        foreach (var alvo in alvos)
        {
            arquivos = arquivos.Remove(Mundo.Chave(maquina, alvo));
            if (maquina == MaquinaId.Servidor) contextos = contextos.Remove(alvo);
        }

        var novo = maquina == MaquinaId.Servidor
            ? m with { Arquivos = arquivos, Servidor = m.Servidor with { Contextos = contextos } }
            : m with { Arquivos = arquivos };
        return new(Alterado(novo, maquina), $"{norm} excluído.", true);
    }

    public static Resultado AplicarAcao(Mundo m, Acao acao)
    {
        ResultadoOperacaoArquivo r = acao switch
        {
            Acao.CopiarArquivo c => Copiar(m, c.Maquina, c.Origem, c.Destino, c.Sobrescrever, c.OrigemEstacao),
            Acao.MoverArquivo mv => Mover(m, mv.Maquina, mv.Origem, mv.Destino, mv.Sobrescrever, mv.OrigemEstacao),
            Acao.ExcluirArquivo ex => Excluir(m, ex.Maquina, ex.Caminho, ex.OrigemEstacao),
            _ => new ResultadoOperacaoArquivo(m, "Operação de arquivo desconhecida.", false),
        };
        return new Resultado(r.Mundo, r.Saida, r.Aceita);
    }
}
