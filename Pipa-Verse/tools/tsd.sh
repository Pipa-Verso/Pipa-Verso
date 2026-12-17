#!/bin/bash
# tsd.sh ARG -> teste do jogo sem a missão da demo (teste_semdemo.cs) no Play
sed "s#@ARG@#$1#" ue/rs/teste_semdemo.cs > ue/rs/teste_semdemo_tmp.cs
timeout 120 bash rs.sh teste_semdemo_tmp.cs 100 2>&1 | grep -o '"result":"[^"]*"\|"error":"[^"]*"\|"message":"[^U][^"]*"' | head -3
