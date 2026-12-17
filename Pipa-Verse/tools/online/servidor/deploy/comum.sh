# Usado pelos outros scripts de deploy (rodam no PC, no Git Bash). Não rodar sozinho.
# IP do servidor: 1º argumento, ou o que estiver salvo em tools/online/segredos/servidor_ip.txt.
AQUI="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
SERVIDOR="$(cd "$AQUI/.." && pwd)"
SEGREDOS="$(cd "$AQUI/../../segredos" && pwd)"
CHAVE="$HOME/.ssh/pipaverse_hetzner"   # nome antigo do arquivo; é a chave do servidor da Vultr
IP="${1:-}"
[ -z "$IP" ] && [ -f "$SEGREDOS/servidor_ip.txt" ] && IP="$(tr -d ' \r\n' < "$SEGREDOS/servidor_ip.txt")"
[ -n "$IP" ] || { echo "informe o IP: $0 <IPv4>"; exit 1; }
[ -f "$CHAVE" ] || { echo "chave $CHAVE não existe"; exit 1; }
echo "$IP" > "$SEGREDOS/servidor_ip.txt"
SSH=(ssh -i "$CHAVE" -o StrictHostKeyChecking=accept-new -o ConnectTimeout=15 "root@$IP")
