using Godot;
using Manguinhos.Motor;
using System.Linq;

namespace Manguinhos.Jogo;

/// <summary>Mira e inspeção somente de leitura. O contorno segue a caixa de interação na cena.</summary>
public partial class Mira : Control
{
    readonly Vector2[] _vertices = new Vector2[8];
    readonly Color _fundo = new(Paleta.FioPreto, .93f);
    readonly Color _destaque = Paleta.AmareloComercio;
    Camera3D _camera = null!;
    CollisionShape3D? _forma;
    string _acao = "", _nome = "", _detalhe = "";
    bool _inspecao;

    public override void _Ready()
    {
        MouseFilter = MouseFilterEnum.Ignore;
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
    }

    public void Atualizar(Camera3D camera, CollisionShape3D? forma, string id, string texto, bool inspecao)
    {
        _camera = camera;
        _forma = forma;
        _acao = texto.Length == 0 ? "" : Entradas.Instrucao(texto);
        _inspecao = inspecao;
        if (texto.Length > 0)
        {
            (_nome, _detalhe) = Descrever(id, Partida.Atual.Mundo);
            if (inspecao && _detalhe.Length > 0) _acao = _detalhe;
        }
        QueueRedraw();
    }

    static (string Nome, string Detalhe) Descrever(string id, Mundo m)
    {
        var g = m.Grafica;
        var l = m.Laboratorio;
        if (id.StartsWith("posto:"))
        {
            var posto = RedeTelecentro.Postos.First(p => p.Codigo == id[6..]);
            return ($"Posto {posto.Codigo}", $"{posto.Funcao} · {posto.Rede}");
        }
        return id switch
        {
            "gabinete" => ("Gabinete do PC", "Tampa lateral articulada · cooler e placa-mãe"),
            "energia_pc" => ("Botão frontal", "Alimentação do PC de casa"),
            "baia" => ("Gaveta removível", "Disco SATA · unidade do sistema"),
            "energia_rede" => ("Interruptor do roteador", m.RoteadorLigado ? "Rede ligada" : "Rede desligada"),
            "ventilador" => ("Ventilador de coluna", "Interruptor da coluna"),
            "computador" when m.Local == Local.Grafica => ("PC do balcão", $"Fila de impressão · {g.Fila.Count} trabalho(s)"),
            "computador" => ("PC de casa", m.CaboPcConectado ? "Cabo de rede encaixado no roteador" : "Cabo de rede solto"),
            "servidor" => ("Servidor de casa", "Notebook do laboratório · hospeda o portal"),
            "roteador" when m.Local == Local.Grafica => ("Roteador da gráfica", g.RoteadorTravado ? "Luzes âmbar, sem atividade" : "Luzes verdes em atividade"),
            "roteador" => ("Roteador de casa · 192.168.10.1", (m.RoteadorLigado ? "Ligado" : "Desligado") +
                (m.CaboPcConectado ? " · cabo do PC conectado" : " · cabo do PC desconectado")),
            "impressora" => ("Multifuncional", g.PapelAtolado ? "Luz laranja · papel preso" : "Luz verde · bandeja livre"),
            "folha" => ("Bandeja de saída", "Folha impressa disponível para leitura"),
            "pc05" or "gabinete05" => ("PC 05", l.DiscoPc05Novo ? "HD de reserva instalado" : "HD original instalado"),
            "pc07" or "cabo07" => ("PC 07", l.PontaPc07Ruim ? "A trava do conector está quebrada" : "Conector de rede encaixado"),
            "professor" => ("PC do professor", l.SaidaVgaAtiva ? "Saída VGA ativa" : "Saída VGA inativa"),
            "switch" => ("Switch do laboratório", "Porta de console no rack"),
            "wifi" => ("Wi-Fi do laboratório", LaboratorioColegio.ApNoAr(l) ? "Luz do ponto de acesso acesa" : "Luz do ponto de acesso apagada"),
            "controle" => ("Controle do projetor", "O botão SOURCE alterna as entradas de vídeo"),
            "tela" => ("Projeção", LaboratorioColegio.ProjetorComImagem(l) ? "Imagem do computador visível" : "Sem imagem do computador"),
            "simulado" => ("Colégio Imperial", "Sala 204 · segunda, 8h · portões até 8h15"),
            "mural" => ("Mural", "Atividades da comunidade"),
            "rede_telecentro" => ("Infraestrutura", "Redes do telecentro"),
            "garrafa_termica" => ("Garrafa térmica", "Café da manhã na mesa"),
            "geladeira" => ("Geladeira", "Geladeira da cozinha"),
            "fogao" => ("Fogão", "Quatro bocas · botijão ao lado"),
            "tanque" => ("Tanque", "Área de serviço"),
            "quadro_luz" => ("Quadro elétrico", "Disjuntores da casa e do laboratório"),
            "cama" => ("Cama", "Descanso a partir das 18h"),
            "porta_casa" or "passagem_casa" => ("Corredor", "Acesso à casa"),
            "porta_quarto" or "passagem_quarto" => ("Quarto", "Acesso ao laboratório de casa"),
            _ => ("", ""),
        };
    }

    public override void _Draw()
    {
        var centro = GetViewport().GetVisibleRect().Size / 2;
        var ativo = _acao.Length > 0;
        if (ativo && IsInstanceValid(_forma) && _forma!.Shape is BoxShape3D caixa)
            Contornar(_forma.GlobalTransform, caixa.Size);
        if (!_inspecao)
        {
            DrawCircle(centro, 3.5f, _fundo);
            DrawCircle(centro, 2, Colors.White);
            if (!ativo) return;
            DrawArc(centro, 8, 0, Mathf.Tau, 32, _fundo, 4, true);
            DrawArc(centro, 8, 0, Mathf.Tau, 32, _destaque, 2, true);
        }
        if (!ativo) return;

        var titulo = _nome;
        var tecla = Entradas.Nome("inspecionar");
        var ajuda = _inspecao ? $"Solte {tecla} para voltar" : $"Segure {tecla} para inspecionar";
        var largura = Mathf.Max(Paleta.AdwaitaSansNegrito.GetStringSize(_acao, fontSize: 17).X,
            Paleta.AdwaitaSans.GetStringSize(titulo, fontSize: 15).X) + 40;
        largura = Mathf.Clamp(largura, 260, centro.X * 2 - 16);
        var y = Mathf.Min(centro.Y + (_inspecao ? 132 : 75), centro.Y * 2 - 92);
        var x = centro.X - largura / 2;
        var altura = titulo.Length == 0 ? 62 : 84;
        DrawRect(new Rect2(x, y, largura, altura), _fundo);
        DrawRect(new Rect2(x, y, 3, altura), _destaque);
        if (titulo.Length > 0)
        {
            DrawString(Paleta.AdwaitaSans, new Vector2(x, y + 21), titulo, HorizontalAlignment.Center, largura, 15, _destaque);
            y += 22;
        }
        DrawString(Paleta.AdwaitaSansNegrito, new Vector2(x, y + 24), _acao, HorizontalAlignment.Center, largura, 17, Colors.White);
        DrawString(Paleta.AdwaitaSans, new Vector2(x, y + 47), ajuda, HorizontalAlignment.Center, largura, 14, Paleta.RebocoGasto);
    }

    void Contornar(Transform3D transformacao, Vector3 tamanho)
    {
        for (var i = 0; i < 8; i++)
        {
            var canto = new Vector3((i & 1) - .5f, ((i >> 1) & 1) - .5f, ((i >> 2) & 1) - .5f);
            var ponto = transformacao * (canto * tamanho);
            if (_camera.IsPositionBehind(ponto)) return;
            _vertices[i] = _camera.UnprojectPosition(ponto);
        }
        var borda = Geometry2D.ConvexHull(_vertices);
        if (borda.Length < 3) return;
        DrawPolyline(borda, new Color(_destaque, .15f), 6, true);
        DrawPolyline(borda, new Color(_destaque, .95f), Opcoes.Atual.Contraste ? 3.5f : 1.6f, true);
    }
}
