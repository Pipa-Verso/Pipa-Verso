R="D:/Pipa Verse/Pipa-Verse"; cd "$R"; D="$R/tools/agentes_2026-11-12/build_o12"
until [ "$(head -1 tools/.fila_unity.txt | tr -d '')" = "BUILD_b17 (coordenador)" ] && [ ! -f tools/.PARAR_MEMORIA ] && mkdir tools/.trava_unity 2>/dev/null; do sleep 15; done; echo "$(date +%T) trava pega pela b17"
echo "coordenador 0dc3 BUILD b17 (editor fechado) $(date +%H:%M)" > tools/.trava_unity/dono.txt
cp tools/web/dependencias.txt tools/web/dependencias_anterior.txt; echo "$(date +%T) dependências: $(timeout 900 bash tools/rs.sh web_medir.cs 840 | grep -o "arquivos dependentes: [0-9]*")"; python tools/web/unir_dependencias.py
echo "$(date +%T) fechando editor: $(timeout 60 bash tools/rs.sh o12c_sair_se_limpo.cs 30 | grep -o '"result":"[^"]*"')"
for i in $(seq 1 40); do tasklist | grep -q "^Unity.exe" || break; sleep 3; done
if tasklist | grep -q "^Unity.exe"; then P=$(powershell -NoProfile -Command "(Get-CimInstance Win32_Process -Filter \"name='Unity.exe'\" | ? {\$_.CommandLine -like '*PipaVerse-Unity63*' -and \$_.CommandLine -notlike '*AssetImportWorker*'}).ProcessId"); echo "forçando $P"; for p in $P; do taskkill //PID $p //T //F; done; sleep 10; fi
bash "$D/build17_so.sh"; echo "build17_so saiu com código $?"
"C:/Program Files/Unity/Hub/Editor/6000.3.25f1/Editor/Unity.exe" -projectPath "$R/PipaVerse-Unity63" -force-d3d11 > /dev/null 2>&1 &
sleep 60; for i in $(seq 1 50); do r=$(timeout 20 bash tools/rs.sh so_play.cs 15 2>/dev/null | grep -o '"result":"[^"]*"'); [ -n "$r" ] && { echo "editor reaberto $r"; break; }; sleep 10; done
rm -f tools/.trava_unity/dono.txt; rmdir tools/.trava_unity; python -c "p='tools/.fila_unity.txt'; L=[x for x in open(p,encoding='utf-8').read().splitlines() if x.strip() and not x.startswith('BUILD_b17')]; open(p,'w',encoding='utf-8',newline='\n').write(chr(10).join(L)+chr(10))"; echo "$(date +%T) TUDO FIM"
