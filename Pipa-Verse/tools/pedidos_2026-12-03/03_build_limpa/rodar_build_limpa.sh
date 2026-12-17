# 03/12/2026 — lote 03/12, item 03. Roteiro completo da compilação limpa (base: rodar_b20.sh).
# Pré-requisitos: arquivo LIBERADO nesta pasta; editor do Unity63 ABERTO, fora do Play (bash tools/rs.sh so_play.cs 30 -> play=False);
# ninguém mais com a trava do Unity. Rodar DESANEXADO da sessão (a 2ª tentativa da b20 morreu quando a sessão fechou):
#   cd "D:/Pipa Verse/Pipa-Verse"; nohup bash tools/pedidos_2026-12-03/03_build_limpa/rodar_build_limpa.sh >> tools/pedidos_2026-12-03/03_build_limpa/build.log 2>&1 &
# e um vigia (Monitor) até aparecer "TUDO FIM" em build.log (LEI feedback-acompanhar-build).
R="D:/Pipa Verse/Pipa-Verse"; cd "$R" || exit 1; P="$R/tools/pedidos_2026-12-03/03_build_limpa"; D="$R/tools/agentes_2026-11-12/build_o12"
echo "$(date '+%d/%m %T') === compilação limpa (item 03, lote 03/12) ==="
[ -f "$P/LIBERADO" ] || { echo "PARADO: falta $P/LIBERADO"; echo "TUDO FIM"; exit 1; }
[ -f tools/.PARAR_MEMORIA ] && { echo "ALERTA DE MEMÓRIA (tools/.PARAR_MEMORIA) — parado"; echo "TUDO FIM"; exit 1; }
mkdir tools/.trava_unity || { echo "PARADO: trava do Unity ocupada ($(cat tools/.trava_unity/dono.txt 2>/dev/null))"; echo "TUDO FIM"; exit 1; }
echo "item 03 lote 03/12 BUILD LIMPA $(date +%H:%M)" > tools/.trava_unity/dono.txt
# 1) lista de arquivos de HOJE, com o editor aberto (LEI feedback-build-cidade-atual: "arquivos dependentes: N>0", senão parar)
cp tools/web/dependencias.txt tools/web/dependencias_anterior.txt
DEP=$(timeout 900 bash tools/rs.sh web_medir.cs 840 | grep -o "arquivos dependentes: [0-9]*"); echo "$(date +%T) $DEP"
N=$(echo "$DEP" | tr -dc 0-9); [ -n "$N" ] && [ "$N" -gt 0 ] || { echo "PARADO: web_medir não deu a lista (editor fechado/em Play?)"; rm -f tools/.trava_unity/dono.txt; rmdir tools/.trava_unity; echo "TUDO FIM"; exit 1; }
python tools/web/unir_dependencias.py
# 2) fechar o editor (só se nenhuma cena estiver suja) — o batch da cópia não roda com ele aberto
echo "$(date +%T) fechando editor: $(timeout 60 bash tools/rs.sh o12c_sair_se_limpo.cs 30 | grep -o '"result":"[^"]*"')"
for i in $(seq 1 40); do tasklist | grep -q "^Unity.exe" || break; sleep 3; done
tasklist | grep -q "^Unity.exe" && { echo "PARADO: o editor não fechou (cena suja?). Nunca matar Unity de outra sessão."; rm -f tools/.trava_unity/dono.txt; rmdir tools/.trava_unity; echo "TUDO FIM"; exit 1; }
# 3) ProjectSettings do original = HEAD + bloco do ícone (LEI editor-salva-projectsettings)
python "$D/limpar_ps_b19.py"
# 4) sincronizar + compilar limpo + conferências
bash "$P/build_limpa.sh"; echo "build_limpa saiu com código $?"
rm -f tools/.trava_unity/dono.txt; rmdir tools/.trava_unity; echo "$(date +%T) TUDO FIM"
