using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using Godot;
using Manguinhos.Motor;

namespace Manguinhos.Jogo;

/// <summary>Primeira sede navegável, montada com os mesmos dados da planta dimensionada.</summary>
public partial class Telecentro : Node3D
{
    public const string CaminhoPlanta = "res://assets/telecentro/planta.json";
    public JsonElement Planta { get; private set; }
    public Estacao Estacao { get; private set; } = null!;
    public Jogador Jogador { get; private set; } = null!;
    MontadorSala _m = null!;
    readonly Dictionary<MaquinaId, (SubViewport Vista, Label Texto, ColorRect Fundo)> _telas = new();
    readonly Dictionary<MaquinaId, EstadoEstacao> _estadosVistos = new();
    readonly Dictionary<string, Node3D> _modelos = new();

    static float F(JsonElement no, string chave) => no.GetProperty(chave).GetSingle();
    static string S(JsonElement no, string chave) => no.GetProperty(chave).GetString()!;
    static float[] Vetor(JsonElement no, string chave) => no.GetProperty(chave).EnumerateArray().Select(n => n.GetSingle()).ToArray();
    static Vector3 P(float x, float y, float z) => new(x - 9, y, z - 6);
    static Vector3 Posicao(JsonElement no)
    {
        var p = Vetor(no, "centro_base_godot_m");
        return new(p[0], p[1], p[2]);
    }

    public override void _Ready()
    {
        Entradas.Registrar();
        using var doc = JsonDocument.Parse(Godot.FileAccess.GetFileAsString(CaminhoPlanta));
        Planta = doc.RootElement.Clone();
        if (Planta.GetProperty("versao").GetInt32() != 1) throw new InvalidOperationException("Planta do telecentro incompatível.");
        _m = new MontadorSala(this);
        CriarArquitetura();
        CriarMobiliario();
        CriarSinalizacao();
        CriarIluminacao();
        Estacao = new Estacao { Name = "Estacao", ComputadorInicial = MaquinaId.Pc01Telecentro, Maquinas = RedeTelecentro.Maquinas.Select(m => m.Id).ToArray() };
        AddChild(Estacao);
        Jogador = _m.CriarJogador(P(9, 0, 11.2f), 0);
        Jogador.Ocupado = () => Estacao.Aberta;
        Jogador.TextoDoAlvo = TextoDoAlvo;
        Jogador.Interagiu += Interagir;
        Partida.Atual.BloquearCelular(this, () => Estacao.Aberta);
        Partida.Atual.Ouvir(this, mundo: AtualizarTelas);
        AtualizarTelas(Partida.Atual.Mundo);
    }

    void CriarMobiliario()
    {
        foreach (var p in Planta.GetProperty("pecas").EnumerateArray())
        {
            var id = S(p, "id");
            var modelo = _m.Colocar(S(p, "recurso_godot"), Posicao(p), F(p, "rotacao_y_graus"), comColisao: p.GetProperty("bloqueia_piso").GetBoolean());
            modelo.Name = "Modelo_" + id;
            _modelos.Add(id, modelo);
            if (S(p, "papel") == "gabinete") modelo.AddToGroup(SonsEquipamentos.Gabinetes);
            if (S(p, "papel") == "monitor")
            {
                var codigo = S(p, "rotulo");
                CriarMonitor(RedeTelecentro.Postos.Single(posto => posto.Codigo == codigo), modelo);
            }
        }
        foreach (var p in Planta.GetProperty("pecas_a_produzir").EnumerateArray())
        {
            var r = Vetor(p, "retangulo_xz_m");
            var altura = S(p, "id") == "vaso" ? .45f : .80f;
            var louca = _m.Caixa(new Vector3(r[2], .15f, r[3]), P(r[0]+r[2]/2, altura, r[1]+r[3]/2), MontadorSala.Cor("#F0EEE5"));
            louca.Name = "Louca_" + S(p,"id");
            _m.Caixa(new Vector3(.22f, altura, .22f), P(r[0]+r[2]/2, altura/2, r[1]+r[3]/2), MontadorSala.Cor("#DCDAD2"));
        }
        _m.Colocar("res://assets/modelos/carioca/extintor.glb", P(10.35f,.3f,10.95f),90,comColisao:false);
        _m.Colocar("res://assets/modelos/ia/laboratorio/quadro_branco_apagado.glb",P(3.9f,1.55f,.31f),0,comColisao:false,naBase:false);
        _m.Texto("OFICINAS ABERTAS\nRedes · manutenção · autonomia",P(3.9f,1.65f,.36f),0,18,"#26574F",largura:1.05f);
        _m.Papel(P(12,.762f,2.3f),12);
    }

    void CriarMonitor(PostoTelecentro posto, Node3D modelo)
    {
        var vista = new SubViewport { Name = "Vista_" + posto.Codigo, Size = new Vector2I(320,240), RenderTargetUpdateMode = SubViewport.UpdateMode.Once };
        AddChild(vista);
        var fundo = new ColorRect { Size = new Vector2(320,240), Color = new Color("#E8E6D6") };
        vista.AddChild(fundo);
        vista.AddChild(new ColorRect { Size = new Vector2(320,22), Color = new Color("#235C59") });
        var texto = new Label { Position = new Vector2(18,40), Size = new Vector2(285,190), AutowrapMode = TextServer.AutowrapMode.WordSmart };
        texto.AddThemeFontOverride("font",Paleta.AdwaitaSans);
        texto.AddThemeFontSizeOverride("font_size",16);
        vista.AddChild(texto);
        _telas.Add(posto.Id,(vista,texto,fundo));
        var tela = new MeshInstance3D
        {
            Name = "Tela_" + posto.Codigo,
            Mesh = new QuadMesh { Size = new Vector2(.345f,.259f) },
            MaterialOverride = new StandardMaterial3D { AlbedoTexture = vista.GetTexture(), ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded },
            Transform = modelo.Transform * new Transform3D(Basis.Identity,new Vector3(0,.23046f,.0378f)),
        };
        AddChild(tela);
        var alvo = new StaticBody3D { Name = "Alvo_"+posto.Codigo, Transform = modelo.Transform * new Transform3D(Basis.Identity,new Vector3(0,.23f,0)) };
        alvo.SetMeta("interacao","posto:"+posto.Codigo);
        alvo.SetMeta("maquina",posto.Id.ToString());
        alvo.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = new Vector3(.40f,.40f,.19f) } });
        AddChild(alvo);
    }

    void AtualizarTelas(Mundo mundo)
    {
        foreach (var posto in RedeTelecentro.Postos)
        {
            var e = Computadores.Estado(mundo,posto.Id);
            if (_estadosVistos.TryGetValue(posto.Id,out var antes) && antes == e) continue;
            _estadosVistos[posto.Id] = e;
            var (vista,texto,fundo) = _telas[posto.Id];
            fundo.Color = new Color(e.Escuro ? "#263B3E" : "#E8E6D6");
            texto.AddThemeColorOverride("font_color",new Color(e.Escuro ? "#F6F0DF" : "#243C3D"));
            texto.Text = $"MouriscoOS · {posto.Codigo}\n{posto.Funcao}\n\n{(e.Usuario is null ? "Sessão visitante" : "Conta da protagonista")}\n\nFundação Manguinhos\ntelecentro.sistemas";
            vista.RenderTargetUpdateMode = SubViewport.UpdateMode.Once;
        }
    }

    static string? TextoDoAlvo(string alvo) => alvo.StartsWith("posto:")
        ? $"[E] Usar o computador {alvo[6..]}"
        : alvo switch { "mural" => "[E] Consultar oficinas e oportunidades", "rede_telecentro" => "[E] Consultar a infraestrutura", _ => null };

    void Interagir(string alvo)
    {
        if (!alvo.StartsWith("posto:")) Sons.Atual?.TocarInteracao();
        if (alvo.StartsWith("posto:")) Estacao.Abrir(RedeTelecentro.Postos.Single(p => p.Codigo == alvo[6..]).Id);
        else if (alvo == "mural") Partida.Atual.Avisar("Telecentro · atividades abertas", "Oficinas de redes e manutenção. Extensão: colegio.sistemas. Pesquisa: universidade.sistemas. Informações: telecentro.sistemas.",Paleta.CobreOxidado);
        else if (alvo == "rede_telecentro") Partida.Atual.Avisar("Infraestrutura do telecentro", "Postos públicos: 10.42.10.0/24. Equipe e recepção: 10.42.20.0/24. Desenvolvimento e sustentação: Empresa Pública.",Paleta.AzulEstacao);
    }

    void AlvoAviso(string id, Vector3 centro, Vector3 tamanho)
    {
        var alvo = new StaticBody3D { Name = "Alvo_"+id, Position = centro };
        alvo.SetMeta("interacao",id);
        alvo.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = tamanho } });
        AddChild(alvo);
    }

    void CriarSinalizacao()
    {
        _m.Texto("TELECENTRO\nFUNDAÇÃO MANGUINHOS",P(9,2.85f,12.035f),0,28,"#F3E7CC",fundo:"#235C59",largura:2.8f);
        _m.Texto("ACESSO PÚBLICO",P(7.98f,3.18f,8.2f),90,15,"#235C59",largura:1.3f);
        _m.Texto("ATENDIMENTO",P(10.02f,3.18f,5.8f),270,15,"#235C59",largura:1.4f);
        _m.Texto("OFICINA DE REDES",P(7.97f,2.65f,3.5f),90,15,"#235C59",fundo:"#F3E7CC",largura:1.5f);
        _m.Texto("EXTENSÃO E PESQUISA",P(10.03f,2.65f,3.5f),270,15,"#235C59",fundo:"#F3E7CC",largura:1.7f);
        _m.Texto("CONVIVÊNCIA",P(10.03f,2.95f,9.65f),270,15,"#235C59",largura:1.3f);
        _m.Texto("SANITÁRIO",P(14.48f,2.6f,9.5f),270,14,"#235C59",fundo:"#F3E7CC",largura:1.0f);
        _m.Texto("EMPRESA PÚBLICA\nInfraestrutura e Sustentação Tecnológica\n\nCooperação: Colégio Imperial · UFGB",P(9,1.5f,.30f),0,14,"#235C59",fundo:"#F3E7CC",largura:1.65f);
        var logo = new Sprite3D { Name = "LogoEmpresaPublica", Texture = GD.Load<Texture2D>("res://assets/identidade/empresa_publica.svg"), Position = P(9,2.3f,.31f), PixelSize=.005f };
        AddChild(logo);
        _m.Texto("OFICINAS E OPORTUNIDADES\n\nRedes de computadores\nManutenção e cuidado com os equipamentos\n\nExtensão · Colégio Imperial\nIniciação científica · UFGB\n\nConhecimento a serviço da comunidade",P(11.6f,1.85f,11.72f),180,16,"#243C3D",fundo:"#F3E7CC",largura:1.8f);
        AlvoAviso("mural",P(11.6f,1.85f,11.70f),new Vector3(1.8f,1.0f,.025f));
        AlvoAviso("rede_telecentro",P(.78f,1.45f,3.45f),new Vector3(.05f,.6f,.65f));
        _m.Texto("Saída pelo campus\nMapa no celular",P(9,2.85f,11.7f),180,14,"#235C59",largura:1.65f);
    }

    void CriarIluminacao()
    {
        var sol = _m.Ambiente(new Vector3(-48,-25,0),energiaSol:1.15f,sombraMaxima:32,neblinaFim:140);
        foreach (var (x,z) in new[] { (2f,6.5f),(6f,6.5f),(2f,9.6f),(6f,9.6f),(3.9f,2.5f),(14f,2.5f),(14f,6f),(12f,9.6f),(16.2f,10f),(9f,3f),(9f,8.4f) })
            _m.Calha(P(x,3.38f,z),comprimento:1.1f,energia:.65f,alcance:5.2f);
        LuzDoDia.Ligar(this,sol);
    }
}
