#!/bin/bash
# t17 rodada14 — DIAGNÓSTICO da sola −20 mm (Play da cidade aberto, com a trava; não grava nada; rodar ANTES do aplicar.sh e ANTES de
# qualquer prova com escada no mesmo Play). tools/ue/rs/t17_prova_sola14.cs: chão plano, parado → andando com IK → andando SEM IK →
# parado; sola de cada malha do avatar VISÍVEL × malha visível e × colisor, estado do PesNoChao, PoseAtiva, fotos na altura do pé.
# Saída: prova_sola_resumo.txt com T17_SOLA=MEDIDOR|REAL_CLIPE|REAL_IK_DESLIGADO|OK e TORNOZELO_APOIO_CLIPE=<m>; med_sola.txt; fotos/.
cd "D:/Pipa Verse/Pipa-Verse/tools" || exit 1
P=agentes_12-11/t17_andar/rodada14_sola; R=$P/prova_sola_resumo.txt
rm -f "$R" $P/med_sola.txt
bash rs.sh db_modo_livre.cs 50
r=$(bash rs.sh fechar_dialogo.cs 50); echo "$r"; [[ "$r" == *"aberto=True"* ]] && { echo "ABORTADO: diálogo aberto"; exit 2; }
sleep 3
bash rs.sh t17_prova_sola14.cs 120
for k in $(seq 1 40); do grep -q "^FIM" "$R" 2>/dev/null && break; sleep 5; done
cat "$R"; grep -q "^FIM" "$R" || { echo "DIAGNÓSTICO NÃO TERMINOU"; exit 3; }
grep "^T17_SOLA=\|^TORNOZELO_APOIO_CLIPE=" "$R"
