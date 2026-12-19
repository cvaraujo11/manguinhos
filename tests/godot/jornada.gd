extends SceneTree
# Execute via jornada.sh. O tempo é acelerado pelas regras da demo, sem editar o save.
var erros := 0
var partida
var dia
var pausa

func _initialize():
    iniciar.call_deferred()

func conferir(ok, descricao):
    if ok:
        print("OK ", descricao)
    else:
        erros += 1
        push_error(descricao)

func botao(pai, texto):
    for b in pai.find_children("*", "Button", true, false):
        if b.text.begins_with(texto) and b.visible and not b.is_queued_for_deletion():
            return b
    return null

func contem(pai, texto):
    for l in pai.find_children("*", "Label", true, false):
        if texto in l.text:
            return true
    return false

func rotina():
    return JSON.parse_string(FileAccess.get_file_as_string("user://save.json")).rotina

func aguardar():
    for i in range(4):
        await physics_frame
    await process_frame

func esperar(hora):
    pausa.visible = true
    botao(pausa, "Esperar").pressed.emit()
    botao(pausa, "Confirmar espera").pressed.emit()
    conferir(not pausa.visible and rotina().minuto == hora, "espera até o minuto %d" % hora)

func dormir(hora):
    partida.PrepararSono()
    botao(pausa, "Confirmar sono").pressed.emit()
    conferir(rotina().minuto == hora, "acordar no minuto %d" % hora)

func viajar(destino, cena):
    conferir(partida.IrPara(destino), "viagem para " + cena)
    await scene_changed
    await aguardar()
    while partida.Carregando:
        await process_frame
    conferir(current_scene.scene_file_path.ends_with(cena + ".tscn"), "chegada em " + cena)

func tutorial():
    var jogador = current_scene.get_node("Jogador")
    var celular = partida.get_node("Celular")
    var pc = current_scene.get_node("Estacao")
    var terminal = pc.find_child("EntradaTerminal", true, false)
    await create_timer(0.3).timeout
    var olhar = InputEventMouseMotion.new()
    olhar.relative = Vector2(480, 0)
    Input.parse_input_event(olhar)
    await aguardar()
    jogador.rotation = Vector3.ZERO
    jogador.position = Vector3(-1.1, 0.05, 0.6)
    for acao in ["direita", "esquerda"]:
        Input.action_press(acao)
        for i in range(34):
            await physics_frame
        Input.action_release(acao)
    await aguardar()
    celular.Abrir()
    await aguardar()
    var resposta = botao(celular, "Organizar a visita")
    conferir(resposta != null, "olhar e andar liberam a mensagem da gráfica")
    if resposta == null:
        partida.Encerrar(1)
        return
    resposta.pressed.emit()
    await aguardar()
    celular.Fechar()
    pc.Abrir()
    terminal.text_submitted.emit("ip addr")
    await aguardar()
    conferir("NO-CARRIER" in pc.find_child("SaidaTerminal", true, false).get_parsed_text(), "diagnóstico no terminal")
    pc.Fechar()
    jogador.position = Vector3(-1.4, 0.05, -0.22)
    jogador.rotation = Vector3.ZERO
    root.get_camera_3d().look_at(current_scene.get_node("Roteador").global_position)
    await aguardar()
    await interagir()
    conferir(not current_scene.get_node("CaboRede").get_child(-1).visible, "cabo encaixado no tutorial")
    pc.Abrir()
    terminal.text_submitted.emit("ping 192.168.10.1")
    await aguardar()
    pc.Fechar()
    dia._Process(2.0)
    conferir(contem(partida.get_node("Hud"), "08:01"), "comprovação encerra tutorial e libera o relógio")

func simulado():
    var jogador = current_scene.get_node("Jogador")
    var ponto = current_scene.get_node("Alvo_simulado").get_child(0).global_position
    jogador.position = Vector3(ponto.x, 0.05, ponto.z - 1.2)
    jogador.rotation = Vector3.ZERO
    root.get_camera_3d().look_at(ponto)
    await aguardar()
    await interagir()
    conferir(contem(partida.get_node("Hud"), "12:00"), "simulado pela interação na sala 204")

func interagir():
    for pressionada in [true, false]:
        var evento = InputEventAction.new()
        evento.action = "interagir"
        evento.pressed = pressionada
        Input.parse_input_event(evento)
        await aguardar()

func iniciar():
    if not OS.has_environment("MANGUINHOS_JORNADA") or not OS.get_user_data_dir().begins_with(OS.get_environment("MANGUINHOS_JORNADA") + "/"):
        quit(2)
        return
    change_scene_to_file("res://cenas/Quarto.tscn")
    await scene_changed
    await aguardar()
    partida = root.get_node("Partida")
    pausa = partida.get_node("MenuPausa")
    dia = partida.get_node("Dia")
    dia.set_process(false)
    var args = OS.get_cmdline_user_args()
    var presente = "presente" in args
    var rever = "rever" in args
    if rever:
        var continuar = current_scene.find_child("Continuar", true, false)
        conferir(continuar.text == "Rever balanço da demo", "reabertura do balanço")
        continuar.pressed.emit()
        await aguardar()
    else:
        current_scene.find_child("IncluirTutorial", true, false).button_pressed = presente
        current_scene.find_child("NovoJogo", true, false).pressed.emit()
        await aguardar()
        if "viagem" in args:
            conferir(partida.IrPara(2) and partida.Carregando, "saída solicitada a caminho da gráfica")
            if erros:
                partida.Encerrar(erros)
                return
            root.close_requested.emit()
            return
        if "fechar" in args:
            dia._Process(20.0)
            DirAccess.make_dir_absolute("user://save.json.tmp")
            root.close_requested.emit()
            await process_frame
            var aviso = partida.get_node("FalhaAoSair")
            conferir(aviso.visible and paused, "falha de gravação impede saída automática")
            aviso.get_cancel_button().pressed.emit()
            await process_frame
            conferir(not paused, "cancelar a saída devolve o controle")
            DirAccess.remove_absolute("user://save.json.tmp")
            if erros:
                partida.Encerrar(erros)
                return
            root.close_requested.emit()
            return
        if presente:
            await tutorial()
            if erros:
                partida.Encerrar(1)
                return
        partida.get_node("Celular/Musica").Alternar()
        conferir(partida.get_node("Celular/Musica/Tocador").playing, "música em reprodução")
        if presente:
            await viajar(2, "Grafica")
            await viajar(0, "Quarto")
        esperar(1080)
        conferir(rotina().reputacao == 50, "sábado sem compromissos preserva reputação")
        dormir(1830)
        esperar(2520)
        dormir(3270)
        esperar(3300)
        pausa.visible = true
        conferir(botao(pausa, "Esperar") == null, "espera não pula a prova")
        botao(pausa, "Continuar").pressed.emit()
        if presente:
            await viajar(1, "Laboratorio")
            await simulado()
            await viajar(0, "Quarto")
        else:
            dia._Process(152.0)
            conferir(contem(partida.get_node("Hud"), "08:16"), "portões fechados às 8h16")
        esperar(3960)
        partida.PrepararSono()
        botao(pausa, "Encerrar e ver").pressed.emit()
        await aguardar()
    var fim = partida.get_node("FimDaDemo")
    var esperado = "concluído" if presente else "ausente"
    conferir(contem(fim, "Simulado do Colégio Imperial: " + esperado), "balanço com simulado " + esperado)
    conferir(contem(fim, "Compromissos vencidos: 0") and contem(fim, "Ofertas expiradas sem penalidade:"), "ofertas e compromissos separados")
    var central = partida.get_node("Central")
    botao(fim, "Resumo por dia").pressed.emit()
    conferir(central.visible and contem(central, "Dia 1") and contem(central, "Dia 2") and contem(central, "Dia 3"), "três resumos no balanço")
    botao(central, "Voltar").pressed.emit()
    var salvo = rotina()
    conferir(salvo.fimDaDemo and salvo.simuladoFeito == presente and salvo.reputacao == 50, "resultado persistido")
    var antes = salvo.minuto
    dia._Process(120.0)
    conferir(contem(partida.get_node("Hud"), "06:30") and rotina().minuto == antes, "relógio parado após o fim")
    if erros:
        partida.Encerrar(erros)
    else:
        botao(fim, "Sair do jogo").pressed.emit()
