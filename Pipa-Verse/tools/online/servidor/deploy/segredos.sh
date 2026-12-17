#!/usr/bin/env bash
# Traz os segredos gerados no servidor para tools/online/segredos/servidor_env.txt (só no PC do Eduardo).
# O site da loja e o servidor da cidade precisam deles. Nunca colar no chat.
set -euo pipefail
. "$(dirname "$0")/comum.sh"
umask 077
"${SSH[@]}" "cat /opt/pipaverse/.env" > "$SEGREDOS/servidor_env.txt"
echo "segredos salvos em tools/online/segredos/servidor_env.txt"
