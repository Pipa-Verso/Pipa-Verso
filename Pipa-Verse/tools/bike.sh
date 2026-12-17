#!/bin/bash
# bike.sh <comando> — ganchos do teste da bicicletaria (16/10/2026)
sed "s/@ARG@/$1/g" ue/rs/bike_t.cs > ue/rs/bike_tmp.cs
timeout 120 bash rs.sh bike_tmp.cs 100 2>&1 | grep -o '"result":"[^"]*"\|"error":"[^"]*"\|"message":"[^"]*"' | head -2
