R="D:/Pipa Verse/Pipa-Verse"; Q="$R/tools/agentes_2026-11-06/QQ_streaming/guarda_roupa_2026-11-10"; N="$R/tools/agentes_2026-11-06/QQ_streaming/npcs_2026-11-10"
W="D:/Pipa Verse/PipaVerse-Web"; B="$W/Build/Windows"; EV="$R/production/qa/evidence/guarda-roupa-2026-11-10/build"; mkdir -p "$EV"
S="/c/Users/Usuário/AppData/LocalLow/Pipa Verse/Pipa Verse/save"
mkdir "$R/tools/.trava_unity_web" 2>/dev/null; echo "teste build 10/11 22h" > "$R/tools/.trava_unity_web/dono.txt"
# teste do guarda-roupa DENTRO da build (sem gravar o save)
cp -p "$S/jogador.json" "$Q/save_antes_b6.json"
rm -f "$B"/teste_guarda_roupa* "$B"/teste_carretel_*
( cd "$B"; ./PipaVerse.exe -teste-guarda-roupa -screen-fullscreen 0 -screen-width 1600 -screen-height 900 > /dev/null 2>&1 & )
sleep 15; for i in $(seq 1 120); do tasklist | grep -q PipaVerse.exe || break; sleep 5; done; taskkill //F //IM PipaVerse.exe > /dev/null 2>&1
cp "$B"/teste_guarda_roupa* "$B"/teste_carretel_* "$EV/" 2>/dev/null; echo "--- guarda-roupa na build:"; grep -a -E "RESULTADO|FALHA" "$B/teste_guarda_roupa.txt" | cut -c1-160
cmp "$S/jogador.json" "$Q/save_antes_b6.json" && echo "save igual (guarda-roupa)"
rm -f "$R/tools/.trava_unity_web/dono.txt"; rmdir "$R/tools/.trava_unity_web"; echo FIM
