"""Ablação pareada em câmera fixa: uma GPU/processo, três rodadas alternadas."""
from pathlib import Path
import importlib.util
import tempfile

spec = importlib.util.spec_from_file_location('execucoes', Path(__file__).with_name('revisar_execucoes.py'))
e = importlib.util.module_from_spec(spec)
spec.loader.exec_module(e)
SCRIPT = '''extends SceneTree
var pasta = "@PASTA@"
var resultados = []

func _initialize():
    call_deferred("abrir")

func preparar(no):
    if no is CanvasLayer:
        no.visible = false
    if no is CharacterBody3D:
        no.set_physics_process(false)
    for filho in no.get_children():
        preparar(filho)

func abrir():
    change_scene_to_file("res://cenas/poc/RuaManguinhos.tscn")
    await scene_changed
    await process_frame
    preparar(root)
    root.size = Vector2i(1920,1080)
    root.content_scale_size = Vector2i(1920,1080)
    root.content_scale_mode = Window.CONTENT_SCALE_MODE_VIEWPORT
    root.content_scale_aspect = Window.CONTENT_SCALE_ASPECT_IGNORE
    DisplayServer.window_set_vsync_mode(DisplayServer.VSYNC_DISABLED)
    Engine.max_fps = 0
    var cena = current_scene
    var ambiente = cena.get_node("AtmosferaFimDeTarde").environment
    var sol = cena.get_node("Sol")
    var camera = Camera3D.new()
    cena.add_child(camera)
    camera.position = Vector3(16,1.75,3.9)
    camera.fov = 70
    camera.far = 1600
    var planta = JSON.parse_string(FileAccess.get_file_as_string("res://cenas/poc/RuaManguinhos.planta.json"))
    for c in planta.cameras:
        if c.nome == "olhos":
            camera.look_at(Vector3(c.alvo[0],c.alvo[1],c.alvo[2]))
    camera.make_current()
    var nomes_fundo = ["Colina", "Castelo", "VegetacaoDistante", "SoloDeFundo", "TelhadosAtrasDaQuadra", "MatoRasteiroDeFundo"]
    for f in planta.fundo:
        nomes_fundo.append(f.id)
        nomes_fundo.append(f.id+"_casario")
    var fundo = []
    var vegetacao = []
    for no in cena.get_children():
        if no is Node3D and str(no.name) in nomes_fundo:
            fundo.append(no)
        if no is MultiMeshInstance3D:
            var caminho = no.multimesh.mesh.resource_path
            if "rua_arvore_calcada" in caminho or "rua_touceira" in caminho or "rua_vaso_espada" in caminho:
                vegetacao.append(no)
    for rodada in range(3):
        var casos = ["base", "sombras", "ssao", "msaa", "nevoa", "fundo", "vegetacao"]
        if rodada == 1:
            casos.reverse()
        for caso in casos:
            sol.shadow_enabled = caso != "sombras"
            ambiente.ssao_enabled = caso != "ssao"
            ambiente.fog_enabled = caso != "nevoa"
            root.msaa_3d = Viewport.MSAA_DISABLED if caso == "msaa" else Viewport.MSAA_4X
            for no in fundo:
                no.visible = caso != "fundo"
            for no in vegetacao:
                no.visible = caso != "vegetacao"
            var inicio = Time.get_ticks_usec()
            while Time.get_ticks_usec()-inicio < 2000000:
                await process_frame
            var tempos = []
            var draws = []
            var primitivas = []
            inicio = Time.get_ticks_usec()
            var anterior = inicio
            while Time.get_ticks_usec()-inicio < 5000000:
                await process_frame
                var agora = Time.get_ticks_usec()
                tempos.append((agora-anterior)/1000.0)
                anterior = agora
                draws.append(Performance.get_monitor(Performance.RENDER_TOTAL_DRAW_CALLS_IN_FRAME))
                primitivas.append(Performance.get_monitor(Performance.RENDER_TOTAL_PRIMITIVES_IN_FRAME))
            var media = soma(tempos)/tempos.size()
            resultados.append({"rodada": rodada+1, "caso": caso, "quadros": tempos.size(),
                "quadro_ms_medio": media, "fps": 1000.0/media,
                "draw_calls_media": soma(draws)/draws.size(), "primitivas_media": soma(primitivas)/primitivas.size()})
            print("E_PERFIL ", rodada+1, " ", caso, " ", media)
    var arquivo = FileAccess.open(pasta+"/perfil_estatico.json",FileAccess.WRITE)
    arquivo.store_string(JSON.stringify({"gpu":RenderingServer.get_video_adapter_name(),
        "renderizador":RenderingServer.get_current_rendering_method(),"camera":"olhos", "resolucao":[1920,1080],
        "metodo":"3 rodadas, ordem invertida na segunda; 2 s estabilização + 5 s amostragem por caso; mesmo processo/GPU; alta nativa",
        "nos_fundo": fundo.size(), "grupos_vegetacao":vegetacao.size(), "resultados":resultados},"  "))
    arquivo.close()
    quit()

func soma(valores):
    var total = 0.0
    for v in valores:
        total += v
    return total
'''


def main():
    with tempfile.TemporaryDirectory(prefix='revisao_E_perfil_') as d:
        script = Path(d)/'perfil.gd'
        script.write_text(SCRIPT.replace('@PASTA@', str(e.SAIDA)))
        e.executar('perfil_estatico', ['--qualidade=alta', '--diagnostico-render'], script, limite=220)


if __name__ == '__main__':
    main()
