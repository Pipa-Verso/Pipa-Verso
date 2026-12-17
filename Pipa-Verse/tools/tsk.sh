#!/bin/bash
sed "s#@ARG@#$1#" ue/rs/teste_skate.cs > ue/rs/teste_skate_tmp.cs
timeout 120 bash rs.sh teste_skate_tmp.cs 100 2>&1 | grep -o '"result":"[^"]*"\|"error":"[^"]*"' | head -2
