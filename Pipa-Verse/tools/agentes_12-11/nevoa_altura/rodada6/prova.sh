#!/bin/bash
# nevoa_altura RODADA 6 — PROVA (Play JÁ aberto com a cidade carregada; não entra/sai do Play, não grava .cs, não troca o save). ~70 s.
# Câmera FORÇADA em terceira pessoa (a Fase F rodou toda em primeira pessoa) e devolvida no fim. Rua antes/depois (tem que dar IGUAL: farClip 115,
# névoa até 108) e telhado do T3_Recepcao (100 m) antes/depois, A/B pela chave Horizonte.AlturaLigada no mesmo Play; vista por 100 raios.
cd "D:/Pipa Verse/Pipa-Verse/tools" || exit 1
P=agentes_12-11/nevoa_altura/rodada6; R=$P/prova6_resumo.txt; mkdir -p $P/fotos; rm -f "$R" $P/fotos/nevoa6_*.png
r=$(bash rs.sh so_play.cs 50); [[ "$r" == *"play=True"* ]] || { echo "ABORTADO: o editor não está em Play"; exit 1; }
bash rs.sh db_modo_livre.cs 50 >/dev/null
r=$(bash rs.sh fechar_dialogo.cs 50); [[ "$r" == *"aberto=True"* ]] && { echo "ABORTADO: diálogo continua aberto"; exit 1; }
sleep 3
bash rs.sh nevoa_prova6.cs 60 | grep -o '"result":"[^"]*"\|rror[^"]*' | head -3
for k in $(seq 1 16); do grep -q "^FIM" "$R" 2>/dev/null && break; sleep 6; done
cat "$R"
echo "---- conferência automática"
grep -q "^FIM" "$R" || echo "FALHOU: a prova não terminou"
grep -q "ATÉ 25 m IGUAL À RUA" "$R" && echo "CHÃO: tabela igual até 25 m" || echo "CHÃO: ERRO (mudou abaixo de 25 m) — chamar nevoa_altura"
grep -c "PRIMEIRA_PESSOA\|CAMERA_PRESA\|CAMERA_COLADA" "$R" | xargs -I{} echo "fotos com câmera inválida: {} (tem que ser 0)"
grep -A1 "^\[rua_" "$R" | grep -o "farClip [0-9.,]* m\|névoa ligada Linear [0-9.,–]* m" | sort | uniq -c
grep -A6 "^\[topo_antes" "$R" | grep -q "SEM CIDADE" && echo "TELHADO ANTES: SEM CIDADE (esperado: é o defeito)" || echo "TELHADO ANTES: tinha cidade (?)"
grep -A6 "^\[topo_depois" "$R" | grep -q "VISTA OK" && echo "TELHADO DEPOIS: VISTA OK" || echo "TELHADO DEPOIS: SEM CIDADE — chamar nevoa_altura"
ls -la $P/fotos/nevoa6_*.png
