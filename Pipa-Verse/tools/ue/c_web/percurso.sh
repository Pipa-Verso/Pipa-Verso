#!/bin/bash
# agente C2: percurso em Play na CÓPIA (teleporte em passos de 25 m a cada ~1,5 s ≈ bike) medindo setores, chão e duplicados.
cd "$(dirname "$0")/../.."
OUT=web/prints/setores/v6_percurso_play.txt; : > $OUT
pts="0,-50 -10,100 -10,323 150,350 371,371 560,360 778,354 775,200 771,40 560,45 371,49 200,0 0,-50"
prev=""
for p in $pts; do
  if [ -n "$prev" ]; then
    x0=${prev%,*}; z0=${prev#*,}; x1=${p%,*}; z1=${p#*,}
    n=$(python -c "import math;print(max(1,int(math.hypot($x1-($x0),$z1-($z0))/25)))")
    for i in $(seq 1 $n); do
      x=$(python -c "print(($x0)+(($x1)-($x0))*$i/$n)"); z=$(python -c "print(($z0)+(($z1)-($z0))*$i/$n)")
      sed "s/__X__/$x/; s/__Z__/$z/; s/__TP__/true/" ue/c_web/passo_tmpl.cs > ue/c_web/_passo.cs
      r=$(timeout 40 bash ue_web.sh "$PWD/ue/c_web/_passo.cs" 20 2>&1 | tail -1 | grep -o '"result":"[^"]*"')
      echo "$x,$z $r" >> $OUT; sleep 1
    done
  fi
  prev=$p
  # parado 6 s no ponto (deixa carregar/descarregar)
  sleep 6; sed "s/__X__/0/; s/__Z__/0/; s/__TP__/false/" ue/c_web/passo_tmpl.cs > ue/c_web/_passo.cs
  r=$(timeout 40 bash ue_web.sh "$PWD/ue/c_web/_passo.cs" 20 2>&1 | tail -1 | grep -o '"result":"[^"]*"'); echo "PARADO $p $r" >> $OUT
done
echo FIM >> $OUT
