#!/bin/bash
# 11/11/2026 (agente item 5): roda tools/ue/rs/i5_linha.cs com o modo $1
cd "D:/Pipa Verse/Pipa-Verse"; sed "s/@ARG@/$1/g" tools/ue/rs/i5_linha.cs > tools/ue/rs/i5_tmp.cs; bash tools/rs.sh i5_tmp.cs 60 2>&1 | grep -o '"result":"[^"]*"\|error[^,]*' | sed 's/\n/\n/g'
