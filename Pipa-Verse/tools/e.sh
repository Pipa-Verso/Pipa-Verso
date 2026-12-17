#!/bin/bash
# e.sh <gancho> [arg] — ganchos do teste do equipamento (16/10/2026)
f="ue/rs/equip_$1.cs"; if [ -n "$2" ]; then sed "s/@ARG@/$2/g" "$f" > ue/rs/equip_tmp.cs; f=ue/rs/equip_tmp.cs; fi
timeout 120 bash rs.sh "$(basename $f)" 100 2>&1 | grep -o '"result":"[^"]*"\|"error":"[^"]*"\|"message":"[^"]*"\|Cannot connect' | head -3
