using System;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using Godot;
using Manguinhos.Jogo;
using Manguinhos.Motor;

/// <summary>Exercita a sede real, a física, os monitores e a persistência em perfil temporário.</summary>
public partial class TesteTelecentro : Node
{
    Telecentro _sala = null!;
    int _checagens;
    void Exigir(bool ok,string texto) { if(!ok)throw new Exception(texto);_checagens++;GD.Print("PASS: "+texto); }
    async Task Quadros(int n=3) { for(var i=0;i<n;i++)await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame); }
    async Task Fisica() => await ToSignal(GetTree(),SceneTree.SignalName.PhysicsFrame);
    async Task Esperar(Local local)
    {
        for(var i=0;i<2400;i++)
        {
            await Quadros(1);
            if(!Partida.Atual.Carregando&&GetTree().CurrentScene?.SceneFilePath==Partida.Cenas[local])
            {
                await Quadros(6);
                if(local==Local.Telecentro)_sala=(Telecentro)GetTree().CurrentScene;
                return;
            }
        }
        throw new Exception("Carregamento não terminou: "+local);
    }
    async Task Foto(string nome,Vector3 pos,Vector3 alvo)
    {
        if(DisplayServer.GetName()=="headless")return;
        var camera=_sala.Jogador.GetChildren().OfType<Camera3D>().Single();
        camera.GlobalPosition=pos;camera.LookAt(alvo);
        await Quadros(5);await ToSignal(RenderingServer.Singleton,RenderingServer.SignalName.FramePostDraw);
        GetViewport().GetTexture().GetImage().SavePng(OS.GetEnvironment("MOURISCO_TEST_OUTPUT")+"/"+nome+".png");
    }
    void ConferirEstado()
    {
        var e=Computadores.Estado(Partida.Atual.Mundo,MaquinaId.Pc01Telecentro);
        Exigir(e.Escuro&&e.Usuario==Computadores.Protagonista&&e.Navegacao.LastOrDefault()=="http://telecentro.sistemas","P01 restaura aparência, sessão e navegador");
        Exigir(Partida.Atual.Mundo.Ler(MaquinaId.Pc01Telecentro,"/home/telecentro/notas.txt")=="Notas da sede","arquivo de P01 persiste");
        Exigir(!Computadores.Estado(Partida.Atual.Mundo,MaquinaId.Pc02Telecentro).Escuro,"P02 não herda o estado de P01");
    }
    public override async void _Ready()
    {
        try
        {
            await Quadros(1);Reparent(Partida.Atual);
            if(OS.GetCmdlineUserArgs().Contains("restaurar"))
            {
                var save=SaveJogo.Ler();Exigir(save?.Estado is not null,"save do telecentro disponível em outro processo");
                Partida.Atual.Restaurar(save!.Estado!);await Esperar(Local.Telecentro);
                ConferirEstado();_sala.Estacao.Abrir(MaquinaId.Pc01Telecentro);await Quadros();
                Exigir(_sala.Estacao.Computador==MaquinaId.Pc01Telecentro,"MouriscoOS restaura no posto físico correto");
            }
            else
            {
                var novo=EstadoJogo.Novo();
                Partida.Atual.Restaurar(novo with { Mundo=novo.Mundo with { Local=Local.Telecentro },PrimeirosPassos=novo.PrimeirosPassos.Pular() });
                await Esperar(Local.Telecentro);await Fisica();await Fisica();
                Exigir(AppMapa.Destinos.Any(d=>d.Local==Local.Telecentro),"telecentro aparece no mapa");
                Exigir(_sala.GetChildren().Count(n=>n.Name.ToString().StartsWith("Modelo_"))==100,"cem modelos da planta instanciados");
                _sala.Jogador.SetPhysicsProcess(false);
                foreach(var rota in _sala.Planta.GetProperty("rotas_verificadas").EnumerateObject())
                {
                    var pontos=rota.Value.GetProperty("pontos_xz_m").EnumerateArray().ToArray();
                    Vector3 P(System.Text.Json.JsonElement p)=>new(p[0].GetSingle()-9,.05f,p[1].GetSingle()-6);
                    _sala.Jogador.GlobalPosition=P(pontos[0]);
                    foreach(var ponto in pontos.Skip(1))
                    {
                        var destino=P(ponto);var delta=destino-_sala.Jogador.GlobalPosition;
                        if(_sala.Jogador.TestMove(_sala.Jogador.GlobalTransform,delta))throw new Exception($"Colisão na rota {rota.Name}, ponto {destino}");
                        _sala.Jogador.GlobalPosition=destino;
                    }
                    Exigir(true,"percurso físico livre: "+rota.Name);
                }
                foreach(var posto in RedeTelecentro.Postos)
                {
                    var modelo=_sala.GetNode<Node3D>("Modelo_"+posto.Codigo+"_monitor");
                    var origem=modelo.GlobalTransform*(posto.Codigo=="A01" ? new Vector3(-.9f,.55f,.9f) : new Vector3(0,1.6f-modelo.GlobalPosition.Y,1.65f));
                    var destino=modelo.GlobalTransform*new Vector3(0,.33f,.05f);
                    Exigir(origem.DistanceTo(destino)<1.8f,"posto ao alcance do raio: "+posto.Codigo);
                    var corpo=new PhysicsShapeQueryParameters3D { Shape=new CapsuleShape3D { Radius=.3f,Height=1.7f },Transform=new Transform3D(Basis.Identity,new Vector3(origem.X,.9f,origem.Z)),Exclude=new Godot.Collections.Array<Rid>{_sala.Jogador.GetRid()} };
                    Exigir(_sala.GetWorld3D().DirectSpaceState.IntersectShape(corpo).Count==0,"há espaço para ficar diante do posto: "+posto.Codigo);
                    var consulta=PhysicsRayQueryParameters3D.Create(origem,destino);
                    consulta.Exclude=new Godot.Collections.Array<Rid>{_sala.Jogador.GetRid()};
                    var hit=_sala.GetWorld3D().DirectSpaceState.IntersectRay(consulta);
                    Exigir(hit.Count>0&&hit["collider"].AsGodotObject() is Node n&&n.HasMeta("interacao")&&n.GetMeta("interacao").AsString()=="posto:"+posto.Codigo,"monitor sem obstáculo no raio: "+posto.Codigo);
                    _sala.Estacao.Abrir(posto.Id);await Quadros(1);
                    Exigir(_sala.Estacao.Aberta&&_sala.Estacao.Computador==posto.Id,"posto abre seu próprio desktop: "+posto.Codigo);
                    _sala.Estacao.Fechar();
                }
                Partida.Atual.Aplicar(new Acao.GuardarEstacao(MaquinaId.Pc01Telecentro,Computadores.Estado(Partida.Atual.Mundo,MaquinaId.Pc01Telecentro) with { Escuro=true,Usuario=Computadores.Protagonista }));
                Partida.Atual.Aplicar(new Acao.Editar(MaquinaId.Pc01Telecentro,"/home/telecentro/notas.txt","Notas da sede",MaquinaId.Pc01Telecentro));
                Partida.Atual.Aplicar(new Acao.Navegar(MaquinaId.Pc01Telecentro,"http://telecentro.sistemas"));
                await Foto("telecentro-galeria",new Vector3(0,1.6f,4.9f),new Vector3(0,1.7f,-3));
                await Foto("telecentro-sala",new Vector3(-1.7f,1.8f,5.2f),new Vector3(-5.1f,1.15f,.2f));
                await Foto("telecentro-oficina",new Vector3(-1.6f,1.7f,-1.6f),new Vector3(-6,1.2f,-4.2f));
                await Foto("telecentro-fachada",new Vector3(13,5,18),new Vector3(0,2,4));
                _sala.Estacao.Abrir(MaquinaId.Pc01Telecentro);await Quadros();
                if(DisplayServer.GetName()!="headless")GetViewport().GetTexture().GetImage().SavePng(OS.GetEnvironment("MOURISCO_TEST_OUTPUT")+"/telecentro-desktop.png");
                foreach(var site in WebSimulada.Sites)
                {
                    typeof(Estacao).GetMethod("NavegarWeb",BindingFlags.Instance|BindingFlags.NonPublic)!.Invoke(_sala.Estacao,new object[]{"http://"+site.Host});
                    await Quadros();
                    var marca=(TextureRect)typeof(Estacao).GetField("_marcaPublicaWeb",BindingFlags.Instance|BindingFlags.NonPublic)!.GetValue(_sala.Estacao)!;
                    Exigir(marca.Visible&&marca.Texture is not null,"sistema exibe a logo da Empresa Pública: "+site.Host);
                }
                ((Janela)typeof(Estacao).GetField("_janNavegador",BindingFlags.Instance|BindingFlags.NonPublic)!.GetValue(_sala.Estacao)!).Mostrar();
                await Quadros();
                if(DisplayServer.GetName()!="headless")GetViewport().GetTexture().GetImage().SavePng(OS.GetEnvironment("MOURISCO_TEST_OUTPUT")+"/telecentro-navegador.png");
                _sala.Estacao.Fechar();
                Exigir(Partida.Atual.IrPara(Local.Quarto),"mapa deixa sair do telecentro");await Esperar(Local.Quarto);
                Exigir(Partida.Atual.IrPara(Local.Telecentro),"mapa deixa voltar ao telecentro");await Esperar(Local.Telecentro);
                ConferirEstado();
                Exigir(Partida.Atual.GetNode<SaveJogo>("SaveJogo").Gravar(Partida.Atual.Estado),"save do telecentro gravado em perfil temporário");
            }
            GD.Print($"DESKTOP OK: {_checagens} verificações do telecentro");
            await EncerramentoTeste.Concluir(this);
        }
        catch(Exception e){GD.PushError(e.ToString());await EncerramentoTeste.Concluir(this,1);}
    }
}
