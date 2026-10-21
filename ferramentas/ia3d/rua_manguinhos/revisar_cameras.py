"""Câmeras e contagem E em script temporário fora do repositório."""
from pathlib import Path
import importlib.util
import tempfile

spec = importlib.util.spec_from_file_location('execucoes',Path(__file__).with_name('revisar_execucoes.py'))
e = importlib.util.module_from_spec(spec)
spec.loader.exec_module(e)

SCRIPT = '''extends SceneTree
var pasta = "@PASTA@"
var contagem = []

func _initialize():
    call_deferred("abrir")

func contar(no):
    if no is CanvasLayer:
        no.visible = false
    if no is CharacterBody3D:
        no.set_physics_process(false)
    var malha = null
    var instancias = 1
    if no is MeshInstance3D and no.is_visible_in_tree():
        malha = no.mesh
    if no is MultiMeshInstance3D and no.is_visible_in_tree():
        malha = no.multimesh.mesh
        instancias = no.multimesh.instance_count
    if malha != null:
        var tri = malha.get_faces().size() / 3
        contagem.append({"no": str(no.get_path()), "recurso": malha.resource_path,
            "tri_por_malha": tri, "instancias": instancias, "tri_instanciados": tri*instancias})
    for filho in no.get_children():
        contar(filho)

func abrir():
    change_scene_to_file("res://cenas/poc/RuaManguinhos.tscn")
    await scene_changed
    await process_frame
    root.size = Vector2i(1920, 1080)
    root.content_scale_size = Vector2i(1920, 1080)
    root.content_scale_mode = Window.CONTENT_SCALE_MODE_VIEWPORT
    root.content_scale_aspect = Window.CONTENT_SCALE_ASPECT_IGNORE
    contar(root)
    var total = 0
    for item in contagem:
        total += item.tri_instanciados
    var arquivo = FileAccess.open(pasta + "/cena_runtime.json", FileAccess.WRITE)
    arquivo.store_string(JSON.stringify({"triangulos_base_visiveis_na_arvore": total,
        "metodo": "Faces base importadas; instâncias multiplicadas; inclui procedural; sem frustum/LOD/sombras", "nos": contagem}, "  "))
    arquivo.close()
    var camera = Camera3D.new()
    current_scene.add_child(camera)
    camera.far = 1600
    camera.near = 0.06
    camera.make_current()
    Input.mouse_mode = Input.MOUSE_MODE_VISIBLE
    var cameras = [
        ["muro_1m", Vector3(16,1.4,3.85), Vector3(16,1.15,4.9), 65],
        ["portao_1m", Vector3(14.9,1.4,3.85), Vector3(14.9,1.3,4.9), 65],
        ["arvore_3m", Vector3(44.9,1.75,-3.8), Vector3(44.9,3.05,-7.1), 70],
        ["vaso_1m", Vector3(26.2,.85,-6.0), Vector3(26.8,.72,-7.4), 50],
        ["cadeiras_2m", Vector3(28.4,1.3,-4.9), Vector3(28.4,.65,-6.95), 65],
        ["engradados_2m", Vector3(31.6,1.25,-5.7), Vector3(32.4,.65,-7.2), 50],
        ["calcada_proxima", Vector3(20,1.75,3.7), Vector3(22,.15,3.8), 65],
        ["cabos_fixacao", Vector3(37,8.6,-2.7), Vector3(37,9,-6.475), 50],
        ["cabos_sem_sombras", Vector3(37,8.6,-2.7), Vector3(37,9,-6.475), 50],
        ["arvore_contato", Vector3(44,1.7,-6.4), Vector3(44.9,.25,-7.1), 65],
        ["fachadas_norte", Vector3(9,2.8,-1), Vector3(9,2.5,7), 70],
        ["transicao_80m", Vector3(77,1.75,-3.9), Vector3(91,1.5,0), 70],
    ]
    for c in cameras:
        current_scene.get_node("Sol").shadow_enabled = c[0] != "cabos_sem_sombras"
        camera.position = c[1]
        camera.look_at(c[2])
        camera.fov = c[3]
        for i in range(36):
            await process_frame
        await RenderingServer.frame_post_draw
        var erro = root.get_texture().get_image().save_png(pasta + "/" + c[0] + ".png")
        print("E_CAPTURA ", c[0], " ", erro)
    print("E_TRIANGULOS_CENA ", total)
    quit()
'''


def main():
    pasta = e.SAIDA/'extras'
    pasta.mkdir(exist_ok=True)
    with tempfile.TemporaryDirectory(prefix='revisao_E_cameras_') as d:
        script = Path(d)/'cameras.gd'
        script.write_text(SCRIPT.replace('@PASTA@', str(pasta)))
        e.executar('cameras_extras', ['--diagnostico-render'], script, limite=90)


if __name__ == '__main__':
    main()
