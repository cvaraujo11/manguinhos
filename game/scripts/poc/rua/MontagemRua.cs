using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Dicionario = Godot.Collections.Dictionary;

namespace Manguinhos.Jogo;

/// <summary>Peças, perfil caminhável e limites da união dos retângulos da planta.</summary>
public sealed class MontagemRua(Node3D raiz, PlantaRua planta, LotesRua lotes, bool agrupar, bool variarCasas = true)
{
    readonly Dictionary<string, PackedScene?> _modelos = [];
    readonly MateriaisRua _materiais = new();
    readonly AcabamentosRua _acabamentos = new(raiz, lotes);
    string _ultimoMuro = "";
    public int Modelos { get; private set; }
    public int Bloqueios { get; private set; }
    public readonly HashSet<string> Ausentes = [];
    readonly Dictionary<string, int> _instanciasPorAsset = [];

    public void Montar()
    {
        foreach (var p in planta.Lista("pecas"))
        {
            var asset = EscolherVariante(p);
            var t = PlantaRua.Transformacao(p);
            var bloqueio = p["bloqueio"].AsGodotDictionary();
            var tamanho = PlantaRua.Vetor(bloqueio, "tamanho");
            var cor = new Color(PlantaRua.Texto(bloqueio, "cor"));
            var colisao = PlantaRua.Texto(p, "colisao") != "nenhuma" && PlantaRua.Texto(p, "colisao") != "sem";
            if (!_modelos.TryGetValue(asset, out var modelo))
            {
                var caminho = $"res://assets/modelos/ia/rua_manguinhos/{asset}.glb";
                _modelos[asset] = modelo = asset != "bloqueio" && ResourceLoader.Exists(caminho) ? GD.Load<PackedScene>(caminho) : null;
            }
            if (modelo is not null)
            {
                var no = modelo.Instantiate<Node3D>();
                no.Name = PlantaRua.Texto(p, "id");
                no.SetMeta("asset_rua", asset);
                no.Transform = t;
                raiz.AddChild(no);
                if (!colisao) DesligarColisoes(no);
                else if (!TemColisao(no)) Colisao(t.Origin + Vector3.Up * tamanho.Y / 2, tamanho, t.Basis);
                var casa = variarCasas && asset is "rua_casa_a" or "rua_casa_b";
                var pavimento = asset.StartsWith("rua_pavimento_trecho");
                var tom = casa ? MateriaisRua.Tom(p) : Colors.White;
                no.SetMeta("tom_rua", tom);
                PrepararModelo(no, Transform3D.Identity, PlantaRua.Texto(p, "camada") != "fundo", casa, pavimento, tom);
                Modelos++;
                _instanciasPorAsset[asset] = _instanciasPorAsset.GetValueOrDefault(asset) + 1;
            }
            else
            {
                Bloqueios++;
                if (asset != "bloqueio") Ausentes.Add(asset);
                if (PlantaRua.Texto(p, "papel") == "casa_protagonista")
                {
                    CasaProtagonistaRua.Montar(raiz, lotes, t);
                    if (colisao) Colisao(t.Origin + Vector3.Up * tamanho.Y / 2, tamanho, t.Basis);
                }
                else if (asset.StartsWith("rua_pavimento_trecho"))
                {
                    Caixa(t.Origin + new Vector3(0, -0.1f, 0), new Vector3(8, 0.2f, 6), new Color("#515457"), true, t.Basis);
                    foreach (var lado in new[] { -1, 1 })
                        Caixa(t.Origin + new Vector3(0, 0.075f, lado * 3.9f), new Vector3(8, 0.15f, 1.8f), cor, true, t.Basis);
                }
                else if (asset == "bloqueio" && (PlantaRua.Texto(p, "id").Contains("arremate") || PlantaRua.Texto(p, "id").Contains("beco_") && PlantaRua.Texto(p, "papel") != "piso_recuo"))
                {
                    var centro = t.Origin + Vector3.Up * tamanho.Y / 2;
                    _acabamentos.Muro(t, tamanho);
                    if (colisao) Colisao(centro, tamanho, t.Basis);
                }
                else if (PlantaRua.Texto(p, "papel") == "piso_recuo")
                {
                    _acabamentos.Piso(t, tamanho);
                    if (colisao) Colisao(t.Origin + Vector3.Up * tamanho.Y / 2, tamanho, t.Basis);
                }
                else Caixa(t.Origin + Vector3.Up * tamanho.Y / 2, tamanho, cor, colisao, t.Basis);
            }
        }
        CriarPisosDosLotes();
        CriarLimites();
        CriarTravessias();
        _acabamentos.Juntas(planta);
        _acabamentos.Numeros(planta);
        GD.Print($"RUA_MONTAGEM glb={Modelos} bloqueios={Bloqueios} assets_ausentes={string.Join(',', Ausentes.Order())}");
        foreach (var (asset, quantidade) in _instanciasPorAsset.OrderBy(x => x.Key))
            GD.Print($"RUA_ASSET id={asset} instancias={quantidade}");
    }

    void CriarPisosDosLotes()
    {
        var pisos = planta.Lista("pecas").Where(p => PlantaRua.Texto(p, "papel") == "piso_recuo").Select(p =>
        {
            var pos = PlantaRua.Vetor(p, "posicao");
            var tam = PlantaRua.Vetor(p["bloqueio"].AsGodotDictionary(), "tamanho");
            return new Rect2(pos.X - tam.X / 2, pos.Z - tam.Z / 2, tam.X, tam.Z);
        }).ToArray();
        foreach (var lote in planta.Lista("lotes"))
        {
            var minX = PlantaRua.Numero(lote, "x_min"); var maxX = PlantaRua.Numero(lote, "x_max");
            var norte = PlantaRua.Texto(lote, "lado") == "norte";
            var profundidade = PlantaRua.Numero(lote, "profundidade");
            var minZ = norte ? 4.8f : -4.8f - profundidade; var maxZ = norte ? 4.8f + profundidade : -4.8f;
            var xs = new[] { minX, maxX }.Concat(pisos.SelectMany(r => new[] { r.Position.X, r.End.X }))
                .Where(x => x >= minX && x <= maxX).Distinct().Order().ToArray();
            var zs = new[] { minZ, maxZ }.Concat(pisos.SelectMany(r => new[] { r.Position.Y, r.End.Y }))
                .Where(z => z >= minZ && z <= maxZ).Distinct().Order().ToArray();
            for (var i = 0; i < xs.Length - 1; i++) for (var j = 0; j < zs.Length - 1; j++)
            {
                var centro = new Vector2((xs[i] + xs[i + 1]) / 2, (zs[j] + zs[j + 1]) / 2);
                if (pisos.Any(r => r.HasPoint(centro))) continue;
                // Apoio visual em Y=0,15; recuos caminháveis mantêm seus pisos e colisões originais.
                lotes.Caixa(new Vector3(centro.X, -0.035f, centro.Y), new Vector3(xs[i + 1] - xs[i], 0.37f, zs[j + 1] - zs[j]),
                    new Color("#9A9A8C"), sombra: false);
            }
        }
    }

    void PrepararModelo(Node no, Transform3D pai, bool sombra, bool casa, bool pavimento, Color tom)
    {
        var t = no is Node3D n ? pai * n.Transform : pai;
        if (no is Light3D luz) luz.Visible = false;
        if (no is MeshInstance3D m && m.Mesh is not null)
        {
            if ((casa || pavimento) && m.GetActiveMaterial(0) is BaseMaterial3D original)
                m.MaterialOverride = _materiais.Adaptar(original, pavimento);
            if (!agrupar && casa) m.SetInstanceShaderParameter("tom_individual", tom);
            if (agrupar)
            {
                // Uma superfície pode ter override próprio; conservar esses materiais ao extrair a malha.
                var malha = m.Mesh;
                if (Enumerable.Range(0, malha.GetSurfaceCount()).Any(i => m.GetSurfaceOverrideMaterial(i) is not null))
                {
                    malha = (Mesh)malha.Duplicate();
                    for (var i = 0; i < malha.GetSurfaceCount(); i++)
                        if (m.GetSurfaceOverrideMaterial(i) is { } mat) malha.SurfaceSetMaterial(i, mat);
                }
                lotes.Adicionar(malha, m.MaterialOverride, t, sombra, casa ? tom : null);
                m.Visible = false;
            }
            m.CastShadow = sombra ? GeometryInstance3D.ShadowCastingSetting.On : GeometryInstance3D.ShadowCastingSetting.Off;
        }
        foreach (var filho in no.GetChildren()) PrepararModelo(filho, t, sombra, casa, pavimento, tom);
    }
    static bool TemColisao(Node no) => no is CollisionShape3D { Disabled: false } || no.GetChildren().Any(TemColisao);
    static void DesligarColisoes(Node no)
    {
        if (no is CollisionShape3D forma) forma.Disabled = true;
        foreach (var filho in no.GetChildren()) DesligarColisoes(filho);
    }
    void Caixa(Vector3 centro, Vector3 tamanho, Color cor, bool colisao, Basis giro)
    {
        lotes.Caixa(centro, tamanho, cor, giro);
        if (colisao) Colisao(centro, tamanho, giro);
    }
    void Colisao(Vector3 centro, Vector3 tamanho, Basis? giro = null)
    {
        var corpo = new StaticBody3D { Transform = new Transform3D(giro ?? Basis.Identity, centro) };
        corpo.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = tamanho } });
        raiz.AddChild(corpo);
    }

    void CriarLimites()
    {
        var regioes = planta.Lista("limites_jogaveis").Select(d =>
        {
            var min = d["min"].AsGodotArray(); var max = d["max"].AsGodotArray();
            return new Rect2((float)min[0].AsDouble(), (float)min[1].AsDouble(),
                (float)(max[0].AsDouble() - min[0].AsDouble()), (float)(max[1].AsDouble() - min[1].AsDouble()));
        }).ToArray();
        var xs = regioes.SelectMany(r => new[] { r.Position.X, r.End.X }).Distinct().Order().ToArray();
        var zs = regioes.SelectMany(r => new[] { r.Position.Y, r.End.Y }).Distinct().Order().ToArray();
        bool Dentro(float x, float z) => regioes.Any(r => r.HasPoint(new Vector2(x, z)));
        // Só as arestas expostas da união recebem paredes invisíveis; não fechar os recuos.
        for (var i = 0; i < xs.Length; i++)
            for (var j = 0; j < zs.Length - 1; j++)
            {
                var z = (zs[j] + zs[j + 1]) / 2;
                if (Dentro(xs[i] - 0.01f, z) != Dentro(xs[i] + 0.01f, z))
                    Colisao(new Vector3(xs[i], 2, z), new Vector3(0.04f, 6, zs[j + 1] - zs[j]));
            }
        for (var j = 0; j < zs.Length; j++)
            for (var i = 0; i < xs.Length - 1; i++)
            {
                var x = (xs[i] + xs[i + 1]) / 2;
                if (Dentro(x, zs[j] - 0.01f) != Dentro(x, zs[j] + 0.01f))
                    Colisao(new Vector3(x, 2, zs[j]), new Vector3(xs[i + 1] - xs[i], 6, 0.04f));
            }
    }

    void CriarTravessias()
    {
        // Rampas apenas físicas sobre a sarjeta: não alteram os GLB nem o controle da campanha.
        foreach (var x in new[] { 15f, 30f, 45f, 65f })
            foreach (var lado in new[] { -1f, 1f })
            {
                var pontos = new List<Vector3>();
                foreach (var dx in new[] { -1f, 1f })
                {
                    pontos.Add(new Vector3(x + dx, -0.12f, lado * 2.35f));
                    pontos.Add(new Vector3(x + dx, -0.12f, lado * 3.15f));
                    pontos.Add(new Vector3(x + dx, 0, lado * 2.35f));
                    pontos.Add(new Vector3(x + dx, 0.15f, lado * 3.15f));
                }
                var corpo = new StaticBody3D { Name = "RampaTravessia" };
                corpo.AddChild(new CollisionShape3D { Shape = new ConvexPolygonShape3D { Points = pontos.ToArray() } });
                raiz.AddChild(corpo);
            }
    }

    string EscolherVariante(Dicionario p)
    {
        var asset = PlantaRua.Texto(p, "asset");
        var id = PlantaRua.Texto(p, "id");
        // FNV-1a estável: não depende do hash aleatório do processo ou de ciclos A/B/C/D.
        uint hash = 2166136261;
        foreach (var c in id) hash = unchecked((hash ^ c) * 16777619);
        string[] candidatos = asset.StartsWith("rua_muro_modulo") ?
            ["rua_muro_modulo", "rua_muro_modulo_b", "rua_muro_modulo_c", "rua_muro_modulo_d"] :
            asset.StartsWith("rua_muro_pilar") ? ["rua_muro_pilar", "rua_muro_pilar_b"] : [];
        var existentes = candidatos.Where(a => ResourceLoader.Exists($"res://assets/modelos/ia/rua_manguinhos/{a}.glb")).ToArray();
        if (existentes.Length == 0) return asset;
        var indice = (int)((hash ^ (hash >> 13)) % existentes.Length);
        if (asset.StartsWith("rua_muro_modulo") && existentes.Length > 2)
        {
            if (existentes[indice] == _ultimoMuro) indice = (indice + 1 + (int)(hash % (uint)(existentes.Length - 1))) % existentes.Length;
            _ultimoMuro = existentes[indice];
        }
        // Os pilares do portão 24 nunca repetem a mesma mancha no par.
        if (existentes.Length == 2 && id == "N3_pilar_portao_esq") indice = 0;
        if (existentes.Length == 2 && id == "N3_pilar_portao_dir") indice = 1;
        return existentes[indice];
    }
}
