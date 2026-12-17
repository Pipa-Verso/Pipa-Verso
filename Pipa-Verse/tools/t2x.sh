#!/bin/bash
# uso: bash t2x.sh "comando args"  (Play das provas T08/T09/T18/T21/T22)
A=$(printf '%s' "$1" | sed 's/[#&]/\&/g')
sed "s#@ARG@#$A#" ue/rs/t2x_play_tpl.cs > ue/rs/t2x_tmp.cs
timeout 100 bash rs.sh t2x_tmp.cs 80 2>&1 | grep -o '"result":"[^"]*"\|"error":"[^"]*"\|"message":"[^"]*"' | head -3
