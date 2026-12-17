#!/bin/bash
# agente F: menu -> cidade -> menu (soltar ON por padrão; arg1=off para medir o antes) -> cidade, com tempos e fotos
T="D:/Pipa Verse/Pipa-Verse/tools"; D="$T/agentes_2026-11-04/memoria-ram"; cd "$T"
MODO="${1:-on}"; LOG="$D/medidas/sequencia_$MODO.txt"; : > "$LOG"
ev() { timeout 40 bash ue.sh "$1" 30 2>/dev/null | tail -1 | grep -o '"result":"[^"]*"'; }
est() { ev "$D/est.cs"; }
esperar() { # $1 = padrão; $2 = máx s
  local t0=$(date +%s); while true; do r=$(est); echo "$r" | grep -q "$1" && { echo $(( $(date +%s) - t0 )); return; }; [ $(( $(date +%s) - t0 )) -gt $2 ] && { echo "TIMEOUT"; return; }; sleep 3; done; }
bash rs.sh sem_gravar.cs 60 >/dev/null 2>&1
ev "$T/ue/c/menuleve/play_abertura.cs" >> "$LOG"
echo "menu 1: $(esperar 'menu=True' 300) s" >> "$LOG"; sleep 8
bash "$D/foto.sh" ${MODO}_menu1 >/dev/null 2>&1
ev "$T/ue/c/menuleve/continuar.cs" >> "$LOG"
echo "1ª entrada até o jogador: $(esperar 'cena=ReeloCity.*jogador=True' 900) s" >> "$LOG"; sleep 60
bash "$D/foto.sh" ${MODO}_cidade1 >/dev/null 2>&1
[ "$MODO" = off ] && ev "$D/soltar_off.cs" >> "$LOG"
ev "$D/voltar_menu.cs" >> "$LOG"
echo "volta ao menu: $(esperar 'menu=True' 300) s" >> "$LOG"; sleep 15
bash "$D/foto.sh" ${MODO}_menu2 >/dev/null 2>&1
ev "$T/ue/c/menuleve/continuar.cs" >> "$LOG"
echo "2ª entrada até o jogador: $(esperar 'cena=ReeloCity.*jogador=True' 900) s" >> "$LOG"; sleep 45
bash "$D/foto.sh" ${MODO}_cidade2 >/dev/null 2>&1
ev "$T/ue/c/stop.cs" >> "$LOG"; sleep 6; ev "$T/ue/c/menuleve/sem_inicio.cs" >> "$LOG"
echo FIM >> "$LOG"; cat "$LOG"
