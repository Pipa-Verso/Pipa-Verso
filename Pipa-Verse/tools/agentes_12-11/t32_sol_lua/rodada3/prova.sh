#!/bin/bash
# t32 rodada3 — PROVA 3 (Play JÁ aberto, cidade carregada, depois do aplicar.sh). Não entra/sai do Play.
cd "D:/Pipa Verse/Pipa-Verse/tools" || exit 1
bash rs.sh db_modo_livre.cs 50
bash rs.sh fechar_dialogo.cs 50 | tee /tmp/t32_dlg.txt
grep -q 'aberto=True' /tmp/t32_dlg.txt && { echo "ABORTADO: diálogo continua aberto"; exit 1; }
bash tel.sh pos "771;0.3;40"         # Campão da Praça do Vento: céu aberto (a lua não fica atrás de prédio), chão seco
sleep 8
bash rs.sh t32_prova3.cs 60
sleep 45
cat agentes_12-11/t32_sol_lua/rodada3/prova3.txt
ls -la agentes_12-11/t32_sol_lua/rodada3/fotos/
