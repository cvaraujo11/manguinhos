#!/usr/bin/env bash
set -euo pipefail
raiz_projeto="$(cd -- "$(dirname -- "${BASH_SOURCE[0]}")/../.." && pwd)"
validacao_desktop="$(mktemp -d /tmp/manguinhos-desktop.XXXXXX)"
godot_desktop="${GODOT_CMD:-godot-mono}"
export MOURISCO_TEST_OUTPUT="$validacao_desktop"
export LIBGL_ALWAYS_SOFTWARE=1
export XDG_DATA_HOME="$validacao_desktop/perfil"
rsync -a --exclude=.godot --exclude=bin --exclude=obj "$raiz_projeto/game" "$raiz_projeto/src" "$validacao_desktop/"
# Copia o cache de recursos, sem compartilhar arquivos graváveis com o jogo aberto.
if [[ -d "$raiz_projeto/game/.godot/imported" ]]; then
    mkdir -p "$validacao_desktop/game/.godot"
    cp -a --reflink=auto "$raiz_projeto/game/.godot/imported" "$validacao_desktop/game/.godot/"
fi
cp "$raiz_projeto/tests/Manguinhos.Desktop.Testes/"*.cs "$validacao_desktop/game/scripts/"
cat > "$validacao_desktop/game/cenas/TesteDesktop.tscn" <<'SCENE'
[gd_scene load_steps=2 format=3]
[ext_resource type="Script" path="res://scripts/TesteDesktop.cs" id="1"]
[node name="TesteDesktop" type="Node"]
script = ExtResource("1")
SCENE
cat > "$validacao_desktop/game/cenas/TesteComputadores.tscn" <<'SCENE'
[gd_scene load_steps=2 format=3]
[ext_resource type="Script" path="res://scripts/TesteComputadores.cs" id="1"]
[node name="TesteComputadores" type="Node"]
script = ExtResource("1")
SCENE
cat > "$validacao_desktop/game/cenas/TesteTelecentro.tscn" <<'SCENE'
[gd_scene load_steps=2 format=3]
[ext_resource type="Script" path="res://scripts/TesteTelecentro.cs" id="1"]
[node name="TesteTelecentro" type="Node"]
script = ExtResource("1")
SCENE
dotnet build "$validacao_desktop/game/Manguinhos.csproj" > "$validacao_desktop/build.log" 2>&1 || { cat "$validacao_desktop/build.log"; exit 1; }
"$godot_desktop" --headless --path "$validacao_desktop/game" --editor --import --quit > "$validacao_desktop/import.log" 2>&1
executar_desktop() {
    local nome_teste="$1"
    shift
    local modo_render=()
    if [[ "$cena_desktop" == TesteComputadores || "$cena_desktop" == TesteTelecentro ]]; then modo_render=(--headless); fi
    local resolucao_xvfb="1280x720x24"
    if [[ "$nome_teste" == "celular" || "$nome_teste" == "mentoria" ]]; then resolucao_xvfb="1920x1080x24"; fi
    timeout 120s xvfb-run -a -s "-screen 0 $resolucao_xvfb" "$godot_desktop" "${modo_render[@]}" --path "$validacao_desktop/game" --rendering-method gl_compatibility --audio-driver Dummy "res://cenas/$cena_desktop.tscn" -- "$@" > "$validacao_desktop/$nome_teste.log" 2>&1 || { cat "$validacao_desktop/$nome_teste.log"; exit 1; }
    if grep -E -n '^ERROR:|^SCRIPT ERROR:' "$validacao_desktop/$nome_teste.log"; then exit 1; fi
    grep -E '^PASS:|^DESKTOP OK:' "$validacao_desktop/$nome_teste.log"
}
cena_desktop=TesteDesktop
executar_desktop desktop
executar_desktop restauracao restaurar
export XDG_DATA_HOME="$validacao_desktop/perfil-invalido"
mkdir -p "$XDG_DATA_HOME/godot/app_userdata/Manguinhos"
cat > "$XDG_DATA_HOME/godot/app_userdata/Manguinhos/mourisco-desktop.cfg" <<'CONFIG'
[aparencia]
escuro="sim"
fundo="inexistente"
acento="inexistente"
texto="enorme"
[janela-quarto-Terminal]
posicao=Vector2(-999, -999)
tamanho=Vector2(-3, -4)
modo=99
CONFIG
cat > "$XDG_DATA_HOME/godot/app_userdata/Manguinhos/opcoes.cfg" <<'OPCOES'
[audio]
master="alto"
musica=-50
[controles]
sensibilidade=9999
[video]
ssao="sim"
tela_cheia="nao"
OPCOES
executar_desktop invalidas invalidas
export XDG_DATA_HOME="$validacao_desktop/perfil-design"
executar_desktop design design
export XDG_DATA_HOME="$validacao_desktop/perfil-arquivos"
executar_desktop arquivos arquivos
export XDG_DATA_HOME="$validacao_desktop/perfil-integracao"
executar_desktop integracao integracao
export XDG_DATA_HOME="$validacao_desktop/perfil-celular"
executar_desktop celular celular
export XDG_DATA_HOME="$validacao_desktop/perfil-mentoria"
executar_desktop mentoria mentoria
export XDG_DATA_HOME="$validacao_desktop/perfil-computadores"
cena_desktop=TesteComputadores
executar_desktop computadores
executar_desktop computadores-restauracao restaurar
export XDG_DATA_HOME="$validacao_desktop/perfil-equipamentos"
executar_desktop equipamentos equipamentos
export XDG_DATA_HOME="$validacao_desktop/perfil-telecentro"
cena_desktop=TesteTelecentro
executar_desktop telecentro
executar_desktop telecentro-restauracao restaurar
printf 'Logs e capturas: %s\n' "$validacao_desktop"
