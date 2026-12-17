#!/bin/bash
sed "s#@ARG@#$1#" ue/rs/teste_pisca.cs > ue/rs/teste_pisca_tmp.cs
timeout 120 bash rs.sh teste_pisca_tmp.cs 100 2>&1 | grep -o '"result":"[^"]*"\|"error":"[^"]*"' | head -2
