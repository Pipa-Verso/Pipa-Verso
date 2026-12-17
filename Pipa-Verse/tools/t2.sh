#!/bin/bash
sed "s#@ARG@#$1#" ue/rs/hist_c2_teste.cs > ue/rs/hist_c2_tmp.cs; timeout 120 bash rs.sh hist_c2_tmp.cs 100 2>&1 | grep -o '"result":"[^"]*"\|"error":"[^"]*"' | head -2
