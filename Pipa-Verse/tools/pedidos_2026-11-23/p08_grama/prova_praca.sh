#!/bin/bash
# P08 — piso da Praça do Vento (PisoPraca, triângulos de até 212 m): acha um ponto onde o piso é a superfície de cima e fotografa fraco × normal.
cd "D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-11-23/p08_grama"; T="$1"
[ -e ../../.PARAR_MEMORIA ] && { echo "PARAR_MEMORIA"; exit 1; }
c(){ bash play.sh c "$1" ${2:-60}; }; espera(){ timeout "$1" tail -f /dev/null 2>/dev/null; }
bash play.sh entrar
c "ir 913 69"; espera 20
for p in "913 69" "915 20" "905 40" "800 106"; do c "chao $p" | cut -c1-300; done
for perfil in 0 1; do
  n=$([ $perfil = 0 ] && echo fraco || echo normal); c "perfil $perfil"
  c "set 900 8 80 918 0 60"; c "ir 913 69"; espera 20; c "foto ${T}_${n}_praca_piso_leste"; espera 3
  c "set 903 8 5 918 0 28"; c "ir 915 20"; espera 20; c "foto ${T}_${n}_praca_piso_sul"; espera 3
done
c "perfil 1"; c "fim"; bash play.sh sair
python -I medir_cor.py "$T" 2>/dev/null | grep -a praca
