#!/bin/bash
# t17 rodada14 — COMPARAÇÃO dos clipes NOVO × NOVO sem IK × ANTES (tools/ue/rs/t17_prova_clipes14.cs = a da rodada 13 com o lugar só
# num círculo plano de 1,5 m — tenta o jogador, a calçada da corrida (4,00; 0,16; 74,50), a da prova 8 e a grade até 60 m — e o avatar
# VISÍVEL na medida). Usa as cópias de ANTES que o rodada13_clipes/aplicar.sh já pôs em Assets/PipaVerse/Animacoes/t17_comparar (ainda lá).
# Play da cidade aberto, com a trava; não grava nada. Saída: prova_compara_resumo.txt, T17_COMPARA= e T17_PIORES=.
# Depois (fora do Play): bash ../rodada13_clipes/aplicar.sh limpar ; para cada clipe em T17_PIORES: bash ../rodada13_clipes/aplicar.sh desfazer <nome>
cd "D:/Pipa Verse/Pipa-Verse/tools" || exit 1
P=agentes_12-11/t17_andar/rodada14_clipes; RK=$P/prova_compara_resumo.txt
ls ../PipaVerse-Unity63/Assets/PipaVerse/Animacoes/t17_comparar/*_antes.anim >/dev/null 2>&1 || echo "AVISO: sem as cópias de ANTES (bash agentes_12-11/t17_andar/rodada13_clipes/aplicar.sh, fora do Play)"
rm -f "$RK" $P/med_clipe_*.txt
bash rs.sh db_modo_livre.cs 50
r=$(bash rs.sh fechar_dialogo.cs 50); echo "$r"; [[ "$r" == *"aberto=True"* ]] && { echo "ABORTADO: diálogo aberto"; exit 2; }
sleep 3
bash rs.sh t17_prova_clipes14.cs 120
for k in $(seq 1 90); do grep -q "^FIM" "$RK" 2>/dev/null && break; sleep 5; done
cat "$RK"; grep -q "^FIM" "$RK" || { echo "COMPARAÇÃO NÃO TERMINOU"; exit 3; }
grep "^T17_COMPARA=\|^T17_PIORES=" "$RK"
