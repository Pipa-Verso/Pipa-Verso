#!/usr/bin/env bash
# Traz o backup mais recente do banco para o PC (cópia fora do servidor): tools/online/backups/
#   bash deploy/baixar_backup.sh [IPv4]
set -euo pipefail
. "$(dirname "$0")/comum.sh"
DEST="$SERVIDOR/../backups"; mkdir -p "$DEST"
ULTIMO=$("${SSH[@]}" "ls -1t /opt/pipaverse/backups/nakama-*.sql.gz 2>/dev/null | head -1")
[ -n "$ULTIMO" ] || { echo "ainda não há backup no servidor (o primeiro sai às 3h, ou rode: pipaverse-backup)"; exit 1; }
"${SSH[@]}" "cat '$ULTIMO'" > "$DEST/$(basename "$ULTIMO")"
echo "baixado: tools/online/backups/$(basename "$ULTIMO") ($(du -h "$DEST/$(basename "$ULTIMO")" | cut -f1))"
