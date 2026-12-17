#!/usr/bin/env bash
# Roda o mesmo teste de ponta a ponta (testes/integracao.js) contra o servidor de verdade, por HTTPS (pelo Caddy).
# Cria contas de teste (e-mails @teste.pv) e códigos do beta no lote "teste-integracao". Use no servidor de testes, não no de lançamento.
# O código de 6 números do e-mail vem do log do carteiro pelo SSH (endereços @teste.pv nunca são enviados, só registrados).
# Atenção: o teste fecha o beta por ~1 s (e abre de novo) para conferir o "beta_fechado".
set -euo pipefail
. "$(dirname "$0")/comum.sh"
ENV="$("${SSH[@]}" "cat /opt/pipaverse/.env")"
valor() { echo "$ENV" | grep "^$1=" | cut -d= -f2-; }
PV_SSH_CHAVE="$CHAVE" PV_SSH_HOST="root@$IP" \
  node "$SERVIDOR/modulo/testes/integracao.js" "https://$(valor DOMINIO_API)" "$(valor CHAVE_SERVIDOR)" "$(valor HTTP_KEY)" "$(valor SEGREDO_CIDADE)" "$(valor SEGREDO_SITE)"
