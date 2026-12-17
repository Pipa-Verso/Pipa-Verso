#!/bin/bash
# 06/12/2026 (LEI feedback-chao-colisao-exata, 02/12): antes de toda compilação, furo de chão = 0 (pares.py a 0,25 m², mapa inteiro).
# Resultado guardado por md5 da cena (tools/web/furos/<md5>.txt): se a cena não mudou, não roda de novo (~30 min).
# Sai 0 = nenhum furo em piso (chão/calçada/rua/guia/grama/terreno/laje/piso/praça); sai 1 = há furo de chão (lista impressa).
R="D:/Pipa Verse/Pipa-Verse"; CENA="$R/PipaVerse-Unity63/Assets/PipaVerse/Cenas/ReeloCity.unity"; F="$R/tools/web/furos"; mkdir -p "$F"
M=$(md5sum < "$CENA" | cut -c1-12); OUT="$F/$M.txt"
# outra execução para a mesma cena em andamento: espera ela terminar (até 60 min)
for i in $(seq 1 360); do [ -d "$F/$M.rodando" ] || break; sleep 10; done
if [ ! -s "$OUT" ] || ! grep -q "^#FIM" "$OUT"; then
  mkdir "$F/$M.rodando" 2>/dev/null; trap 'rmdir "$F/$M.rodando" 2>/dev/null' EXIT
  echo "$(date +%T) furos: rodando pares.py no mapa inteiro (cena $M, ~30 min)"
  ( cd "$R/tools/pedidos_2026-12-01/03_buracos_chao" && PARES_AREA_MIN=0.25 python pares.py "$R/PipaVerse-Unity63/Assets" "$CENA" "$OUT.tmp" > "$F/$M.log" 2>&1 ) || { echo "furos: pares.py falhou"; tail -5 "$F/$M.log"; exit 1; }
  { cat "$OUT.tmp"; echo "#FIM $(date '+%d/%m %T')"; } > "$OUT"; rm -f "$OUT.tmp"
fi
CH=$(grep -a -E "^ *[0-9.]+ \| " "$OUT" | awk -F' [|] ' '{n=split($2,a,"/"); o=a[n]; if (tolower(o) ~ /chao|chão|calcada|calçada|piso|rua|asfalto|guia|passeio|grama|terreno|laje|praca|praça|degrau|patamar|escada/) print}')
N=$(grep -a -c -E "^ *[0-9.]+ \| " "$OUT"); NC=$(printf "%s" "$CH" | grep -c . )
echo "furos (cena $M): $N objetos listados a ≥0,25 m², $NC em piso"
[ "$NC" = 0 ] && exit 0
echo "$CH" | head -20; exit 1
