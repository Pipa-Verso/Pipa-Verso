#!/bin/bash
# t25 rodada5 — prova num Play NOVO (a placa é objeto de cena), cidade carregada. Gera fotos/raio/depois52_Predio_93_*.png + prova2_depois5_*.png
# Critério: no raio do 93_mega, deMenosZ vaza=0 (era 90 na Fase E) e as 4 fachadas vaza=0; dentro=0. Fotos sem céu pelas janelas.
cd "D:/Pipa Verse/Pipa-Verse/tools" || exit 1
bash agentes_12-11/t25_predios/rodada2/prova.sh depois5
grep -o "Predio_93_mega[^|]*" agentes_12-11/t25_predios/fotos/raio/depois52.txt
