#!/bin/bash
# t35 — prova 4 (rodada 4, 13/11). Play NOVO, aberto DEPOIS do aplicar.sh, com a cidade carregada; não entra/sai do Play.
cd "D:/Pipa Verse/Pipa-Verse/tools" || exit 1
bash rs.sh db_modo_livre.cs 50
r=$(bash rs.sh fechar_dialogo.cs 50); echo "$r"
if [[ "$r" == *"aberto=True"* ]]; then echo "ABORTADO: a fala do Digo continua aberta"; exit 1; fi
bash rs.sh t35_prova4.cs 60
sleep 80
cat "agentes_12-11/t35_cerca/prova4.txt"
