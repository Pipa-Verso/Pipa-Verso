#!/bin/bash
# r.sh script.cs [ARG] -> roda com @ARG@ trocado
cd "/d/Pipa Verse/Pipa-Verse/tools"; n=$(basename "$1" .cs)
sed "s#@ARG@#$2#g" "ue/rs/$1" > "ue/rs/${n}_t.cs"
bash rs.sh "${n}_t.cs" ${3:-80} 2>&1 | grep -o '"result":"[^"]*"\|"error":"[^"]*"' | head -2
