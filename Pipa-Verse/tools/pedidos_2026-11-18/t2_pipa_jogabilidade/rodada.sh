#!/bin/bash
# 18/11/2026 (T2): uma rodada de prova no Play (cidade pelo Continuar, sem gravar). Uso: bash rodada.sh antes|depois
# Precisa da trava do Unity (quem chama pega e solta). Joga com as teclas/mouse de verdade (Input System, a9_segura).
N="$1"; R="D:/Pipa Verse/Pipa-Verse"; T="$R/tools"; RS="$T/ue/rs"; W="$T/pedidos_2026-11-18/t2_pipa_jogabilidade"; M="$W/medidas"; mkdir -p "$M"
cd "$T"
rs() { timeout $(( ${2:-60} + 40 )) bash rs.sh "$1" "${2:-60}" 2>&1 | grep -o '"result":"[^"]*"\|"error":"[^"]*"\|error CS[^"]*' | head -3; }
arg() { sed "s#@ARG@#$2#g" "$RS/$1.cs" > "$RS/t2tmp_$1.cs"; rs "t2tmp_$1.cs" "${3:-60}"; }
seg() { arg t2p_entrada "$1"; sleep "$(python -c "print(float('$1'.split()[0])+0.6)")"; }
cap() { arg cap_tela "t2_$1" 30; sleep 2; cp "$T/historia/cap2/missao/fotos/t2_$1.png" "$M/$1.png" 2>/dev/null; }
echo "== $N $(date +%T)"
rs sem_gravar.cs 30
rs play_on.cs 30; sleep 25
for i in $(seq 1 20); do r=$(rs so_play.cs 20); echo "$r" | grep -q "play=True" && break; sleep 5; done; echo "play: $r"
rs fundo_on.cs 30; sleep 3
for i in $(seq 1 30); do r=$(rs db_entrar_cidade.cs 40); echo "$r" | grep -q "jogo=True" && break; sleep 8; done; echo "cidade: $r"
sleep 15; rs continuar_sem_gravar.cs 40; sleep 25; rs fundo_on.cs 30; rs db_modo_livre.cs 40; sleep 15
arg i5_linha "fim" 30
arg i5_linha "estado" 30
# 1) F de verdade: do aperto até a pipa à vista e 10 m acima da mão (vigia 12 s)
arg t2p_vigia "12 ${N}_soltar F" 30; sleep 13
arg t2p_vigia "ler ${N}_soltar" 30 | head -c 600; echo
cap "${N}_soltou"
# 2) empinando com o mouse (direita, esquerda, puxada, dar linha) — quadros a cada 0,5 s e vigia de 14 s (fps, ms, tranco)
arg t2p_vigia "14 ${N}_empinar" 30; sleep 1
( for k in 1 2 3 4 5 6 7 8; do sleep 1.4; arg cap_tela "t2_${N}_seq$k" 20 > /dev/null; done ) &
seg "2.5 dx:25"; seg "2.5 dx:-25"; seg "2 mouseL"; seg "3 mouseR"; wait; sleep 3
for k in 1 2 3 4 5 6 7 8; do cp "$T/historia/cap2/missao/fotos/t2_${N}_seq$k.png" "$M/${N}_seq$k.png" 2>/dev/null; done
arg t2p_vigia "ler ${N}_empinar" 30 | head -c 900; echo
# 3) linhas: céu e perto, medidas no print
arg i5_linha "ceu 0.45" 30; sleep 3; arg t2p_linha "${N}_ceu" 30; sleep 3
python "$W/medir_px.py" "$M/${N}_ceu"
arg i5_linha "jog 180 6" 30; sleep 3; arg t2p_linha "${N}_jogador" 30; sleep 3
python "$W/medir_px.py" "$M/${N}_jogador"
arg i5_linha "npc 0 180 6" 30; sleep 3; arg t2p_linha "${N}_crianca" 30; sleep 3
python "$W/medir_px.py" "$M/${N}_crianca"
arg i5_linha "npc 1 150 6" 30; sleep 3; arg t2p_linha "${N}_crianca2" 30; sleep 3
python "$W/medir_px.py" "$M/${N}_crianca2"
arg i5_linha "fim" 30
rs parar_play.cs 30; sleep 8; rs so_play.cs 20
echo "== fim $N $(date +%T)"
