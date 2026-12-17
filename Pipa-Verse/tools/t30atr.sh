#!/bin/bash
# t30atr.sh grupo ini fim
cd "D:/Pipa Verse/Pipa-Verse/tools"
sed "s#@ARG@#$1|$2|$3#" ue/rs/t30_atravessa.cs > ue/rs/t30_atr_tmp.cs
timeout 320 bash rs.sh t30_atr_tmp.cs 300 2>&1 | grep -o '"result":"[^"]*"\|error[^,]*' | head -3
