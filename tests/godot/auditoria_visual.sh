#!/usr/bin/env bash
# Use uma pasta nova para cada referência. Exige o projeto compilado e importado.
set -eu
destino=$(realpath -m "${1:?Informe a pasta de evidências}")
modo=${2:?Use medir, fotos, filme ou teste}
shift 2
if (($# == 0)); then set -- Quarto Casa Grafica Laboratorio Telecentro; fi
for local in "$@"; do
    pasta="$destino/$local"
    mkdir -p "$pasta"
    log="$pasta/$modo.log"
    (set -C; : > "$log")
    perfil=$(mktemp -d)
    ritmo=()
    if [[ $modo == filme ]]; then ritmo=(--fixed-fps 12); fi
    XDG_DATA_HOME="$perfil" timeout 600 godot "${ritmo[@]}" --disable-vsync --max-fps 0 --resolution 1920x1080 \
        --position 0,0 --borderless --audio-driver Dummy --rendering-method forward_plus \
        --path "${PROJETO:-game}" --script "${ROTEIRO:-$PWD/tests/godot/auditoria_visual.gd}" \
        -- "$destino" "$local" "$modo" >> "$log" 2>&1 &
    processo=$!
    if [[ $modo == medir ]]; then
        echo 'utc,rss_kib,vram_global_bytes' > "$pasta/memoria.csv"
        while kill -0 "$processo" 2>/dev/null; do
            pid=$(awk '/^PERFIL /{print $NF}' "$log")
            if [[ -n $pid && -r /proc/$pid/status ]]; then
                rss=$(awk '/^VmRSS:/{print $2}' "/proc/$pid/status" || true)
                echo "$(date -u +%FT%T),$rss,$(cat /sys/class/drm/card0/device/mem_info_vram_used)" >> "$pasta/memoria.csv"
            fi
            sleep 1
        done
    fi
    wait "$processo" || { tail "$log"; exit 1; }
    grep -Fx "FIM $local" "$log"
    rm -rf -- "$perfil"
done
