#!/bin/bash
# t17_andar — prova2 (rodada 2). Play JÁ aberto com a cidade carregada; não entra/sai do Play, não grava .cs, não troca o save.
cd "D:/Pipa Verse/Pipa-Verse/tools" || exit 1
echo "== modo livre + fechar diálogo"
bash rs.sh db_modo_livre.cs 50
r=$(bash rs.sh fechar_dialogo.cs 50); echo "$r"
if [[ "$r" == *"aberto=True"* ]]; then echo "ABORTADA: diálogo continua aberto"; exit 2; fi
bash rs.sh t17_prova2.cs 60
# 4 trechos (~32 s de jogo com relógio 1/60 ≈ 2,5 min de relógio)
for i in $(seq 1 40); do grep -q "^fim:" agentes_12-11/t17_andar/rodada2/prova2_resumo.txt 2>/dev/null && break; sleep 10; done
cat agentes_12-11/t17_andar/rodada2/prova2_resumo.txt
