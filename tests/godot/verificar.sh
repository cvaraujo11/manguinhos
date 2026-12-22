#!/usr/bin/env bash
# Regressão da demo já importada e compilada. Nunca usa o perfil de jogo do desenvolvedor.
set -euo pipefail
cd "$(dirname "$0")/../.."
relatorio=$(mktemp -d)
echo "Logs em $relatorio"
executar() {
    local nome="$1" log="$relatorio/$1.log"
    shift
    if ! "$@" >"$log" 2>&1 || grep -Eq '^ERROR:|^SCRIPT ERROR:|instances were leaked|Resource still in use' "$log" || ! grep -q '^OK ' "$log"; then
        cat "$log"
        exit 1
    fi
    printf '%s · OK = %s\n' "$nome" "$(grep -c '^OK ' "$log")"
}
godot_teste() {
    local perfil="$1" script="$2"
    shift 2
    XDG_DATA_HOME="$relatorio/$perfil" timeout 90 godot --headless --path game --script "$PWD/tests/godot/$script.gd" -- "$@"
}
# Abertura direta da cena inicial, sem roteiro que substitua o encerramento do jogo.
iniciar_e_sair() {
    XDG_DATA_HOME="$relatorio/inicio" timeout 45 godot --headless --path game --quit --verbose || return 1
    echo "OK inicialização e encerramento imediato"
}
executar inicio iniciar_e_sair
executar interacoes godot_teste interacoes interacoes
executar fisica godot_teste fisica fisica
executar iluminacao godot_teste iluminacao iluminacao
executar paisagem godot_teste paisagem paisagem
executar ritmo godot_teste ritmo ritmo
executar tutorial godot_teste tutorial ritmo tutorial
executar acessibilidade godot_teste opcoes acessibilidade
executar preferencias godot_teste opcoes acessibilidade reabrir
executar salvamento bash tests/godot/salvamento.sh
executar jornada bash tests/godot/jornada.sh
