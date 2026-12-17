#!/bin/bash
# t19 rodada 3 — Pedalar.cs: 1 linha (Batida: o contato logo depois de uma batida real não marca "absorveu"). Coordenador, com a trava
# do Unity e o editor FORA do Play. Relê o arquivo de Assets, guarda cópia em rodada3/antes/, confere o trecho (1 vez) e só então
# grava (mantém BOM e CRLF). Espera compilar e conta error CS; erro no Pedalar.cs = desfaz sozinho.
cd "D:/Pipa Verse/Pipa-Verse/tools" || exit 1
T=agentes_12-11/t19_bike_parede/rodada3; A=../PipaVerse-Unity63/Assets/PipaVerse/Scripts
r=$(bash rs.sh so_play.cs 50); echo "$r" | grep -o 'play=[A-Za-z]* compilando=[A-Za-z]*'
[[ "$r" == *"play=False"* && "$r" == *"compilando=False"* ]] || { echo "NAO: editor em Play/compilando"; exit 1; }
mkdir agentes_12-11/travas/Pedalar.cs || { echo "Pedalar.cs travado por outro"; exit 1; }
mkdir -p $T/antes; cp $A/Pedalar.cs $T/antes/Pedalar_$(date +%H%M).cs
python $T/patch_queda.py conferir $A || { rmdir agentes_12-11/travas/Pedalar.cs; echo "NAO: trecho não bate — nada gravado"; exit 1; }
r=$(bash rs.sh so_play.cs 50); [[ "$r" == *"play=False"* ]] || { rmdir agentes_12-11/travas/Pedalar.cs; echo "NAO: entrou em Play — nada gravado"; exit 1; }
L="$LOCALAPPDATA/Unity/Editor/Editor.log"; n0=$(wc -l < "$L")
python $T/patch_queda.py aplicar $A; ok=$?
rmdir agentes_12-11/travas/Pedalar.cs
[ $ok = 0 ] || { echo "falhou ao gravar"; exit 1; }
echo "APLICADO $(date +%T) — compilando..."
bash rs.sh estado.cs 120 | grep -o 'play=[A-Za-z]* compilando=[A-Za-z]*'
for i in $(seq 1 45); do s=$(bash rs.sh so_play.cs 50 | grep -o 'compilando=[A-Za-z]*'); echo "$s"; [[ "$s" == "compilando=False" ]] && break; sleep 4; done
tail -n +$n0 "$L" | grep "error CS" | head -10
nmeu=$(tail -n +$n0 "$L" | grep "error CS" | grep -c "Pedalar.cs")
echo "erros CS: $(tail -n +$n0 "$L" | grep -c 'error CS') (no Pedalar.cs: $nmeu)"
if [ "$nmeu" != "0" ]; then echo "ERRO MEU -> desfazendo"; bash $T/desfazer.sh; exit 1; fi
echo "OK. Prova (Play novo com a cidade): bash $T/prova.sh"
