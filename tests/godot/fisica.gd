extends SceneTree
# Exercita os alvos e a tecla de interação das cenas reais em um perfil temporário.
var erros := 0
var camera: Camera3D

func _initialize():
    iniciar.call_deferred()

func conferir(ok, texto):
    if ok:
        print("OK ", texto)
    else:
        erros += 1
        push_error(texto)

func entrar(nome):
    change_scene_to_file("res://cenas/" + nome + ".tscn")
    await scene_changed
    await process_frame
    await process_frame
    camera = root.get_camera_3d()
    await create_timer(.15).timeout

func mirar(origem, alvo):
    camera.global_position = origem
    camera.look_at(alvo)
    for i in range(3):
        await physics_frame
    await process_frame

func usar():
    var evento = InputEventAction.new()
    evento.action = "interagir"
    evento.pressed = true
    Input.parse_input_event(evento)
    await process_frame
    var soltar = InputEventAction.new()
    soltar.action = "interagir"
    Input.parse_input_event(soltar)
    await process_frame

func foto(nome):
    if DisplayServer.get_name() != "headless" and OS.has_environment("FOTOS_MANGUINHOS"):
        await RenderingServer.frame_post_draw
        root.get_texture().get_image().save_png(OS.get_environment("FOTOS_MANGUINHOS") + "/" + nome + ".png")

func iniciar():
    if FileAccess.file_exists("user://opcoes.cfg") or Array(DirAccess.get_files_at("user://")).any(func(f): return f.begins_with("save")):
        quit(2)
        return
    var partida = root.get_node("Partida")
    partida.get_node("SaveJogo").set_process(false)
    await entrar("Grafica")
    var g = current_scene
    var painel = g.get_node("Resultado").get_child(0)
    await mirar(Vector3(1.33,1.12,-.85),g.get_node("Alvo_impressora").global_position)
    await usar()
    await create_timer(.22).timeout
    conferir(g.get_node("EntradaPapel").visible and not g.get_node("FolhaPronta").visible, "alimentação antes da saída")
    conferir(not painel.visible, "resultado não encobre a entrada de papel")
    await foto("07-alimentacao")
    await create_timer(.86).timeout
    conferir(g.get_node("SaidaPapel").visible and not g.get_node("EntradaPapel").visible, "ejeção durante a impressão")
    await foto("08-ejecao")
    await create_timer(.75).timeout
    conferir(g.get_node("FolhaPronta").visible and not g.get_node("SaidaPapel").visible, "página disponível na bandeja")
    conferir(painel.visible, "resultado acompanha a entrega na bandeja")
    await foto("09-bandeja")
    await entrar("Quarto")
    var q = current_scene
    q.find_child("IncluirTutorial",true,false).button_pressed = false
    q.find_child("NovoJogo",true,false).pressed.emit()
    await create_timer(.75).timeout
    camera = root.get_camera_3d()
    var pc = q.get_node("Gabinete")
    var botao = pc.get_node("Botao")
    var baia = pc.get_node("Baia")
    var tampa = pc.get_node("Tampa")
    var origem = Vector3(.32,1.33,-.67)
    var rotor = pc.get_node("Cooler")
    var antes = rotor.rotation.x
    await create_timer(.15).timeout
    await mirar(origem, botao.global_position)
    conferir(antes != rotor.rotation.x and pc.get_node("LedPc").visible, "PC ligado gira cooler e acende LED")
    await foto("01-pc")
    await usar()
    await create_timer(.65).timeout
    var parado = rotor.rotation.x
    await mirar(origem, pc.global_position + Vector3(.04,-.09,.21))
    conferir(not q.PcLigado and not q.get_node("TelaPc").visible and not pc.get_node("LedPc").visible and is_equal_approx(parado,rotor.rotation.x), "botão desliga tela, LED e cooler")
    conferir(q.get_node("SonsEquipamentos/ventoinha").stream_paused and not q.get_node("SonsEquipamentos/servidor").stream_paused, "manutenção silencia só o PC")
    await usar()
    await create_timer(.52).timeout
    conferir(q.TampaAberta and abs(tampa.rotation_degrees.z) > 90, "gabinete abre pela mira")
    await mirar(Vector3(.16,1.17,-1.01), pc.global_position)
    await foto("02-tampa")
    await mirar(origem,baia.global_position)
    await usar()
    await create_timer(.52).timeout
    conferir(q.DiscoFora and baia.position.z > .37, "gaveta do disco desliza para fora")
    await mirar(origem,baia.global_position)
    Input.action_press("inspecionar")
    await create_timer(.45).timeout
    await foto("03-disco")
    await usar()
    conferir(camera.fov < 45 and q.DiscoFora, "inspeção do disco é somente leitura")
    Input.action_release("inspecionar")
    await create_timer(.4).timeout
    await mirar(Vector3(.92,1.08,-.74),botao.global_position)
    await usar()
    conferir(not q.PcLigado and q.DiscoFora, "não religa com a gaveta fora")
    await mirar(origem,baia.global_position)
    await usar()
    await create_timer(.5).timeout
    await mirar(origem,pc.global_position+Vector3(.04,-.09,.21))
    await usar()
    await create_timer(.45).timeout
    await mirar(origem,botao.global_position)
    await usar()
    conferir(q.PcLigado and not q.TampaAberta and not q.DiscoFora and q.get_node("TelaPc").visible, "recolocar, fechar e religar")
    var r = q.get_node("Roteador")
    var frontal = Vector3(-1.4,1.6,-.92)
    await mirar(frontal,r.get_node("Chave").global_position)
    await usar()
    conferir(not r.get_node("Led0").visible and not r.get_node("Led3").visible, "interruptor desliga roteador")
    await foto("04-chave")
    await usar()
    conferir(r.get_node("Led0").visible and r.get_node("Led3").visible, "rede volta pelo interruptor")
    await mirar(frontal,r.global_position)
    var ponta = q.get_node("CaboRede/Conector")
    await usar()
    await create_timer(.2).timeout
    conferir(not r.get_node("Led3").visible and ponta.position.y > .03 and ponta.position.y < 1.45, "cabo em movimento e LED de enlace apagado")
    await mirar(Vector3(-1.39,1.25,-.28),Vector3(-1.53,1.13,-1.24))
    await foto("05-cabo")
    await create_timer(.55).timeout
    conferir(ponta.position.y < .03, "plugue repousa no piso")
    await mirar(frontal,r.global_position)
    await usar()
    await create_timer(.65).timeout
    conferir(r.get_node("Led3").visible and ponta.position.y > 1.4, "conector e LED voltam à porta")
    var ventilador = q.get_node("Ventilador")
    await mirar(Vector3(-1,1.18,.18),ventilador.get_node("Chave").global_position)
    await usar()
    conferir(not q.VentiladorLigado, "interruptor do ventilador de coluna")
    await foto("10-ventilador")
    await mirar(Vector3(-.5,1.5,.18), Vector3(-1,1.17,1.7))
    q.AlternarPorta()
    await create_timer(.17).timeout
    await foto("11-porta")
    q.AlternarPorta()
    await create_timer(.5).timeout
    conferir(abs(q.get_node("DobradicaPortaCasa").rotation_degrees.y) < .1, "reversão da porta não acumula animações")
    var reduzir = partida.find_child("Reduzir",true,false)
    reduzir.button_pressed = true
    q.AlternarPorta()
    conferir(abs(q.get_node("DobradicaPortaCasa").rotation_degrees.y) > 90, "movimento reduzido aplica posição final")
    reduzir.button_pressed = false
    await entrar("Casa")
    var garrafa = current_scene.get_node("Garrafa")
    var repouso = garrafa.position
    await mirar(repouso+Vector3(-.4,.56,.62),repouso+Vector3.UP*.10)
    await usar()
    await create_timer(.7).timeout
    conferir(garrafa.position.y > repouso.y+.12 and garrafa.rotation_degrees.z < -30, "garrafa inclina na direção da caneca")
    await foto("06-cafe")
    await create_timer(1.2).timeout
    conferir(garrafa.position.is_equal_approx(repouso), "garrafa volta à mesa")
    partida.Encerrar(1 if erros else 0)
