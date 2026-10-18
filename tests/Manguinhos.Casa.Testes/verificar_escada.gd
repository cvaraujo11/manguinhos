extends SceneTree

const CENA := "res://cenas/Casa.tscn"

func _initialize() -> void:
    call_deferred("_executar")

func _andar(jogador: CharacterBody3D, acao: StringName, quadros: int) -> void:
    Input.action_press(acao)
    for _frame in range(quadros):
        await physics_frame
    Input.action_release(acao)

func _executar() -> void:
    var pacote := load(CENA) as PackedScene
    if pacote == null:
        push_error("Não foi possível carregar " + CENA)
        quit(2)
        return

    var casa := pacote.instantiate()
    root.add_child(casa)
    await physics_frame
    await physics_frame
    var jogador := casa.find_child("Jogador", true, false) as CharacterBody3D
    if jogador == null:
        push_error("Casa.tscn não contém um CharacterBody3D chamado Jogador")
        quit(3)
        return

    # Parte do ponto real de entrada no corredor e segue pela cozinha até a porta da área de serviço.
    # No corredor z=5,05, y=0,02. A câmera fica neutra para os controles reproduzirem os eixos da planta.
    jogador.rotation = Vector3.ZERO
    await _andar(jogador, "esquerda", 7)  # corredor: X planta 4,65 -> ~4,36
    await _andar(jogador, "frente", 49)   # corredor/cozinha: Z planta 5,05 -> ~3,01
    await _andar(jogador, "esquerda", 84) # cozinha: X planta ~4,36 -> ~0,86
    await _andar(jogador, "frente", 5)    # chega ao ponto de partida da cozinha (~0,85;2,80)
    var posicao_cozinha := jogador.global_position

    # Vai para o alinhamento da escada e atravessa a passagem ampla com movimento normal, sem teleportar.
    await _andar(jogador, "direita", 24) # X planta ~0,85 -> ~1,85
    var posicao_pe_rampa := jogador.global_position
    await _andar(jogador, "tras", 180)
    await _andar(jogador, "direita", 30)

    var p := jogador.global_position
    var resultado := {
        "kitchen_start": [posicao_cozinha.x, posicao_cozinha.y, posicao_cozinha.z],
        "ramp_foot_approach": [posicao_pe_rampa.x, posicao_pe_rampa.y, posicao_pe_rampa.z],
        "position": [p.x, p.y, p.z],
        "velocity": [jogador.velocity.x, jogador.velocity.y, jogador.velocity.z],
        "on_floor": jogador.is_on_floor(),
        "target_y": 2.65,
        "roof_exit_x_min": -2.52,
        "no_teleport": true
    }
    print("RESULT=" + JSON.stringify(resultado))
    quit(0 if p.y > 2.65 and p.z > 2.5 and p.x > -2.52 and jogador.is_on_floor() else 1)
