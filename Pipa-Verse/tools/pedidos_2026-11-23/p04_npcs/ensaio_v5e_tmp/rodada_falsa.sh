#!/bin/bash
n=$(cat ensaio_v5e_tmp/cont 2>/dev/null || echo 0); n=$((n+1)); echo $n > ensaio_v5e_tmp/cont; set -- 0; eval "exit \${$n:-0}"
