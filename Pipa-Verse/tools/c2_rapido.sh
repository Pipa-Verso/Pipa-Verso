#!/bin/bash
# 17/10/2026: faz a 2.2 (clássica azul e branca) e a 2.3 (estrela + raio, nome Relâmpago) pelos ganchos, para testar as missões seguintes.
T=t2.sh
bash $T "iniciar 2.2:0"; sleep 8
for a in avancar avancar avancar; do bash $T $a; sleep 1.5; done
for e in 0 0 1 4 2 1 0 0; do bash $T "escolher $e"; sleep 1.5; done
bash $T avancar; sleep 1.5; bash $T "regua 0.2"; sleep 2.5; bash $T "regua -0.4"; sleep 2.5
bash $T "interagir cortar"; bash $T "segurar 1"; sleep 2.2; bash $T "segurar 0"
bash $T "interagir amarrar"; bash $T "segurar 1"; sleep 2.7; bash $T "segurar 0"; sleep 1
for k in 1 2 3 4; do bash $T "interagir ponta $k de"; sleep 1; done
bash $T "regua 0.3"; sleep 2.5; bash $T "interagir cortar o papel"; bash $T "segurar 1"; sleep 2; bash $T "segurar 0"; sleep 1
bash $T "segurar 3.0"; bash $T "interagir cola"; sleep 4
bash $T "interagir perna de cima"; sleep 1; bash $T "interagir perna de baixo"; sleep 2; bash $T avancar; sleep 1.5
bash $T "interagir tiras da rabiola"; bash $T "segurar 1"; sleep 2.8; bash $T "segurar 0"; sleep 2; bash $T avancar; sleep 4
for a in avancar avancar avancar; do bash $T $a; sleep 1.5; done; sleep 2
s(){ sed "s#@ARG@#$1#" ue/rs/simb_teste.cs > ue/rs/simb_tmp.cs; sh rs.sh simb_tmp.cs 30 | tail -1 | grep -o '"result":"[^"]*"'; }
s dois; sleep 1; s concluir; sleep 2
bash $T "interagir colar o símbolo"; bash $T "segurar 1"; sleep 2.6; bash $T "segurar 0"; sleep 1; bash $T avancar; sleep 2
sh rs.sh nome_teste.cs 30 | tail -1 | grep -o '"result":"[^"]*"'; sleep 2; bash $T avancar; sleep 1.5; bash $T avancar; sleep 3
bash $T estado
