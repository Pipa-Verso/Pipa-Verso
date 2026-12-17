#!/bin/bash
# t29v.sh "<ARG>" -> roda ue/rs/t29v.cs (teste T29 carros, 29/10) no Play
cd "D:/Pipa Verse/Pipa-Verse/tools"
sed "s#@ARG@#$1#" ue/rs/t29v.cs > ue/rs/t29v_tmp.cs
timeout 100 bash rs.sh t29v_tmp.cs 80 2>&1 | grep -o '"result":"[^"]*"\|"error":"[^"]*"\|"message":"[^U][^"]*"' | head -3
