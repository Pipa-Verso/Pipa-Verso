#!/bin/bash
# rodar.sh "<arg>" [timeout] -> roda tools/ue/rs/t26_teste.cs com ARG substituído
A="$1"; T="${2:-60}"; R="D:/Pipa Verse/Pipa-Verse/tools/ue/rs"
sed "s#@ARG@#$A#" "$R/t26_teste.cs" > "$R/t26_teste_r.cs"
bash "D:/Pipa Verse/Pipa-Verse/tools/rs.sh" t26_teste_r.cs "$T"
