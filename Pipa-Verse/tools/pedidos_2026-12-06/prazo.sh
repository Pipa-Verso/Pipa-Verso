#!/bin/bash
# cronômetro do prazo 07/12 08:00
agora=$(date +%s); fim=$(date -d "2026-12-07 08:00" +%s); r=$((fim-agora))
printf "PRAZO 07/12 08:00 — faltam %dh%02dmin (agora %s)\n" $((r/3600)) $(((r%3600)/60)) "$(date +%H:%M)"
for m in "2026-12-07 00:30|correções aplicadas+compilando" "2026-12-07 02:30|testes OK, iniciar build" "2026-12-07 04:00|ÚLTIMO início da build" "2026-12-07 07:30|build+smoke+fotos"; do
  t=$(date -d "${m%%|*}" +%s); d=$((t-agora)); [ $d -gt 0 ] && printf "  %s %s: em %dh%02dmin\n" "${m%%|*}" "${m##*|}" $((d/3600)) $(((d%3600)/60)); done
