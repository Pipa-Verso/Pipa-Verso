#!/bin/bash
# t15 rodada 2: volta o RecolherNoite.cs de antes (só se der error CS por causa da rodada 2), editor fora do Play
cd "D:/Pipa Verse/Pipa-Verse/tools"; T=agentes_12-11/t15_npcs_noite/rodada2
r=$(bash rs.sh so_play.cs 50); [[ "$r" == *"play=False"* ]] || { echo "NAO: $r"; exit 1; }
cp $T/antes/RecolherNoite.cs ../PipaVerse-Unity63/Assets/PipaVerse/Scripts/Mundo/RecolherNoite.cs && echo DESFEITO
