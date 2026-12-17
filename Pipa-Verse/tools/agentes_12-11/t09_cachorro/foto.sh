#!/bin/bash
# t09: bash foto.sh nome  -> print da tela do Play em t09_cachorro/fotos/nome.png
cd "D:/Pipa Verse/Pipa-Verse/tools"
sed "s#@ARG@#t09_$1#g" ue/rs/cap_tela.cs > ue/rs/cap_t09.cs; bash agentes_12-11/t09_cachorro/r.sh cap_t09.cs 60
sleep 2; cp "historia/cap2/missao/fotos/t09_$1.png" agentes_12-11/t09_cachorro/fotos/ && echo "foto $1 ok"
