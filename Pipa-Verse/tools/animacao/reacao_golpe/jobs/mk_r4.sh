#!/bin/sh
# uso: mk_r4.sh ACAO "(fotos)" "(bacia)" '{contatos}'
D="$(dirname "$0")"
{ echo "ACAO=\"$1\"; FOTOS=$2; BACIA=$3; CONTATOS=$4"; tail -n +2 "$D/r_recoil.py"; } > "$D/r4_$1.py"
