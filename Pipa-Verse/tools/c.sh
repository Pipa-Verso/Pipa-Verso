#!/bin/bash
f="ue/rs/hist_$1.cs"; if [ -n "$2" ]; then sed "s/@ARG@/$2/" "$f" > ue/rs/hist_tmp_c.cs; f=ue/rs/hist_tmp_c.cs; fi
timeout 120 bash rs.sh "$(basename $f)" 100 2>&1 | grep -o '"result":"[^"]*"\|"error":"[^"]*"\|"errorDetails":"[^\]*' | head -3
