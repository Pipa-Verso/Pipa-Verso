#!/bin/bash
# t32 rodada4 — PROVA 4 (Play JÁ aberto; shader v3 JÁ aplicado na Fase D — nada a aplicar). Só falta a LUA, que nas Fases C e D ficou
# atrás de um prédio do Centro porque o tel.sh do meu prova.sh tinha a sintaxe errada. Teleporte certo para o Campão (céu aberto).
cd "D:/Pipa Verse/Pipa-Verse/tools" || exit 1
bash rs.sh db_modo_livre.cs 50
bash tel.sh "pos 771;0.3;40"
sleep 10
bash rs.sh fechar_dialogo.cs 50 | tee /tmp/t32_dlg.txt
grep -q 'aberto=True' /tmp/t32_dlg.txt && { echo "ABORTADO: diálogo continua aberto"; exit 1; }
bash tel.sh "" | tee /tmp/t32_est.txt
grep -q 'dialogo=True' /tmp/t32_est.txt && { echo "ABORTADO: diálogo aberto"; exit 1; }
bash rs.sh t32_prova4.cs 60
sleep 50
cat agentes_12-11/t32_sol_lua/rodada4/prova4.txt
ls -la agentes_12-11/t32_sol_lua/rodada4/fotos/
