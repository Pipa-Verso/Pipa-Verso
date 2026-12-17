#!/bin/bash
# nevoa_altura — PROVA (Play JÁ aberto com a cidade carregada; não entra/sai do Play, não grava .cs, não troca o save). ~60 s.
# Rua antes/depois (tem que dar IGUAL: farClip 115, névoa até 108) e telhado do T3_Recepcao (100 m) antes/depois, A/B pela chave
# Horizonte.AlturaLigada no mesmo Play. Fotos em nevoa_altura/fotos/nevoa_*.png, números em nevoa_altura/prova_resumo.txt.
cd "D:/Pipa Verse/Pipa-Verse/tools" || exit 1
P=agentes_12-11/nevoa_altura; R=$P/prova_resumo.txt; rm -f "$R" $P/fotos/nevoa_*.png
r=$(bash rs.sh so_play.cs 50); [[ "$r" == *"play=True"* ]] || { echo "ABORTADO: o editor não está em Play"; exit 1; }
bash rs.sh db_modo_livre.cs 50 >/dev/null
r=$(bash rs.sh fechar_dialogo.cs 50); [[ "$r" == *"aberto=True"* ]] && { echo "ABORTADO: diálogo continua aberto"; exit 1; }
sleep 3
bash rs.sh nevoa_prova.cs 60 | grep -o '"result":"[^"]*"\|rror[^"]*' | head -3
for k in $(seq 1 14); do grep -q "^FIM" "$R" 2>/dev/null && break; sleep 6; done
cat "$R"
echo "---- conferência automática"
grep -q "^FIM" "$R" || echo "FALHOU: a prova não terminou"
grep -c "CAMERA_PRESA\|NADA (sem chão" "$R" | xargs -I{} echo "fotos com câmera presa/sem chão: {}"
grep -A1 "^\[rua_" "$R" | grep -o "farClip [0-9.,]* m\|névoa ligada Linear [0-9.,–]* m" | sort | uniq -c
grep -A6 "^\[topo_depois" "$R" | grep -q "VISTA OK" && echo "TELHADO DEPOIS: VISTA OK" || echo "TELHADO DEPOIS: SEM CIDADE — chamar nevoa_altura"
ls -la $P/fotos/nevoa_*.png
