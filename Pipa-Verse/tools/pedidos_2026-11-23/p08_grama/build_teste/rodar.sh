#!/bin/bash
# P08: roda a build da cópia PipaVerse-Web (a mesma que vai para o notebook) com o roteiro -conferir, num perfil.
# Uso: bash rodar.sh <prefixo> [args do jogo...]   ex.: bash rodar.sh minimo -pc-fraco -vram 512 -ram 4096
# Save do Eduardo: -conferir só lê; mesmo assim é copiado antes e conferido (cmp) depois. Trava da cópia web: tools/.trava_unity_web.
R="D:/Pipa Verse/Pipa-Verse"; D="$R/tools/pedidos_2026-11-23/p08_grama/build_teste"; B="D:/Pipa Verse/PipaVerse-Web/Build/Windows"
S="$(cygpath -m "$USERPROFILE")/AppData/LocalLow/Pipa Verse/Pipa Verse/save"; EV="$R/production/qa/evidence/pedidos_2026-11-23/p08_grama"
[ -e "$R/tools/.PARAR_MEMORIA" ] && { echo "PARAR_MEMORIA: não rodo"; exit 1; }
livre=$(powershell -NoProfile -Command "[int]((Get-CimInstance Win32_OperatingSystem).FreePhysicalMemory/1MB)"); [ "$livre" -lt 7 ] && { echo "RAM livre ${livre} GB < 7: não rodo"; exit 1; }
mkdir "$R/tools/.trava_unity_web" 2>/dev/null || { echo "trava web ocupada: $(cat "$R/tools/.trava_unity_web/dono.txt")"; exit 1; }
echo "P08 grama (build -conferir, só leitura) $(date '+%d/%m %H:%M')" > "$R/tools/.trava_unity_web/dono.txt"
pre="$1"; shift; mkdir -p "$EV" "$D/save"
[ -f "$D/save/jogador.json" ] || cp -p "$S/jogador.json" "$S/jogador.json.bak" "$D/save/" 2>/dev/null
rm -rf "$B/conferir_p08"; [ -d "$B/conferir" ] && mv "$B/conferir" "$B/conferir_guardado_p08"
( cd "$B"; ./PipaVerse.exe -conferir "$(cygpath -w "$D/roteiro_p08.txt")" -screen-fullscreen 0 -screen-width 1600 -screen-height 900 -logFile "$(cygpath -w "$D/player_$pre.log")" "$@" > /dev/null 2>&1 & )
sleep 30
for i in $(seq 1 240); do
  n=$(powershell -NoProfile -Command "@(Get-Process PipaVerse -ErrorAction SilentlyContinue | ? { \$_.Path -like '*PipaVerse-Web*' }).Count")
  [ "$n" = "0" ] && break
  [ -e "$R/tools/.PARAR_MEMORIA" ] && { echo "PARAR_MEMORIA no meio: fecho o jogo"; break; }
  sleep 5
done
powershell -NoProfile -Command "Get-Process PipaVerse -ErrorAction SilentlyContinue | ? { \$_.Path -like '*PipaVerse-Web*' } | Stop-Process -Force" 2>/dev/null
for f in "$B"/conferir/*.png; do [ -f "$f" ] && cp "$f" "$EV/${pre}_$(basename "$f")"; done
cp "$B/conferir/conferir.txt" "$EV/${pre}_conferir.txt" 2>/dev/null
mv "$B/conferir" "$B/conferir_p08_$pre" 2>/dev/null; [ -d "$B/conferir_guardado_p08" ] && mv "$B/conferir_guardado_p08" "$B/conferir"
cmp "$S/jogador.json" "$D/save/jogador.json" && echo "save igual ($(md5sum "$S/jogador.json" | cut -c1-32))" || { cp -p "$D/save/jogador.json" "$S/jogador.json"; echo "save DEVOLVIDO da cópia"; }
rm -f "$R/tools/.trava_unity_web/dono.txt"; rmdir "$R/tools/.trava_unity_web"
echo "$(date +%T) $pre: $(ls "$EV" | grep -c "^${pre}_.*png") fotos; $(grep -a -m3 'OrcamentoVideo\]\|PcFraco\]' "$D/player_$pre.log" | tr '\n' ' ')"
