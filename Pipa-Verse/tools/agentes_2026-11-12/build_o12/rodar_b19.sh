# 30/11 b19 — roda com o editor do original ABERTO e a trava tools/.trava_unity já com o coordenador (itens 4/5/8/9/7b aplicados antes).
R="D:/Pipa Verse/Pipa-Verse"; cd "$R"; D="$R/tools/agentes_2026-11-12/build_o12"
[ -f tools/.PARAR_MEMORIA ] && { echo "ALERTA DE MEMÓRIA — parado"; exit 1; }
echo "coordenador 0dc3 BUILD b19 I04 I07 $(date +%H:%M)" > tools/.trava_unity/dono.txt
cp tools/web/dependencias.txt tools/web/dependencias_anterior.txt; echo "$(date +%T) dependências: $(timeout 900 bash tools/rs.sh web_medir.cs 840 | grep -o "arquivos dependentes: [0-9]*")"; python tools/web/unir_dependencias.py
echo "$(date +%T) fechando editor: $(timeout 60 bash tools/rs.sh o12c_sair_se_limpo.cs 30 | grep -o '"result":"[^"]*"')"
for i in $(seq 1 40); do tasklist | grep -q "^Unity.exe" || break; sleep 3; done
if tasklist | grep -q "^Unity.exe"; then P=$(powershell -NoProfile -Command "(Get-CimInstance Win32_Process -Filter \"name='Unity.exe'\" | ? {\$_.CommandLine -like '*PipaVerse-Unity63*' -and \$_.CommandLine -notlike '*AssetImportWorker*'}).ProcessId"); echo "forçando $P"; for p in $P; do taskkill //PID $p //T //F; done; sleep 10; fi
echo "$(date +%T) 7b: $(python tools/pedidos_2026-11-29/i07b_calcadas/aplicar_b.py --aplicar | tail -2 | tr '
' ' ')"
python "$D/limpar_ps_b19.py"
bash "$D/build19.sh"; echo "build19 saiu com código $?"
rm -f tools/.trava_unity/dono.txt; rmdir tools/.trava_unity; echo "$(date +%T) TUDO FIM"
