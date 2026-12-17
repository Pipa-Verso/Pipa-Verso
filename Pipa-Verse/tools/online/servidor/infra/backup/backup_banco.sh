#!/usr/bin/env bash
# Cópia do banco do Pipa Verse (contas, carteiras, inventários, progresso). Roda todo dia às 3h (cron).
# Guarda 14 dias em /opt/pipaverse/backups. Na Vultr, o "Automatic Backups" do painel guarda cópias do disco inteiro (opcional, pago à parte).
# O deploy/baixar_backup.sh traz a última cópia para o PC do Eduardo (cópia fora do servidor).
set -euo pipefail
cd /opt/pipaverse
mkdir -p backups
chmod 700 backups
arq="backups/nakama-$(date +%Y-%m-%d_%H%M).sql.gz"
docker compose exec -T banco pg_dump -U nakama -d nakama --no-owner | gzip -9 > "$arq.parcial"
# só vale se o arquivo tem conteúdo de verdade (pg_dump vazio = erro silencioso)
[ "$(gzip -dc "$arq.parcial" | head -c 200 | grep -c "PostgreSQL database dump")" -ge 1 ] || { echo "$(date) backup vazio"; exit 1; }
mv "$arq.parcial" "$arq"
chmod 600 "$arq"
find backups -name 'nakama-*.sql.gz' -mtime +14 -delete
echo "$(date) ok $arq $(du -h "$arq" | cut -f1)"
