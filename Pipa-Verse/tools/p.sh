#!/bin/bash
# p.sh <gancho> [arg] — roda um gancho do teste do Prólogo
f="ue/rs/hist_p_$1.cs"; if [ -n "$2" ]; then sed "s/@ARG@/$2/" "$f" > ue/rs/hist_p_tmp.cs; f=ue/rs/hist_p_tmp.cs; fi
timeout 120 bash rs.sh "$(basename $f)" 100 2>&1 | grep -o '"result":"[^"]*"\|"error":"[^"]*"\|"message":"[^"]*"\|Cannot connect' | head -3
