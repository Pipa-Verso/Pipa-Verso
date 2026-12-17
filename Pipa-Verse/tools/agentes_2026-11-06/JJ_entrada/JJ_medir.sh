#!/bin/bash
# JJ (06/11/2026): mede a entrada na cidade no editor (1ª entrada, fotos em pontos fixos, volta ao menu, 2ª entrada).
# Uso: JJ_medir.sh <1 = como antes | 0 = depois> <rotulo> [prof]
cd "D:/Pipa Verse/Pipa-Verse/tools"; L="$LOCALAPPDATA/Unity/Editor/Editor.log"; M=agentes_2026-11-06/JJ_entrada/medicoes
r() { bash rs.sh "$@" | grep -o '"result":"[^"]*"\|"error":"[^"]*"' | cut -c1-300; }
u() { bash ue.sh "$@" | grep -o '"result":"[^"]*"\|"error":"[^"]*"' | cut -c1-300; }
echo "$1" > $M/ab.txt; r JJ_ab.cs 30; r sem_gravar.cs 30
n0=$(wc -l < "$L"); u c/menuleve/play_abertura.cs 30
for i in $(seq 1 40); do sleep 4; tail -n +$n0 "$L" | grep -aq "\[MenuLeve\] menu inicial" && break; done
sleep 4; r fundo_on.cs 30; sleep 2
[ "$3" = prof ] && r FF_prof_on.cs 30
n1=$(wc -l < "$L"); u c/menuleve/continuar.cs 30
for i in $(seq 1 60); do sleep 3; tail -n +$n1 "$L" | grep -aq "\[Ativacao\] FIM" && break; done
echo "$2_1" > $M/rotulo.txt; r JJ_conferir.cs 60
echo "$2_1_controle" > $M/foto.txt; r JJ_foto.cs 30
tail -n +$n1 "$L" | grep -a "\[Ativacao\]\|\[Povoar\]\|\[Gatos\]\|\[Galinhas\]\|\[Animais\]\|Exception\|NullReference" | cut -c1-260 > $M/editor_$2_1.txt
[ "$3" = prof ] && FF_SAIDA="D:/Pipa Verse/Pipa-Verse/tools/$M/prof_$2.txt" bash rs.sh FF_prof_dump.cs 280 | grep -o '"result":"[^"]*"' | cut -c1-300
# fotos nos mesmos pontos (calçada mais perto do ponto, mesmo rumo)
for pt in "vila;0;-50;0" "laje;-10;323;1.57" "centro;371;371.5;3.14" "praca;771;40;-1.57"; do
  IFS=';' read nome x z yaw <<< "$pt"; echo "$x;$z;$yaw" > $M/ir.txt; r JJ_ir.cs 30; sleep 5; echo "$2_ponto_$nome" > $M/foto.txt; r JJ_foto.cs 30; sleep 1; done
# volta ao menu e 2ª entrada
n2=$(wc -l < "$L"); u c/HH_voltar.cs 30
for i in $(seq 1 40); do sleep 3; tail -n +$n2 "$L" | grep -aq "\[MenuLeve\] menu inicial" && break; done; sleep 5; r fundo_on.cs 30
n3=$(wc -l < "$L"); u c/menuleve/continuar.cs 30
for i in $(seq 1 60); do sleep 3; tail -n +$n3 "$L" | grep -aq "\[Ativacao\] FIM" && break; done
echo "$2_2" > $M/rotulo.txt; r JJ_conferir.cs 60
echo "$2_2_controle" > $M/foto.txt; r JJ_foto.cs 30; sleep 2
tail -n +$n3 "$L" | grep -a "\[Ativacao\]\|\[Povoar\]\|\[Gatos\]\|\[Galinhas\]\|\[Animais\]\|Exception\|NullReference" | cut -c1-260 > $M/editor_$2_2.txt
u c/stop.cs 30
grep -a "FIM\|quadro longo\|Exception" $M/editor_$2_1.txt $M/editor_$2_2.txt | head -40
