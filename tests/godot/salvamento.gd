extends SceneTree
# Execute pelo salvamento.sh. Cada fase abre a mesma partida em outro processo.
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

func minuto(arquivo):
    return JSON.parse_string(FileAccess.get_file_as_string("user://" + arquivo)).rotina.minuto

func escolher(versoes, id):
    var indice = versoes.get_item_index(id)
    conferir(indice >= 0, "cópia disponível no menu")
    versoes.select(indice)
    versoes.item_selected.emit(indice)

func iniciar():
    if not OS.has_environment("MANGUINHOS_TESTE_SAVE") or not OS.get_user_data_dir().begins_with(OS.get_environment("MANGUINHOS_TESTE_SAVE") + "/"):
        quit(2)
        return
    change_scene_to_file("res://cenas/Quarto.tscn")
    await scene_changed
    await process_frame
    await process_frame
    var partida = root.get_node("Partida")
    var arquivo = partida.get_node("SaveJogo")
    var dia = partida.get_node("Dia")
    var pausa = partida.get_node("MenuPausa")
    var versoes = controle("Versoes")
    var continuar = controle("Continuar")
    var novo = controle("NovoJogo")
    dia.set_process(false)
    arquivo.set_process(false)
    match OS.get_cmdline_user_args()[0]:
        "criar":
            conferir(not continuar.visible, "espaço vazio")
            controle("Espaco2").pressed.emit()
            controle("IncluirTutorial").button_pressed = false
            novo.pressed.emit()
            await process_frame
            pausa.visible = true
            controle("SalvarAgora").pressed.emit()
            conferir(minuto("save2.manual.json") == 480, "cópia manual às 8h")
            pausa.visible = false
            dia._Process(20.0)
            pausa.visible = true
            for b in pausa.find_children("*", "Button", true, false):
                if b.text.begins_with("Esperar"):
                    b.pressed.emit()
                    conferir(not FileAccess.file_exists("user://save2.retorno.json"), "prévia não cria retorno")
                    b.pressed.emit()
                    break
            conferir(minuto("save2.retorno.json") == 490, "retorno antes da espera")
            conferir(minuto("save2.json") == 1080, "avanço salvo imediatamente")
            conferir(minuto("save2.anterior.json") == 490, "cópia anterior preservada")
            partida.PrepararSono()
            for b in pausa.find_children("*", "Button", true, false):
                if b.text == "Confirmar sono":
                    b.pressed.emit()
                    break
            conferir(minuto("save2.retorno.json") == 1080, "retorno antes do sono")
            conferir(minuto("save2.json") == 1830 and minuto("save2.manual.json") == 480, "domingo não substitui cópia manual")
            conferir(not FileAccess.file_exists("user://save.json"), "primeiro espaço intacto")
        "voltar":
            conferir(versoes.item_count == 4, "reabre espaço mais recente com quatro versões")
            novo.pressed.emit()
            conferir(novo.text == "Confirmar novo jogo", "confirmação de substituição")
            controle("Espaco3").pressed.emit()
            conferir(not continuar.visible and novo.text == "Novo jogo", "mudar espaço cancela confirmação")
            controle("Espaco2").pressed.emit()
            escolher(versoes, 2)
            continuar.pressed.emit()
            conferir(minuto("save2.json") == 1830, "restauração exige confirmação")
            continuar.pressed.emit()
            conferir(minuto("save2.json") == 1080 and minuto("save2.anterior.json") == 1830, "retorno mantém domingo recuperável")
        "recuperar":
            conferir(versoes.get_item_index(0) == -1 and continuar.visible, "isolou arquivo corrompido")
            escolher(versoes, 1)
            continuar.pressed.emit()
            continuar.pressed.emit()
            conferir(minuto("save2.json") == 480, "restauração manual")
            var guardados = Array(DirAccess.get_files_at("user://")).filter(func(f): return f.begins_with("save2.recusado-"))
            conferir(guardados.size() == 1 and FileAccess.get_file_as_string("user://" + guardados[0]) == "{", "arquivo recusado preservado")
            conferir(minuto("save2.anterior.json") == 1830, "arquivo inválido não substitui a cópia anterior")
        "falha":
            continuar.pressed.emit()
            await process_frame
            dia._Process(10.0)
            DirAccess.make_dir_absolute("user://save2.json.tmp")
            arquivo._Process(1.0)
            conferir(minuto("save2.json") == 480, "falha de escrita conserva original")
            DirAccess.remove_absolute("user://save2.json.tmp")
            arquivo._Process(5.1)
            conferir(minuto("save2.json") == 485, "nova tentativa automática")
        _:
            quit(2)
            return
    print("Falhas de salvamento: ", erros)
    root.get_node("Partida").Encerrar(erros)
