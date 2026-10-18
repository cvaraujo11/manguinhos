using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using Godot;

namespace Manguinhos.Jogo;

public partial class Telecentro
{
    readonly record struct Vao(float Inicio, float Fim, float Base, float Topo, bool Arco);
    StandardMaterial3D _creme = null!, _tijolo = null!, _madeira = null!, _pedra = null!;

    void CriarArquitetura()
    {
        _creme = MontadorSala.Cor("#E5DCC7");
        _madeira = MontadorSala.Cor("#5B4536");
        _pedra = MontadorSala.Cor("#A79E8B");
        _tijolo = MontadorSala.Cor("#FFFFFF");
        _tijolo.AlbedoTexture = GD.Load<Texture2D>("res://assets/telecentro/tijolo.png");
        _tijolo.Uv1Triplanar = true;
        _tijolo.Uv1WorldTriplanar = true;
        _tijolo.Uv1Scale = new Vector3(1.2f,1.2f,1.2f);
        _m.Caixa(new Vector3(18,.18f,12),new Vector3(0,-.09f,0),MontadorSala.Cor("#ABA89A"));
        _m.Caixa(new Vector3(18,.12f,12),new Vector3(0,3.46f,0),_creme);
        foreach (var a in Planta.GetProperty("ambientes").EnumerateArray())
        {
            var r = Vetor(a,"retangulo_xz_m");
            var mosaico = S(a,"id") is "galeria" or "apoio";
            var material = MontadorSala.Cor(mosaico ? "#FFFFFF" : "#C8C3AF");
            if (mosaico)
            {
                material.AlbedoTexture = GD.Load<Texture2D>("res://assets/telecentro/mosaico.png");
                material.Uv1Scale = new Vector3(r[2]/1.6f,r[3]/1.6f,1);
            }
            AddChild(new MeshInstance3D { Name="Piso_"+S(a,"id"), Mesh=new PlaneMesh { Size=new Vector2(r[2],r[3]) },Position=P(r[0]+r[2]/2,.003f,r[1]+r[3]/2),MaterialOverride=material });
        }
        foreach (var parede in Planta.GetProperty("paredes").EnumerateArray()) CriarParede(parede);
        CriarCobertura();
        CriarCampus();
    }

    void CriarParede(JsonElement parede)
    {
        var id = S(parede,"id");
        var r = Vetor(parede,"retangulo_xz_m");
        var vertical = r[3]>r[2];
        var inicio = vertical ? r[1] : r[0];
        var fim = inicio+(vertical ? r[3] : r[2]);
        var vaos = new List<Vao>();
        foreach (var p in Planta.GetProperty("portas").EnumerateArray().Where(p=>S(p,"parede")==id))
        {
            var arco = S(p,"tipo")=="arco_aberto";
            var a = F(p,"inicio_m");var largura = F(p,"largura_livre_m");
            vaos.Add(new(a,a+largura,0,arco ? 3.05f : F(p,"altura_livre_m"),arco));
            if (arco) CriarArco(r,a,largura);
            else if (S(p,"tipo")=="correr")
            {
                // A folha fica recolhida junto à parede, fora da passagem dimensionada.
                var pos = vertical ? P(r[0]+r[2]/2,1.08f,a-largura/2-.03f) : P(a-largura/2-.03f,1.08f,r[1]+r[3]/2);
                _m.Caixa(vertical ? new Vector3(.06f,2.16f,largura) : new Vector3(largura,2.16f,.06f),pos,_madeira,comColisao:false).Name="PortaAberta_"+S(p,"id");
            }
        }
        foreach (var j in Planta.GetProperty("janelas").EnumerateArray().Where(j=>S(j,"parede")==id))
        {
            var a=F(j,"inicio_m");var largura=F(j,"largura_m");
            vaos.Add(new(a,a+largura,F(j,"peitoril_m"),F(j,"verga_m"),false));
            CriarJanela(r,a,largura,F(j,"peitoril_m"),F(j,"verga_m"));
        }
        var cortes = vaos.SelectMany(v=>new[]{v.Inicio,v.Fim}).Append(inicio).Append(fim).Distinct().Order().ToArray();
        for (var i=0;i<cortes.Length-1;i++)
        {
            var a=cortes[i];var b=cortes[i+1];var meio=(a+b)/2;
            var vao=vaos.Where(v=>v.Inicio<meio&&v.Fim>meio).ToArray();
            var trecho=vertical ? new[]{r[0],a,r[2],b-a} : new[]{a,r[1],b-a,r[3]};
            if (vao.Length==0) TrechoParede(id,trecho,0,3.4f);
            else
            {
                if (vao[0].Base>0) TrechoParede(id,trecho,0,vao[0].Base);
                TrechoParede(id,trecho,vao[0].Topo,3.4f);
            }
        }
    }

    void TrechoParede(string id,float[] r,float baixo,float alto)
    {
        if (alto<=baixo) return;
        var externa = id is "oeste" or "leste" or "fundo" or "frente";
        _m.Bloco(P(r[0],baixo,r[1]),P(r[0]+r[2],alto,r[1]+r[3]),externa ? _tijolo : _creme);
        if (externa)
        {
            var p=(float[])r.Clone();
            switch(id)
            {
                case "oeste":p[0]+=p[2]+.001f;p[2]=.008f;break;
                case "leste":p[0]-=.009f;p[2]=.008f;break;
                case "fundo":p[1]+=p[3]+.001f;p[3]=.008f;break;
                case "frente":p[1]-=.009f;p[3]=.008f;break;
            }
            _m.Bloco(P(p[0],baixo,p[1]),P(p[0]+p[2],alto,p[1]+p[3]),_creme,comColisao:false);
            if (baixo<.6f) _m.Bloco(P(r[0]-.005f,baixo,r[1]-.005f),P(r[0]+r[2]+.005f,Mathf.Min(alto,.6f),r[1]+r[3]+.005f),_pedra,comColisao:false);
        }
        if (baixo<.12f)
            _m.Bloco(P(r[0]-.012f,baixo,r[1]-.012f),P(r[0]+r[2]+.012f,Mathf.Min(alto,.12f),r[1]+r[3]+.012f),_madeira,comColisao:false);
    }

    void CriarJanela(float[] r,float inicio,float largura,float baixo,float alto)
    {
        var vertical=r[3]>r[2];var altura=alto-baixo;
        Vector3 Q(float u,float y) => vertical ? P(r[0]+r[2]/2,y,inicio+u) : P(inicio+u,y,r[1]+r[3]/2);
        var vidro=new StandardMaterial3D { AlbedoColor=new Color(.42f,.65f,.68f,.18f),Transparency=BaseMaterial3D.TransparencyEnum.Alpha,CullMode=BaseMaterial3D.CullModeEnum.Disabled,Roughness=.3f };
        AddChild(new MeshInstance3D { Mesh=new QuadMesh { Size=new Vector2(largura,altura) },Position=Q(largura/2,(baixo+alto)/2),RotationDegrees=new Vector3(0,vertical ? 90 : 0,0),MaterialOverride=vidro });
        foreach(var u in new[]{0f,largura/2,largura})
            _m.Caixa(vertical ? new Vector3(.12f,altura,.055f) : new Vector3(.055f,altura,.12f),Q(u,(baixo+alto)/2),_madeira,comColisao:false);
        foreach(var y in new[]{baixo,alto-.42f,alto})
            _m.Caixa(vertical ? new Vector3(.12f,.055f,largura) : new Vector3(largura,.055f,.12f),Q(largura/2,y),_madeira,comColisao:false);
        _m.Caixa(vertical ? new Vector3(.4f,.055f,largura+.1f) : new Vector3(largura+.1f,.055f,.4f),Q(largura/2,baixo-.03f),_creme,comColisao:false);
        // Bandeira de vidro âmbar: referência de cor do pavilhão, desenho próprio.
        var bandeira=MontadorSala.Cor("#B88C41");
        foreach(var u in new[]{largura*.25f,largura*.75f})
            _m.Caixa(vertical ? new Vector3(.016f,.30f,largura/2-.06f) : new Vector3(largura/2-.06f,.30f,.016f),Q(u,alto-.21f),bandeira,comColisao:false);
    }

    void CriarArco(float[] r,float inicio,float largura)
    {
        var vertical=r[3]>r[2];
        Vector3 Q(float u,float y,float esp) => vertical ? P(r[0]+r[2]/2+esp,y,inicio+u) : P(inicio+u,y,r[1]+r[3]/2+esp);
        var st=new SurfaceTool();st.Begin(Mesh.PrimitiveType.Triangles);
        void Quad(Vector3 a,Vector3 b,Vector3 c,Vector3 d)
        {
            foreach(var p in new[]{a,b,c,a,c,d}) st.AddVertex(p);
        }
        const int passos=48;
        float Perfil(float u)
        {
            var t=u/largura;
            return 2.4f+.49f*Mathf.Sqrt(Mathf.Max(0,1-Mathf.Pow(2*t-1,2)))-.045f*Mathf.Pow(Mathf.Sin(t*Mathf.Pi*7),2);
        }
        for(var i=0;i<passos;i++)
        {
            var a=largura*i/passos;var b=largura*(i+1)/passos;
            var ya=Perfil(a);var yb=Perfil(b);
            foreach(var lado in new[]{-.115f,.115f}) Quad(Q(a,ya,lado),Q(b,yb,lado),Q(b,3.05f,lado),Q(a,3.05f,lado));
            Quad(Q(a,ya,-.115f),Q(a,ya,.115f),Q(b,yb,.115f),Q(b,yb,-.115f));
        }
        st.GenerateNormals();
        var mat=MontadorSala.Cor("#D8C9A7");mat.CullMode=BaseMaterial3D.CullModeEnum.Disabled;
        AddChild(new MeshInstance3D { Name="Arco",Mesh=st.Commit(),MaterialOverride=mat });
        foreach(var u in new[]{-.075f,largura+.075f})
        {
            _m.Caixa(vertical ? new Vector3(.24f,2.4f,.14f) : new Vector3(.14f,2.4f,.24f),Q(u,1.2f,0),_creme,comColisao:false);
            _m.Caixa(vertical ? new Vector3(.29f,.13f,.20f) : new Vector3(.20f,.13f,.29f),Q(u,2.36f,0),_pedra,comColisao:false);
        }
    }

    void CriarCobertura()
    {
        var telha=MontadorSala.Cor("#AE593B");var giro=Mathf.RadToDeg(Mathf.Atan2(1.7f,6.3f));
        foreach(var lado in new[]{-1,1})
        {
            var agua=_m.Caixa(new Vector3(18.7f,.14f,6.53f),new Vector3(0,4.4f,lado*3.15f),telha,comColisao:false);
            agua.RotationDegrees=new Vector3(lado*giro,0,0);
        }
        _m.Caixa(new Vector3(18.8f,.18f,.18f),new Vector3(0,5.27f,0),telha,comColisao:false);
        var ripas=new MalhaColorida();
        foreach(var z in new[]{-6.25f,6.25f}) ripas.Caixa(new Vector3(0,3.5f,z),new Vector3(18.8f,.18f,.18f),new Color("#584535"));
        foreach(var x in new[]{-9.2f,9.2f}) ripas.Caixa(new Vector3(x,3.5f,0),new Vector3(.15f,.18f,12.6f),new Color("#584535"));
        AddChild(ripas.Criar());
        _m.Caixa(new Vector3(1.5f,1.0f,.7f),new Vector3(0,4.25f,5.95f),_tijolo,comColisao:false);
        _m.Colocar("res://assets/modelos/carioca/relogio_parede.glb",new Vector3(0,4.25f,6.32f),0,1.3f,comColisao:false,naBase:false);
        var topo=new SurfaceTool();topo.Begin(Mesh.PrimitiveType.Triangles);
        var cantos=new[]{new Vector3(-.85f,4.75f,5.5f),new Vector3(.85f,4.75f,5.5f),new Vector3(.85f,4.75f,6.4f),new Vector3(-.85f,4.75f,6.4f)};
        for(var i=0;i<4;i++) foreach(var v in new[]{cantos[i],cantos[(i+1)%4],new Vector3(0,6.15f,5.95f)}) topo.AddVertex(v);
        topo.GenerateNormals();var mat=MontadorSala.Cor("#A85C40");mat.CullMode=BaseMaterial3D.CullModeEnum.Disabled;
        AddChild(new MeshInstance3D { Mesh=topo.Commit(),MaterialOverride=mat });
    }

    void CriarCampus()
    {
        _m.Caixa(new Vector3(48,.2f,42),new Vector3(0,-.22f,0),MontadorSala.Cor("#78816A"));
        _m.Caixa(new Vector3(5,.08f,11),new Vector3(0,-.04f,11),_pedra);
        _m.Caixa(new Vector3(5,.08f,8),new Vector3(0,-.04f,-10),_pedra);
        // Limites discretos do pequeno jardim, sem ampliar o jogo para mundo aberto.
        foreach(var x in new[]{-23.5f,23.5f}) _m.Caixa(new Vector3(.5f,1.2f,42),new Vector3(x,.6f,0),MontadorSala.Cor("#57705A"));
        foreach(var z in new[]{-20.5f,20.5f}) _m.Caixa(new Vector3(48,1.2f,.5f),new Vector3(0,.6f,z),MontadorSala.Cor("#57705A"));
        var arvores=new MalhaColorida();
        foreach(var (x,z) in new[]{(-14f,8f),(14f,8f),(-14f,-10f),(14f,-10f)})
        {
            arvores.Caixa(new Vector3(x,2,z),new Vector3(.35f,4,.35f),new Color("#76614A"));
            arvores.Caixa(new Vector3(x,4.6f,z),new Vector3(5,2.5f,4.5f),new Color("#3E6244"));
            arvores.Caixa(new Vector3(x+.7f,5.8f,z),new Vector3(3.5f,1.3f,3.2f),new Color("#5A784D"));
        }
        AddChild(arvores.Criar());
        var castelo=CasteloMourisco.Criar();castelo.Position=new Vector3(-45,0,-100);castelo.Scale=Vector3.One*.45f;AddChild(castelo);
    }
}
