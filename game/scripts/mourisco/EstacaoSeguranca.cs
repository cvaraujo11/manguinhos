using System.Linq;
using Godot;
using Manguinhos.Motor;

namespace Manguinhos.Jogo;

public partial class Estacao
{
    sealed class PainelSeguranca(Janela janela)
    {
        public readonly Janela Janela = janela;
        public readonly OptionButton Alvo = new() { FitToLongestItem = false, ClipText = true };
        public OptionButton Arquivo = null!;
        public readonly Label Titulo = new() { AutowrapMode = TextServer.AutowrapMode.WordSmart };
        public readonly RichTextLabel Detalhe = new()
        {
            FitContent = true, ScrollActive = false, SelectionEnabled = true,
            AutowrapMode = TextServer.AutowrapMode.WordSmart, FocusMode = Control.FocusModeEnum.All,
        };
        public Button Copiar = null!, Acao = null!;
        public MaquinaId? Origem;
        public MaquinaId Maquina;
        public string? Caminho;
        public Mundo? Ultimo;
    }

    PainelSeguranca _integridade = null!, _incidentes = null!;

    void MontarSeguranca()
    {
        _integridade = CriarPainel("integridade", true);
        _incidentes = CriarPainel("incidentes", false);
    }

    PainelSeguranca CriarPainel(string id, bool arquivos)
    {
        var app = CatalogoAplicativos.Obter(id);
        var j = NovaJanela(app.Nome, new Vector2(48, 24), new Vector2(600, 350));
        var p = new PainelSeguranca(j);
        j.IntegrarAlvo(p.Alvo);
        p.Alvo.Resized += () => AtualizarPilula(p.Alvo, p.Maquina);
        p.Alvo.ItemSelected += i =>
        {
            p.Maquina = (MaquinaId)p.Alvo.GetItemId((int)i);
            p.Caminho = null;
            ExibirSeguranca(p);
        };
        p.Copiar = Botao(j.Acoes, "Copiar", () => CopiarTextoCompartilhado(p.Detalhe.Text, app.Nome));
        p.Titulo.AddThemeFontSizeOverride("font_size", TemaMourisco.Secao);
        var rolagem = new ScrollContainer
        {
            FollowFocus = true, HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled,
            SizeFlagsVertical = Control.SizeFlags.ExpandFill,
        };
        var corpo = new VBoxContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        corpo.AddThemeConstantOverride("separation", TemaMourisco.Md);
        j.Conteudo.AddChild(rolagem);
        rolagem.AddChild(corpo);
        corpo.AddChild(p.Titulo);
        if (arquivos)
        {
            p.Arquivo = new OptionButton { FitToLongestItem = false, ClipText = true };
            corpo.AddChild(p.Arquivo);
            p.Arquivo.ItemSelected += i =>
            {
                p.Caminho = p.Arquivo.GetItemText((int)i);
                ExibirSeguranca(p);
            };
            p.Detalhe.AddThemeFontOverride("normal_font", TemaMourisco.Mono);
        }
        corpo.AddChild(p.Detalhe);
        p.Detalhe.AddThemeFontSizeOverride("normal_font_size", TemaMourisco.Corpo);
        p.Acao = Botao(corpo, arquivos ? "Registrar verificação" : "Compartilhar com a Cobra", () =>
        {
            if (arquivos) Aplicar(new Acao.Comando(p.Maquina, "sha256sum " + Seguranca.Portal));
            else AbrirModalCompartilharCobra(new ContextoDiagnostico(app.Nome, p.Maquina, null,
                p.Detalhe.Text, Partida.Atual.Dia.Rotina.ChamadoFixado, "Consulta de registros"), j);
        });
        j.Visible = false;
        j.VisibilityChanged += () => { if (j.Visible) ExibirSeguranca(p); };
        AppNoDash(app.Icone, j, null);
        return p;
    }

    void AbrirIntegridade(ItemArquivo item)
    {
        RegistrarOrigemIntegracao(_janArquivos);
        _integridade.Origem = Computador;
        _integridade.Maquina = item.Maquina;
        _integridade.Caminho = item.Caminho;
        AbrirAplicativo(_integridade.Janela, () => ExibirSeguranca(_integridade));
    }

    void AtualizarSeguranca()
    {
        void Atualizar(PainelSeguranca p)
        {
            if (p.Janela.Visible && (p.Origem != Computador || !ReferenceEquals(p.Ultimo, Mundo))) ExibirSeguranca(p);
        }
        Atualizar(_integridade);
        Atualizar(_incidentes);
    }

    void ExibirSeguranca(PainelSeguranca p)
    {
        p.Ultimo = Mundo;
        p.Detalhe.AddThemeColorOverride("default_color", _cores.Texto);
        var alvos = MaquinasVisiveis.ToArray();
        if (p.Origem != Computador || !alvos.Any(m => m.Id == p.Maquina))
        {
            p.Origem = Computador;
            p.Maquina = Computador;
            p.Caminho = null;
        }
        p.Alvo.Clear();
        foreach (var m in alvos) p.Alvo.AddItem(RotuloAlvo(m), (int)m.Id);
        p.Alvo.Select(p.Alvo.GetItemIndex((int)p.Maquina));
        AtualizarPilula(p.Alvo, p.Maquina);
        var acessivel = Computadores.Acessivel(Mundo, Computador, p.Maquina);
        var texto = "";
        var estado = acessivel ? "Sem registros" : "Sem acesso";
        p.Acao.Visible = false;
        if (p == _integridade)
        {
            p.Arquivo.Clear();
            var caminhos = acessivel ? Mundo.ArquivosDe(p.Maquina) : [];
            foreach (var caminho in caminhos) p.Arquivo.AddItem(caminho);
            p.Caminho ??= caminhos.Contains(Seguranca.Portal) ? Seguranca.Portal : caminhos.FirstOrDefault();
            p.Arquivo.Disabled = caminhos.Count == 0;
            p.Arquivo.Select(caminhos.ToList().IndexOf(p.Caminho ?? ""));
            if (acessivel) estado = "Arquivo indisponível";
            if (p.Caminho is { } c && Seguranca.Inspecionar(Mundo, Computador, p.Maquina, c) is { } resumo)
            {
                estado = resumo.Estado;
                texto = $"{c}\n\nSHA-256\n{resumo.Sha256}";
                if (resumo.Referencia is { } referencia)
                {
                    texto += $"\n\nReferência do portal\n{referencia}";
                    p.Acao.Visible = resumo.Sha256 == referencia;
                    if (Mundo.Seguranca.HashPortal == Mundo.Geracao)
                    {
                        estado = "Verificação registrada";
                        p.Acao.Visible = false;
                    }
                }
            }
        }
        else if (acessivel)
        {
            var itens = Seguranca.Incidentes(Mundo, Computador, p.Maquina).ToList();
            if (itens.Count > 0)
            {
                estado = "Últimos testes por tipo";
                texto = string.Join("\n\n", itens.Select(i =>
                    $"{i.Fonte} · {(i.Atual ? "Atual" : "Desatualizado")} · geração {i.Coleta} de {i.Geracao}\n{i.Resultado}"));
                p.Acao.Visible = true;
            }
        }
        p.Titulo.Text = $"{p.Janela.Titulo} · {estado}";
        p.Copiar.Disabled = texto.Length == 0;
        p.Copiar.TooltipText = p.Copiar.Disabled ? "Nenhum resultado para copiar" : "Copiar resultado";
        if (texto.Length == 0) texto = !acessivel ? "Confira a conexão ou selecione outro equipamento."
            : p == _integridade ? "Escolha outro arquivo ou equipamento." : "Execute um teste nesta máquina para consultar o resultado.";
        if (p.Detalhe.Text != texto) p.Detalhe.Text = texto;
    }
}
