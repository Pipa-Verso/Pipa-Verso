#!/usr/bin/env bash
# PRIMEIRA INSTALAÇÃO (e reinstalação segura): manda tudo para o servidor e roda o instalar.sh.
#   bash deploy/enviar.sh <IPv4> [dominio|auto] [email-dos-avisos]
# Não apaga dados nem troca segredos de uma instalação anterior.
set -euo pipefail
. "$(dirname "$0")/comum.sh"
DOMINIO="${2:-auto}"
EMAIL="${3:-}"
[ -n "$EMAIL" ] || { echo "uso: $0 <IPv4> <dominio|auto> <email-para-avisos-do-certificado>"; exit 1; }
echo "==> montando o módulo e rodando o teste local"
(cd "$SERVIDOR/modulo" && npm run build --silent)
echo "==> enviando para $IP:/opt/pipaverse"
"${SSH[@]}" "mkdir -p /opt/pipaverse/nakama/modules"
tar -C "$SERVIDOR/infra" -czf - . | "${SSH[@]}" "tar --no-same-owner -xzf - -C /opt/pipaverse"
tar -C "$SERVIDOR/modulo/build" -czf - . | "${SSH[@]}" "tar --no-same-owner -xzf - -C /opt/pipaverse/nakama/modules"
"${SSH[@]}" "chmod +x /opt/pipaverse/instalar.sh /opt/pipaverse/backup/backup_banco.sh && bash /opt/pipaverse/instalar.sh '$DOMINIO' '$EMAIL'"
bash "$AQUI/segredos.sh" "$IP"
