#!/bin/bash
# t02 — rodada14_montar (15/11): PROVA no Play do MONTAR na BMX aprovado (pose_montar_bmx = montar_bmx_TENIS1311, rodada6_parado).
# Pré-requisito: rodada6_parado/aplicar.sh já rodado (JSON em Resources) e um Play NOVO aberto depois dele, com a cidade carregada
# (o JSON da pose só é lido no Play novo; a prova sai INVÁLIDA se o Resources não for a TENIS1311).
# Roda ue/rs/t02_prova_montar.cs DENTRO do Play: monta 2 vezes e mede quadro a quadro (sola×chão, corpo×BMX na malha, mão×manopla,
# pé×pedal, perna×tubo/selim, estalo, joelho/cotovelo) + 4 fotos. Não entra/sai do Play, não grava .cs, não troca o save.
# Uso (o coordenador, com a trava do Unity): bash agentes_12-11/t02_manobras_bike1/rodada14_montar/prova.sh
cd "D:/Pipa Verse/Pipa-Verse/tools" || exit 1
D=agentes_12-11/t02_manobras_bike1/rodada14_montar
echo "== modo livre + fechar diálogo"
bash rs.sh db_modo_livre.cs 50
r=$(bash rs.sh fechar_dialogo.cs 50); echo "$r"
if [[ "$r" == *"aberto=True"* ]]; then echo "ABORTADA: diálogo continua aberto"; exit 2; fi
rm -f $D/play_montar_pronto.txt
bash rs.sh t02_prova_montar.cs 60
for i in $(seq 1 48); do [ -f $D/play_montar_pronto.txt ] && break; sleep 10; done
[ -f $D/play_montar_pronto.txt ] || { echo "T02_MONTAR=FALHOU (a prova não terminou em 8 min)"; exit 3; }
echo "== quadros com algo DENTRO ou falha (primeiros 40)"
grep -a "== MONTAGEM\|montagem [12]:\|peças da BMX\|!!\|\[foto" $D/play_montar.txt | head -20
grep -a " q[0-9]* M[12] " $D/play_montar.txt | grep -av "dentro: nada" | head -40
echo "== resumo"
cat $D/play_montar_pronto.txt
ls -la $D/fotos/
grep -a "^T02_MONTAR=" $D/play_montar_pronto.txt
