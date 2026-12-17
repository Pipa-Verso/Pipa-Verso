#!/bin/bash
# uso: bash baixar.sh <pasta> id1 id2 ...   (ids = nomes /kf/ das fotos da galeria do AliExpress)
d="$1"; shift; mkdir -p "$d"; k=0
for u in "$@"; do k=$((k+1)); curl -sfL -A "Mozilla/5.0" -o "$d/$k.${u##*.}" "https://ae-pic-a1.aliexpress-media.com/kf/$u" || echo "falhou $u"; done
echo "$d: $(ls "$d" | wc -l) fotos"
