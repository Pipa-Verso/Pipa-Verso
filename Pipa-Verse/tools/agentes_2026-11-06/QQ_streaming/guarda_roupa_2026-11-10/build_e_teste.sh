R="D:/Pipa Verse/Pipa-Verse"; Q="$R/tools/agentes_2026-11-06/QQ_streaming/guarda_roupa_2026-11-10"; W="D:/Pipa Verse/PipaVerse-Web"; B="$W/Build/Windows"
EV="$R/production/qa/evidence/guarda-roupa-2026-11-10"; mkdir -p "$EV"
echo "$(date +%T) esperando o jogo do Eduardo fechar"
while tasklist | grep -q PipaVerse.exe; do sleep 10; done
mkdir "$R/tools/.trava_unity_web" || { echo "trava ocupada"; exit 1; }; echo "guarda-roupa 10/11" > "$R/tools/.trava_unity_web/dono.txt"
for f in JogoPrologo.cs Demo/CriacaoGenies.cs TesteGuardaRoupa.cs; do cp "$R/PipaVerse-Unity63/Assets/PipaVerse/Scripts/$f" "$W/Assets/PipaVerse/Scripts/$f"; done
LOG="$R/tools/web/unity_WindowsSoBuild.log"; rm -f "$LOG"
echo "$(date +%T) build do player"
"C:/Program Files/Unity/Hub/Editor/6000.3.25f1/Editor/Unity.exe" -batchmode -quit -buildTarget Win64 -projectPath "$W" -executeMethod PipaVerse.Web.WebOtimizar.WindowsSoBuild -logFile "$(cygpath -w "$LOG")"
echo "$(date +%T) build: $(grep -a "resultado" "$R/tools/web/relatorio_build_windows.txt" | tail -1) | erros CS: $(grep -a -c "error CS" "$LOG")"
S="/c/Users/Usuário/AppData/LocalLow/Pipa Verse/Pipa Verse/save"; mkdir -p "$Q/save_antes"; cp -p "$S/jogador.json" "$S/jogador.json.bak" "$Q/save_antes/"
rm -f "$B"/teste_guarda_roupa*
echo "$(date +%T) teste"
( cd "$B"; ./PipaVerse.exe -teste-guarda-roupa -screen-fullscreen 0 -screen-width 1600 -screen-height 900 > /dev/null 2>&1 & )
sleep 15
for i in $(seq 1 120); do tasklist | grep -q PipaVerse.exe || break; sleep 5; done
cp "$B"/teste_guarda_roupa* "$EV/" 2>/dev/null
cat "$B/teste_guarda_roupa.txt"
cmp "$S/jogador.json" "$Q/save_antes/jogador.json" && echo "save igual"; cmp "$S/jogador.json.bak" "$Q/save_antes/jogador.json.bak" && echo "bak igual"
rm -f "$R/tools/.trava_unity_web/dono.txt"; rmdir "$R/tools/.trava_unity_web"
echo "$(date +%T) guarda-roupa fim"
