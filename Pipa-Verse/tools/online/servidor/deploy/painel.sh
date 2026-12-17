#!/usr/bin/env bash
# Abre o painel do Nakama (contas, carteiras, armazenamento) pelo túnel SSH: http://127.0.0.1:7351
# Usuário admin; a senha é SENHA_PAINEL em tools/online/segredos/servidor_env.txt. Ctrl+C fecha o túnel.
set -euo pipefail
. "$(dirname "$0")/comum.sh"
echo "painel em http://127.0.0.1:7351 (Ctrl+C para fechar)"
"${SSH[@]}" -N -L 7351:127.0.0.1:7351
