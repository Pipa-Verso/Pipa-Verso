N="D:/Pipa Verse/Pipa-Verse/tools/agentes_2026-11-06/QQ_streaming/npcs_2026-11-10"; B="D:/Pipa Verse/PipaVerse-Web/Build/Windows"
S="/c/Users/Usuário/AppData/LocalLow/Pipa Verse/Pipa Verse/save"
tasklist | grep -q PipaVerse.exe && { echo "jogo aberto: não rodo"; exit 1; }
mkdir -p "$N/save_eduardo_agora"; cp -p "$S/jogador.json" "$N/save_eduardo_agora/"
cp -p "$N/save_antes/jogador.json" "$S/jogador.json"    # save com o prólogo feito, só durante o teste
rm -rf "$B/conferir"; L="$N/Player_normal3.log"
( cd "$B"; ./PipaVerse.exe -conferir "$(cygpath -w "$N/roteiro_npcs.txt")" -logFile "$(cygpath -w "$L")" -screen-fullscreen 0 -screen-width 1600 -screen-height 900 > /dev/null 2>&1 & )
sleep 20
for i in $(seq 1 150); do n=$(powershell -NoProfile -Command "(Get-CimInstance Win32_Process -Filter \"Name='PipaVerse.exe'\" | ? { \$_.CommandLine -like '*-conferir*' } | measure).Count"); [ "$n" = "0" ] && break; sleep 3; done
powershell -NoProfile -Command "Get-CimInstance Win32_Process -Filter \"Name='PipaVerse.exe'\" | ? { \$_.CommandLine -like '*-conferir*' } | % { Stop-Process -Id \$_.ProcessId -Force }"
sleep 2; cp -p "$N/save_eduardo_agora/jogador.json" "$S/jogador.json"; cmp "$S/jogador.json" "$N/save_eduardo_agora/jogador.json" && echo "save do Eduardo devolvido igual"
mkdir -p "$N/fotos3"; cp "$B"/conferir/* "$N/fotos3/" 2>/dev/null; ls "$N/fotos3"; echo fim
