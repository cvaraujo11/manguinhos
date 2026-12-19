extends SceneTree
# Regressão de luz e perfis, sem gravar progresso nem depender de uma GPU no CI.
var erros := 0

func _initialize():
    iniciar.call_deferred()

func conferir(ok, descricao):
    if ok:
        print("OK ", descricao)
    else:
        erros += 1
        push_error(descricao)

func iniciar():
    if FileAccess.file_exists("user://opcoes.cfg") or Array(DirAccess.get_files_at("user://")).any(func(f): return f.begins_with("save")):
        quit(2)
        return
    var partida = root.get_node("Partida")
    partida.get_node("SaveJogo").set_process(false)
    for lugar in ["Quarto", "Casa", "Grafica", "Laboratorio", "Telecentro"]:
        change_scene_to_file("res://cenas/" + lugar + ".tscn")
        await scene_changed
        await process_frame
        var luz = current_scene.get_node("LuzDoDia")
        var ambiente = current_scene.get_node("Ambiente").environment
        var sol = current_scene.get_node("Sol")
        luz.Aplicar(480)
        conferir(sol.visible and sol.shadow_enabled and sol.light_angular_distance > 0, lugar + " sol com penumbra")
        var claridade = ambiente.ambient_light_energy
        if lugar == "Quarto":
            var raio = -sol.basis.z
            var centro = Vector3(-2.05,1.55,-0.3)
            var alvo = centro + raio * ((0.76-centro.y)/raio.y)
            conferir(abs(alvo.x-.1) < .72 and abs(alvo.z+1.33) < .38, "o sol da manhã alcança a mesa")
            var leve = partida.find_child("Leve",true,false)
            var indireta = partida.find_child("Ssil",true,false)
            var poeira = current_scene.get_node("PoeiraJanela")
            var feixe = current_scene.get_node("FeixeJanela")
            var reduzir = partida.find_child("Reduzir",true,false)
            var forward = RenderingServer.get_current_rendering_method() == "forward_plus"
            conferir(not ambiente.ssil_enabled and ambiente.ssao_enabled == forward, "perfil equilibrado")
            if forward:
                indireta.button_pressed = true
                conferir(ambiente.ssil_enabled and feixe.visible and poeira.visible, "SSIL e atmosfera no Forward+")
            reduzir.button_pressed = true
            conferir(not poeira.visible and feixe.visible == forward, "redução de movimento preserva luz estática")
            leve.button_pressed = true
            conferir(not ambiente.ssil_enabled and not ambiente.ssao_enabled and not ambiente.glow_enabled and not feixe.visible and not poeira.visible and is_zero_approx(sol.light_angular_distance), "leve desativa efeitos")
            leve.button_pressed = false
            reduzir.button_pressed = false
            conferir(ambiente.ssil_enabled == forward and sol.light_angular_distance > 0 and poeira.visible == forward, "restaura perfil escolhido")
            indireta.button_pressed = false
            var lampada = current_scene.get_node("Lampada")
            luz.Aplicar(1120)
            conferir(lampada.shadow_opacity > 0 and lampada.shadow_opacity < .68, "transição da sombra ao anoitecer")
            luz.Aplicar(1200)
            conferir(lampada.shadow_enabled and lampada.shadow_opacity < 1, "sombra noturna suavizada")
            leve.button_pressed = true
            conferir(not lampada.shadow_enabled, "modo leve desativa sombra noturna")
            leve.button_pressed = false
            conferir(not poeira.visible and not feixe.visible and current_scene.get_node("Lampada").visible, "à noite a lâmpada substitui o sol")
        luz.Aplicar(1200)
        conferir(not sol.visible and ambiente.ambient_light_energy < claridade, lugar + " anoitece")
        luz.Aplicar(1440+480)
        conferir(sol.visible and is_equal_approx(ambiente.ambient_light_energy, claridade), lugar + " manhã seguinte sem acúmulo")
    partida.Encerrar(erros)
