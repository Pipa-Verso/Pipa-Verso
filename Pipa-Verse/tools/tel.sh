#!/bin/bash
sed "s#@ARG@#$1#" ue/rs/teste_e_loja.cs > ue/rs/tel_tmp.cs
timeout 100 bash rs.sh tel_tmp.cs 80 2>&1 | grep -o '"result":"[^"]*"\|"error":"[^"]*"\|"message":"[^U][^"]*"' | head -3
