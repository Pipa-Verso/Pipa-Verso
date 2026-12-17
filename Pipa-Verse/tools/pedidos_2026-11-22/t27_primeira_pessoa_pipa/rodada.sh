#!/bin/bash
# 22/11/2026 (T27): uma rodada de prova da primeira pessoa empinando, no Play por setores (cidade pelo Continuar, sem gravar).
# Uso: bash rodada.sh antes|depois   — precisa da trava do Unity (quem chama pega e solta). Teclas/mouse reais (Input System).
N="$1"; R="D:/Pipa Verse/Pipa-Verse"; T="$R/tools"; RS="$T/ue/rs"; W="$T/pedidos_2026-11-22/t27_primeira_pessoa_pipa"; M="$W/medidas"
E="$R/production/qa/evidence/pedidos_2026-11-22/t27_primeira_pessoa_pipa"; FOT="$T/historia/cap2/missao/fotos"; mkdir -p "$M" "$E"
cd "$T"
rs() { timeout $(( ${2:-60} + 40 )) bash rs.sh "$1" "${2:-60}" 2>&1 | grep -o '"result":"[^"]*"\|"error":"[^"]*"\|error CS[^"]*' | head -3; }
arg() { sed "s#@ARG@#$2#g" "$RS/$1.cs" > "$RS/t27pptmp_$1.cs"; rs "t27pptmp_$1.cs" "${3:-60}"; }
seg() { arg t2p_entrada "$1"; sleep "$(python -c "print(float('$1'.split()[0])+0.6)")"; }
cap() { arg cap_tela "t27pp_$1" 30 > /dev/null; sleep 2; cp "$FOT/t27pp_$1.png" "$E/$1.png" 2>/dev/null; arg t27pp_prova estado 30 | sed "s/^/  [$1] /"; }
echo "== $N $(date +%T)"
if [ "$2" != "jaemplay" ]; then
rs sem_gravar.cs 30
rs play_on.cs 30; sleep 25
for i in $(seq 1 20); do r=$(rs so_play.cs 20); echo "$r" | grep -q "play=True" && break; sleep 5; done; echo "play: $r"
rs fundo_on.cs 30; sleep 3
for i in $(seq 1 30); do r=$(rs db_entrar_cidade.cs 40); echo "$r" | grep -q "jogo=True" && break; sleep 8; done; echo "cidade: $r"
sleep 15; rs continuar_sem_gravar.cs 40; sleep 25; rs fundo_on.cs 30; rs db_modo_livre.cs 40; sleep 8; rs db_modo_livre.cs 40; sleep 8
fi
[ -n "$TP" ] && { arg t27pp_tp "$TP" 30; sleep 6; }
arg t27pp_prova fp 30
for t in 1 2 3 4; do arg t27pp_prova estado 30 | grep -q "pipa=Voando" && break; seg "0.3 F"; sleep 3; arg t27pp_prova estado 30 | grep -q "pipa=Voando" && break; echo "F de novo"; sleep 3; done
cap "${N}_01_soltou"
# subir: toques de dar linha (botão direito) — a pipa sobe aos poucos
arg t27pp_prova "vigia 150 ${N}_voo" 30
for k in 1 2 3 4 5 6 7 8; do seg "0.5 mouseR"; sleep 2; done
cap "${N}_02_subindo"
for k in 1 2 3 4 5 6 7 8; do seg "0.5 mouseR"; sleep 2; done
cap "${N}_03_alta"
# direção: mouse para a direita / esquerda (guia a pipa)
seg "2.5 dx:25"; cap "${N}_04_direita"
seg "3 dx:-25"; cap "${N}_05_esquerda"
# puxar (botão esquerdo) e recolher um pouco (Z)
seg "2 mouseL"; cap "${N}_06_puxou"
seg "1 Z"; cap "${N}_07_recolheu"
# olhar ao redor com as setas e soltar: a câmera volta para a pipa
seg "1.2 LeftArrow UpArrow"; cap "${N}_08_setas"
sleep 3; cap "${N}_09_voltou"
sleep 8; arg t27pp_prova "ler ${N}_voo" 30 | head -c 400; echo
cp "$M/${N}_voo.txt" "$E/${N}_voo.txt" 2>/dev/null
echo "== fim $N $(date +%T)"
