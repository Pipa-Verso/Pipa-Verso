#!/usr/bin/env bash
# Como está o servidor: serviços, HTTPS, memória, disco, últimos backups e erros recentes.
#   bash deploy/conferir.sh [IPv4]
set -euo pipefail
. "$(dirname "$0")/comum.sh"
"${SSH[@]}" 'cd /opt/pipaverse; set -a; . ./.env; set +a
  echo "== serviços"; docker compose ps --format "table {{.Service}}\t{{.State}}\t{{.Status}}"
  echo "== HTTPS"; curl -fsS -o /dev/null -w "https://$DOMINIO_API/healthcheck -> %{http_code} em %{time_total}s\n" "https://$DOMINIO_API/healthcheck" || echo "https://$DOMINIO_API não respondeu"
  echo "== memória"; free -h | head -2
  echo "== disco"; df -h / | tail -1
  echo "== backups"; ls -lh backups 2>/dev/null | tail -3 || echo "nenhum ainda"
  echo "== erros do Nakama (última hora)"; docker compose logs --since 1h nakama 2>/dev/null | grep -c "\"level\":\"error\"" || true'
