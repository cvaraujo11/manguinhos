#!/usr/bin/env bash
set -eu
export XDG_DATA_HOME
XDG_DATA_HOME=$(mktemp -d)
export MANGUINHOS_TESTE_SAVE="$XDG_DATA_HOME"
trap 'rm -rf -- "$XDG_DATA_HOME"' EXIT
for fase in criar voltar recuperar falha; do
    if [ "$fase" = recuperar ]; then
        printf '{' > "$XDG_DATA_HOME/godot/app_userdata/Manguinhos/save2.json"
    fi
    timeout 45 godot --headless --path game --script "$PWD/tests/godot/salvamento.gd" -- "$fase"
done
