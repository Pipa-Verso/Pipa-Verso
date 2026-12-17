#!/bin/sh
# fz.sh NOME "ALVO" DIST "ROT" [PERSP] [LENTE]
cd "$(dirname "$0")"
sed -e "s/^NOME = .*/NOME = \"$1\"; ALVO = ($2); DIST = $3; ROT = ($4); PERSP = '${5:-ORTHO}'; LENTE = ${6:-50}/" foto.py > _f_$1.py
./ln.sh _f_$1.py 120; rm -f _f_$1.py
