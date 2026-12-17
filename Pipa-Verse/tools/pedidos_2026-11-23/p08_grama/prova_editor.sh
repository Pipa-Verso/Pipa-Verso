#!/bin/bash
# P08 — prova no Play do EDITOR no perfil da máquina fraca (Horizonte.Nivel 0 por reflexão; nada gravado em ProjectSettings).
# Uso: bash prova_editor.sh antes|depois   (precisa da trava do Unity; play.sh guarda/devolve o save do Eduardo)
cd "D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-11-23/p08_grama"; T="$1"; L=play.log
[ -e ../../.PARAR_MEMORIA ] && { echo "PARAR_MEMORIA: não rodo"; exit 1; }
[ -d ../../.trava_unity ] && grep -q "P08" ../../.trava_unity/dono.txt || { echo "sem a trava do P08"; exit 1; }
c(){ bash play.sh c "$1" ${2:-60}; }
espera(){ timeout "$1" tail -f /dev/null 2>/dev/null; }
bash play.sh entrar
# 1) ponto c11 da build (faixa sul da Laje Nova, avenida): de perto, perfil fraco (Baixa) e normal
for perfil in 0 1; do
  n=$([ $perfil = 0 ] && echo fraco || echo normal)
  c "perfil $perfil"; c "ir -10 230"; espera 25
  c "set -17.47 5.32 233.64 -3 0 226"; espera 8; c "nevoa"; c "foto ${T}_${n}_c11_perto"; espera 3
  c "set 39.90 5.22 245.40 54 0 236"; c "ir 47 241"; espera 20; c "foto ${T}_${n}_c10_perto"; espera 3
  c "set -40 14 255 20 0 222"; c "ir -10 235"; espera 20; c "foto ${T}_${n}_faixa_longe"; espera 3
  c "set -150 9 300 -165 0 345"; c "ir -150 318"; espera 20; c "foto ${T}_${n}_area_vazia"; espera 3
  # outros setores com grama/chão dos 4 shaders: Campão (ChaoNatural), praça (PisoPraca), lago (TerrenoMistura), campinho da Vila (Lit, controle)
  c "set 765 8 20 780 0 50"; c "ir 775 40"; espera 25; c "foto ${T}_${n}_campao"; espera 3
  c "set 728 8 128 745 0 150"; c "ir 740 145"; espera 20; c "foto ${T}_${n}_praca_piso"; espera 3
  c "set -110 8 -140 -95 0 -165"; c "ir -100 -150"; espera 25; c "foto ${T}_${n}_lago_terreno"; espera 3
  c "set 20 8 0 35 0 15"; c "ir 30 10"; espera 20; c "foto ${T}_${n}_vila_campinho"; espera 3
done
c "chao -10 230"; c "perfil 1"; c "fim"
bash play.sh sair
python -I medir_cor.py "$T"
