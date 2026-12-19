extends SceneTree
# Teste visual com perfil temporário. Passe a pasta de capturas (absoluta) após --.
var alvo: SubViewport

func _initialize():
    iniciar.call_deferred()

func iniciar():
    if FileAccess.file_exists("user://opcoes.cfg") or Array(DirAccess.get_files_at("user://")).any(func(f): return f.begins_with("save")):
        push_error("Use XDG_DATA_HOME temporário.")
        quit(2)
        return
    root.unfocusable = true
    if OS.get_cmdline_user_args().is_empty():
        push_error("Informe a pasta de capturas após --")
        quit(2)
        return
    var pasta = OS.get_cmdline_user_args()[0]
    DirAccess.make_dir_recursive_absolute(pasta)
    change_scene_to_file("res://cenas/Quarto.tscn")
    await scene_changed
    await process_frame
    await process_frame
    var partida = root.get_node("Partida")
    current_scene.find_child("IncluirTutorial", true, false).button_pressed = false
    current_scene.find_child("NovoJogo", true, false).pressed.emit()
    await process_frame
    Input.mouse_mode = Input.MOUSE_MODE_VISIBLE
    partida.get_node("Dia").set_process(false)
    partida.get_node("SaveJogo").set_process(false)
    for no in root.find_children("*","CanvasLayer",true,false):
        no.hide()
    var camera = Camera3D.new()
    current_scene.add_child(camera)
    camera.make_current()
    camera.fov = 66
    var luz = current_scene.get_node("LuzDoDia")
    print("GPU ",RenderingServer.get_video_adapter_name()," ",RenderingServer.get_current_rendering_method())
    for m in [480,720,1050,1200,390]:
        luz.call("Aplicar",m)
        print("MIN ",m," ",current_scene.get_node("Sol").rotation_degrees)
        camera.position = Vector3(0.55,1.56,1.03)
        camera.look_at(Vector3(-0.51,1.03,-1.06))
        await foto(pasta+"/quarto-%04d.png"%m)
        if m == 480 or m == 1200:
            camera.position = Vector3(-0.28,1.37,-0.05)
            camera.look_at(Vector3(0,1.02,-1.4))
            await foto(pasta+"/mesa-%04d.png"%m)
    if "medir" in OS.get_cmdline_user_args():
        # O gerenciador de janelas pode limitar a janela à área útil do monitor.
        alvo = SubViewport.new()
        alvo.size = Vector2i(1920,1080)
        alvo.render_target_update_mode = SubViewport.UPDATE_ALWAYS
        root.add_child(alvo)
        camera.reparent(alvo)
        camera.make_current()
        root.disable_3d = true
        luz.call("Aplicar",480)
        var leve = partida.find_child("Leve",true,false)
        var ssil = partida.find_child("Ssil",true,false)
        await medir("equilibrado")
        if ssil != null and not ssil.disabled:
            ssil.button_pressed = true
            await medir("indireta")
            await foto(pasta+"/indireta.png")
        leve.button_pressed = true
        await medir("leve")
        await foto(pasta+"/leve.png")
    partida.Encerrar(0)

func foto(arquivo):
    for i in 12:
        await RenderingServer.frame_post_draw
    var superficie = alvo if alvo else root
    if superficie.get_texture().get_image().save_png(arquivo) != OK:
        push_error("Falha de captura")
        quit(1)

func medir(perfil):
    alvo.scaling_3d_scale = root.scaling_3d_scale
    alvo.msaa_3d = root.msaa_3d
    for i in 45:
        await RenderingServer.frame_post_draw
    var inicio = Time.get_ticks_usec()
    var tempos = []
    var anterior = inicio
    for i in 180:
        await RenderingServer.frame_post_draw
        var agora = Time.get_ticks_usec()
        tempos.append((agora-anterior)/1000.)
        anterior = agora
    tempos.sort()
    print("MEDIDA ", perfil, " ",alvo.size," FPS %.1f P95 %.2f ms" % [180000000./(anterior-inicio),tempos[170]])
