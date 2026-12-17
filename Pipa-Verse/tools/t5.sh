#!/bin/bash
# t5.sh <arg> — ganchos do teste da TAREFA 5 (18/11/2026): entrar:<loja> · abas · gratis · carreteis · sair · estado
cd "D:/Pipa Verse/Pipa-Verse/tools"
sed "s/@ARG@/$1/g" ue/rs/t5_play.cs > ue/rs/t5_tmp.cs
timeout 150 bash rs.sh t5_tmp.cs 120 2>&1 | grep -o '"result":"[^"]*"\|"error":"[^"]*"\|"message":"[^"]*"\|Cannot connect\|error CS[^"]*' | head -5
