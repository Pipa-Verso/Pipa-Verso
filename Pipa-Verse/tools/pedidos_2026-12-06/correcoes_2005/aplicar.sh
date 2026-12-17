#!/bin/bash
# aplica as cópias de trabalho de <pastas> no Unity63, conferindo que o original não mudou desde a cópia (antes/)
R="D:/Pipa Verse/Pipa-Verse"; A="$R/PipaVerse-Unity63"; C="$R/tools/pedidos_2026-12-06/correcoes_2005"
tasklist | grep -qi "Unity.exe" && { echo "Unity aberto — não aplico"; exit 1; }
mkdir "$R/tools/.trava_unity" 2>/dev/null || { echo "trava ocupada: $(cat "$R/tools/.trava_unity/dono.txt" 2>/dev/null)"; exit 1; }
echo "correcoes_2005 aplicar $(date +%H:%M)" > "$R/tools/.trava_unity/dono.txt"
for d in "$@"; do
  (cd "$C/$d" && find Assets -type f) | while read -r f; do
    src="$C/$d/$f"; dst="$A/$f"
    ant="$C/$d/antes/$f"; [ -f "$ant" ] || ant="$C/$d/antes/$(basename "$f")"
    if [ -f "$dst" ]; then
      [ -f "$ant" ] || { echo "SEM ORIGINAL GUARDADO: $d/$f — pulo"; continue; }
      cmp -s "$ant" "$dst" || { echo "ORIGINAL MUDOU desde a cópia: $f — pulo"; continue; }
    else echo "novo: $f"; fi
    mkdir -p "$(dirname "$dst")"; cp "$src" "$dst" && echo "aplicado $d: $f"
  done
done
rm -f "$R/tools/.trava_unity/dono.txt"; rmdir "$R/tools/.trava_unity"; echo "trava solta"
