#!/bin/bash
# t02 — rodada16_montar (16/11): a MESMA prova do montar da rodada14 (2 montagens, quadro a quadro, mesma BMX, mesmo ponto, mesmos limites),
# com o medidor corrigido (ue/rs/t02_prova_montar16.cs, gerado por gerar_prova16.py): malha aberta (Frameset/Bars/Stem/Forks) pela face mais
# perto em vez da paridade; pé de apoio fora de q26–q32 (pose aprovada sem pé no chão); roupa do vértice dentro, ossos e IK das mãos no log.
# Pré-requisito: rodada16_montar/aplicar.sh rodado e um Play NOVO aberto depois dele, com a cidade carregada (código novo só vale no Play novo).
# Não entra/sai do Play, não grava .cs, não troca o save. Uso (o coordenador, com a trava do Unity):
#   bash agentes_12-11/t02_manobras_bike1/rodada16_montar/prova.sh
cd "D:/Pipa Verse/Pipa-Verse/tools" || exit 1
D=agentes_12-11/t02_manobras_bike1/rodada16_montar
echo "== modo livre + fechar diálogo"
bash rs.sh db_modo_livre.cs 50
r=$(bash rs.sh fechar_dialogo.cs 50); echo "$r"
if [[ "$r" == *"aberto=True"* ]]; then echo "ABORTADA: diálogo continua aberto"; exit 2; fi
rm -f $D/play_montar_pronto.txt
bash rs.sh t02_prova_montar16.cs 60
for i in $(seq 1 48); do [ -f $D/play_montar_pronto.txt ] && break; sleep 10; done
[ -f $D/play_montar_pronto.txt ] || { echo "T02_MONTAR=FALHOU (a prova não terminou em 8 min)"; exit 3; }
echo "== cabeçalho (peças abertas, ossos do avatar)"
grep -a "== MONTAGEM\|montagem [12]:\|peças da BMX\|ossos do avatar\|!!\|\[foto" $D/play_montar.txt | head -20
echo "== quadros com algo DENTRO (primeiros 40)"
grep -a " q[0-9]* M[12] " $D/play_montar.txt | grep -av "dentro: nada" | head -40
echo "== resumo"
cat $D/play_montar_pronto.txt
ls -la $D/fotos/
grep -a "^T02_MONTAR=" $D/play_montar_pronto.txt
