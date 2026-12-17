#!/bin/bash
# t31: atalhos do teste (rodar de dentro de tools/). uso: bash agentes_12-11/t31_manobras_bike2/t31.sh prep "ARG" | zb "ARG" | rs arquivo.cs
cd "D:/Pipa Verse/Pipa-Verse/tools"
case "$1" in
  prep) sed "s#@ARG@#$2#g" ue/rs/t31_prep.cs > ue/rs/t31_prep_tmp.cs; bash rs.sh t31_prep_tmp.cs 60 2>&1 | grep -o '"result":"[^"]*"\|rror[^,]*' | head -3;;
  zb)   sed "s#@ARG@#$2#g" ue/rs/t31_zb_vigia.cs > ue/rs/t31_zb_tmp.cs; bash rs.sh t31_zb_tmp.cs 60 2>&1 | grep -o '"result":"[^"]*"\|rror[^,]*' | head -3;;
  rs)   bash rs.sh "$2" ${3:-60} 2>&1 | grep -o '"result":"[^"]*"\|rror[^,]*' | head -3;;
esac
