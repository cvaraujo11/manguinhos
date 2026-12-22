extends SceneTree
# Exercita a mixagem com a câmera, colisões e portas das cenas reais.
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
    var partida = root.get_node("Partida")
    partida.get_node("SaveJogo").set_process(false)
    var anterior
    for lugar in ["Quarto", "Casa", "Grafica", "Laboratorio", "Telecentro"]:
        change_scene_to_file("res://cenas/" + lugar + ".tscn")
        await scene_changed
        await process_frame
        await process_frame
        var cena = current_scene
        var som = cena.get_node("PaisagemSonora")
        var fontes = som.get_children()
        conferir(not is_instance_valid(anterior) and fontes.size() == 7 and fontes.all(func(f):
            return f is AudioStreamPlayer3D and f.bus == "Efeitos" and f.stream is AudioStreamWAV and f.stream.loop_mode == AudioStreamWAV.LOOP_FORWARD and f.stream.get_length() >= 10
        ), lugar + " substitui as fontes e usa loops 3D no canal de efeitos")
        anterior = som
        som.Aplicar(9*60)
        await create_timer(.45).timeout
        conferir(fontes.all(func(f): return f.playing == (f.name != "grilos")), lugar + " ativa seis fontes pela manhã")
        if lugar != "Quarto":
            continue
        var tv = som.get_node("tv")
        var rua = som.get_node("transito")
        var camera = root.get_camera_3d()
        camera.global_position = Vector3(-1, 1.6, .65)
        await create_timer(1.2).timeout
        var fechado = tv.volume_db
        conferir(tv.attenuation_filter_cutoff_hz < 1500, "porta fechada abafa a TV")
        cena.AlternarPorta()
        await create_timer(1.6).timeout
        print("TV fechada e aberta (dB): ", fechado, " / ", tv.volume_db)
        conferir(tv.volume_db > fechado + 10 and tv.attenuation_filter_cutoff_hz > 7500, "abrir a porta deixa passar a TV")
        camera.global_position = Vector3(0, 1.6, -.3)
        await create_timer(1.2).timeout
        var janela = rua.volume_db
        camera.global_position = Vector3(0, 1.6, 1.3)
        await create_timer(1.2).timeout
        conferir(rua.volume_db < janela - 10, "parede atenua o trânsito em relação ao vão da janela")
        som.Aplicar(13*60)
        await create_timer(1.8).timeout
        conferir(not som.get_node("passaros").playing and som.get_node("comercio").playing and som.get_node("radio").playing, "tarde sem pássaros, com comércio e rádio")
        var dia = rua.volume_db
        som.Aplicar(23*60)
        await create_timer(1.9).timeout
        conferir(som.get_node("grilos").playing and rua.volume_db < dia - 10 and not som.get_node("comercio").playing and not som.get_node("conversas").playing and not som.get_node("radio").playing, "noite com grilos e trânsito reduzido")
        som.Aplicar(1440+480)
        await create_timer(1.9).timeout
        conferir(som.get_node("passaros").playing and not som.get_node("grilos").playing, "manhã seguinte sem sobrepor grilos")
    partida.Encerrar(erros)
