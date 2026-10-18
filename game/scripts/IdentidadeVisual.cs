using Godot;
using Manguinhos.Motor;

namespace Manguinhos.Jogo;

/// <summary>Letreiro e linguagem dos menus do jogo; a estação mantém o tema Adwaita do MouriscoOS.</summary>
public static class IdentidadeVisual
{
    public const string CaminhoMarca = "res://assets/identidade/manguinhos.svg";
    public static Theme Tema(int tamanho = 18) => new() { DefaultFont = Paleta.AdwaitaSans, DefaultFontSize = tamanho };

    public static TextureRect Marca(float largura = 432) => new()
    {
        Name = "LetreiroManguinhos",
        Texture = GD.Load<Texture2D>(CaminhoMarca),
        CustomMinimumSize = new Vector2(largura, largura * 126 / 736),
        ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
        StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
        MouseFilter = Control.MouseFilterEnum.Ignore,
    };

    public static string Nome(Local local) => local switch
    {
        Local.Grafica => "Gráfica do bairro",
        Local.Colegio => "Colégio Imperial",
        Local.Telecentro => "Telecentro",
        _ => "Casa",
    };

    public static string Regiao(Local local) => local switch
    {
        Local.Colegio => "CENTRO · RIO DE JANEIRO",
        Local.Telecentro => "FUNDAÇÃO MANGUINHOS · RIO DE JANEIRO",
        _ => "MANGUINHOS · RIO DE JANEIRO",
    };
    public static Color Cor(Local local) => local switch
    {
        Local.Grafica => Paleta.AmareloComercio,
        Local.Colegio => Paleta.CobreOxidado,
        Local.Telecentro => Paleta.AzulEstacao,
        _ => Paleta.TerracotaCastelo,
    };

    public static string Data(Rotina rotina)
    {
        string[] dias = { "Sábado", "Domingo", "Segunda-feira", "Terça-feira", "Quarta-feira", "Quinta-feira", "Sexta-feira" };
        var hora = Calendario.HoraDoDia(rotina.Minuto);
        return $"{dias[Calendario.DiaDaSemana(rotina.Dia)]} · {hora / 60:00}:{hora % 60:00}";
    }
}
