#!/usr/bin/env bash
# Uma medição do agente RR (06/11/2026): abre o PipaVerse.exe de uma pasta de build com os argumentos dados, liga o amostrador
# externo (amostrador.ps1) e espera o jogo fechar. Resultados em tools/agentes_2026-11-06/RR_memoria/medidas/<nome>/.
# Uso: medir.sh <nome> <pasta_build_windows> <limite_s> <args do jogo...>
set -u
NOME="$1"; BUILD="$2"; LIMITE="$3"; shift 3
AQUI="$(cd "$(dirname "$0")" && pwd)"
OUT="$AQUI/medidas/$NOME"; mkdir -p "$OUT"
EXE_W="$(cygpath -w "$BUILD/PipaVerse.exe")"
LOG_W="$(cygpath -w "$OUT/Player.log")"
rm -f "$BUILD"/percurso*.txt "$BUILD"/desempenho*.txt "$BUILD"/memoria_*.txt
powershell -NoProfile -ExecutionPolicy Bypass -File "$(cygpath -w "$AQUI/amostrador.ps1")" -Exe "$EXE_W" -Saida "$(cygpath -w "$OUT/amostras.csv")" -Intervalo 2 -Fim "$LIMITE" -Marca "$NOME" &
AM=$!
# 06/11 (coordenador): medição só com o PC livre — registra a cada 30 s o que mais está aberto (Unity/PipaVerse/Blender) e o Play do editor
( while true; do echo "== $(date +%H:%M:%S)"; tasklist //FO CSV //NH | grep -i "unity.exe\|pipaverse\|blender.exe" ; grep -a "Entering Play\|Exiting Play\|EnteredPlayMode\|ExitingPlayMode" "$LOCALAPPDATA/Unity/Editor/Editor.log" 2>/dev/null | tail -1; sleep 30; done ) > "$OUT/outros_processos.txt" 2>&1 &
VIG=$!
"$BUILD/PipaVerse.exe" -screen-fullscreen 0 -screen-width 1600 -screen-height 900 -logFile "$LOG_W" "$@" &
JOGO=$!
T0=$(date +%s)
# espera o jogo (e o processo novo do reinício) fechar, ou o limite
while true; do
  sleep 5
  if ! tasklist //FI "IMAGENAME eq PipaVerse.exe" //FO CSV //V 2>/dev/null | grep -qi "PipaVerse"; then break; fi
  if ! powershell -NoProfile -c "if (Get-Process PipaVerse -ErrorAction SilentlyContinue | Where-Object { \$_.Path -eq '$EXE_W' }) { exit 0 } else { exit 1 }"; then sleep 15; powershell -NoProfile -c "if (Get-Process PipaVerse -ErrorAction SilentlyContinue | Where-Object { \$_.Path -eq '$EXE_W' }) { exit 0 } else { exit 1 }" || break; fi
  if [ $(( $(date +%s) - T0 )) -gt "$LIMITE" ]; then
    echo "limite: fechando"; powershell -NoProfile -c "Get-Process PipaVerse -ErrorAction SilentlyContinue | Where-Object { \$_.Path -eq '$EXE_W' } | Stop-Process -Force"; break
  fi
done
kill $AM $VIG 2>/dev/null
cp "$BUILD"/percurso*.txt "$BUILD"/desempenho*.txt "$BUILD"/memoria_*.txt "$OUT/" 2>/dev/null
cp "$(dirname "$OUT/Player.log")"/Player-reinicio.log "$OUT/" 2>/dev/null
echo "fim $NOME em $(( $(date +%s) - T0 )) s"; ls "$OUT"
