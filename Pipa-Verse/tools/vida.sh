#!/bin/bash
# vida.sh <comando> — ganchos do teste da vida (16/10/2026)
sed "s/@ARG@/$1/g" ue/rs/vida_t.cs > ue/rs/vida_tmp.cs
timeout 120 bash rs.sh vida_tmp.cs 100 2>&1 | grep -o '"result":"[^"]*"\|"error":"[^"]*"\|"message":"[^"]*"' | head -2
