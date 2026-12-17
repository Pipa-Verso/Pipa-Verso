#!/bin/bash
# foto.sh prefixo clipe vista quadros [filtro] -> roda e espera o .txt
cd "D:/Pipa Verse/Pipa-Verse/tools"
F="agentes_29-10/gari/fotos/$1.txt"; rm -f "$F"
sed "s#@ARG@#fotos $1 $2 $3 $4 $5#" ue/rs/gari_medir_tpl.cs > ue/rs/gari_medir_tmp.cs
bash rs.sh gari_medir_tmp.cs 60 | grep -o '"result":"[^"]*"\|"errorDetails":"[^\]*'
for i in $(seq 1 160); do [ -f "$F" ] && break; sleep 1; done
cat "$F"
