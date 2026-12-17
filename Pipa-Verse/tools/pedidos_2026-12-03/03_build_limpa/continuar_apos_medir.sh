# 03/12 11:00 — continuação do rodar_build_limpa.sh depois do web_medir (feito 10:56, 13499 deps). O editor demorou a fechar sozinho e foi fechado pelo menu File>Exit (cena limpa).
R="D:/Pipa Verse/Pipa-Verse"; cd "$R" || exit 1; P="$R/tools/pedidos_2026-12-03/03_build_limpa"; D="$R/tools/agentes_2026-11-12/build_o12"
[ -f tools/.PARAR_MEMORIA ] && { echo "ALERTA DE MEMÓRIA — parado"; echo "TUDO FIM"; exit 1; }
tasklist | grep -q "^Unity.exe" && { echo "PARADO: Unity aberto"; echo "TUDO FIM"; exit 1; }
mkdir tools/.trava_unity || { echo "PARADO: trava ocupada"; echo "TUDO FIM"; exit 1; }
echo "item 03 lote 03/12 BUILD LIMPA $(date +%H:%M)" > tools/.trava_unity/dono.txt
python "$D/limpar_ps_b19.py"
bash "$P/build_limpa.sh"; echo "build_limpa saiu com código $?"
rm -f tools/.trava_unity/dono.txt; rmdir tools/.trava_unity; echo "$(date +%T) TUDO FIM"
