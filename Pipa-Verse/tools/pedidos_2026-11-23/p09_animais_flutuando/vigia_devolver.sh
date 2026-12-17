#!/bin/bash
# P09 — vigia autorizado pelo coordenador (26/11 08:0x): UM, confere a cada 10 s; quando a tools/.trava_unity não existir e não houver
# Unity.exe, pega as duas travas com mkdir atômico (se o mkdir falhar, NÃO segue) e roda o devolver_1bbdb.sh (sem Play, 1 min), que
# volta os dois arquivos, commita, solta as travas e tira a linha P09_DEVOLVER da fila. Termina depois disso.
T="D:/Pipa Verse/Pipa-Verse/tools"; W="$T/pedidos_2026-11-23/p09_animais_flutuando"
while :; do
  if [ ! -e "$T/.PARAR_MEMORIA" ] && [ ! -e "$T/.trava_unity" ] && ! tasklist //FI "IMAGENAME eq Unity.exe" 2>/dev/null | grep -qi unity.exe; then
    if mkdir "$T/.trava_unity" 2>/dev/null; then
      echo "P09 — devolver O/R, O/DA, A2 (sem Play) — $(date '+%d/%m %H:%M')" > "$T/.trava_unity/dono.txt"
      if mkdir "$T/.trava_codigo" 2>/dev/null; then
        echo "P09 — devolver — $(date '+%d/%m %H:%M')" > "$T/.trava_codigo/dono.txt"
        bash "$W/devolver_1bbdb.sh"; exit $?
      fi
      rm -f "$T/.trava_unity/dono.txt"; rmdir "$T/.trava_unity"   # a de código está com outro: devolve a do Unity e espera
    fi
  fi
  sleep 10
done
