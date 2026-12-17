#!/bin/bash
# t26 rodada 2 — PROVA (Play JÁ aberto, cidade carregada). Sem correção de código: só a prova nova. Não entra/sai do Play.
cd "D:/Pipa Verse/Pipa-Verse/tools"
R=agentes_12-11/t26_elevador/rodada2/registro2.txt
bash rs.sh db_modo_livre.cs 50
r=$(bash rs.sh fechar_dialogo.cs 50); echo "$r"
[[ "$r" == *"aberto=True"* ]] && { echo "ABORTADO: diálogo continua aberto"; exit 1; }
bash rs.sh t26_prova2.cs 60
sleep 180
for k in $(seq 1 12); do tail -1 $R 2>/dev/null | grep -q "FIM" && break; sleep 15; done
cat $R
ls -la agentes_12-11/t26_elevador/rodada2/fotos/
