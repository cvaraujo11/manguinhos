extends SceneTree
# Execute com XDG_DATA_HOME isolado. Não use o save de uma partida real.
var jogador: CharacterBody3D
var camera: Camera3D
var erros := 0

func _initialize():
    iniciar.call_deferred()

func conferir(condicao, descricao):
    if not condicao:
        push_error(descricao)
        erros += 1
    else:
        print("OK ", descricao)

func aguardar():
    for i in range(4):
        await physics_frame
    await process_frame

func mirar(posicao, ponto):
    jogador.position = posicao
    jogador.rotation = Vector3.ZERO
    camera.look_at(ponto)
    await aguardar()

func tecla(acao, pressionada):
    var evento = InputEventAction.new()
    evento.action = acao
    evento.pressed = pressionada
    Input.parse_input_event(evento)
    await aguardar()

func usar():
    await tecla("interagir", true)
    await tecla("interagir", false)

func foto(nome):
    if DisplayServer.get_name() != "headless" and OS.has_environment("FOTOS_MANGUINHOS"):
        await RenderingServer.frame_post_draw
        root.get_texture().get_image().save_png(OS.get_environment("FOTOS_MANGUINHOS") + "/" + nome + ".png")

func testar_sala(cena, objeto, deslocamento):
    change_scene_to_file("res://cenas/" + cena + ".tscn")
    await scene_changed
    # A partida posiciona a câmera na entrada no primeiro quadro.
    await process_frame
    await process_frame
    await aguardar()
    jogador = current_scene.get_node("Jogador")
    camera = root.get_camera_3d()
    var corpo = current_scene.get_node(objeto)
    var ponto = corpo.get_child(0).global_position
    var posicao = ponto + deslocamento
    posicao.y = 0.05
    await mirar(posicao, ponto)
    await tecla("inspecionar", true)
    await create_timer(0.45).timeout
    conferir(camera.fov < 45, "inspeção em " + cena + " · " + objeto)
    await foto(cena)
    await tecla("inspecionar", false)

func iniciar():
    if Array(DirAccess.get_files_at("user://")).any(func(f): return f.begins_with("save")):
        push_error("Use um diretório de dados vazio para o teste.")
        quit(2)
        return
    await testar_sala("Casa", "DobradicaPortaQuarto/PortaQuarto", Vector3(-1.3, 0, 0.3))
    await testar_sala("Grafica", "Alvo_roteador", Vector3(-1.15, 0, 0))
    await testar_sala("Laboratorio", "Alvo_simulado", Vector3(0, 0, -1.2))
    await testar_sala("Telecentro", "Alvo_mural", Vector3(0, 0, -1.3))
    change_scene_to_file("res://cenas/Quarto.tscn")
    await scene_changed
    # A partida posiciona a câmera na entrada no primeiro quadro.
    await process_frame
    await process_frame
    current_scene.find_child("IncluirTutorial", true, false).button_pressed = false
    current_scene.find_child("NovoJogo", true, false).pressed.emit()
    await aguardar()
    jogador = current_scene.get_node("Jogador")
    camera = root.get_camera_3d()
    var roteador = current_scene.get_node("Roteador").global_position
    var ponta = current_scene.get_node("CaboRede").get_child(-1)
    conferir(not ponta.visible, "cabo conectado no início sem tutorial")
    await mirar(Vector3(-1.4, 0, 0.65), roteador)
    await usar()
    conferir(not ponta.visible, "alcance limitado a 1,8 m")
    await mirar(Vector3(-1.4, 0, -0.22), roteador)
    var parede = StaticBody3D.new()
    var forma = CollisionShape3D.new()
    forma.shape = BoxShape3D.new()
    forma.shape.size = Vector3(0.7, 0.7, 0.03)
    parede.add_child(forma)
    current_scene.add_child(parede)
    parede.position = roteador + Vector3(0, 0, 0.55)
    await aguardar()
    await usar()
    conferir(not ponta.visible, "obstáculo bloqueia a interação")
    parede.queue_free()
    await aguardar()
    await foto("roteador")
    await tecla("inspecionar", true)
    await create_timer(0.5).timeout
    conferir(camera.fov < 45, "aproximação ao inspecionar")
    await foto("inspecao")
    await usar()
    conferir(not ponta.visible, "inspecionar não desconecta")
    await tecla("inspecionar", false)
    await create_timer(0.5).timeout
    conferir(camera.fov > 69, "retorno da câmera")
    await usar()
    conferir(ponta.visible, "soltar o cabo")
    await foto("cabo")
    await mirar(Vector3(-1.4, 0, -0.22), roteador + Vector3(0.14, 0, 0))
    await usar()
    conferir(not ponta.visible, "encaixar com a mira próxima à borda")
    var dobradica = current_scene.get_node("DobradicaPortaCasa")
    await mirar(Vector3(-1, 0, 0.55), dobradica.position + Vector3(0.4, 1.4, 0))
    await usar()
    await create_timer(0.55).timeout
    conferir(abs(dobradica.rotation_degrees.y) > 85, "uma interação abre a porta")
    print("Falhas de interação: ", erros)
    root.get_node("Partida").Encerrar(0 if erros == 0 else 1)
