#!/usr/bin/env bash
# Teste local completo: liga um Nakama de verdade (Windows) com este módulo, o carteiro (sem SMTP) e o Caddy com o
# MESMO Caddyfile da produção (só trocando o endereço do Nakama), roda testes/integracao.js por ele e desliga tudo.
# Precisa da pasta de teste montada em C:\pvteste (Nakama 3.41.0 + PostgreSQL 16 + Caddy portáteis; o caminho não pode ter acento).
set -u
T=/c/pvteste
MOD="$(cd "$(dirname "$0")/.." && pwd)"
INFRA="$(cd "$MOD/../infra" && pwd)"
SEG_SITE=segredo-site-teste-0123456789abcdef00
SEG_CARTEIRO=segredo-carteiro-teste-0123456789abcdef
parar() { taskkill //F //IM nakama.exe > /dev/null 2>&1; taskkill //F //IM caddy.exe > /dev/null 2>&1; [ -n "${PID_CARTEIRO:-}" ] && kill "$PID_CARTEIRO" 2> /dev/null; }
parar
# variáveis do beta no config de teste (acrescenta as que faltarem; o resto do teste.yml fica como está)
for linha in "CHAVE_SERVIDOR=chave-servidor-teste" "URL_INTERNA=http://127.0.0.1:17350" "CARTEIRO_URL=http://127.0.0.1:18025" \
             "SEGREDO_CARTEIRO=$SEG_CARTEIRO" "GOOGLE_CLIENT_ID=cliente-teste.apps.googleusercontent.com"; do
  grep -q "\"${linha%%=*}=" "$T/teste.yml" || sed -i "/\"TESTE_RELOGIO=1\"/a\\    - \"$linha\"" "$T/teste.yml"
done
"$T/bin_pg/pgsql/bin/pg_ctl.exe" -D "$T/dados_pg" status > /dev/null 2>&1 || "$T/bin_pg/pgsql/bin/pg_ctl.exe" -D "$T/dados_pg" -o "-p 54329" -l "$T/pg.log" start > /dev/null
# banco limpo a cada rodada (o teste confere coisas como "nenhuma cidade ligada")
"$T/bin_pg/pgsql/bin/psql.exe" -q -p 54329 -U postgres -c "drop database if exists nakama;" -c "create database nakama;" > /dev/null || exit 1
"$T/bin_nakama/nakama.exe" migrate up --database.address "postgres@127.0.0.1:54329/nakama?sslmode=disable" > "$T/migrate.log" 2>&1 || exit 1
(cd "$MOD" && npm run build --silent) || exit 1
cp -r "$MOD/build/." "$T/nakama_dados/modules/"
# carteiro sem SMTP: os códigos só vão para o log (como na produção antes do e-mail ser configurado)
SEGREDO_CARTEIRO="$SEG_CARTEIRO" PORTA=18025 SMTP_USUARIO= SMTP_SENHA= node "$INFRA/carteiro/carteiro.js" > "$T/carteiro.log" 2>&1 &
PID_CARTEIRO=$!
# Caddy com o Caddyfile da produção: HTTP na porta 17380, Nakama local, sem painel de administração
sed -e 's|nakama:7350|127.0.0.1:17350|g' -e 's|^\temail {\$EMAIL_AVISOS}|\tadmin off|' "$INFRA/caddy/Caddyfile" > "$T/Caddyfile.teste"
(cd "$T" && DOMINIO_API=":17380" HTTP_KEY=http-key-teste bin_caddy/caddy.exe run --config Caddyfile.teste --adapter caddyfile > "$T/caddy.log" 2>&1 &)
"$T/bin_nakama/nakama.exe" --config "$T/teste.yml" --database.address "postgres@127.0.0.1:54329/nakama?sslmode=disable" > "$T/nakama.log" 2>&1 &
for i in $(seq 1 30); do grep -q "Startup done" "$T/nakama.log" 2>/dev/null && break; sleep 1; done
grep -q "Startup done" "$T/nakama.log" || { echo "Nakama não ligou:"; tail -5 "$T/nakama.log"; parar; exit 1; }
for i in $(seq 1 15); do curl -fsS -o /dev/null http://127.0.0.1:17380/healthcheck 2>/dev/null && break; sleep 1; done
curl -fsS -o /dev/null http://127.0.0.1:17380/healthcheck || { echo "Caddy não ligou:"; tail -5 "$T/caddy.log"; parar; exit 1; }
PV_LOG_CARTEIRO="$T/carteiro.log" node "$MOD/testes/${PV_TESTE:-integracao.js}" http://127.0.0.1:17380 chave-servidor-teste http-key-teste segredo-cidade-teste-0123456789abcdef "$SEG_SITE"
r=$?
parar
exit $r
