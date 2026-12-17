#!/bin/bash
# t32 rodada2 — PROVA (Play JÁ aberto, cidade carregada; depois do aplicar.sh). Não entra/sai do Play.
cd "D:/Pipa Verse/Pipa-Verse/tools" || exit 1
bash rs.sh db_modo_livre.cs 50
bash rs.sh fechar_dialogo.cs 50 | tee /tmp/t32_dlg.txt
grep -q 'aberto=True' /tmp/t32_dlg.txt && { echo "ABORTADO: diálogo continua aberto"; exit 1; }
bash tel.sh pos "830.7;0.3;451"      # chão seco: calçada do Campão ao lado do Poste_contorno_05 (fora do lago)
sleep 8
bash rs.sh t32_prova2.cs 60
sleep 40
cat agentes_12-11/t32_sol_lua/rodada2/prova2.txt
ls -la agentes_12-11/t32_sol_lua/rodada2/fotos/
