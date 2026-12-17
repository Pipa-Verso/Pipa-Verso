#!/bin/bash
# medir_b.sh <rótulo> <pasta de saída> [args extras do jogo]  — QQ 07/11: um -percurso-curto -memoria com o amostrador do RR,
# guardando percurso, relatórios de memória e logs. Espera o jogo (e o processo do reinício) fechar.
ROT="$1"; OUT="$2"; shift 2
B="D:/Pipa Verse/PipaVerse-Web/Build/Windows"; L="/c/Users/Usuário/AppData/LocalLow/Pipa Verse/Pipa Verse"
mkdir -p "$OUT"
E='D:\Pipa Verse\PipaVerse-Web\Build\Windows\PipaVerse.exe'
OW=$(cygpath -w "$OUT")
powershell -NoProfile -ExecutionPolicy Bypass -File "D:/Pipa Verse/Pipa-Verse/tools/agentes_2026-11-06/RR_memoria/amostrador.ps1" -Exe "$E" -Saida "$OW\\${ROT}_amostras.csv" -Intervalo 2 -Fim 900 > /dev/null 2>&1 &
( cd "$B"; rm -f percurso.txt memoria_*.txt; ./PipaVerse.exe -percurso-curto -memoria -qualidade auto -screen-fullscreen 0 -screen-width 1600 -screen-height 900 "$@" > /dev/null 2>&1 )
sleep 5
for i in $(seq 1 600); do
  n=$(powershell -NoProfile -Command "Get-CimInstance Win32_Process -Filter \"Name='PipaVerse.exe'\" | ? { \$_.ExecutablePath -like '*PipaVerse-Web*' } | measure | % Count")
  [ "$n" = "0" ] && break; sleep 3
done
cp "$B/percurso.txt" "$OUT/${ROT}_percurso.txt" 2>/dev/null; cp "$B/censo_video.txt" "$OUT/${ROT}_censo_video.txt" 2>/dev/null; rm -f "$B/censo_video.txt"
for f in "$B"/memoria_*.txt; do cp "$f" "$OUT/${ROT}_$(basename "$f")" 2>/dev/null; done
cp "$L/Player.log" "$OUT/${ROT}_Player.log" 2>/dev/null; cp "$L/Player-reinicio.log" "$OUT/${ROT}_Player-reinicio.log" 2>/dev/null
sleep 6
awk -F, -v r="$ROT" 'NR>1 && $6>0 {if($6>mc)mc=$6; if($4>mw)mw=$4; if($8>mv)mv=$8} END {print r": pico commit",mc,"ws",mw,"video",mv}' "$OUT/${ROT}_amostras.csv"
