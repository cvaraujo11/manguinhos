extends SceneTree

const ARQUIVO_CASA := "res://cenas/Casa.tscn"
var saida := "/tmp/rotas-casa.json"

func _initialize() -> void:
    var argumentos := OS.get_cmdline_user_args()
    for i in range(argumentos.size() - 1):
        if argumentos[i] == "--relatorio":
            saida = argumentos[i + 1]
            break
    call_deferred("_executar")

func _p(x_planta: float, z_planta: float) -> Vector3:
    return Vector3(x_planta - 4.7, 0.02, z_planta - 3.4)

func _segmento(jogador: CharacterBody3D, inicio: Vector3, fim: Vector3, rota: String, indice: int) -> Dictionary:
    var parametros := PhysicsTestMotionParameters3D.new()
    parametros.from = Transform3D(jogador.global_basis, inicio)
    parametros.motion = fim - inicio
    parametros.margin = 0.01
    var resultado := PhysicsTestMotionResult3D.new()
    var bloqueado := PhysicsServer3D.body_test_motion(jogador.get_rid(), parametros, resultado)
    var nome_colisor := ""
    var caminho_colisor := ""
    var posicao_colisor: Array = []
    var dono_colisor := ""
    if bloqueado:
        var colisor := resultado.get_collider()
        if colisor is Node:
            nome_colisor = colisor.name
            caminho_colisor = str(colisor.get_path())
            if colisor is Node3D:
                posicao_colisor = [colisor.global_position.x, colisor.global_position.y, colisor.global_position.z]
            var pai: Node = colisor.get_parent()
            while pai is Node and str(pai.name).begins_with("@"):
                pai = pai.get_parent()
            if pai is Node:
                dono_colisor = str(pai.get_path())
        else:
            nome_colisor = str(resultado.get_collider_rid())
    return {
        "rota": rota,
        "segmento": indice,
        "inicio_planta": [inicio.x + 4.7, inicio.z + 3.4],
        "fim_planta": [fim.x + 4.7, fim.z + 3.4],
        "motion": [parametros.motion.x, parametros.motion.z],
        "bloqueado": bloqueado,
        "collider": nome_colisor,
        "collider_path": caminho_colisor,
        "collider_position": posicao_colisor,
        "collider_owner": dono_colisor,
        "safe_fraction": resultado.get_collision_safe_fraction() if bloqueado else 1.0,
        "ponto_colisao": [resultado.get_collision_point().x, resultado.get_collision_point().y, resultado.get_collision_point().z] if bloqueado else []
    }

func _rota(jogador: CharacterBody3D, nome: String, pontos_planta: Array) -> Array:
    var segmentos: Array = []
    for sentido in [1, -1]:
        var etiqueta := nome + ("_ida" if sentido == 1 else "_volta")
        for passo in range(pontos_planta.size() - 1):
            var i := passo if sentido == 1 else pontos_planta.size() - 1 - passo
            var a: Vector2 = pontos_planta[i]
            var b: Vector2 = pontos_planta[i + 1] if sentido == 1 else pontos_planta[i - 1]
            segmentos.append(_segmento(jogador, _p(a.x, a.y), _p(b.x, b.y), etiqueta, passo + 1))
    return segmentos

func _executar() -> void:
    var pacote := load(ARQUIVO_CASA) as PackedScene
    if pacote == null:
        _gravar({"ok": false, "erro": "Não foi possível carregar " + ARQUIVO_CASA, "segmentos": []})
        quit(2)
        return

    var casa := pacote.instantiate()
    root.add_child(casa)
    await physics_frame
    await physics_frame

    var jogador := casa.find_child("Jogador", true, false) as CharacterBody3D
    if jogador == null:
        _gravar({"ok": false, "erro": "Casa.tscn não contém CharacterBody3D Jogador", "segmentos": []})
        quit(3)
        return

    var segmentos: Array = []
    segmentos.append_array(_rota(jogador, "corredor_quarto", [Vector2(4.65, 5.05), Vector2(5.0, 4.2), Vector2(6.1, 4.2)]))
    segmentos.append_array(_rota(jogador, "corredor_banheiro", [Vector2(4.65, 5.05), Vector2(4.3, 5.0), Vector2(3.3, 5.0)]))
    segmentos.append_array(_rota(jogador, "corredor_cozinha", [Vector2(4.65, 5.05), Vector2(4.3625, 4.0), Vector2(4.3625, 2.8), Vector2(3.4, 2.8)]))
    segmentos.append_array(_rota(jogador, "cozinha_servico", [Vector2(0.85, 2.8), Vector2(0.85, 3.85)]))
    segmentos.append_array(_rota(jogador, "cozinha_sala_entrada", [Vector2(4.2, 2.8), Vector2(4.2, 1.6), Vector2(5.2, 1.6), Vector2(7.0, 1.6), Vector2(7.0, 0.65)]))

    var bloqueios := 0
    for item in segmentos:
        if item["bloqueado"]:
            bloqueios += 1
    var relatorio := {
        "ok": bloqueios == 0,
        "cena": ARQUIVO_CASA,
        "jogador": str(jogador.get_path()),
        "capsula": "CollisionShape3D/CapsuleShape3D radius=0.3 height=1.7",
        "origem_pes_y": 0.02,
        "metodo": "PhysicsServer3D.body_test_motion com a cápsula do Jogador; segmentos horizontais testados nos dois sentidos",
        "rotas": ["corredor_quarto", "corredor_banheiro", "corredor_cozinha", "cozinha_servico", "cozinha_sala_entrada"],
        "total_segmentos": segmentos.size(),
        "total_bloqueios": bloqueios,
        "codigo_saida": 0 if bloqueios == 0 else 1,
        "segmentos": segmentos
    }
    _gravar(relatorio)
    quit(0 if bloqueios == 0 else 1)

func _gravar(valor: Dictionary) -> void:
    var arquivo := FileAccess.open(saida, FileAccess.WRITE)
    if arquivo != null:
        arquivo.store_string(JSON.stringify(valor, "  "))
        arquivo.close()
