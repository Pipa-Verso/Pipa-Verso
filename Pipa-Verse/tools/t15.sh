#!/bin/bash
cd "D:/Pipa Verse/Pipa-Verse/tools"
sed "s#@ARG@#$1#" ue/rs/t15_teste.cs > ue/rs/t15_teste_tmp.cs
bash rs.sh t15_teste_tmp.cs 60 | grep -o '"result":"[^"]*"\|error[^"]*' | head -3 | sed 's/\n/\n/g'
