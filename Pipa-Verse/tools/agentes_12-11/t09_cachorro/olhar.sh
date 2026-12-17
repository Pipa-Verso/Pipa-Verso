#!/bin/bash
# t09: bash olhar.sh "tipo;indice;dist"
cd "D:/Pipa Verse/Pipa-Verse/tools"; sed "s#@ARG@#$1#" ue/rs/t09_olhar_tpl.cs > ue/rs/t09_olhar.cs; bash agentes_12-11/t09_cachorro/r.sh t09_olhar.cs 40
