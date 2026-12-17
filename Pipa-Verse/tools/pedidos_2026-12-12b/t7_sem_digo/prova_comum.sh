# T7: funções das provas no Play (source). rs = roda um .cs e mostra o result; foto NOME = print da tela -> evidência.
TOOLS="D:/Pipa Verse/Pipa-Verse/tools"; EV="D:/Pipa Verse/Pipa-Verse/production/qa/evidence/pedido-2026-12-12b/t7"; T0=$(date +%s)
rs() { (cd "$TOOLS" && timeout $(( ${2:-40} + 30 )) bash rs.sh "$1" "${2:-40}" 2>&1 | grep -o '"result":"[^"]*"\|"error":"[^"]*"' | head -2 | sed "s/^/$(date +%T) $1: /"); }
foto() { (cd "$TOOLS" && sed "s#@ARG@#t07_$1#g" ue/rs/cap_tela.cs > ue/rs/cap_t07.cs && timeout 90 bash rs.sh cap_t07.cs 60 >/dev/null 2>&1); local f="$TOOLS/historia/cap2/missao/fotos/t07_$1.png"; for i in $(seq 1 20); do [ -s "$f" ] && break; sleep 1; done; [ -s "$f" ] && mv "$f" "$EV/t07_$1.png" && echo "$(date +%T) foto $EV/t07_$1.png" || echo "$(date +%T) FOTO FALHOU $1"; }
espera_play() { for i in $(seq 1 40); do sleep 5; r=$(rs so_play.cs 20); echo "$r" | grep -q "play=True" && { echo "$r"; return 0; }; done; echo "PLAY NÃO ENTROU"; return 1; }
tempo() { echo "$(( $(date +%s) - T0 )) s de Play"; }
