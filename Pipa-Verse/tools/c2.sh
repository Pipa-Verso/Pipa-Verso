#!/bin/bash
f="ue/rs/casa_t.cs"; sed "s/@ARG@/$1/g" "$f" > ue/rs/casa_tmp.cs
timeout 120 bash rs.sh casa_tmp.cs 100 2>&1 | grep -o '"result":"[^"]*"\|"error":"[^"]*"' | head -2
