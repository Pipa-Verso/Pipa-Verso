#!/bin/bash
# uso: bash foto.sh "px;pz;tx;tz;dist;nome"
cd "D:/Pipa Verse/Pipa-Verse/tools"
sed "s#@ARG@#$1#" ue/rs/t21_foto_tpl.cs > ue/rs/t21_foto_tmp.cs
timeout 100 bash rs.sh t21_foto_tmp.cs 80 2>&1 | grep -o '"result":"[^"]*"\|"error":"[^"]*"' | head -2
