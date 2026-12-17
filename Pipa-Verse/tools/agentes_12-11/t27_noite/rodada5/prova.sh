#!/bin/bash
# t27 rodada5 — PROVA 5 (Play JÁ aberto, cidade carregada). Não entra/sai do Play, nada a aplicar.
# Prédio de 18–42 m perto do Centro (a cidade cabe no corte de 115 m do Horizonte), cartão escondido, cada foto diz VISTA OK/INVALIDA.
cd "D:/Pipa Verse/Pipa-Verse/tools" || exit 1
R=agentes_12-11/t27_noite/rodada5/prova5_resumo.txt; rm -f "$R"
bash rs.sh db_modo_livre.cs 50
r=$(bash rs.sh fechar_dialogo.cs 50); echo "$r"
[[ "$r" == *"aberto=True"* ]] && { echo "ABORTADO: diálogo continua aberto"; exit 1; }
sleep 3
bash rs.sh t27_prova5.cs 60
for k in $(seq 1 16); do grep -q "^FIM" "$R" 2>/dev/null && break; sleep 10; done
cat "$R"
grep -c "CAMERA_PRESA\|VISTA_INVALIDA" "$R" && echo "ATENÇÃO: foto com câmera presa ou sem cidade = inválida"
ls -la agentes_12-11/t27_noite/fotos/t27_v5_*
