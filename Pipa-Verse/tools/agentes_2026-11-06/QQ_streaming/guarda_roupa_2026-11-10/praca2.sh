# 12/11/2026 (a8): a build b7 na Praça do Vento — duas fotos com 30 s entre elas (faixas largas / pessoa voando). Save de teste já no lugar.
R="D:/Pipa Verse/Pipa-Verse"; N="$R/tools/agentes_2026-11-06/QQ_streaming/npcs_2026-11-10"; B="D:/Pipa Verse/PipaVerse-Web/Build/Windows"
EV="$R/production/qa/evidence/build-final-2026-11-12/praca3"; mkdir -p "$EV"
[ -d "$B/conferir" ] && mv "$B/conferir" "$B/conferir_b7_$(date +%H%M%S)"
( cd "$B"; ./PipaVerse.exe -conferir "$(cygpath -w "$N/roteiro_praca3.txt")" -logFile "$(cygpath -w "$EV/Player.log")" -screen-fullscreen 0 -screen-width 1600 -screen-height 900 > /dev/null 2>&1 & )
sleep 20; for i in $(seq 1 100); do tasklist | grep -q PipaVerse.exe || break; sleep 3; done
tasklist | grep -q PipaVerse.exe && taskkill //F //IM PipaVerse.exe > /dev/null 2>&1; sleep 2
cp "$B"/conferir/* "$EV/"; ls "$EV"
