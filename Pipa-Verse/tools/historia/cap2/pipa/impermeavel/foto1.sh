#!/bin/sh
# uso: foto1.sh nome "x,y,z" "ax,ay,az" lente  -> uma foto
D="$(cd "$(dirname "$0")" && pwd)"
rm -f "$D/fotos/_pronto.txt"
printf 'LISTA=[("%s",(%s),(%s),%s,0)]\nexec(open("%s/fotos_impermeavel.py",encoding="utf-8").read())\n' "$1" "$2" "$3" "$4" "D:/Pipa Verse/Pipa-Verse/tools/historia/cap2/pipa/impermeavel" > "$D/_f.py"
sh "$D/bl.sh" "$D/_f.py" 30 >/dev/null
for i in $(seq 1 40); do [ -f "$D/fotos/_pronto.txt" ] && break; sleep 1; done
echo "$D/fotos/$1.png"
