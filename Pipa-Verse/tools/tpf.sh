#!/bin/bash
sed "s#@ARG@#$1#" ue/rs/perfil_cpu.cs > ue/rs/perfil_cpu_tmp.cs
timeout 600 bash rs.sh perfil_cpu_tmp.cs 580 2>&1 | grep -o '"result":"[^"]*"\|"error":"[^"]*"\|"message":"[^U][^"]*"' | head -3
