#!/bin/bash
# t27 rodada6 — PROVA 6 (Play JÁ aberto, cidade carregada). Não entra/sai do Play, nada a aplicar.
# = prova5 com a câmera FORÇADA em terceira pessoa (a Fase F rodou em primeira pessoa: distCamJog 1,3 m) e a vista por 100 raios.
cd "D:/Pipa Verse/Pipa-Verse/tools" || exit 1
R=agentes_12-11/t27_noite/rodada6/prova6_resumo.txt; rm -f "$R"
bash rs.sh db_modo_livre.cs 50
r=$(bash rs.sh fechar_dialogo.cs 50); echo "$r"
[[ "$r" == *"aberto=True"* ]] && { echo "ABORTADO: diálogo continua aberto"; exit 1; }
sleep 3
bash rs.sh t27_prova6.cs 60
for k in $(seq 1 16); do grep -q "^FIM" "$R" 2>/dev/null && break; sleep 10; done
cat "$R"
grep -c "PRIMEIRA_PESSOA\|CAMERA_PRESA\|CAMERA_COLADA\|VISTA_INVALIDA" "$R" && echo "ATENÇÃO: foto com câmera presa ou sem cidade = inválida"
ls -la agentes_12-11/t27_noite/fotos/t27_v6_*
