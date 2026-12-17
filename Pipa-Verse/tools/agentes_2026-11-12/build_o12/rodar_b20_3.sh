# 01/12 b20 3ª tentativa — rodada DESANEXADA da sessão (a 2ª morreu às 11:28 quando a sessão do Claude fechou)
R="D:/Pipa Verse/Pipa-Verse"; cd "$R"; D="$R/tools/agentes_2026-11-12/build_o12"
{ echo "$(date +%T) === 3ª tentativa do b20 (2ª morreu às 11:28 com a sessão) ==="; bash "$D/build20.sh"; echo "build20 saiu com código $?"; rm -f tools/.trava_unity/dono.txt; rmdir tools/.trava_unity; echo "$(date +%T) TUDO FIM"; } >> "$D/b20.log" 2>&1
