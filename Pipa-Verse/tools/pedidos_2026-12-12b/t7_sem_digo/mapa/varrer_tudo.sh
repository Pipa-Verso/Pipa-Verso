#!/bin/bash
# T7: varredura .prefab/.asset pasta por pasta (cada uma com timeout 900 s). Uso: bash varrer_tudo.sh <Assets> <rotulo>
A="$1"; R="$2"; M="D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-12-12b/t7_sem_digo/mapa"; O="$M/varredura_$R"; mkdir -p "$O"
pastas=(); for d in "$A"/*/; do n=$(basename "$d"); [ "$n" = PipaVerse ] && continue; pastas+=("$d"); done
for d in "$A"/PipaVerse/*/; do pastas+=("$d"); done
for d in "${pastas[@]}"; do
  n=$(echo "${d#$A/}" | tr '/ ' '__'); n="${n%_}"
  timeout 900 python -I "$M/varrer_prefab_asset.py" "${d%/}" "$O/$n.txt" || echo "TEMPO/ERRO $d (código $?)" >> "$O/_falhas.txt"
done
# arquivos soltos na raiz de Assets e de Assets/PipaVerse
for f in "$A"/*.asset "$A"/PipaVerse/*.asset; do [ -f "$f" ] && echo "raiz: $f" >> "$O/_raiz.txt"; done
echo "TUDO FIM $R" > "$O/_fim.txt"
