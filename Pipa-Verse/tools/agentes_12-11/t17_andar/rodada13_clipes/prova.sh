#!/bin/bash
# t17 rodada13 — Play da cidade já aberto (com a trava; não grava nada):
#  (1) COMPARAÇÃO dos clipes que falharam na rodada 12 (tools/ue/rs/t17_prova_clipes13.cs): cada um tocado NOVO, NOVO sem IK e ANTES
#      no mesmo lugar (círculo de 1,5 m plano, malha visível = colisor, fora de hall/tapete) → prova_compara_resumo.txt, linhas
#      T17_COMPARA=<clipe>:<(b) NOVO PIOR | (c) já existia | IK piora | ok> e T17_PIORES=<voltam ao de antes: bash aplicar.sh desfazer ...>
#  (2) CORRIDA COM A PIPA de novo (t17_prova_correr12.cs) depois do correrPipaApoio novo → T17_CORRER
cd "D:/Pipa Verse/Pipa-Verse/tools" || exit 1
P=agentes_12-11/t17_andar/rodada13_clipes; RK=$P/prova_compara_resumo.txt; RC=agentes_12-11/t17_andar/rodada12_clipes/prova_correr_resumo.txt
ls ../PipaVerse-Unity63/Assets/PipaVerse/Animacoes/t17_comparar/*_antes.anim >/dev/null 2>&1 || echo "AVISO: sem as cópias de ANTES (rode bash $P/aplicar.sh fora do Play) — a passada ANTES será pulada"
rm -f "$RK" $P/med_clipe_*.txt
bash rs.sh db_modo_livre.cs 50
r=$(bash rs.sh fechar_dialogo.cs 50); echo "$r"; [[ "$r" == *"aberto=True"* ]] && { echo "ABORTADO: diálogo aberto"; exit 2; }
sleep 3
echo "== (1) comparação NOVO × NOVO sem IK × ANTES =="
bash rs.sh t17_prova_clipes13.cs 120
for k in $(seq 1 90); do grep -q "^FIM" "$RK" 2>/dev/null && break; sleep 5; done
cat "$RK"; grep -q "^FIM" "$RK" || { echo "COMPARAÇÃO NÃO TERMINOU"; exit 3; }
sleep 2
echo "== (2) corrida com a pipa =="
rm -f "$RC"; bash rs.sh t17_prova_correr12.cs 90
for k in $(seq 1 30); do grep -q "^FIM" "$RC" 2>/dev/null && break; sleep 5; done
cat "$RC"; cp "$RC" $P/prova_correr_resumo.txt 2>/dev/null
grep "^T17_COMPARA=\|^T17_PIORES=" "$RK"; grep -o "^T17_CORRER=[A-Z]*" "$RC" | tail -1
echo "Depois (fora do Play): bash $P/aplicar.sh limpar   e, para cada clipe em T17_PIORES: bash $P/aplicar.sh desfazer <nome>"
