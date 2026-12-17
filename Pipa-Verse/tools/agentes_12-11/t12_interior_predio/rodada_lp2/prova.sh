#!/bin/bash
# t12 — prova nos prédios LOW POLY (rodada LP2, 16/11/2026: medidor corrigido/diagnóstico; ver cabeçalho de tools/ue/rs/t12_prova_lp2.cs). Play JÁ aberto com a cidade carregada (não entra/sai do Play, não grava .cs,
# não troca o save, sem trava nova: quem chama já está com a trava da Fase B). ~5 min. Resultado: última linha T12_LP=PASSOU|FALHOU.
cd "D:/Pipa Verse/Pipa-Verse/tools" || exit 1
R="agentes_12-11/t12_interior_predio/rodada_lp2/registro.txt"
res() { echo "$1" | grep -o "\"result\":\"[^\"]*\"\|\"error\":\"[^\"]*\"\|\"message\":\"[^U][^\"]*\"" | head -3; }
r=$(bash rs.sh so_play.cs 50); res "$r"
if [[ "$r" != *"play=True"* ]]; then echo "ABORTADO: o editor não está em Play (esta prova roda dentro de um Play com a cidade carregada)"; echo "T12_LP=FALHOU (não rodou: fora do Play)"; exit 1; fi
r=$(bash rs.sh db_modo_livre.cs 50); res "$r"
r=$(bash rs.sh fechar_dialogo.cs 50); res "$r"
if [[ "$r" == *"aberto=True"* ]]; then echo "ABORTADO: a fala continua aberta"; echo "T12_LP=FALHOU (não rodou: diálogo aberto)"; exit 1; fi
rm -f "$R"
r=$(bash rs.sh t12_prova_lp2.cs 60); res "$r"
if [[ "$r" == *"ABORTADO"* || "$r" == *"fora do Play"* || "$r" == *"sem Jogo"* ]]; then cat "$R" 2>/dev/null; echo "T12_LP=FALHOU (não rodou)"; exit 1; fi
for i in $(seq 1 60); do sleep 10; grep -q "^.\{9\}FIM\|ABORTADO" "$R" 2>/dev/null && break; done
cat "$R"
grep -q "T12_LP=" "$R" || echo "T12_LP=FALHOU (a prova não terminou em 10 min — ver $R)"
grep -o "T12_LP=[A-Z]*.*" "$R" | tail -1
