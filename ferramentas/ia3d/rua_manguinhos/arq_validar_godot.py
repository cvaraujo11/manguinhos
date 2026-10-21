"""Importação e captura Forward+ em cena temporária, sem editar a campanha.

~/ia3d-env/bin/python ferramentas/ia3d/rua_manguinhos/arq_validar_godot.py [--capturar]
Gera GDScript temporário e registra só os processos que este programa iniciou.
"""
import argparse
import datetime as dt
import json
import os
from pathlib import Path
import subprocess
import tempfile
import time
import xml.etree.ElementTree as ET

REPO=Path(__file__).resolve().parents[3]
BASE=Path.home()/'rua_poc'
IDS=['rua_pavimento_trecho','rua_pavimento_trecho_b','rua_casa_a','rua_casa_c_comercio','rua_casa_b',
     'rua_muro_modulo','rua_muro_modulo_b','rua_muro_pilar','rua_portao_social','rua_portao_garagem',
     'rua_poste','rua_caixa_dagua','rua_laje_ferros','rua_laje_varal','rua_laje_antena','rua_muro_modulo_c','rua_muro_modulo_d','rua_muro_pilar_b']


def executar(cmd,tarefa,env=None):
    inicio=dt.datetime.now(dt.timezone.utc).isoformat();pico=0.;gpu_usada=None
    log=BASE/'logs'/('B_'+tarefa+'.log');log.parent.mkdir(parents=True,exist_ok=True)
    with log.open('w') as f:
        processo=subprocess.Popen(cmd,cwd=REPO,stdout=f,stderr=subprocess.STDOUT,env=env)
        try:
            limite=time.monotonic()+180
            while processo.poll() is None:
                if time.monotonic()>limite:
                    processo.terminate();processo.wait(timeout=15);raise TimeoutError(tarefa)
                try:
                    xml=ET.fromstring(subprocess.check_output(['nvidia-smi','-q','-x'],text=True))
                    for indice,gpu in enumerate(xml.findall('gpu')):
                        for info in gpu.findall('./processes/process_info'):
                            if info.findtext('pid')==str(processo.pid):
                                valor=info.findtext('used_memory','0 MiB');pico=max(pico,float(valor.split()[0])/1024);gpu_usada=indice
                except (OSError,ValueError,ET.ParseError):pass
                time.sleep(.5)
        finally:
            if processo.poll() is None:processo.terminate();processo.wait(timeout=15)
            saida=log.read_text();erro_script='SCRIPT ERROR' in saida or 'ERROR:' in saida
            registro=dict(agente='B',tarefa=tarefa,gpu=gpu_usada,pid=processo.pid,inicio=inicio,
                fim=dt.datetime.now(dt.timezone.utc).isoformat(),vram_pico_gib=round(pico,3),arquivos=[str(log)],
                status='concluido' if processo.returncode==0 and not erro_script else 'erro',erro=('Godot registrou erro no log' if erro_script else (None if processo.returncode==0 else f'exit {processo.returncode}')))
            with (BASE/'recursos.jsonl').open('a') as f:f.write(json.dumps(registro,ensure_ascii=False)+'\n')
    print(log.read_text())
    assert processo.returncode==0, f'{tarefa} exit {processo.returncode}'
    assert 'SCRIPT ERROR' not in log.read_text() and 'ERROR:' not in log.read_text(), f'{tarefa}: erro no log'
    return log


GDSCRIPT=r'''extends SceneTree
var ids = __IDS__
var capturar = __CAPTURAR__
var raiz: Node3D
var camera: Camera3D

func _initialize():
    call_deferred("executar")

func contar(no: Node, tipo: String) -> int:
    var total := 1 if no.is_class(tipo) else 0
    for filho in no.get_children():
        total += contar(filho, tipo)
    return total

func materiais(no: Node) -> void:
    if no is MeshInstance3D and no.mesh:
        for i in range(no.mesh.get_surface_count()):
            var m = no.mesh.surface_get_material(i)
            assert(m is StandardMaterial3D)
            assert(m.albedo_texture != null and m.normal_enabled and m.normal_texture != null)
            assert(m.roughness_texture != null and m.ao_enabled and m.ao_texture != null)
            assert(is_zero_approx(m.metallic))
            if "_metrico_" in m.resource_name or "_calcada_metrica" in m.resource_name:
                assert(m.vertex_color_use_as_albedo)
    for filho in no.get_children():
        materiais(filho)

func executar():
    root.msaa_3d = Viewport.MSAA_4X
    raiz = Node3D.new()
    root.add_child(raiz)
    for id in ids:
        var pacote = load("res://assets/modelos/ia/rua_manguinhos/" + id + ".glb") as PackedScene
        assert(pacote != null)
        var instancia = pacote.instantiate()
        raiz.add_child(instancia)
        materiais(instancia)
        var formas = contar(instancia, "CollisionShape3D")
        if id not in ["rua_caixa_dagua", "rua_laje_ferros", "rua_laje_varal", "rua_laje_antena"]:
            assert(formas > 0)
        print("GODOT_OK ", id, " malhas=", contar(instancia, "MeshInstance3D"), " colisoes=", formas)
        raiz.remove_child(instancia)
        instancia.free()
    if capturar:
        configurar_luz()
        for id in ["rua_casa_a", "rua_casa_c_comercio", "rua_casa_b", "rua_pavimento_trecho_b"]:
            var instancia = load("res://assets/modelos/ia/rua_manguinhos/" + id + ".glb").instantiate()
            raiz.add_child(instancia)
            camera.fov = 58
            camera.position = Vector3(8.3, 4.8, 12.5)
            camera.look_at(Vector3(0, 2.5, 0))
            if id == "rua_casa_b":
                camera.position = Vector3(7, 3.4, 11)
                camera.look_at(Vector3(0, 1.5, 0))
            if id == "rua_pavimento_trecho_b":
                camera.position = Vector3(8, 8, 11)
                camera.look_at(Vector3.ZERO)
            await salvar(id + "_godot.png")
            if "pavimento" in id:
                camera.position = Vector3(-5, 1.60, 1.35)
                camera.look_at(Vector3(0, 0, 1.35))
                await salvar(id + "_godot_olho_5m.png")
            if "casa" in id:
                camera.fov = 50
                camera.position = Vector3(0, 1.60, 11.5)
                camera.look_at(Vector3(0, 2.60, 3.2))
                await salvar(id + "_godot_olho_8m.png")
            if id == "rua_casa_c_comercio":
                camera.position = Vector3(1, 1.65, 8.3)
                camera.look_at(Vector3(-.3, 2.1, 2.7))
                await salvar(id + "_godot_olho.png")
            raiz.remove_child(instancia)
            instancia.free()
    print("GODOT_TOTAL_OK ", ids.size())
    quit(0)

func configurar_luz():
    var ambiente := WorldEnvironment.new()
    var e := Environment.new()
    e.background_mode = Environment.BG_SKY
    e.sky = Sky.new()
    var ceu := ProceduralSkyMaterial.new()
    ceu.sky_top_color = Color(.25, .49, .76)
    ceu.sky_horizon_color = Color(.72, .79, .82)
    e.sky.sky_material = ceu
    e.ambient_light_source = Environment.AMBIENT_SOURCE_COLOR
    e.ambient_light_color = Color(.59, .70, .88)
    e.ambient_light_energy = .65
    e.tonemap_mode = Environment.TONE_MAPPER_FILMIC
    ambiente.environment = e
    raiz.add_child(ambiente)
    var sol := DirectionalLight3D.new()
    sol.light_color = Color(1, .85, .67)
    sol.light_energy = 1.8
    sol.shadow_enabled = true
    sol.directional_shadow_max_distance = 70
    sol.rotation_degrees = Vector3(-31, -48, 0)
    raiz.add_child(sol)
    var piso := MeshInstance3D.new()
    var plano := PlaneMesh.new()
    plano.size = Vector2(120, 120)
    piso.mesh = plano
    piso.position.y = -.008
    var m := StandardMaterial3D.new()
    m.albedo_color = Color(.32, .30, .26)
    m.roughness = .9
    piso.material_override = m
    raiz.add_child(piso)
    camera = Camera3D.new()
    camera.fov = 58
    camera.near = .05
    raiz.add_child(camera)
    camera.current = true

func salvar(nome: String):
    for i in range(12):
        await process_frame
    await RenderingServer.frame_post_draw
    var imagem = root.get_texture().get_image()
    var caminho = __DESTINO__ + "/" + nome
    assert(imagem.save_png(caminho) == OK)
    print("CAPTURA_FORWARD_PLUS ", caminho)
'''


def main():
    ap=argparse.ArgumentParser(description=__doc__);ap.add_argument('--capturar',action='store_true');args=ap.parse_args()
    executar(['godot','--headless','--path',str(REPO/'game'),'--import'],'importacao_godot')
    with tempfile.TemporaryDirectory(prefix='rua-B-godot-') as pasta:
        script=Path(pasta)/'verificar.gd'
        destino=str(REPO/'ferramentas/ia3d/previas/rua_manguinhos')
        codigo=GDSCRIPT.replace('__IDS__',json.dumps(IDS)).replace('__CAPTURAR__','true' if args.capturar else 'false').replace('__DESTINO__',json.dumps(destino))
        script.write_text(codigo)
        env=dict(os.environ,DISPLAY=':10.0',XAUTHORITY=str(Path.home()/'.Xauthority'))
        cmd=['godot','--path',str(REPO/'game'),'--script',str(script),'--resolution','1440x900','--rendering-method','forward_plus']
        if not args.capturar:cmd.insert(1,'--headless')
        log=executar(cmd,'validacao_godot',env)
        texto=log.read_text()
        assert f'GODOT_TOTAL_OK {len(IDS)}' in texto, 'Confirmação de todos os assets ausente'
        assert 'SCRIPT ERROR' not in texto and 'ERROR:' not in texto, 'Godot registrou erro'
    print('VALIDACAO_GODOT_CONCLUIDA')


if __name__=='__main__':main()
