#!/bin/bash
# QQ 07/11: b12 desacoplada. Espera a b11 terminar (b11 fim), tira as fotos ANTES do tingir 512 com a build da b11, sincroniza,
# copia os .cs de tools/web, faz a build da b12, mede (PC fraco, mínimo com censo), tira as fotos DEPOIS. Save guardado e conferido.
R="D:/Pipa Verse/Pipa-Verse"; Q="$R/tools/agentes_2026-11-06/QQ_streaming"; B="D:/Pipa Verse/PipaVerse-Web/Build/Windows"
S="/c/Users/Usuário/AppData/LocalLow/Pipa Verse/Pipa Verse/save"; EV="$R/production/qa/evidence/tingir512-2026-11-07"
until grep -q "b11 fim" "$Q/b11_tudo.log" 2>/dev/null; do sleep 60; done
echo "$(date +%T) início"
# 10/11: a 1ª tentativa ficou parada aqui para sempre — a trava era a MINHA (de um lançamento anterior que eu parei); a minha é reaproveitada
until mkdir "$R/tools/.trava_unity_web" 2>/dev/null || grep -q "QQ streaming (b12)" "$R/tools/.trava_unity_web/dono.txt" 2>/dev/null; do echo "$(date +%T) trava da cópia ocupada: $(cat "$R/tools/.trava_unity_web/dono.txt" 2>/dev/null)"; sleep 30; done
echo "QQ streaming (b12)" > "$R/tools/.trava_unity_web/dono.txt"; echo "$(date +%T) trava pega"
mkdir -p "$EV" "$Q/save_antes12"; cp -p "$S/jogador.json" "$S/jogador.json.bak" "$Q/save_antes12/"
fotos() {   # fotos <prefixo>
  rm -rf "$B/conferir"
  ( cd "$B"; ./PipaVerse.exe -conferir "$(cygpath -w "$Q/roteiro_tingir512.txt")" -pc-fraco -vram 512 -ram 4096 -screen-fullscreen 0 -screen-width 1600 -screen-height 900 > /dev/null 2>&1 & )
  sleep 20
  for i in $(seq 1 200); do
    n=$(powershell -NoProfile -Command "Get-CimInstance Win32_Process -Filter \"Name='PipaVerse.exe'\" | ? { \$_.ExecutablePath -like '*PipaVerse-Web*' } | measure | % Count")
    [ "$n" = "0" ] && break; sleep 3
  done
  powershell -NoProfile -Command "Get-CimInstance Win32_Process -Filter \"Name='PipaVerse.exe'\" | ? { \$_.ExecutablePath -like '*PipaVerse-Web*' } | % { Stop-Process -Id \$_.ProcessId -Force }" 2>/dev/null
  for f in "$B"/conferir/*.png; do [ -f "$f" ] && cp "$f" "$EV/$1_$(basename "$f")"; done
  cp "$B/conferir/conferir.txt" "$EV/$1_conferir.txt" 2>/dev/null
  echo "fotos $1: $(ls "$EV" | grep -c "^$1_.*png")"
}
echo "$(date +%T) fotos antes"
fotos antes_1024_b11
echo "$(date +%T) sincronizando"
cd "$R/tools/web"
PYTHONIOENCODING=utf-8 python sincronizar.py > sincronizar_2026-11-07g.log 2>&1
for f in WebSetoresCenas.cs WebStreamingMip.cs; do cp "$f" "D:/Pipa Verse/PipaVerse-Web/Assets/WebOtimizar/Editor/$f"; done
mv -f unity_Windows.log unity_Windows_b11.log 2>/dev/null
echo "$(date +%T) build"
powershell -NoProfile -ExecutionPolicy Bypass -File lancar_Windows.ps1
sleep 60
bash "$Q/b12_tudo.sh"
echo "$(date +%T) fotos depois"
fotos depois_512_b12
cmp "$S/jogador.json" "$Q/save_antes12/jogador.json" && echo "save igual (fotos)"; cmp "$S/jogador.json.bak" "$Q/save_antes12/jogador.json.bak" && echo "bak igual (fotos)"
rm -f "$R/tools/.trava_unity_web/dono.txt"; rmdir "$R/tools/.trava_unity_web"
echo "b12 fim"
