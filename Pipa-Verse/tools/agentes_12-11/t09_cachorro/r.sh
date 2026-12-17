#!/bin/bash
# t09: roda um .cs do ue/rs e mostra só o resultado
cd "D:/Pipa Verse/Pipa-Verse/tools"
timeout $(( ${2:-60} + 40 )) bash rs.sh "$1" "${2:-60}" 2>&1 | grep -o '"result":"[^"]*"\|"error":"[^"]*"\|"message":"[^"]*"' | head -5 | sed 's/\n/\n/g'
