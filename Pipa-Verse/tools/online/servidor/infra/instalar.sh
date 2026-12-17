#!/usr/bin/env bash
# Instala o Pipa Verse online num Ubuntu 24.04+ novo (Hostinger KVM 8 em SP; antes Vultr). Roda no servidor, como root:
#   bash /opt/pipaverse/instalar.sh <dominio-ou-"auto"> <email-para-avisos-do-certificado>
# "auto" usa <ip-com-tracos>.sslip.io até o domínio pipaverse.com.br existir.
# Pode rodar de novo quantas vezes quiser: não apaga dados nem troca segredos que já existem.
set -euo pipefail

DOMINIO="${1:-auto}"
EMAIL="${2:-}"
BASE=/opt/pipaverse
[ "$(id -u)" = 0 ] || { echo "rode como root"; exit 1; }
[ -n "$EMAIL" ] || { echo "uso: instalar.sh <dominio|auto> <email>"; exit 1; }
cd "$BASE"
passo() { echo; echo "==> $*"; }

passo "1/8 Fuso de São Paulo e atualizações do sistema"
timedatectl set-timezone America/Sao_Paulo
export DEBIAN_FRONTEND=noninteractive
apt-get update -q
apt-get -y -q -o Dpkg::Options::=--force-confold upgrade
apt-get -y -q install ufw fail2ban unattended-upgrades curl jq gzip
# Docker: a Hostinger já entrega o docker-ce oficial (que conflita com o docker.io do Ubuntu); só instala se faltar
if ! docker compose version > /dev/null 2>&1; then
  apt-get -y -q install docker.io docker-compose-v2
fi

passo "2/8 Atualizações de segurança automáticas"
cat > /etc/apt/apt.conf.d/20auto-upgrades <<'EOF'
APT::Periodic::Update-Package-Lists "1";
APT::Periodic::Unattended-Upgrade "1";
EOF
# reinicia sozinho de madrugada se uma atualização pedir (4h de São Paulo)
cat > /etc/apt/apt.conf.d/52pipaverse-reinicio <<'EOF'
Unattended-Upgrade::Automatic-Reboot "true";
Unattended-Upgrade::Automatic-Reboot-Time "04:30";
EOF

passo "3/8 SSH só com chave (sem senha)"
cat > /etc/ssh/sshd_config.d/10-pipaverse.conf <<'EOF'
PasswordAuthentication no
KbdInteractiveAuthentication no
PermitRootLogin prohibit-password
MaxAuthTries 3
EOF
systemctl reload ssh || systemctl reload sshd
systemctl enable --now fail2ban

passo "4/8 Firewall: só SSH, HTTP/HTTPS e as portas das cidades"
ufw default deny incoming
ufw default allow outgoing
ufw allow 22/tcp
ufw allow 80/tcp
ufw allow 443/tcp
ufw allow 443/udp
ufw allow 7770:7790/udp   # servidores das cidades (FishNet), um por porta
ufw --force enable

passo "5/8 Memória de troca (swap) de 4 GB"
if ! swapon --show | grep -q /swapfile; then
  fallocate -l 4G /swapfile && chmod 600 /swapfile && mkswap /swapfile && swapon /swapfile
  grep -q /swapfile /etc/fstab || echo "/swapfile none swap sw 0 0" >> /etc/fstab
fi

passo "6/8 Segredos (gerados aqui, uma vez só; ficam em $BASE/.env)"
gerar() { head -c 48 /dev/urandom | base64 | tr -dc 'A-Za-z0-9' | head -c 40; }
IP=$(curl -4 -fsS https://ifconfig.me || hostname -I | awk '{print $1}')
[ "$DOMINIO" = auto ] && DOMINIO="$(echo "$IP" | tr . -).sslip.io"
if [ ! -f .env ]; then
  umask 077
  cat > .env <<EOF
SENHA_BANCO=$(gerar)
CHAVE_SERVIDOR=pv-$(gerar | head -c 16)
HTTP_KEY=$(gerar)
SENHA_PAINEL=$(gerar | head -c 24)
CHAVE_PAINEL=$(gerar)
CHAVE_SESSAO=$(gerar)
CHAVE_SESSAO_RENOVAR=$(gerar)
SEGREDO_CIDADE=$(gerar)
SEGREDO_SITE=$(gerar)
DOMINIO_API=$DOMINIO
EMAIL_AVISOS=$EMAIL
EOF
fi
chmod 600 .env
# variáveis do beta (01/12/2026): acrescenta só as que faltam, sem trocar nenhum valor que já existe.
# Vazias = recurso desligado: TURNSTILE_SEGREDO (anti-robô do cadastro), IDADE_MINIMA_BETA (vazio = 18),
# R2_* (link do instalador), SMTP_* (e-mails; sem eles o código só vai para o log do carteiro). Valores sem espaços.
acrescentar() { grep -q "^$1=" .env && return 0; [ -z "$(tail -c1 .env)" ] || echo >> .env; echo "$1=$2" >> .env; }
acrescentar SEGREDO_CARTEIRO "$(gerar)"
for v in TURNSTILE_SEGREDO IDADE_MINIMA_BETA GOOGLE_CLIENT_ID R2_CONTA R2_CHAVE_ID R2_CHAVE_SEGREDO R2_BALDE R2_OBJETO_INSTALADOR \
         SMTP_MODO SMTP_USUARIO SMTP_SENHA SMTP_REMETENTE; do
  acrescentar "$v" ""
done
# domínio e e-mail podem mudar numa nova rodada (ex.: quando o pipaverse.com.br ficar pronto)
sed -i "s|^DOMINIO_API=.*|DOMINIO_API=$DOMINIO|; s|^EMAIL_AVISOS=.*|EMAIL_AVISOS=$EMAIL|" .env
set -a; . ./.env; set +a
# valor dentro de "..." no YAML e na troca do sed: escapa \ e " (YAML), depois \ & | (sed)
esc() { printf '%s' "$1" | sed -e 's/\\/\\\\/g' -e 's/"/\\"/g' | sed -e 's/[\\&|]/\\&/g'; }
umask 077
sed -e "s|__CHAVE_SESSAO__|$CHAVE_SESSAO|" -e "s|__CHAVE_SESSAO_RENOVAR__|$CHAVE_SESSAO_RENOVAR|" \
    -e "s|__CHAVE_SERVIDOR__|$CHAVE_SERVIDOR|" -e "s|__SENHA_PAINEL__|$SENHA_PAINEL|" -e "s|__CHAVE_PAINEL__|$CHAVE_PAINEL|" \
    -e "s|__HTTP_KEY__|$HTTP_KEY|" -e "s|__SEGREDO_CIDADE__|$SEGREDO_CIDADE|" -e "s|__SEGREDO_SITE__|$SEGREDO_SITE|" \
    -e "s|__SEGREDO_CARTEIRO__|$(esc "$SEGREDO_CARTEIRO")|" -e "s|__TURNSTILE_SEGREDO__|$(esc "$TURNSTILE_SEGREDO")|" \
    -e "s|__IDADE_MINIMA_BETA__|$(esc "$IDADE_MINIMA_BETA")|" -e "s|__GOOGLE_CLIENT_ID__|$(esc "$GOOGLE_CLIENT_ID")|" -e "s|__R2_CONTA__|$(esc "$R2_CONTA")|" \
    -e "s|__R2_CHAVE_ID__|$(esc "$R2_CHAVE_ID")|" -e "s|__R2_CHAVE_SEGREDO__|$(esc "$R2_CHAVE_SEGREDO")|" \
    -e "s|__R2_BALDE__|$(esc "$R2_BALDE")|" -e "s|__R2_OBJETO_INSTALADOR__|$(esc "$R2_OBJETO_INSTALADOR")|" \
    nakama/config.modelo.yml > nakama/config.yml
umask 022
# o Nakama roda dentro do container com outro usuário: precisa conseguir ler o config
chmod 644 nakama/config.yml
# (ignora comentários: o cabeçalho do modelo cita "__NOME__" como exemplo)
grep -v '^[[:space:]]*#' nakama/config.yml | grep -q "__[A-Z_]*__" && { echo "faltou trocar algum segredo no config.yml"; exit 1; }

passo "7/8 Ligando banco, carteiro, Nakama e HTTPS"
systemctl enable --now docker
docker compose pull -q banco nakama caddy
docker compose build -q carteiro
docker compose up -d banco carteiro
# Nakama e Caddy recriados para lerem o config.yml, o módulo e o Caddyfile novos (poucos segundos fora do ar)
docker compose up -d --force-recreate nakama caddy

passo "8/8 Backup diário do banco (3h) e conferência"
install -m 755 backup/backup_banco.sh /usr/local/bin/pipaverse-backup
cat > /etc/cron.d/pipaverse-backup <<'EOF'
0 3 * * * root /usr/local/bin/pipaverse-backup >> /var/log/pipaverse-backup.log 2>&1
EOF
for i in $(seq 1 60); do
  docker compose exec -T nakama /nakama/nakama healthcheck > /dev/null 2>&1 && break
  sleep 2
done
docker compose ps
echo
if curl -fsS "https://$DOMINIO/healthcheck" > /dev/null 2>&1; then
  echo "PRONTO: https://$DOMINIO responde (certificado HTTPS ok)."
else
  echo "Nakama ligado, mas https://$DOMINIO ainda não responde (o certificado pode levar 1 minuto; rode deploy/conferir.sh)."
fi
