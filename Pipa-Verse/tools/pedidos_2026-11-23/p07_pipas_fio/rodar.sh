#!/bin/bash
# rodar.sh "<rotulo>|<segundos>" -> roda tools/ue/rs/p07_medir.cs com o ARG (P07)
A="$1"; R="D:/Pipa Verse/Pipa-Verse/tools/ue/rs"
[ -e "D:/Pipa Verse/Pipa-Verse/tools/.PARAR_MEMORIA" ] && { echo "PARAR_MEMORIA existe: não rodo"; exit 1; }
sed "s#@ARG@#$A#" "$R/p07_medir.cs" > "$R/p07_medir_r.cs"
bash "D:/Pipa Verse/Pipa-Verse/tools/rs.sh" p07_medir_r.cs 60
