# 04/12 — retoma depois do web_medir (lista de dependências já feita às 15:31): ProjectSettings + sincronizar + compilar + conferências
R="D:/Pipa Verse/Pipa-Verse"; cd "$R" || exit 1; P="$R/tools/pedidos_2026-12-04/build_perfeita"; D="$R/tools/agentes_2026-11-12/build_o12"
echo "$(date '+%d/%m %T') === retomada (lista de dependências das 15:31) ==="
tasklist | grep -q "^Unity.exe" && { echo "PARADO: Unity aberto"; echo "TUDO FIM"; exit 1; }
mkdir tools/.trava_unity || { echo "PARADO: trava ocupada ($(cat tools/.trava_unity/dono.txt 2>/dev/null))"; echo "TUDO FIM"; exit 1; }
echo "build perfeita 04/12 (retomada) $(date +%H:%M)" > tools/.trava_unity/dono.txt
python "$D/limpar_ps_b19.py"
bash "$P/build_limpa.sh"; echo "build_limpa saiu com código $?"
rm -f tools/.trava_unity/dono.txt; rmdir tools/.trava_unity; echo "$(date +%T) TUDO FIM"
