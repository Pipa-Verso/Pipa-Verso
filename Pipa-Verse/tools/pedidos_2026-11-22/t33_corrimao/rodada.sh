#!/bin/bash
# 22/11/2026 (T33): entra no Play da cidade (por setores, Continuar sem gravar, mundo livre) e roda a prova do grind básico.
# Precisa da trava do Unity (quem chama pega e solta). Uso: rodada.sh [semplay] ["alvo1|alvo2"]
R="D:/Pipa Verse/Pipa-Verse"; T="$R/tools"; RS="$T/ue/rs"; EV="$R/production/qa/evidence/pedidos_2026-11-22/t33_corrimao"
cd "$T"
rs() { timeout $(( ${2:-60} + 40 )) bash rs.sh "$1" "${2:-60}" 2>&1 | grep -o '"result":"[^"]*"\|"error":"[^"]*"\|error CS[^"]*' | head -3; }
ALVOS="${2:-Lojas_Rodas/PF_pista_skate_vila/Grind/Grind_rail_flatbar|Lojas_Rodas/PF_pista_skate_vila/Grind/Grind_ledge_Ledge_y0|Lojas_Rodas/PF_pista_skate_vila/Grind/Grind_rail_funbox_rail|Lojas_Rodas/PF_pista_skate_vila/Grind/Grind_corrimao_escada_corrimao|Grind_Cidade/Grind_rail_Entrada_Escadaria_1_corrimao_a_87|Grind_Cidade/Grind_rail_Entrada_Norte_Escada_O_corrimao_dir_69|Grind_Cidade/Grind_rail_Ponte_B2_B3_1}"
echo "== $(date +%T)"
if [ "$1" != "semplay" ]; then
rs sem_gravar.cs 30
rs play_on.cs 30; sleep 25
for i in $(seq 1 20); do r=$(rs so_play.cs 20); echo "$r" | grep -q "play=True" && break; sleep 5; done; echo "play: $r"
rs fundo_on.cs 30; sleep 3
for i in $(seq 1 30); do r=$(rs db_entrar_cidade.cs 40); echo "$r" | grep -q "jogo=True" && break; sleep 8; done; echo "cidade: $r"
sleep 15; rs continuar_sem_gravar.cs 40; sleep 25; rs fundo_on.cs 30; rs db_modo_livre.cs 40; sleep 8; rs db_modo_livre.cs 40; sleep 10
fi
rs db_modo_livre.cs 40; sleep 2
sed "s#@ARG@#$ALVOS#g" "$RS/t33_corrimao_prova.cs" > "$RS/t33tmp_prova.cs"; rs t33tmp_prova.cs 60
for i in $(seq 1 60); do [ -f "$EV/t33_pronto.txt" ] && break; sleep 10; done
cat "$EV/t33_prova.txt"
echo "== fim $(date +%T)"
