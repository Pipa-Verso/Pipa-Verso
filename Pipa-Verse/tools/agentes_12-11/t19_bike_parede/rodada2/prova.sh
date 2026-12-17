#!/bin/bash
# t19_bike_parede — prova2 (rodada 2). Play JÁ aberto com a cidade carregada; não entra/sai do Play, não grava .cs, não troca o save.
cd "D:/Pipa Verse/Pipa-Verse/tools" || exit 1
echo "== modo livre + fechar diálogo"
bash rs.sh db_modo_livre.cs 50
r=$(bash rs.sh fechar_dialogo.cs 50); echo "$r"
if [[ "$r" == *"aberto=True"* ]]; then echo "ABORTADA: diálogo continua aberto"; exit 2; fi
bash rs.sh t19_prova2.cs 120
# 7 cenários (~25 s de jogo + esperas de queda; ≈ 3 min de relógio)
for i in $(seq 1 60); do grep -q "^FIM" agentes_12-11/t19_bike_parede/rodada2/prova2_resultado.txt 2>/dev/null && break; sleep 10; done
cat agentes_12-11/t19_bike_parede/rodada2/prova2_resultado.txt
