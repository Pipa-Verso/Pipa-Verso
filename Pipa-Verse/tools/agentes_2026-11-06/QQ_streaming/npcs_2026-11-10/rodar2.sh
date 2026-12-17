R="D:/Pipa Verse/Pipa-Verse"; N="$R/tools/agentes_2026-11-06/QQ_streaming/npcs_2026-11-10"; B="D:/Pipa Verse/PipaVerse-Web/Build/Windows"
S="/c/Users/Usuário/AppData/LocalLow/Pipa Verse/Pipa Verse"
tasklist | grep -q PipaVerse.exe && { echo "jogo aberto: não rodo"; exit 1; }
mkdir -p "$N/save_antes2"; cp -p "$S/save/jogador.json" "$N/save_antes2/"; cp -p "$S/save/jogador.json.bak" "$N/save_antes2/" 2>/dev/null
rm -rf "$B/conferir"; L="$N/Player_normal2.log"
( cd "$B"; ./PipaVerse.exe -conferir "$(cygpath -w "$N/roteiro_npcs.txt")" -logFile "$(cygpath -w "$L")" -screen-fullscreen 0 -screen-width 1600 -screen-height 900 > /dev/null 2>&1 & )
sleep 20
for i in $(seq 1 200); do n=$(powershell -NoProfile -Command "(Get-CimInstance Win32_Process -Filter \"Name='PipaVerse.exe'\" | ? { \$_.CommandLine -like '*-conferir*' } | measure).Count"); [ "$n" = "0" ] && break; sleep 3; done
mkdir -p "$N/fotos2"; cp "$B"/conferir/* "$N/fotos2/" 2>/dev/null
cmp "$S/save/jogador.json" "$N/save_antes2/jogador.json" && echo "save igual"
echo fim
