#!/bin/bash
P="/d/Pipa Verse/Pipa-Verse"; LOG="$P/tools/pedidos_2026-12-11_limpeza/vigia.log"
echo "$(date '+%d/%m %H:%M') vigia iniciado" >> "$LOG"
while true; do
  aberto=$(powershell -NoProfile -Command "@(Get-CimInstance Win32_Process -Filter \"name='Unity.exe'\" | Where-Object { \$_.CommandLine -like '*PipaVerse-Unity63*' }).Count" | tr -d '\r ')
  if [ "$aberto" = "0" ] && mkdir "$P/tools/.trava_unity" 2>/dev/null; then
    echo "limpeza (sessão 0dc3cc47) $(date)" > "$P/tools/.trava_unity/dono.txt"
    antes=$(df -h /d | tail -1)
    rm -rf "$P/PipaVerse-Unity63/Assets/_Recovery"
    rm -f "$P/PipaVerse-Unity63/Assets/_Recovery.meta"
    rm -rf "$P/PipaVerse-Unity63/Library/PlayerDataCache"
    depois=$(df -h /d | tail -1)
    rm -f "$P/tools/.trava_unity/dono.txt"; rmdir "$P/tools/.trava_unity"
    { echo "$(date '+%d/%m %H:%M') APAGADO _Recovery(+meta) e Library/PlayerDataCache"
      echo "  antes:  $antes"; echo "  depois: $depois"
      ls -d "$P/PipaVerse-Unity63/Assets/_Recovery" "$P/PipaVerse-Unity63/Library/PlayerDataCache" 2>&1 | sed 's/^/  conferir: /'; } >> "$LOG"
    exit 0
  fi
  sleep 60
done
