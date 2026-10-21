using System;
using System.Linq;
using System.Collections.Generic;
using Godot;
using Dicionario = Godot.Collections.Dictionary;

namespace Manguinhos.Jogo;

/// <summary>Arremates métricos, juntas fechadas e plaquetas vetoriais por lote.</summary>
public sealed class AcabamentosRua(Node3D raiz, LotesRua lotes)
{
    readonly Dictionary<(int, int), SurfaceTool> _rebocos = [];
    readonly BoxMesh _caixa = new() { Size = Vector3.One };
    readonly Material _bloco = MateriaisRua.Tileavel("alvenaria_bloco");
    readonly Material _reboco = MateriaisRua.Tileavel("reboco_pintado");
    readonly Material _concreto = MateriaisRua.Tileavel("concreto");
    readonly Material _placa = new StandardMaterial3D { AlbedoColor = new Color("#E3DAC2"), Roughness = .85f, Metallic = 0 };
    void Caixa(Transform3D t, Vector3 local, Vector3 tam, Material mat, bool sombra = true) =>
        lotes.Adicionar(_caixa, mat, t * new Transform3D(Basis.Identity.Scaled(tam), local), sombra);

    public void Piso(Transform3D t, Vector3 tamanho) => Caixa(t, Vector3.Up * tamanho.Y / 2, tamanho, MateriaisRua.PisoMundial(false), false);

    public void Muro(Transform3D t, Vector3 tamanho)
    {
        Caixa(t, Vector3.Up * tamanho.Y / 2, tamanho, _bloco);
        // Reboco parcial com arremate irregular, sem esticar os módulos GLB de dois metros.
        var celula = (Mathf.FloorToInt(t.Origin.X / 16), Mathf.FloorToInt(t.Origin.Z / 32));
        if (!_rebocos.TryGetValue(celula, out var st))
        {
            st = new SurfaceTool(); st.Begin(Mesh.PrimitiveType.Triangles); _rebocos[celula] = st;
        }
        for (var lado = -1; lado <= 1; lado += 2)
        {
            var z = lado * (tamanho.Z / 2 + .001f);
            for (var i = 0; i < 48; i++)
            {
                var x0 = -tamanho.X / 2 + tamanho.X * i / 48;
                var x1 = -tamanho.X / 2 + tamanho.X * (i + 1) / 48;
                float H(float x) => tamanho.Y * (.61f + .035f * Mathf.Sin(x * 9 + t.Origin.X) + .022f * Mathf.Sin(x * 17 + 1));
                var vs = new[] { new Vector3(x0, .12f, z), new Vector3(x0, H(x0), z), new Vector3(x1, H(x1), z), new Vector3(x1, .12f, z) };
                foreach (var k in lado > 0 ? new[] { 0, 2, 1, 0, 3, 2 } : new[] { 0, 1, 2, 0, 2, 3 })
                { st.SetNormal(t.Basis * Vector3.Back * lado); st.AddVertex(t * vs[k]); }
            }
        }
        var reboco = (BaseMaterial3D)_reboco;
        reboco.CullMode = BaseMaterial3D.CullModeEnum.Disabled;

        Caixa(t, new Vector3(0, .09f, 0), new Vector3(tamanho.X, .18f, tamanho.Z + .004f), _concreto);
        Caixa(t, new Vector3(0, tamanho.Y - .045f, 0), new Vector3(tamanho.X, .09f, tamanho.Z + .035f), _concreto);
    }

    public void Juntas(PlantaRua planta)
    {
        var muros = planta.Lista("pecas").Where(p => PlantaRua.Texto(p, "asset").StartsWith("rua_muro_modulo")).ToArray();
        var n = 0;
        for (var i = 0; i < muros.Length; i++) for (var j = i + 1; j < muros.Length; j++)
        {
            var a = PlantaRua.Transformacao(muros[i]); var b = PlantaRua.Transformacao(muros[j]);
            var eixo = a.Basis.X.Normalized(); var delta = b.Origin - a.Origin;
            if (Mathf.Abs(Mathf.Abs(delta.Dot(eixo)) - 2) > .012f || (delta - eixo * delta.Dot(eixo)).Length() > .012f) continue;
            var t = new Transform3D(a.Basis, (a.Origin + b.Origin) / 2);
            Caixa(t, new Vector3(0, .91f, 0), new Vector3(.024f, 1.82f, .198f), _concreto);
            Caixa(t, new Vector3(0, 1.86f, 0), new Vector3(.024f, .08f, .205f), _concreto);
            n++;
        }
        foreach (var st in _rebocos.Values) lotes.Adicionar(st.Commit(), _reboco, Transform3D.Identity, true);
        _rebocos.Clear();
        GD.Print($"RUA_JUNTAS encontros_preenchidos={n}");
    }

    public void Numeros(PlantaRua planta)
    {
        var quantidade = 0;
        foreach (var lote in planta.Lista("lotes"))
        {
            var id = PlantaRua.Texto(lote, "id");
            var casa = planta.Lista("pecas").FirstOrDefault(p => PlantaRua.Texto(p, "id") == id + "_casa");
            if (casa is null) continue;
            var asset = PlantaRua.Texto(casa, "asset");
            Transform3D t;
            if (asset == "bloqueio")
            {
                var portao = planta.Lista("pecas").First(p => PlantaRua.Texto(p, "id") == id + "_portao");
                var pos = PlantaRua.Vetor(portao, "posicao");
                t = new Transform3D(new Basis(Vector3.Up, pos.Z > 0 ? Mathf.Pi : 0), pos + new Vector3(0, 1.75f, pos.Z > 0 ? -.084f : .084f));
            }
            else
            {
                // Centro da plaqueta de B: largura/2−0,55, altura 1,85; +Z é a frente.
                var local = asset == "rua_casa_a" ? new Vector3(-2.4f, 1.85f, 3.252f) :
                    asset == "rua_casa_b" ? new Vector3(-1.9f, 1.85f, 3.252f) : new Vector3(-2.9f, 1.85f, 2.607f);
                if (casa.ContainsKey("plaqueta_local")) local = PlantaRua.Vetor(casa, "plaqueta_local");
                t = PlantaRua.Transformacao(casa) * new Transform3D(Basis.Identity, local);
            }
            Caixa(t, Vector3.Zero, new Vector3(.43f, .225f, .012f), _placa, false);
            var label = new Label3D { Name = "Numero_" + id, Text = PlantaRua.Texto(lote, "numero_ficticio"), Font = Paleta.Interface,
                FontSize = 64, PixelSize = .0021f, OutlineSize = 0, Modulate = new Color("#30382F"),
                Transform = t * new Transform3D(Basis.Identity, new Vector3(0, 0, .007f)), DoubleSided = false };
            raiz.AddChild(label); quantidade++;
        }
        GD.Print($"RUA_NUMERACAO plaquetas={quantidade} fonte=numero_ficticio");
    }
}
