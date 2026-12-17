#!/bin/bash
# Lote 5 (cena) — roda com a trava JÁ pega pelo lote4 (dono COORDENADOR). Não pega nem solta a trava.
cd "D:/Pipa Verse/Pipa-Verse/tools"; L=agentes_12-11/lote.log
grep -q COORDENADOR .trava_unity/dono.txt || { echo "SEM TRAVA DO COORDENADOR" >> $L; exit 1; }
r(){ echo "=== $1 $(date +%T)" >> $L; x=$(bash rs.sh so_play.cs 50); [[ "$x" == *"play=False"* ]] || { echo "PLAY - parei" >> $L; exit 1; }
     shift; bash rs.sh "$@" 2>&1 | grep -o '"result":"[^"]*"\|error[^"]*' | head -20 >> $L; }
r t05 t05_muro_apl.cs 300
r t01 t01_cena.cs 360
r t24 t24_cena.cs 400
r t34 t34_cena.cs 400
r t35a t35_restaura_apl2.cs 160
r t35b t35_frente_sim.cs 160
r t35c t35_recorte_sim.cs 160
echo "=== FIM LOTE5 $(date +%T)" >> $L
