#!/bin/bash
# t19: roda tools/ue/rs/t19_bike.cs com ARG. Uso: bash t19.sh "montar x;y;z;graus" | "vigia 4 nome" | "estado"
cd "D:/Pipa Verse/Pipa-Verse/tools"
sed "s#@ARG@#$1#" ue/rs/t19_bike.cs > ue/rs/t19_tmp.cs
timeout 100 bash rs.sh t19_tmp.cs 80 2>&1 | grep -o '"result":"[^"]*"\|"error":"[^"]*"\|rror[^"]*' | head -3
