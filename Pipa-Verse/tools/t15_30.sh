#!/bin/bash
cd "D:/Pipa Verse/Pipa-Verse/tools"
sed "s#@ARG@#$1#" ue/rs/t15_teste30.cs > ue/rs/t15_teste30_tmp.cs
bash rs.sh t15_teste30_tmp.cs 60 | grep -o '"result":"[^"]*"\|error[^"]*' 
