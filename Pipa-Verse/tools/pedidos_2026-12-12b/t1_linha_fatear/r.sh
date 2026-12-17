#!/bin/bash
# r.sh script.cs [ARG] — roda um script de tools/ue/rs (com @ARG@ trocado) e mostra só o resultado
cd "D:/Pipa Verse/Pipa-Verse/tools"
f="$1"; if [ -n "$2" ]; then sed "s#@ARG@#$2#g" "ue/rs/$1" > "ue/rs/t1_tmp_${1}"; f="t1_tmp_${1}"; fi
timeout 150 bash rs.sh "$f" 120 2>&1 | grep -o '"result":"[^"]*"\|"error":"[^"]*"\|"message":"[^"]*"\|Error[^"]*' | head -3
