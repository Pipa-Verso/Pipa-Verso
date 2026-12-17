#!/usr/bin/env bash
# Leva para o servidor as credenciais do beta que o Eduardo grava no PC, sem mostrar nenhum valor na tela.
#   bash deploy/credenciais.sh [IPv4]
# Lê tools/online/segredos/beta_credenciais.env (pasta fora do Git), uma por linha, NOME=valor, sem espaços nem aspas:
#   TURNSTILE_SEGREDO=...      (Cloudflare > Turnstile > "Pipa Verso cadastro" > Secret key)
#   SMTP_MODO=relay            (envio pelo redirecionamento SMTP do Workspace, sem senha; recomendado)
#   SMTP_USUARIO / SMTP_SENHA  (só sem relay: conta + senha de app do Google, sem espaços)
#   SMTP_REMETENTE=nao-responda@pipa-verso.com
#   R2_CONTA=... R2_CHAVE_ID=... R2_CHAVE_SEGREDO=... R2_BALDE=... R2_OBJETO_INSTALADOR=...
#   IDADE_MINIMA_BETA=18
# Linhas vazias, comentários (#) e nomes fora da lista são ignorados. Depois reinstala com segurança (enviar.sh).
set -euo pipefail
. "$(dirname "$0")/comum.sh" "${1:-}"
ARQ="$SEGREDOS/beta_credenciais.env"
[ -f "$ARQ" ] || { echo "falta $ARQ (veja o cabeçalho deste script)"; exit 1; }
PERMITIDAS="TURNSTILE_SEGREDO SMTP_MODO SMTP_USUARIO SMTP_SENHA SMTP_REMETENTE R2_CONTA R2_CHAVE_ID R2_CHAVE_SEGREDO R2_BALDE R2_OBJETO_INSTALADOR IDADE_MINIMA_BETA"
LIMPO="$(mktemp)"; trap 'rm -f "$LIMPO"' EXIT
n=0
while IFS= read -r linha || [ -n "$linha" ]; do
  linha="${linha%$'\r'}"
  case "$linha" in ''|\#*) continue ;; esac
  nome="${linha%%=*}"; valor="${linha#*=}"
  case " $PERMITIDAS " in *" $nome "*) ;; *) echo "ignorado (nome desconhecido): $nome"; continue ;; esac
  [ -n "$valor" ] || { echo "vazio, ignorado: $nome"; continue; }
  case "$valor" in *[[:space:]\"\'\|]*) echo "ERRO: $nome tem espaço, aspas ou |; corrija no arquivo"; exit 1 ;; esac
  printf '%s=%s\n' "$nome" "$valor" >> "$LIMPO"; n=$((n+1)); echo "ok: $nome"
done < "$ARQ"
[ "$n" -gt 0 ] || { echo "nenhuma credencial preenchida"; exit 1; }
# troca (ou acrescenta) cada NOME= no /opt/pipaverse/.env do servidor; os valores só passam pelo SSH
"${SSH[@]}" 'set -e; cd /opt/pipaverse; umask 077; cp .env .env.antes-credenciais
while IFS= read -r l; do n="${l%%=*}"; grep -v "^$n=" .env > .env.novo || true; printf "%s\n" "$l" >> .env.novo; mv .env.novo .env; done
chmod 600 .env; echo "servidor: $(grep -c . .env) variáveis no .env"' < "$LIMPO"
echo "==> reinstalando com segurança para aplicar"
DOM="$("${SSH[@]}" "grep ^DOMINIO_API= /opt/pipaverse/.env | cut -d= -f2-")"
case "$DOM" in *sslip.io) DOM=auto ;; esac
bash "$AQUI/enviar.sh" "$IP" "$DOM" administrador@pipa-verso.com | grep -E "==>|PRONTO|Nakama ligado|faltou"
