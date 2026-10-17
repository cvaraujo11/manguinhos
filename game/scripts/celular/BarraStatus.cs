using Godot;

namespace Manguinhos.Jogo;

/// <summary>Barra de status do celular: hora do jogo, sinal de Wi-Fi (do roteador do motor) e bateria.</summary>
public partial class BarraStatus : PanelContainer
{
    Label _hora = null!;
    Label _musica = null!;
    Label _wifi = null!;
    Label _bateria = null!;
    Control _sinal = null!;
    bool _conectado;
    int _barras;

    public override void _Ready()
    {
        MouseFilter = MouseFilterEnum.Ignore;
        AddThemeStyleboxOverride("panel", TemaCelular.Caixa(new Color(TemaCelular.Moldura, 0.55f), 0, 6));
        var linha = new HBoxContainer();
        linha.AddThemeConstantOverride("separation", 6);
        AddChild(linha);
        _hora = TemaCelular.Rotulo("", 14, TemaCelular.Branco);
        _hora.AutowrapMode = TextServer.AutowrapMode.Off;
        linha.AddChild(_hora);
        _musica = TemaCelular.Rotulo("♪", 13, TemaCelular.Branco, quebrar: false);
        _musica.Visible = false;
        linha.AddChild(_musica);
        linha.AddChild(new Control { SizeFlagsHorizontal = SizeFlags.ExpandFill });
        _wifi = TemaCelular.Rotulo("", 13, TemaCelular.Branco);
        _wifi.AutowrapMode = TextServer.AutowrapMode.Off;
        linha.AddChild(_wifi);
        _sinal = new Control { CustomMinimumSize = new Vector2(20, 16), MouseFilter = MouseFilterEnum.Ignore };
        _sinal.Draw += DesenharSinal;
        linha.AddChild(_sinal);
        _bateria = TemaCelular.Rotulo("", 14, TemaCelular.Branco);
        _bateria.AutowrapMode = TextServer.AutowrapMode.Off;
        linha.AddChild(_bateria);
    }

    /// <param name="barras">Sinal de 0 a 3, de <c>Rede.SinalWifi</c>.</param>
    public void Mostrar(string hora, bool conectado, int barras, int bateria, bool tocando = false)
    {
        if (_hora is null) return;
        _hora.Text = hora;
        _musica.Visible = tocando;
        _wifi.Text = conectado ? "Wi-Fi" : "Sem Wi-Fi";
        _bateria.Text = $"{bateria}%";
        if (conectado == _conectado && barras == _barras) return;
        _conectado = conectado;
        _barras = barras;
        _sinal.QueueRedraw();
    }

    void DesenharSinal()
    {
        var apagado = new Color(1, 1, 1, 0.3f);
        for (var i = 0; i < 3; i++)
        {
            var altura = 5 + i * 5;
            var cor = _conectado && i < _barras ? TemaCelular.Branco : apagado;
            _sinal.DrawRect(new Rect2(2 + i * 6, 16 - altura, 4, altura), cor);
        }
        if (!_conectado)
        {
            _sinal.DrawLine(new Vector2(1, 1), new Vector2(19, 15), TemaCelular.Branco, 1.5f, true);
        }
    }
}
