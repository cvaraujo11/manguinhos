using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using Godot;
using Manguinhos.Motor;

namespace Manguinhos.Jogo;

public partial class Estacao
{
    readonly Dictionary<string, (Vector2 Posicao, Vector2 Tamanho)> _geometriasIniciais = new();
    bool _prontaDesktop, _guardandoDesktop, _restaurandoDesktop, _abrindoDesktop;
    EstadoEstacao? _estadoDesktopVisto;
    Button _botaoConta = null!;
    bool ContaConectada => Computadores.Estado(Mundo, Computador).Usuario == Computadores.Protagonista;

    void GuardarDesktop()
    {
        if (!_prontaDesktop || _guardandoDesktop || _restaurandoDesktop || _abrindoDesktop || !Computadores.Presencial(Mundo, Computador)) return;
        var e = Computadores.Estado(Mundo, Computador);
        var janelas = _janelas.ToImmutableSortedDictionary(j => j.Titulo, j =>
        {
            var r = j.RetanguloLivre;
            return new GeometriaJanela(r.Position.X, r.Position.Y, r.Size.X, r.Size.Y, (int)j.Modo, j.Visible);
        });
        var edicoes = _edicoesDesktop.ToImmutableSortedDictionary(p => p.Key, p => new EdicaoEstacao(p.Value.Texto, p.Value.Base));
        var atalhos = _atalhosDesktop.ToImmutableList();
        if (e.AtalhosDesktop is { } atalhosSalvos && atalhosSalvos.SequenceEqual(atalhos)) atalhos = atalhosSalvos;
        var posicoes = _posicoesAtalhos.ToImmutableSortedDictionary(StringComparer.Ordinal);
        if (e.PosicoesAtalhos is { } posicoesSalvas && posicoesSalvas.SequenceEqual(posicoes)) posicoes = posicoesSalvas;
        if (e.Janelas.SequenceEqual(janelas)) janelas = e.Janelas;
        if (e.Edicoes.SequenceEqual(edicoes)) edicoes = e.Edicoes;
        var histArq = HistoricoDaMaquina(_maquinaArquivos).ToImmutableList();
        var idxHistArq = IndiceHistoricoDaMaquina(_maquinaArquivos);
        if (e.HistoricoArquivos is { } histSalvo && histSalvo.SequenceEqual(histArq)) histArq = histSalvo;
        var docsAbertos = _abertasEditor
            .Select(d => new DocumentoAbertoEstacao(d.Maquina, d.Caminho, d.Editor.GetCaretLine(), d.Editor.GetCaretColumn(), d.Editor.ScrollVertical))
            .ToImmutableList();
        if (e.DocumentosAbertos is { } docsSalvos && docsSalvos.SequenceEqual(docsAbertos)) docsAbertos = docsSalvos;
        var novo = e with { Terminal = _maquina, Arquivos = _maquinaArquivos, Caminho = _caminho, Janelas = janelas, Edicoes = edicoes,
            JanelaAtiva = _janelas.FirstOrDefault(j => j.Ativa && j.Visible)?.Titulo ?? "",
            AplicativosEmExecucao = _emExecucao.ToImmutableSortedSet(StringComparer.Ordinal),
            Escala = _escalaDesktop, AtalhosDesktop = atalhos, PosicoesAtalhos = posicoes,
            DiretorioAtual = _diretorioArquivos, ModoArquivos = _modoVistaArquivos,
            HistoricoArquivos = histArq, IndiceHistoricoArquivos = idxHistArq,
            DocumentosAbertos = docsAbertos, DocumentoAtivo = DocumentoAtivo?.Chave };
        if (novo == e) return;
        _guardandoDesktop = true;
        try { Partida.Atual.Aplicar(new Acao.GuardarEstacao(Computador, novo)); }
        finally { _guardandoDesktop = false; }
    }

    void RestaurarDesktop()
    {
        if (_restaurandoDesktop) return;
        _restaurandoDesktop = true;
        try
        {
            var foco = GetViewport().GuiGetFocusOwner();
            if (foco is not null && _raiz.IsAncestorOf(foco)) foco.ReleaseFocus();
            _focosJanelas.Clear();
            _ordemFoco.Clear();
            _previaEncaixe.Visible = false;
            _preferencias.MigrarLegado();
            var e = Computadores.Estado(Mundo, Computador);
            _estadoDesktopVisto = e;
            AplicarEscalaDesktop(e.Escala, persistir: false);
            RestaurarAtalhosDesktop(e);
            _pcDesktop = Computador;
            _emExecucao.Clear();
            var emExecucao = MigrarAplicativosEmExecucao(e);
            if (e.Janelas.Count == 0 && e.AplicativosEmExecucao is null) emExecucao = emExecucao.Add("terminal");
            foreach (var id in emExecucao) _emExecucao.Add(id);
            var ids = MaquinasVisiveis.Select(m => m.Id).ToArray();
            _maquina = ids.Contains(e.Terminal) ? e.Terminal : Computador;
            _maquinaArquivos = ids.Contains(e.Arquivos) ? e.Arquivos : Computador;
            RecarregarSeletores();
            _caminho = e.Caminho;
            _arvoreChaveDesktop = null;
            _edicoesDesktop.Clear();
            foreach (var (chave, d) in e.Edicoes) _edicoesDesktop[chave] = (d.Texto, d.Base);
            for (var i = 0; i < _seletores.Count; i++)
                _seletores[i].Select(_seletores[i].GetItemIndex((int)(i == 0 ? _maquina : _maquinaArquivos)));
            ReiniciarAbasTerminalParaEstacao();
            RestaurarEstadoNavegacaoArquivos(e);
            foreach (var j in _janelas)
            {
                var inicial = _geometriasIniciais[j.Titulo];
                j.Position = inicial.Posicao;
                j.Size = inicial.Tamanho;
                j.RestaurarModo(ModoJanela.Livre);
                j.Visible = e.Janelas.Count == 0 && j == _janTerminal;
                _preferencias.RestaurarJanela(j.Titulo, j);
                j.Visible = j.Visible && _emExecucao.Contains(j.IdAplicativo);
                j.MarcarAtiva(false);
            }
            foreach (var j in _janelas.Where(j => j.Visible)) _ordemFoco.Insert(0, j);
            _janelas.FirstOrDefault(j => j.Titulo == e.JanelaAtiva && j.Visible)?.Focar();
            _emailSelecionado = _chamadoSelecionado = _assinaturaCorreio = _assinaturaRegistros = null;
            _resultadoChamado = null;
            _papoPc.Focar(null);
            _papoPc.RestaurarRascunho(e.RascunhoPapo);
            AplicarTema(_preferencias.Tema);
            AtualizarConta();
            AtualizarArquivos();
            AtualizarConfiguracoes();
            _enderecoWeb.ReleaseFocus();
            AtualizarNavegador();
            AtualizarRede();
            AtualizarEstadoDesktop();
            AtualizarObjetivo();
            AtualizarRegistrosDesktop(forcar: true);
        }
        finally { _restaurandoDesktop = false; }
        RetomarFocoDesktop();
    }

    IEnumerable<Evento> HistoricoDestaEstacao() => Mundo.Historico.Where(h =>
        h.Estacao == Computador || h.Estacao is null && (h.Maquina == Computador || EhOPcDeCasa && Homelab.Maquinas.Any(m => m.Id == h.Maquina)));

    void AlternarConta()
    {
        GuardarDesktop();
        var e = Computadores.Estado(Mundo, Computador);
        Partida.Atual.Aplicar(new Acao.GuardarEstacao(Computador, e with { Usuario = ContaConectada ? null : Computadores.Protagonista }));
    }

    void AtualizarConta()
    {
        if (_botaoConta is null) return;
        _notificacaoDesktop.Visible = false;
        _botaoConta.Text = ContaConectada ? "Sair" : "Entrar";
        _botaoConta.TooltipText = $"{Homelab.DaMaquina(Computador).Nome} · {(ContaConectada ? "sua conta conectada; clique para sair" : "sessão visitante; clique para entrar")}";
        AtualizarIdentificacaoTerminal();
        AtualizarContextoEstacao();
        AtualizarCorreioDesktop(forcar: true);
        AtualizarPapo(forcar: true);
        AtualizarIndicadoresDash();
    }
}
