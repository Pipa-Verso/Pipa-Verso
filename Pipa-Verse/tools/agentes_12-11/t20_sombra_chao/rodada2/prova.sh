#!/bin/bash
# t20_sombra_chao — prova 2 (rodada 2, 12/11). Play JÁ aberto com a cidade carregada; não entra/sai do Play. Rodar a partir de qualquer pasta.
cd "D:/Pipa Verse/Pipa-Verse/tools" || exit 1
bash rs.sh db_modo_livre.cs 50
r=$(bash rs.sh fechar_dialogo.cs 50); echo "$r"
if [[ "$r" == *"aberto=True"* ]]; then echo "ABORTADO: a fala do Digo continua aberta"; exit 1; fi
bash rs.sh t20_prova2.cs 60
sleep 40
cat "agentes_12-11/t20_sombra_chao/fotos/prova2.txt"
