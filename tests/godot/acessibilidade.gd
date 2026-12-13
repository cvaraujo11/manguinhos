extends SceneTree
# Use um XDG_DATA_HOME temporário. A fase "reabrir" usa o mesmo perfil.
var erros := 0

func _initialize():
    iniciar.call_deferred()

func conferir(ok, descricao):
    if ok:
        print("OK ", descricao)
    else:
        erros += 1
        push_error(descricao)

func controle(nome):
    return root.find_child(nome, true, false)

func quadros():
    for i in range(5):
        await process_frame

func tecla(codigo):
    for pressionada in [true, false]:
        var evento = InputEventKey.new()
        evento.pressed = pressionada
        evento.physical_keycode = codigo
        evento.keycode = codigo
        Input.parse_input_event(evento)
        await quadros()

func iniciar():
    var reabrir = "reabrir" in OS.get_cmdline_user_args()
    if Array(DirAccess.get_files_at("user://")).any(func(f): return f.begins_with("save")) or (not reabrir and FileAccess.file_exists("user://opcoes.cfg")):
        push_error("Use um diretório de dados vazio.")
        quit(2)
        return
    change_scene_to_file("res://cenas/Quarto.tscn")
    await scene_changed
    await quadros()
    var partida = root.get_node("Partida")
    partida.get_node("SaveJogo").set_process(false)
    controle("Opcoes").pressed.emit()
    await quadros()
    var abas = controle("AbasOpcoes")
    var interagir = controle("Tecla_interagir")
    var escala = controle("Escala")
    if not reabrir:
        abas.current_tab = 1
        interagir.pressed.emit()
        await tecla(KEY_C)
        conferir(interagir.text.contains("Em uso"), "recusa atalho em uso")
        await tecla(KEY_ESCAPE)
        conferir(interagir.text == "E" and abas.is_visible_in_tree(), "Esc cancela só a captura")
        interagir.pressed.emit()
        await tecla(KEY_R)
        controle("Tecla_chamados").pressed.emit()
        await tecla(KEY_K)
        abas.current_tab = 2
        escala.value = 75
        await quadros()
        conferir(is_equal_approx(root.content_scale_factor, 0.75), "escala mínima")
        escala.value = 200
        controle("FonteTerminal").value = 24
        controle("Contraste").button_pressed = true
        controle("Reduzir").button_pressed = true
        abas.current_tab = 3
        controle("CampoVisao").value = 90
        controle("Leve").button_pressed = true
        await quadros()
    conferir(root.content_scale_factor == 2.0, "escala máxima")
    conferir(root.get_visible_rect().encloses(abas.get_global_rect()), "abas dentro da tela")
    conferir(interagir.text == "R" and InputMap.action_get_events("interagir")[0].physical_keycode == KEY_R, "remapeamento ativo")
    conferir(controle("AltoContraste").visible and controle("Reduzir").button_pressed, "contraste e movimento")
    conferir(is_equal_approx(root.scaling_3d_scale, 0.7) and root.msaa_3d == 0, "modo leve")
    conferir(controle("SaidaTerminal").get_theme_font_size("normal_font_size") == 24 and controle("EntradaTerminal").get_theme_font_size("font_size") == 24, "fonte do terminal")
    await tecla(KEY_ESCAPE)
    controle("IncluirTutorial").button_pressed = false
    controle("NovoJogo").pressed.emit()
    await quadros()
    conferir(is_equal_approx(root.get_camera_3d().fov, 90.0), "campo de visão")
    await tecla(KEY_J)
    conferir(not controle("Aparelho").visible, "atalho antigo removido")
    await tecla(KEY_K)
    var telefone = controle("Aparelho")
    conferir(telefone.visible and root.get_visible_rect().encloses(telefone.get_global_rect()), "celular acessível em 200%")
    await tecla(KEY_ESCAPE)
    var pc = controle("Estacao")
    pc.Abrir()
    await quadros()
    var entrada = controle("EntradaTerminal").get_global_rect()
    conferir(entrada.position.y >= 0 and entrada.end.y <= root.get_visible_rect().end.y, "linha de comando visível em 200%")
    var central = controle("Central")
    central.Abrir(1)
    await quadros()
    var painel = central.find_children("*", "PanelContainer", true, false)[0]
    conferir(root.get_visible_rect().encloses(painel.get_global_rect()), "central dentro da tela em 200%")
    await tecla(KEY_ESCAPE)
    conferir(not central.visible and not paused and controle("EntradaTerminal").is_visible_in_tree(), "Esc fecha apenas a central sobre o PC")
    pc.Fechar()
    if reabrir:
        await tecla(KEY_ESCAPE)
        partida.AbrirOpcoes(false)
        await quadros()
        controle("Padroes").pressed.emit()
        await quadros()
        conferir(root.content_scale_factor == 1.0 and root.scaling_3d_scale == 1.0 and not controle("AltoContraste").visible, "padrões visuais")
        conferir(interagir.text == "E" and InputMap.action_get_events("chamados")[0].physical_keycode == KEY_J, "padrões do teclado")
    print("Falhas de acessibilidade: ", erros)
    root.get_node("Partida").Encerrar(erros)
