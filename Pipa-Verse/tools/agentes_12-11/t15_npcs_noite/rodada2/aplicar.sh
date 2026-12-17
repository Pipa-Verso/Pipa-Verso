#!/bin/bash
# t15 rodada 2 (coordenador, com a trava do Unity, editor FORA do Play): edição mínima no RecolherNoite.cs — o recolher da noite
# deixa de ser bloqueado pela missão da campanha (MotorHistoria.EmMissao); só congela em cena/Prólogo/diálogo/fora do jogo.
cd "D:/Pipa Verse/Pipa-Verse/tools"
T=agentes_12-11/t15_npcs_noite/rodada2; F=../PipaVerse-Unity63/Assets/PipaVerse/Scripts/Mundo/RecolherNoite.cs
r=$(bash rs.sh so_play.cs 50); [[ "$r" == *"play=False"* && "$r" == *"compilando=False"* ]] || { echo "NAO: $r"; exit 1; }
mkdir agentes_12-11/travas/RecolherNoite.cs || { echo "RecolherNoite.cs travado por outro"; exit 1; }
mkdir -p $T/antes; cp $F $T/antes/RecolherNoite.cs; cp $F $T/RecolherNoite_base.cs      # relê do disco (outro pode ter mudado)
python $T/patch_recolher.py $T/RecolherNoite_base.cs $T/RecolherNoite.cs || { rmdir agentes_12-11/travas/RecolherNoite.cs; echo "patch falhou (arquivo mudou?)"; exit 1; }
r=$(bash rs.sh so_play.cs 50); [[ "$r" == *"play=False"* ]] || { rmdir agentes_12-11/travas/RecolherNoite.cs; echo "entrou em Play"; exit 1; }
wc -c < "$LOCALAPPDATA/Unity/Editor/Editor.log" > $T/log_ini.txt
cp $T/RecolherNoite.cs $F
rmdir agentes_12-11/travas/RecolherNoite.cs
echo "APLICADO $(date +%T) — agora: bash rs.sh estado.cs 50 até compilando=False e conferir error CS no Editor.log (a partir de $(cat $T/log_ini.txt) bytes)"
