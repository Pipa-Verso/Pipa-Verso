#!/bin/bash
# 25/11/2026 (P04_V4). Uso: bash rodada4.sh   (quem chama pega .trava_unity + .trava_codigo; editor aberto, fora do Play)
# Retomada por passo (medidas/feito/). Ordem: 1) patch 7 (sola pelo calçado, sem PlantarNaCadeira, chegada do banco 0,20 m, assento sobe ≤ 6 mm)
# fora do Play + compilar 0 erros; 2) Vila (primeiro: ficou sem medida na V3), 3) Campão (+ peles Genies e A/B do tornozelo), 4) praça da pista.
# Antes de CADA setor o editor é reiniciado (memória); se a guarda de memória cortar, reinicia e repete o setor uma vez (LEI: reiniciar e seguir).
# Desfazer o patch 7: copiar patch7/antes/* de volta (fora do Play) e compilar.
set -u
W="D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-11-23/p04_npcs"; M="$W/medidas"; F="$M/feito"; T="D:/Pipa Verse/Pipa-Verse/tools"
D="D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63"; mkdir -p "$F"; cd "$W"
log() { echo "$(date +%H:%M:%S) [v4] $*" | tee -a "$M/rodada2.log"; }
ping() { ( cd "$T" && timeout 50 bash rs.sh p04_ping.cs 20 2>&1 ) | grep -o 'play=[A-Za-z]*'; }
compilar() {
  ( cd "$T" && timeout 120 bash rs.sh p04_compilar_tudo.cs 90 >/dev/null 2>&1 ); local t0=$(date +%s)
  until [ "$(stat -c %Y "$D/Library/ScriptAssemblies/Assembly-CSharp.dll")" -gt "$t0" ] || tail -300 "$LOCALAPPDATA/Unity/Editor/Editor.log" | grep -q "error CS"; do sleep 10; done
  ! tail -300 "$LOCALAPPDATA/Unity/Editor/Editor.log" | grep -q "error CS"
}
reiniciar() {
  log "reiniciando o editor (livre $(powershell -c "[math]::Round((Get-CimInstance Win32_OperatingSystem).FreePhysicalMemory/1MB,1)" | tr -d '\r') GB)"
  ( cd "$T" && timeout 50 bash rs.sh p04_fechar.cs 20 >/dev/null 2>&1; sleep 10; timeout 50 bash rs.sh p04_fechar.cs 20 >/dev/null 2>&1 )
  for i in $(seq 1 24); do tasklist | grep -qi "^Unity.exe" || break; sleep 5; done
  tasklist | grep -qi "^Unity.exe" && { log "editor não fechou: não forço"; exit 6; }
  powershell -NoProfile -Command "Start-Process -FilePath 'C:\Program Files\Unity\Hub\Editor\6000.3.25f1\Editor\Unity.exe' -ArgumentList '-projectPath \"D:\Pipa Verse\Pipa-Verse\PipaVerse-Unity63\"'"
  for i in $(seq 1 60); do [ "$(ping)" = "play=False" ] && break; sleep 10; done
  [ "$(ping)" = "play=False" ] || { log "editor não respondeu"; exit 6; }
  grep -q "error CS" "$LOCALAPPDATA/Unity/Editor/Editor.log" && { log "error CS ao abrir"; exit 5; }
  log "editor de pé, 0 error CS"
}
[ "$(ping)" = "play=False" ] || { log "editor em Play ou sem resposta"; exit 2; }
if [ ! -e "$F/v4_patch7" ]; then
  PYTHONIOENCODING=utf-8 python -I patch7/aplicar7.py > "$M/aplicar7.out" 2>&1; rc=$?; cat "$M/aplicar7.out" >> "$M/rodada2.log"
  [ $rc -eq 0 ] || { log "FALHA NO PATCH 7"; exit 4; }
  compilar || { log "ERRO DE COMPILAÇÃO no patch 7"; exit 5; }
  log "patch 7: compilou 0 erros"; date +%H:%M:%S > "$F/v4_patch7"
fi
for s in vila campao praca; do
  [ -e "$F/${s}_v4_fotos" ] && { log "$s v4 já medido (retomada)"; continue; }
  reiniciar
  bash rodada2.sh "$s" v4; rc=$?
  if [ $rc -eq 3 ]; then log "$s: guarda de memória cortou — reinicio e repito uma vez"; reiniciar; bash rodada2.sh "$s" v4 || { log "$s parou de novo ($?)"; exit 3; }
  elif [ $rc -ne 0 ]; then log "$s parou ($rc)"; exit $rc; fi
done
log "V4 completa"
