#!/usr/bin/env bash
# Sobe o Painel Manguinhos (v1) se não estiver rodando e abre no navegador.
# Uso:
#   ./ferramentas/abrir_painel.sh          # sobe (se preciso) e abre a URL
#   ./ferramentas/abrir_painel.sh --parar  # encerra o servidor em segundo plano
set -eu

REPO="$(cd "$(dirname "$0")/.." && pwd)"
PORTA="${PAINEL_PORTA:-8787}"
URL="http://127.0.0.1:${PORTA}"
PID_FILE="$REPO/builds/painel.pid"
LOG_FILE="$REPO/builds/painel.log"

mkdir -p "$REPO/builds"

esta_vivo() {
  python3 -c "import socket,sys; s=socket.create_connection(('127.0.0.1', int(sys.argv[1])), 0.3); s.close()" "$PORTA" 2>/dev/null
}

if [[ "${1:-}" == "--parar" ]]; then
  if [[ -f "$PID_FILE" ]]; then
    pid="$(cat "$PID_FILE")"
    if kill -0 "$pid" 2>/dev/null; then
      kill "$pid"
      echo "Painel encerrado (PID $pid)."
    fi
    rm -f "$PID_FILE"
  else
    echo "Nenhum PID registrado em $PID_FILE."
  fi
  exit 0
fi

if ! esta_vivo; then
  nohup python3 "$REPO/ferramentas/painel_manguinhos.py" --porta "$PORTA" >> "$LOG_FILE" 2>&1 < /dev/null &
  echo $! > "$PID_FILE"
  for _ in $(seq 1 30); do
    if esta_vivo; then
      break
    fi
    sleep 0.1
  done
fi

if esta_vivo; then
  xdg-open "$URL" >/dev/null 2>&1 &
  echo "Painel ativo em $URL"
else
  echo "Falha ao subir o painel. Veja $LOG_FILE" >&2
  exit 1
fi
