#!/bin/bash
# roda o Capítulo 1 passo a passo e fotografa cada cena nova (16/10/2026)
mkdir -p historia/fotos/cap1; n=0
for k in $(seq 1 400); do
  r=$(timeout 100 bash rs.sh cap1_passo.cs 60 2>&1 | grep -o '"result":"[^"]*"\|"errorDetails":"[^\]*' | head -1)
  echo "$k $r" >> historia/fotos/cap1/log.txt
  case "$r" in
    *FOTO:*) n=$((n+1)); nome=$(echo "$r" | sed 's/.*FOTO:\([^"]*\)".*/\1/'); f=$(printf "%02d_%s" $n "$nome"); bash p.sh foto "cap1_$f" >/dev/null; mv historia/fotos/play/cap1_$f.png historia/fotos/cap1/$f.png 2>/dev/null;;
    *FIM*) echo FIM; break;;
    *esperando*|*andando*) sleep 1;;
  esac
done
echo "fotos: $n"
