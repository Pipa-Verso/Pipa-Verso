#!/bin/bash
# t31 rodada 2 — peças da BMX pelo nome-base (Bicicleta.cs + Bike/GuidaoBike.cs). O coordenador roda com a trava do Unity e o editor
# FORA do Play. Relê os 2 arquivos de Assets na hora, guarda cópia em rodada2/antes/, confere que os 3 trechos batem 1 vez cada e só
# então grava (edição mínima, mantém BOM e fim de linha). Depois espera compilar e conta error CS; erro nos meus arquivos = desfaz.
cd "D:/Pipa Verse/Pipa-Verse/tools" || exit 1
T=agentes_12-11/t31_manobras_bike2/rodada2; A=../PipaVerse-Unity63/Assets/PipaVerse/Scripts
r=$(bash rs.sh so_play.cs 50); echo "$r" | grep -o 'play=[A-Za-z]* compilando=[A-Za-z]*'
[[ "$r" == *"play=False"* && "$r" == *"compilando=False"* ]] || { echo "NAO: editor em Play/compilando"; exit 1; }
mkdir agentes_12-11/travas/Bicicleta.cs || { echo "Bicicleta.cs travado por outro"; exit 1; }
mkdir agentes_12-11/travas/GuidaoBike.cs || { rmdir agentes_12-11/travas/Bicicleta.cs; echo "GuidaoBike.cs travado por outro"; exit 1; }
solta() { rmdir agentes_12-11/travas/GuidaoBike.cs agentes_12-11/travas/Bicicleta.cs 2>/dev/null; }
h=$(date +%H%M); mkdir -p $T/antes
cp $A/Bicicleta.cs $T/antes/Bicicleta_$h.cs; cp $A/Bike/GuidaoBike.cs $T/antes/GuidaoBike_$h.cs
python $T/patch_pecas.py conferir $A || { solta; echo "NAO: trecho não bate (arquivo mudou?) — nada gravado"; exit 1; }
r=$(bash rs.sh so_play.cs 50); [[ "$r" == *"play=False"* ]] || { solta; echo "NAO: entrou em Play — nada gravado"; exit 1; }
L="$LOCALAPPDATA/Unity/Editor/Editor.log"; n0=$(wc -l < "$L")
python $T/patch_pecas.py aplicar $A || { solta; echo "falhou ao gravar"; exit 1; }
solta
echo "APLICADO $(date +%T) — compilando..."
bash rs.sh estado.cs 120 | grep -o 'play=[A-Za-z]* compilando=[A-Za-z]*'
for i in $(seq 1 45); do s=$(bash rs.sh so_play.cs 50 | grep -o 'compilando=[A-Za-z]*'); echo "$s"; [[ "$s" == "compilando=False" ]] && break; sleep 4; done
tail -n +$n0 "$L" | grep "error CS" | head -10
nmeu=$(tail -n +$n0 "$L" | grep "error CS" | grep -c "Bicicleta.cs\|GuidaoBike.cs")
echo "erros CS: $(tail -n +$n0 "$L" | grep -c 'error CS') (nos meus arquivos: $nmeu)"
if [ "$nmeu" != "0" ]; then echo "ERRO MEU -> desfazendo"; bash $T/desfazer.sh; exit 1; fi
echo "OK. Prova: bash $T/prova.sh  (a t31_prova2 escreve 'GuidaoBike achou N de 9' por bike; esperado 9 de 9 nas 4 cores)"
