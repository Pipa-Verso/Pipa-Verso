#!/usr/bin/env bash
# Troca só as regras do jogo (módulo do Nakama) no servidor, depois de passar no teste local.
#   bash deploy/atualizar_modulo.sh [IPv4]
set -euo pipefail
. "$(dirname "$0")/comum.sh"
echo "==> teste local (Nakama de verdade no PC)"
bash "$SERVIDOR/modulo/testes/rodar_local.sh" | tail -1
echo "==> enviando o módulo"
"${SSH[@]}" "mkdir -p /opt/pipaverse/nakama/modules.novo"
tar -C "$SERVIDOR/modulo/build" -czf - . | "${SSH[@]}" "tar --no-same-owner -xzf - -C /opt/pipaverse/nakama/modules.novo"
"${SSH[@]}" 'set -e; cd /opt/pipaverse/nakama
  rm -rf modules.anterior; mv modules modules.anterior; mv modules.novo modules
  cd /opt/pipaverse; docker compose restart nakama
  for i in $(seq 1 30); do docker compose exec -T nakama /nakama/nakama healthcheck >/dev/null 2>&1 && exit 0; sleep 2; done
  echo "Nakama não voltou: restaurando o módulo anterior"; cd nakama; rm -rf modules; mv modules.anterior modules; cd ..; docker compose restart nakama; exit 1'
echo "==> módulo novo no ar"
