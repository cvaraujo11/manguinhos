#!/usr/bin/env bash
set -eu
export MANGUINHOS_JORNADA
MANGUINHOS_JORNADA=$(mktemp -d)
trap 'rm -rf -- "$MANGUINHOS_JORNADA"' EXIT
for caminho in presente ausente fechar viagem; do
    export XDG_DATA_HOME="$MANGUINHOS_JORNADA/$caminho"
    # O tutorial precisa da captura do mouse. O backend headless não captura o ponteiro.
    if [ "$caminho" = presente ]; then
        timeout 150 xvfb-run -a godot --resolution 480x270 --rendering-method gl_compatibility --audio-driver Dummy \
            --path game --script "$PWD/tests/godot/jornada.gd" -- "$caminho"
    else
        timeout 90 godot --headless --path game --script "$PWD/tests/godot/jornada.gd" -- "$caminho"
    fi
    if [ "$caminho" = viagem ]; then
        python3 -c 'import json,sys; assert json.load(open(sys.argv[1]))["mundo"]["local"] == "Grafica"' "$XDG_DATA_HOME/godot/app_userdata/Manguinhos/save.json"
        echo "OK fechamento durante viagem preservou o destino"
    elif [ "$caminho" = fechar ]; then
        python3 -c 'import json,sys; assert json.load(open(sys.argv[1]))["rotina"]["minuto"] == 490' "$XDG_DATA_HOME/godot/app_userdata/Manguinhos/save.json"
        echo "OK fechamento pela janela gravou a partida"
    else
        timeout 45 godot --headless --path game --script "$PWD/tests/godot/jornada.gd" -- "$caminho" rever
    fi
done
