extends SceneTree
# Execute em diretório de dados vazio. O segundo cenário usa -- tutorial.
var erros := 0

func _initialize():
    iniciar.call_deferred()

func conferir(ok, descricao):
    if not ok:
        push_error(descricao)
        erros += 1
    else:
        print("OK ", descricao)

func botao(pai, texto):
    for b in pai.find_children("*", "Button", true, false):
        if b.text.begins_with(texto) and not b.is_queued_for_deletion():
            return b
    return null

func contem(pai, texto):
    for l in pai.find_children("*", "Label", true, false):
        if texto in l.text:
            return true
    return false

func iniciar():
    if Array(DirAccess.get_files_at("user://")).any(func(f): return f.begins_with("save")) or FileAccess.file_exists("user://opcoes.cfg"):
        push_error("Use um diretório de dados vazio.")
        quit(2)
        return
    change_scene_to_file("res://cenas/Quarto.tscn")
    await scene_changed
    await process_frame
    await process_frame
    var partida = root.get_node("Partida")
    var hud = partida.get_node("Hud")
    var dia = partida.get_node("Dia")
    var celular = partida.get_node("Celular")
    var pausa = partida.get_node("MenuPausa")
    var ritmo = partida.find_child("RitmoJogo", true, false)
    var tutorial = "tutorial" in OS.get_cmdline_user_args()
    current_scene.find_child("IncluirTutorial", true, false).button_pressed = tutorial
    current_scene.find_child("NovoJogo", true, false).pressed.emit()
    await process_frame
    dia.set_process(false)
    dia._Process(4.0)
    if tutorial:
        conferir(contem(hud, "08:00"), "relógio pausado no tutorial")
        root.get_node("Partida").Encerrar(erros)
        return
    conferir(contem(hud, "08:02"), "ritmo equilibrado por padrão")
    ritmo.item_selected.emit(0)
    dia._Process(4.0)
    conferir(contem(hud, "08:03"), "ritmo de aprendizado")
    celular.Abrir()
    dia._Process(8.0)
    conferir(contem(hud, "08:03"), "celular pausa em aprendizado")
    celular.Fechar()
    ritmo.item_selected.emit(2)
    dia._Process(17.0)
    conferir(contem(hud, "08:20"), "ritmo de simulação")
    var pc = current_scene.get_node("Estacao")
    pc.Abrir()
    var abas = pc.find_child("AbasCorreio", true, false)
    abas.current_tab = 1
    await process_frame
    botao(pc, "Novo · Gráfica").pressed.emit()
    await process_frame
    var recusa = botao(pc, "Recusar")
    recusa.pressed.emit()
    conferir(recusa.text == "Confirmar recusa", "recusa pede confirmação")
    recusa.pressed.emit()
    await process_frame
    conferir(contem(pc, "Oferta recusada"), "recusa no MouriscoOS")
    pc.Fechar()
    dia.Esperar()
    partida.PrepararSono()
    await process_frame
    conferir(pausa.visible and contem(pausa, "50% → 50%"), "prévia sem perda por ofertas")
    botao(pausa, "Cancelar").pressed.emit()
    conferir(not pausa.visible and contem(hud, "18:00"), "cancelar mantém a hora")
    var tecla = InputEventKey.new()
    tecla.keycode = KEY_J
    tecla.pressed = true
    Input.parse_input_event(tecla)
    await process_frame
    await process_frame
    botao(celular, "Gráfica").pressed.emit()
    await process_frame
    botao(celular, "Assumir").pressed.emit()
    await process_frame
    conferir(contem(hud, "último minuto"), "lembrete ao assumir no limite")
    celular.Fechar()
    partida.PrepararSono()
    conferir(contem(pausa, "50% → 45%"), "prévia de compromisso vencendo")
    botao(pausa, "Confirmar sono").pressed.emit()
    conferir(contem(hud, "Dom, dia 2 · 06:30"), "confirmar avança ao domingo")
    conferir(contem(hud, "Reputação 45%"), "perda igual à prévia")
    root.get_node("Partida").Encerrar(erros)
