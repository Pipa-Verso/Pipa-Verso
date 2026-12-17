#!/bin/sh
# antes de salvar: exige >= 3 GB livres no C: (regra do coordenador 17/10)
L=$(df -m /c | awk 'NR==2{print $4}'); echo "C: livre ${L} MB"
[ "$L" -ge 3072 ] || { echo "DISCO < 3 GB — NÃO SALVAR, avisar o coordenador"; exit 1; }
