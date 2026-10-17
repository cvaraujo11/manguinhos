#!/usr/bin/env bash
# Envia as builds de teste do Manguinhos para o itch.io com o butler.
#
# Uso:
#   BUTLER_API_KEY=... ITCH_PROJETO=usuario/manguinhos ferramentas/publicar_itch.sh [opções]
#
# Opções:
#   --exportar   exporta Linux e Windows com o Godot antes de enviar
#                (usa a variável GODOT, ou o comando "godot" do PATH)
#   --simular    roda o butler com --dry-run: confere tudo e não envia nada
#   --so-linux   envia só a build de Linux
#   --so-windows envia só a build de Windows
#   --publica    build pública: recusa a execução se alguma peça marcada
#                "só para prova" (LICENCAS.md em game/assets) aparecer em game/
#                (.cs, .tscn, .tres), em outro LICENCAS.md ou como arquivo em
#                game/assets (o export leva todos os recursos). Sem a opção, a
#                build de teste pode ter essas peças
#
# A chave do itch.io vem só da variável BUTLER_API_KEY. Ela nunca é gravada,
# impressa nem passada na linha de comando. Instruções completas no README.md,
# seção "Build de teste no itch.io".

set -euo pipefail

raiz="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
builds="$raiz/builds"

exportar=0
simular=0
publica=0
canais=(linux windows)

for arg in "$@"; do
    case "$arg" in
        --exportar) exportar=1 ;;
        --simular) simular=1 ;;
        --publica) publica=1 ;;
        --so-linux) canais=(linux) ;;
        --so-windows) canais=(windows) ;;
        -h|--help) sed -n '2,/^$/p' "$0" | sed 's/^# \{0,1\}//'; exit 0 ;;
        *) echo "Opção desconhecida: $arg (use --help)" >&2; exit 2 ;;
    esac
done

falhar() { echo "Erro: $*" >&2; exit 1; }

# Com --publica, peça "só para prova" não pode entrar na build pública.
# Os nomes vêm das tabelas dos LICENCAS.md (linhas com a marca, 1ª coluna entre crases).
if (( publica )); then
    marca="só para prova"
    nomes=()
    licencas=()
    while IFS= read -r lic; do
        grep -qF "$marca" "$lic" || continue
        licencas+=("$lic")
        while IFS= read -r nome; do
            nomes+=("$nome")
        done < <(awk -F'|' -v m="$marca" 'index($0, m) { n = $2; gsub(/^[ `]+|[ `]+$/, "", n); if (n != "") print n }' "$lic")
    done < <(find "$raiz/game/assets" -name LICENCAS.md | sort)

    if (( ${#licencas[@]} > 0 )); then
        (( ${#nomes[@]} > 0 )) || falhar "LICENCAS.md com a marca \"$marca\" não tem peça na primeira coluna da tabela."
        mapfile -t nomes < <(printf '%s\n' "${nomes[@]}" | sort -u)
        args=()
        for nome in "${nomes[@]}"; do args+=(-e "$nome"); done

        achados=()
        while IFS= read -r linha; do
            achados+=("$linha")
        done < <(cd "$raiz" && grep -rnF --include='*.cs' --include='*.tscn' --include='*.tres' --exclude-dir=.godot "${args[@]}" game || true)
        # O export usa export_filter="all_resources": o arquivo vai para o .pck mesmo sem referência no código.
        for nome in "${nomes[@]}"; do
            while IFS= read -r arq; do
                achados+=("${arq#"$raiz"/} (o export leva todos os recursos)")
            done < <(find "$raiz/game/assets" -name "$nome.*" -not -name '*.md' | sort)
        done
        for lic in "${licencas[@]}"; do
            while IFS= read -r linha; do
                [[ "$linha" == *"$marca"* ]] || achados+=("${lic#"$raiz"/}:$linha")
            done < <(grep -nF "${args[@]}" "$lic" || true)
        done

        if (( ${#achados[@]} > 0 )); then
            lista="$(printf '  %s\n' "${achados[@]}")"
            falhar "build pública recusada: peças \"$marca\" (${nomes[*]}) aparecem em:"$'\n'"$lista"$'\n'"Tire as referências ou rode sem --publica para build de teste."
        fi
        echo "Conferência de peças \"$marca\": nenhuma referência em game/."
    fi
fi

# Conferências antes de qualquer envio.
[[ -n "${BUTLER_API_KEY:-}" ]] || falhar "defina BUTLER_API_KEY com a chave de https://itch.io/user/settings/api-keys."
[[ -n "${ITCH_PROJETO:-}" ]] || falhar "defina ITCH_PROJETO no formato usuario/projeto (ex.: cvaraujo11/manguinhos)."
[[ "$ITCH_PROJETO" =~ ^[A-Za-z0-9_-]+/[A-Za-z0-9_-]+$ ]] || falhar "ITCH_PROJETO deve ser usuario/projeto, sem URL. Recebido: $ITCH_PROJETO"
command -v butler >/dev/null || falhar "butler não encontrado no PATH. Baixe em https://itch.io/docs/butler/installing.html."
export BUTLER_API_KEY

cd "$raiz"
if [[ -n "$(git status --porcelain --untracked-files=no 2>/dev/null)" ]]; then
    echo "Aviso: há mudanças não commitadas; a build pode não corresponder a nenhum commit." >&2
fi
versao="$(git describe --tags --always --dirty 2>/dev/null || echo sem-git)"

if (( exportar )); then
    godot="${GODOT:-godot}"
    command -v "$godot" >/dev/null || falhar "Godot .NET não encontrado. Defina GODOT com o caminho do executável."
    "$godot" --headless --path game --build-solutions --quit
    for canal in "${canais[@]}"; do
        rm -rf "${builds:?}/$canal"
        mkdir -p "$builds/$canal"
        case "$canal" in
            linux) "$godot" --headless --path game --export-release "Linux" ../builds/linux/Manguinhos.x86_64 ;;
            windows) "$godot" --headless --path game --export-release "Windows" ../builds/windows/Manguinhos.exe ;;
        esac
    done
fi

# Uma build vazia ou incompleta não pode virar "envio feito".
for canal in "${canais[@]}"; do
    case "$canal" in
        linux) exe="$builds/linux/Manguinhos.x86_64" ;;
        windows) exe="$builds/windows/Manguinhos.exe" ;;
    esac
    pck="$(dirname "$exe")/Manguinhos.pck"
    [[ -f "$exe" ]] || falhar "falta $exe. Exporte antes ou use --exportar."
    [[ -f "$pck" ]] || falhar "falta $pck. A exportação ficou incompleta."
    ls -d "$builds/$canal"/data_Manguinhos_* >/dev/null 2>&1 || falhar "falta a pasta data_Manguinhos_* em builds/$canal (assemblies do C#)."
done

opcoes=(--userversion "$versao")
(( simular )) && opcoes+=(--dry-run)

for canal in "${canais[@]}"; do
    echo "Enviando builds/$canal para $ITCH_PROJETO:$canal (versão $versao)..."
    butler push "${opcoes[@]}" "$builds/$canal" "$ITCH_PROJETO:$canal"
done

if (( simular )); then
    echo "Simulação concluída; nada foi enviado."
else
    butler status "$ITCH_PROJETO"
    echo "Envio feito. A página continua como estiver no itch.io (rascunho ou restrita); confira em https://itch.io/dashboard."
fi
