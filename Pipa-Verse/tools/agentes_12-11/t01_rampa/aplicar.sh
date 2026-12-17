#!/bin/bash
# t01: aplica a lateral fechada (fora do Play), com a trava do Unity já pega
cd "D:/Pipa Verse/Pipa-Verse/tools"
sed "s#@ARG@#aplicar#" agentes_12-11/t01_rampa/t01_fechar_lateral.cs > ue/rs/t01_aplicar.cs
r=$(bash rs.sh so_play.cs 50); [[ "$r" == *"play=False"* ]] || { echo "em play: $r"; exit 1; }
timeout 400 bash rs.sh t01_aplicar.cs 360 > agentes_12-11/t01_rampa/aplicar.txt 2>&1
python agentes_12-11/t01_rampa/res.py agentes_12-11/t01_rampa/aplicar.txt | sed 's/\r\n/\n/g'
