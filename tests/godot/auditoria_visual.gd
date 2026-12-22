extends SceneTree
# Câmera do jogador sobre trilhos. Cada processo começa com um perfil descartável.
# Posição de entrada, giro Y, posto, detalhe e alvo em coordenadas globais (m).
const ROTAS = {
    "Quarto": [Vector3(.3,1.6,.7),0,Vector3(-.28,1.37,-.05),Vector3(.32,1.33,-.67),Vector3(.62,.99,-1.157)],
    "Casa": [Vector3(-.46,1.6,.77),-90,Vector3(-1.8,1.6,-.56),Vector3(-2.5,1.355,-1.33),Vector3(-2.1,.895,-1.95)],
    "Grafica": [Vector3(-.3,1.6,2.9),0,Vector3(.48,1.6,2.23),Vector3(-.2,1.55,1.32),Vector3(-.2,1.25,.55)],
    "Laboratorio": [Vector3(2.5,1.6,3),50,Vector3(.64,1.6,1.65),Vector3(-.42,1.52,1.28),Vector3(-.42,1,.53)],
    "Telecentro": [Vector3(0,1.6,5.2),0,Vector3(-.65,1.6,2.28),Vector3(-2.85,1.5,1.02),Vector3(-2.85,.98,.2)]
}
var pasta: String
var local: String
var camera: Camera3D
var pontos := []
var partida
var falhou := false
var cafe_y: float

func _initialize():
    iniciar.call_deferred()

func exigir(ok, msg):
    if not ok:
        push_error(msg)
        falhou = true
        quit(1)

func iniciar():
    var args = OS.get_cmdline_user_args()
    if args.size()!=3 or not args[1] in ROTAS or not args[2] in ["teste","medir","fotos","filme"] or FileAccess.file_exists("user://opcoes.cfg") or Array(DirAccess.get_files_at("user://")).any(func(f): return f.begins_with("save")):
        push_error("Use perfil temporário e -- pasta local teste|medir|fotos|filme")
        quit(2)
        return
    local = args[1]
    pasta = args[0].path_join(local)
    DirAccess.make_dir_recursive_absolute(pasta)
    root.unfocusable = true
    root.mode = Window.MODE_FULLSCREEN
    partida = root.get_node("Partida")
    partida.get_node("Dia").set_process(false)
    partida.get_node("SaveJogo").set_process(false)
    var inicio = Time.get_ticks_msec()
    change_scene_to_file("res://cenas/"+local+".tscn")
    await scene_changed
    await process_frame
    if local=="Quarto":
        current_scene.find_child("IncluirTutorial",true,false).button_pressed=false
        current_scene.find_child("NovoJogo",true,false).pressed.emit()
    else:
        await process_frame # Partida._Process sincroniza o local antes de iniciar.
        partida.Iniciar()
    await RenderingServer.frame_post_draw
    print("PRIMEIRO_QUADRO_MS ",Time.get_ticks_msec()-inicio)
    Input.mouse_mode = Input.MOUSE_MODE_VISIBLE
    await create_timer(3.6).timeout
    camera = root.get_camera_3d()
    var gpu = RenderingServer.get_video_adapter_name()
    print("PERFIL ",gpu," ",RenderingServer.get_current_rendering_method()," ",root.size," escala ",root.scaling_3d_scale," FOV ",camera.fov," VSync ",DisplayServer.window_get_vsync_mode()," PID ",OS.get_process_id())
    exigir(root.size==Vector2i(1920,1080) and root.scaling_3d_scale==1 and RenderingServer.get_current_rendering_method()=="forward_plus" and "RX 580" in gpu and DisplayServer.window_get_vsync_mode()==DisplayServer.VSYNC_DISABLED and Engine.max_fps==0,"Perfil inválido")
    var r = ROTAS[local]
    pontos = [Transform3D(Basis(Vector3.UP,deg_to_rad(r[1])),r[0])]
    for i in [2,3]:
        var alvo = Vector3(-.15,1.02,-1.4) if local=="Quarto" and i==2 else r[4]
        pontos.append(Transform3D(Basis.IDENTITY,r[i]).looking_at(alvo))
    if local=="Casa":
        cafe_y=current_scene.get_node("Garrafa").position.y
    current_scene.get_node("LuzDoDia").Aplicar(480)
    match args[2]:
        "medir":
            await percurso(30.,0)
            for volta in range(1,4):
                await percurso(60.,volta)
        "teste":
            await percurso(15.,-1)
        "fotos":
            await fotos()
        "filme":
            await filme()
    if not falhou:
        print("FIM ",local)
        partida.Encerrar(0)

func usar():
    for pressionado in [true,false]:
        var evento = InputEventAction.new()
        evento.action="interagir"
        evento.pressed=pressionado
        Input.parse_input_event(evento)

func verificar():
    match local:
        "Quarto": exigir(not current_scene.PcLigado,"PC não desligou")
        "Casa": exigir(current_scene.get_node("Garrafa").position.y > cafe_y+.04,"Café não servido")
        _: exigir(current_scene.get_node("Estacao").Aberta,"Estação não abriu")

func fechar():
    if local=="Quarto":
        usar()
    elif local!="Casa":
        current_scene.get_node("Estacao").Fechar()
        Input.mouse_mode = Input.MOUSE_MODE_VISIBLE

func trilho(t):
    var fase = min(t,60.-t)
    var x = smoothstep(2.,14.,fase)
    var y = smoothstep(15.,26.,fase)
    var tr = pontos[0].interpolate_with(pontos[1],x).interpolate_with(pontos[2],y)
    # Desviar da divisória da copa e entrar no salão pelo arco da galeria.
    if local=="Casa" and x<1.:
        var curva = Vector3(-.36,1.6,-.56)
        tr.origin = pontos[0].origin.lerp(curva,smoothstep(0.,.5,x)).lerp(pontos[1].origin,smoothstep(.5,1.,x))
    elif local=="Telecentro" and y>0.:
        var curva = Vector3(-2.85,1.6,2.12)
        tr.origin = pontos[1].origin.lerp(curva,smoothstep(0.,.6,y)).lerp(pontos[2].origin,smoothstep(.6,1.,y))
    tr.basis = tr.basis.rotated(Vector3.UP,.44*sin(PI*x))
    camera.global_transform=tr

func percurso(duracao, volta):
    print("VOLTA ",volta," ",Time.get_datetime_string_from_system(true))
    var linhas = []
    var etapa = 0
    var anterior = Time.get_ticks_usec()
    var inicio = anterior
    var t = 0.
    while t < duracao:
        var fase = 60.*t/duracao
        trilho(fase)
        if volta!=0:
            if etapa==0 and fase>=27:
                usar()
                etapa=1
            elif etapa==1 and fase>=27.65:
                verificar()
                etapa=2
            elif etapa==2 and fase>=32:
                fechar()
                etapa=3
        await RenderingServer.frame_post_draw
        var agora = Time.get_ticks_usec()
        if volta>0:
            linhas.append([agora-inicio,agora-anterior,RenderingServer.get_rendering_info(RenderingServer.RENDERING_INFO_TOTAL_DRAW_CALLS_IN_FRAME),RenderingServer.get_rendering_info(RenderingServer.RENDERING_INFO_VIDEO_MEM_USED)])
        anterior=agora
        t=(agora-inicio)/1000000.
    if volta>0:
        var arquivo = FileAccess.open(pasta+"/volta%d.csv"%volta,FileAccess.WRITE)
        arquivo.store_line("tempo_us,quadro_us,draw_calls,video_bytes")
        for l in linhas:
            arquivo.store_line("%d,%d,%d,%d"%l)
        arquivo.close()
        print("FPS ",linhas.size()/t)

func fotos():
    var instancias = {}
    for n in current_scene.find_children("*","Node",true,false):
        var recurso = n.scene_file_path
        if recurso.ends_with(".glb"):
            instancias[recurso] = instancias.get(recurso,0)+1
    var inventario = FileAccess.open(pasta+"/instancias.json",FileAccess.WRITE)
    inventario.store_string(JSON.stringify(instancias,"  "))
    inventario.close()
    var poses = FileAccess.open(pasta+"/cameras.csv",FileAccess.WRITE)
    poses.store_line("nome,x,y,z,rx_graus,ry_graus,rz_graus,fov_vertical")
    var nomes = ["entrada","posto","detalhe"]
    var minutos = [480,1200,390,720,1050] if local=="Quarto" else [480,1200]
    for m in minutos:
        # Varia somente a luz, assim como em luz.gd. Não avança prazos nem altera o HUD.
        current_scene.get_node("LuzDoDia").Aplicar(m)
        for i in 3:
            camera.global_transform=pontos[i]
            for j in 5:
                await physics_frame
            var p = camera.global_position
            var r = camera.global_rotation_degrees
            var nome = "%04d-%s"%[m,nomes[i]]
            poses.store_line("%s,%f,%f,%f,%f,%f,%f,%f"%[nome,p.x,p.y,p.z,r.x,r.y,r.z,camera.fov])
            await foto(nome+"-jogo")
            var camadas = []
            for c in root.find_children("*","CanvasLayer",true,false):
                if c.visible and c.get_viewport()==root:
                    camadas.append(c)
                    c.hide()
            await foto(nome+"-limpa")
            for c in camadas:
                c.show()
    poses.close()
    current_scene.get_node("LuzDoDia").Aplicar(480)
    for i in 5:
        await physics_frame
    usar()
    await create_timer(.64).timeout
    verificar()
    await foto("acao")
    fechar()
    if local=="Quarto":
        await create_timer(.8).timeout
        camera.global_transform=pontos[1]
        current_scene.get_node("Estacao").Abrir()
        await create_timer(1.).timeout
        await foto("desktop")
        current_scene.get_node("Estacao").Fechar()
        await create_timer(.6).timeout
        var inicio = Time.get_ticks_usec()
        exigir(partida.IrPara(2),"Viagem recusada")
        await scene_changed
        await RenderingServer.frame_post_draw
        print("VIAGEM_PRIMEIRO_QUADRO_MS ",(Time.get_ticks_usec()-inicio)/1000.)
        while partida.Carregando:
            await process_frame
        exigir(current_scene.scene_file_path.ends_with("Grafica.tscn"),"Destino incorreto")
        print("VIAGEM_CONTROLE_MS ",(Time.get_ticks_usec()-inicio)/1000.)
        await foto("chegada-grafica")

func foto(nome):
    for j in 6:
        await RenderingServer.frame_post_draw
    var imagem = root.get_texture().get_image()
    exigir(imagem.get_size()==Vector2i(1920,1080) and imagem.save_png(pasta+"/"+nome+".png")==OK,"Erro ao salvar "+nome)
    print("FOTO ",nome)

func gravar_quadro(indice):
    var imagem = root.get_texture().get_image()
    imagem.resize(768,432,Image.INTERPOLATE_BILINEAR)
    exigir(imagem.save_jpg(pasta+"/quadros/%04d.jpg"%indice,.91)==OK,"Erro ao gravar")

func filme():
    # Amostra a mesma curva a cada 1/3 s de percurso. Reprodução a 12 fps (4x).
    DirAccess.make_dir_recursive_absolute(pasta+"/quadros")
    for i in 181:
        trilho(i/3.)
        if i==81:
            usar()
        if i==89:
            verificar()
        if i==96:
            fechar()
        await RenderingServer.frame_post_draw
        gravar_quadro(i)
    if local=="Quarto":
        var inicio = Time.get_ticks_msec()
        exigir(partida.IrPara(2),"Viagem recusada")
        var i = 181
        while partida.Carregando or i<220:
            await RenderingServer.frame_post_draw
            gravar_quadro(i)
            i+=1
        exigir(current_scene.scene_file_path.ends_with("Grafica.tscn"),"Destino incorreto")
        print("TROCA_GRAVADA_MS ",Time.get_ticks_msec()-inicio)
