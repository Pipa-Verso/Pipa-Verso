R="D:/Pipa Verse/Pipa-Verse"; Q="$R/tools/agentes_2026-11-06/QQ_streaming"; N="$Q/npcs_2026-11-10"; B="D:/Pipa Verse/PipaVerse-Web/Build/Windows"
S="/c/Users/Usuário/AppData/LocalLow/Pipa Verse/Pipa Verse"
mkdir "$R/tools/.trava_unity_web" || { echo trava ocupada; exit 1; }; echo "npcs 10/11" > "$R/tools/.trava_unity_web/dono.txt"
mkdir -p "$N/save_antes"; cp -p "$S/save/jogador.json" "$S/save/jogador.json.bak" "$N/save_antes/"
rm -rf "$B/conferir"; echo "$(date +%T) abrindo"
( cd "$B"; ./PipaVerse.exe -conferir "$(cygpath -w "$N/roteiro_npcs.txt")" -screen-fullscreen 0 -screen-width 1600 -screen-height 900 > /dev/null 2>&1 & )
sleep 20
for i in $(seq 1 300); do n=$(tasklist | grep -c PipaVerse.exe); [ "$n" = "0" ] && break; sleep 3; done
taskkill //F //IM PipaVerse.exe > /dev/null 2>&1
cp "$B"/conferir/* "$N/" 2>/dev/null; cp "$S/Player.log" "$N/Player_normal.log"
cmp "$S/save/jogador.json" "$N/save_antes/jogador.json" && echo "save igual"; cmp "$S/save/jogador.json.bak" "$N/save_antes/jogador.json.bak" && echo "bak igual"
rm -f "$R/tools/.trava_unity_web/dono.txt"; rmdir "$R/tools/.trava_unity_web"; echo "$(date +%T) fim"
