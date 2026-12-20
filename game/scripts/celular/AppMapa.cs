using System;
using System.Linq;
using Godot;
using Manguinhos.Motor;

namespace Manguinhos.Jogo;

/// <summary>
/// Mapa: os destinos da demo. Diferencia consultar o local (destacar no mapa, ver horários e objetivos)
/// de iniciar deslocamento ("Ir", que chama <see cref="Partida.IrPara"/>). O lugar atual vem do motor.
/// </summary>
public sealed class AppMapa : AppCelular
{
    public sealed record Destino(string Nome, string Lugar, string Horario, Vector2 Posicao, Local Local);

    /// <summary>Posições relativas (0 a 1) no desenho do <see cref="MapaBairro"/>.</summary>
    public static readonly Destino[] Destinos =
    {
        new("Casa", "Manguinhos", "Sempre aberta", new Vector2(0.32f, 0.62f), Local.Quarto),
        new("Gráfica do bairro", "Manguinhos", "Seg–Sáb · 08:00 às 19:00", new Vector2(0.52f, 0.44f), Local.Grafica),
        new("Colégio Imperial", "Centro", "Dias úteis · 07:00 às 18:00", new Vector2(0.82f, 0.18f), Local.Colegio),
        new("Telecentro", "Fundação Manguinhos", "Seg–Sáb · 08:00 às 18:00", new Vector2(0.28f, 0.20f), Local.Telecentro),
    };

    Local? _consultado;
    string? _destinoInvalido;
    string? _erroViagem;

    public override string Id => "mapa";
    public override string Nome => "Mapa";
    public override string Icone => "map";
    public override Color Cor => Color.FromHtml("#6FA58C");

    public override bool EmDetalhe => _consultado is not null;

    public override string? DetalheSessao() => _consultado?.ToString().ToLowerInvariant();

    public override string? ResumoSessao(ContextoCelular c)
    {
        if (_consultado is { } l && Destinos.FirstOrDefault(d => d.Local == l) is { } d)
            return $"Consultando · {d.Nome}";
        var aqui = Destinos.FirstOrDefault(d => d.Local == c.Mundo().Local)?.Nome ?? "Bairro";
        return $"Você está em: {aqui}";
    }

    public override void LimparSessao()
    {
        _consultado = null;
        _destinoInvalido = null;
        _erroViagem = null;
    }

    public override bool Voltar()
    {
        if (_consultado is null && _destinoInvalido is null && _erroViagem is null) return false;
        _consultado = null;
        _destinoInvalido = null;
        _erroViagem = null;
        return true;
    }

    public override void Focar(string? detalhe)
    {
        _erroViagem = null;
        if (string.IsNullOrWhiteSpace(detalhe))
        {
            _consultado = null;
            _destinoInvalido = null;
            return;
        }
        var chave = detalhe.Trim().ToLowerInvariant();
        if (Enum.TryParse<Local>(chave, ignoreCase: true, out var local) && Destinos.Any(d => d.Local == local))
        {
            _consultado = local;
            _destinoInvalido = null;
        }
        else
        {
            _consultado = null;
            _destinoInvalido = detalhe;
        }
    }

    public override void Montar(VBoxContainer corpo, ContextoCelular c)
    {
        var mundo = c.Mundo();
        var aqui = mundo.Local;
        var chamadoAtivo = Celular.ResolverChamadoAtivo(c.Dia?.Rotina, out var fixado);
        var guia = chamadoAtivo is not null && c.Dia is { } dGuia ? Orientacao.Criar(chamadoAtivo, dGuia.Rotina, mundo) : null;
        Local? alvo = null;
        string motivoAlvo = "";
        if (Opcoes.Atual.Orientacoes && c.Dia is { } dia)
        {
            if (guia is { NoLocal: false, Pronto: false })
            {
                alvo = guia.Destino;
                motivoAlvo = fixado ? "Destino do chamado fixado" : "Destino do chamado em andamento";
            }
            else if (guia is null && JornadaDemo.Atual(dia.Rotina, mundo, c.Estado()) is { Destino: { } destJ })
            {
                alvo = destJ;
                motivoAlvo = "Destino da jornada";
            }
            if (alvo == aqui) alvo = null;
        }

        if (c.TemOrigem?.Invoke() == true)
            corpo.AddChild(TemaCelular.Botao($"‹ Voltar para {c.RotuloOrigem?.Invoke() ?? "anterior"}", () => c.VoltarOrigem?.Invoke(), quebrar: false));

        corpo.AddChild(TemaCelular.Rotulo("Mapa", 22));
        if (_destinoInvalido is not null)
        {
            var aviso = new VBoxContainer();
            aviso.AddThemeConstantOverride("separation", 4);
            aviso.AddChild(TemaCelular.Rotulo("Destino não encontrado.", 14, TemaCelular.Texto));
            aviso.AddChild(TemaCelular.Rotulo($"O local \"{_destinoInvalido}\" não está disponível no mapa.", 13, TemaCelular.TextoSuave));
            aviso.AddChild(TemaCelular.Botao("Dispensar", () => { _destinoInvalido = null; c.Redesenhar(); }, quebrar: false));
            corpo.AddChild(TemaCelular.EmCartao(aviso, TemaCelular.AvisoClaro));
        }

        if (_erroViagem is not null)
            corpo.AddChild(TemaCelular.EmCartao(TemaCelular.Rotulo(_erroViagem, 13, TemaCelular.Erro), TemaCelular.AvisoClaro));

        var mapa = new MapaBairro
        {
            CustomMinimumSize = new Vector2(0, 192),
            Aqui = aqui,
            Alvo = alvo,
            Consultado = _consultado,
        };
        corpo.AddChild(mapa);

        // Cartão de objetivo / local consultado.
        if (_consultado is { } locConsultado && Destinos.FirstOrDefault(d => d.Local == locConsultado) is { } infoLocal)
        {
            var colC = new VBoxContainer();
            colC.AddThemeConstantOverride("separation", 5);
            colC.AddChild(TemaCelular.Rotulo($"Consultando · {infoLocal.Nome}", 14, TemaCelular.Ok));
            colC.AddChild(TemaCelular.Rotulo($"{infoLocal.Lugar} · {infoLocal.Horario}", 12, TemaCelular.TextoSuave));
            if (infoLocal.Local == aqui)
                colC.AddChild(TemaCelular.Rotulo("Você já está neste local.", 13, TemaCelular.Destaque));
            else if (c.Dia?.Rotina.MotivoFechado(infoLocal.Local) is { } fechadoC)
                colC.AddChild(TemaCelular.Rotulo($"Fechado agora · {fechadoC}", 13, TemaCelular.Aviso));
            else
                colC.AddChild(TemaCelular.BotaoPrincipal($"Ir para {infoLocal.Nome}", () => Viajar(infoLocal.Local, infoLocal.Nome, c)));

            if (c.Dia is { } dC)
            {
                var pendentesNoLocal = dC.Rotina.Chamados
                    .Where(ch => ch.Pendente && Orientacao.Criar(ch, dC.Rotina, mundo).Destino == infoLocal.Local)
                    .ToList();
                if (pendentesNoLocal.Count > 0)
                {
                    colC.AddChild(TemaCelular.Rotulo($"{pendentesNoLocal.Count} chamado(s) ligado(s) a este local:", 12, TemaCelular.TextoSuave));
                    foreach (var ch in pendentesNoLocal.Take(2))
                    {
                        var chId = ch.Id;
                        colC.AddChild(TemaCelular.Botao($"Ver: {ch.Titulo}", () =>
                        {
                            if (c.AbrirComOrigem is not null) c.AbrirComOrigem("chamados", chId);
                            else c.AbrirApp("chamados", chId);
                        }));
                    }
                }
            }
            colC.AddChild(TemaCelular.Botao("Ver horários no Horário", () =>
            {
                if (c.AbrirComOrigem is not null) c.AbrirComOrigem("horario", null);
                else c.AbrirApp("horario", null);
            }, quebrar: false));
            corpo.AddChild(TemaCelular.EmCartao(colC, TemaCelular.OkClaro));
        }

        foreach (var d in Destinos)
        {
            var col = new VBoxContainer();
            col.AddThemeConstantOverride("separation", 4);
            var linha = new HBoxContainer();
            linha.AddThemeConstantOverride("separation", 8);
            var texto = TemaCelular.Rotulo($"{d.Nome}\n{d.Lugar} · {d.Horario}", 14);
            texto.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
            linha.AddChild(texto);

            var destLocal = d.Local;
            if (d.Local == aqui)
                linha.AddChild(TemaCelular.Pilula("Aqui", TemaCelular.DestaqueClaro, TemaCelular.Destaque, 11));
            else if (c.Dia?.Rotina.MotivoFechado(d.Local) is { } fechado)
            {
                texto.Text += $"\n{fechado}";
                linha.AddChild(TemaCelular.Pilula("Fechado", TemaCelular.Linha, TemaCelular.TextoSuave, 11));
            }
            col.AddChild(linha);

            if (d.Local == alvo && motivoAlvo.Length > 0)
                col.AddChild(TemaCelular.Rotulo(motivoAlvo, 12, TemaCelular.Destaque));

            var botoes = new HBoxContainer();
            botoes.AddThemeConstantOverride("separation", 6);
            var bConsultar = TemaCelular.Botao(_consultado == destLocal ? "Consultando" : "Consultar", () =>
            {
                _consultado = destLocal;
                _erroViagem = null;
                c.Redesenhar();
            }, quebrar: false);
            bConsultar.Name = "Consultar_" + destLocal.ToString().ToLowerInvariant();
            botoes.AddChild(bConsultar);

            if (d.Local != aqui)
            {
                var aberto = c.Dia?.Rotina.MotivoFechado(d.Local) is null;
                var nomeD = d.Nome;
                var bIr = TemaCelular.BotaoPrincipal("Ir", () => Viajar(destLocal, nomeD, c), habilitado: aberto);
                bIr.Name = "Ir_" + destLocal.ToString().ToLowerInvariant();
                if (!aberto) bIr.TooltipText = c.Dia?.Rotina.MotivoFechado(d.Local) ?? "Local fechado neste horário.";
                botoes.AddChild(bIr);
            }
            col.AddChild(botoes);

            var fundo = d.Local == _consultado ? TemaCelular.OkClaro
                : d.Local == alvo ? TemaCelular.DestaqueClaro
                : TemaCelular.Cartao;
            corpo.AddChild(TemaCelular.EmCartao(col, fundo));
        }

        if (aqui != Local.Quarto)
            corpo.AddChild(TemaCelular.Rotulo("Longe de casa, o celular fica sem o Wi-Fi do roteador.", 13, TemaCelular.TextoSuave));
    }

    void Viajar(Local destino, string nomeDestino, ContextoCelular c)
    {
        if (c.Dia?.Rotina.MotivoFechado(destino) is { } fechado)
        {
            _erroViagem = $"Não foi possível ir para {nomeDestino}: {fechado}";
            c.Redesenhar();
            return;
        }
        if (!c.IrPara(destino))
        {
            _erroViagem = $"Não foi possível iniciar a viagem para {nomeDestino} agora.";
            c.Redesenhar();
            return;
        }
        _erroViagem = null;
    }
}
