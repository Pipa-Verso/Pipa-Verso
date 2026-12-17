#!/bin/bash
# QQ 10/11: fotos do tingir 512 DE FRENTE. Espera a b12 terminar ("b12 fim"), leva para a cópia SÓ os 3 .cs do retrato/-tingir-1024
# (sem sincronizar: a cena da cópia já está dividida), refaz só o player (WebOtimizar.WindowsSoBuild) e tira, com a MESMA build e a
# MESMA câmera, as fotos ANTES (-tingir-1024) e DEPOIS (512), no mínimo. Save guardado e conferido.
R="D:/Pipa Verse/Pipa-Verse"; Q="$R/tools/agentes_2026-11-06/QQ_streaming"; W="D:/Pipa Verse/PipaVerse-Web"; B="$W/Build/Windows"
S="/c/Users/Usuário/AppData/LocalLow/Pipa Verse/Pipa Verse/save"; EV="$R/production/qa/evidence/tingir512-2026-11-07"
echo "$(date +%T) início"
until grep -q "b12 fim" "$Q/b12_tudo.log" 2>/dev/null; do sleep 60; done
until mkdir "$R/tools/.trava_unity_web" 2>/dev/null || grep -q "QQ streaming (b13 fotos)" "$R/tools/.trava_unity_web/dono.txt" 2>/dev/null; do echo "$(date +%T) trava ocupada: $(cat "$R/tools/.trava_unity_web/dono.txt" 2>/dev/null)"; sleep 30; done
echo "QQ streaming (b13 fotos)" > "$R/tools/.trava_unity_web/dono.txt"; echo "$(date +%T) trava pega"
for f in CameraRig.cs JogoPercurso.cs Avatar/TingirRoupas.cs; do cp "$R/PipaVerse-Unity63/Assets/PipaVerse/Scripts/$f" "$W/Assets/PipaVerse/Scripts/$f"; done
LOG="$R/tools/web/unity_WindowsSoBuild.log"; rm -f "$LOG"
echo "$(date +%T) build do player"
"C:/Program Files/Unity/Hub/Editor/6000.3.25f1/Editor/Unity.exe" -batchmode -quit -buildTarget Win64 -projectPath "$W" -executeMethod PipaVerse.Web.WebOtimizar.WindowsSoBuild -logFile "$(cygpath -w "$LOG")"
grep -a "resultado" "$R/tools/web/relatorio_build_windows.txt" | tail -1
grep -a -c "error CS" "$LOG"
mkdir -p "$Q/save_antes13"; cp -p "$S/jogador.json" "$S/jogador.json.bak" "$Q/save_antes13/"
fotos() {   # fotos <prefixo> [args]
  local pre="$1"; shift
  rm -rf "$B/conferir"
  ( cd "$B"; ./PipaVerse.exe -conferir "$(cygpath -w "$Q/roteiro_tingir512.txt")" -pc-fraco -vram 512 -ram 4096 -screen-fullscreen 0 -screen-width 1600 -screen-height 900 "$@" > /dev/null 2>&1 & )
  sleep 20
  for i in $(seq 1 200); do
    n=$(powershell -NoProfile -Command "Get-CimInstance Win32_Process -Filter \"Name='PipaVerse.exe'\" | ? { \$_.ExecutablePath -like '*PipaVerse-Web*' } | measure | % Count")
    [ "$n" = "0" ] && break; sleep 3
  done
  powershell -NoProfile -Command "Get-CimInstance Win32_Process -Filter \"Name='PipaVerse.exe'\" | ? { \$_.ExecutablePath -like '*PipaVerse-Web*' } | % { Stop-Process -Id \$_.ProcessId -Force }" 2>/dev/null
  for f in "$B"/conferir/*.png; do [ -f "$f" ] && cp "$f" "$EV/${pre}_$(basename "$f")"; done
  cp "$B/conferir/conferir.txt" "$EV/${pre}_conferir.txt" 2>/dev/null
  echo "$(date +%T) fotos $pre: $(ls "$EV" | grep -c "^${pre}_.*png")"
}
fotos frente_antes_1024 -tingir-1024
fotos frente_depois_512
cmp "$S/jogador.json" "$Q/save_antes13/jogador.json" && echo "save igual"; cmp "$S/jogador.json.bak" "$Q/save_antes13/jogador.json.bak" && echo "bak igual"
rm -f "$R/tools/.trava_unity_web/dono.txt"; rmdir "$R/tools/.trava_unity_web"
echo "b13 fotos fim"
