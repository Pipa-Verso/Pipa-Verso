#!/bin/bash
# P09 — depois do Play 8 (entrar_play8.sh), em sequência, UM Play por vez de cada vez que a trava ficar livre (ordem do coordenador
# 25/11 21:1x; espera só a trava, a cada 20 s; solta na hora): Play 9 (S, com a trava de código) → Praça do Vento → Laje Nova → Centro.
T="D:/Pipa Verse/Pipa-Verse/tools"; W="$T/pedidos_2026-11-23/p09_animais_flutuando"
pegar() {   # pegar <codigo:0|1> <rótulo>
  while :; do
    if [ ! -e "$T/.PARAR_MEMORIA" ] && mkdir "$T/.trava_unity" 2>/dev/null; then
      echo "P09 — $2 — $(date '+%d/%m %H:%M')" > "$T/.trava_unity/dono.txt"
      [ "$1" = 0 ] && return 0
      if mkdir "$T/.trava_codigo" 2>/dev/null; then echo "P09 — $2 — $(date '+%d/%m %H:%M')" > "$T/.trava_codigo/dono.txt"; return 0; fi
      rm -f "$T/.trava_unity/dono.txt"; rmdir "$T/.trava_unity"
    fi
    sleep 20
  done
}
while pgrep -f entrar_play8.sh >/dev/null 2>&1 || ps -ef | grep -a "entrar_play8\|bash .*play8.sh" | grep -v grep >/dev/null; do sleep 30; done
pegar 1 "Play 9"; bash "$W/play9.sh"
pegar 0 "censo Praça do Vento"; bash "$W/play_setor.sh" p10_praca 771 5 40 "Praça do Vento"
pegar 0 "censo Laje Nova"; bash "$W/play_setor.sh" p11_laje -10 5 323 "Laje Nova"
pegar 0 "censo Centro"; bash "$W/play_setor.sh" p12_centro 371 5 371.5 "Centro"
