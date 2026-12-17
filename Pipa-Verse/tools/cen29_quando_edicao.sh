#!/bin/bash
# roda um script de leitura assim que o Unity estiver fora do Play: bash cen29_quando_edicao.sh <script.cs> <timeout> <saida>
cd "D:/Pipa Verse/Pipa-Verse/tools"
for i in $(seq 1 400); do r=$(bash cen29_r.sh "$1" "$2" "$3"); echo "$r" | grep -q "NAO RODEI" || { echo "$r" | cut -c1-3000; exit 0; }; python -c "import time;time.sleep(4)"; done; echo desisti
