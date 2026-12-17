#!/usr/bin/env bash
# T3: liga o Nakama LOCAL de teste (mesmo arranjo do testes/rodar_local.sh, banco limpo) e o deixa ligado para o Play do lobby.
# Desligar: bash ligar_local.sh parar. Nada aqui toca na produção.
set -u
T=/c/pvteste
MOD="$(cd "$(dirname "$0")/../../../online/servidor/modulo" && pwd)"
INFRA="$(cd "$MOD/../infra" && pwd)"
SEG_CARTEIRO=segredo-carteiro-teste-0123456789abcdef
parar() { taskkill //F //IM nakama.exe > /dev/null 2>&1; taskkill //F //IM caddy.exe > /dev/null 2>&1; pkill -f carteiro.js 2>/dev/null; }
parar
[ "${1:-}" = "parar" ] && { echo parado; exit 0; }
"$T/bin_pg/pgsql/bin/pg_ctl.exe" -D "$T/dados_pg" status > /dev/null 2>&1 || "$T/bin_pg/pgsql/bin/pg_ctl.exe" -D "$T/dados_pg" -o "-p 54329" -l "$T/pg.log" start > /dev/null
"$T/bin_pg/pgsql/bin/psql.exe" -q -p 54329 -U postgres -c "drop database if exists nakama;" -c "create database nakama;" > /dev/null || exit 1
"$T/bin_nakama/nakama.exe" migrate up --database.address "postgres@127.0.0.1:54329/nakama?sslmode=disable" > "$T/migrate.log" 2>&1 || exit 1
(cd "$MOD" && npm run build --silent) || exit 1
cp -r "$MOD/build/." "$T/nakama_dados/modules/"
(SEGREDO_CARTEIRO="$SEG_CARTEIRO" PORTA=18025 SMTP_USUARIO= SMTP_SENHA= nohup node "$INFRA/carteiro/carteiro.js" > "$T/carteiro.log" 2>&1 &)
sed -e 's|nakama:7350|127.0.0.1:17350|g' -e 's|^\temail {\$EMAIL_AVISOS}|\tadmin off|' "$INFRA/caddy/Caddyfile" > "$T/Caddyfile.teste"
(cd "$T" && DOMINIO_API=":17380" HTTP_KEY=http-key-teste nohup bin_caddy/caddy.exe run --config Caddyfile.teste --adapter caddyfile > "$T/caddy.log" 2>&1 &)
(nohup "$T/bin_nakama/nakama.exe" --config "$T/teste.yml" --database.address "postgres@127.0.0.1:54329/nakama?sslmode=disable" > "$T/nakama.log" 2>&1 &)
for i in $(seq 1 40); do grep -q "Startup done" "$T/nakama.log" 2>/dev/null && break; sleep 1; done
for i in $(seq 1 15); do curl -fsS -o /dev/null http://127.0.0.1:17380/healthcheck 2>/dev/null && break; sleep 1; done
curl -fsS -o /dev/null http://127.0.0.1:17380/healthcheck && echo LIGADO || { echo FALHOU; tail -5 "$T/nakama.log"; exit 1; }
