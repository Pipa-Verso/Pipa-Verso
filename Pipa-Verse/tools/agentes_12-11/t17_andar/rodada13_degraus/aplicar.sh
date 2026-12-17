#!/bin/bash
# t17 rodada13 — degraus: NADA a aplicar (o PesNoChao da rodada 12 já está aplicado e o plano passou); só a prova mudou. Só confere:
cd "D:/Pipa Verse/Pipa-Verse/tools" || exit 1
python -I agentes_12-11/t17_andar/rodada12_degraus/aplicar_pes.py testar
echo "nada a aplicar — rode bash agentes_12-11/t17_andar/rodada13_degraus/prova.sh no Play da cidade"
