#!/bin/bash
# t25: fotos no Play — uso: bash fotos.sh prefixo "x;y;z;yaw;pitch;nome" ...
cd "D:/Pipa Verse/Pipa-Verse/tools"
P="$1"; shift
for a in "$@"; do
  nome="${a##*;}"; arg="${a%;*}"
  sed "s#@ARG@#$arg#" ue/rs/t25_olhar_mod.cs > ue/rs/t25_olhar.cs
  timeout 90 bash rs.sh t25_olhar.cs 60 2>&1 | grep -o '"result":"[^"]*"\|"error":"[^"]*"' | head -1
  sleep 6
  sed "s#@ARG@#t25_${P}_${nome}#g" ue/rs/cap_tela.cs > ue/rs/cap_t25.cs
  timeout 90 bash rs.sh cap_t25.cs 60 2>&1 | grep -o '"result":"[^"]*"' | head -1
  sleep 2
  cp "historia/cap2/missao/fotos/t25_${P}_${nome}.png" agentes_12-11/t25_predios/fotos/ 2>/dev/null && echo "foto $nome"
done
