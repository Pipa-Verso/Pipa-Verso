#!/usr/bin/env bash
# Atualiza apenas o Caddyfile em produção e reinicia o Caddy para reler o bind mount; Nakama não reinicia.
#   bash deploy/atualizar_caddy.sh [IPv4]
set -euo pipefail
. "$(dirname "$0")/comum.sh"

ARQUIVO="$SERVIDOR/infra/caddy/Caddyfile"
NOVO="/opt/pipaverse/caddy/Caddyfile.codex-novo"
ANTERIOR="/opt/pipaverse/caddy/Caddyfile.codex-anterior"
[ -s "$ARQUIVO" ] || { echo "Caddyfile local vazio ou ausente"; exit 1; }

"${SSH[@]}" "test -f /opt/pipaverse/caddy/Caddyfile && test ! -e '$NOVO' && test ! -e '$ANTERIOR'"
"${SSH[@]}" "cat > '$NOVO'" < "$ARQUIVO"
"${SSH[@]}" "chmod 644 '$NOVO' && cd /opt/pipaverse && cp -p caddy/Caddyfile '$ANTERIOR' && cat '$NOVO' > caddy/Caddyfile && rm '$NOVO' && \
  if docker compose restart caddy && docker compose exec -T caddy grep -q apelido_disponivel /etc/caddy/Caddyfile && docker compose exec -T caddy caddy validate --config /etc/caddy/Caddyfile --adapter caddyfile; then \
    rm '$ANTERIOR'; echo 'Caddyfile validado após reiniciar o contêiner'; \
  else \
    cat '$ANTERIOR' > caddy/Caddyfile; docker compose restart caddy || true; rm '$ANTERIOR'; exit 1; \
  fi"
