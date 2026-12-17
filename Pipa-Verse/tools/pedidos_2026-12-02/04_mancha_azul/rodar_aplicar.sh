#!/bin/bash
# item 04: trava do Unity -> aplicador em modo simular, depois aplicar (só se a simulação achou os 2 alvos) -> solta a trava.
cd "/d/Pipa Verse/Pipa-Verse/tools"; D=pedidos_2026-12-02/04_mancha_azul
until mkdir .trava_unity 2>/dev/null; do sleep 10; done
echo "item 04 (mancha azul) 02/12 $(date +%H:%M) — aplicador (apaga Piso_quarteiroes/Calcada_interna do Parque)" > .trava_unity/dono.txt
P=$(timeout 100 bash rs.sh so_play.cs 30 2>&1 | grep -o 'play=[A-Za-z]* compilando=[A-Za-z]*')
echo "estado: $P" > $D/aplicar_saida.txt
if [ "$P" = "play=False compilando=False" ]; then
  echo simular > $D/modo.txt; timeout 300 bash rs.sh item04_aplicar.cs 200 >> $D/aplicar_saida.txt 2>&1
  if [ $(grep -c "ACHADO ReeloCityBairros" $D/aplicar_log.txt) -ge 2 ]; then
    echo aplicar > $D/modo.txt; timeout 400 bash rs.sh item04_aplicar.cs 300 >> $D/aplicar_saida.txt 2>&1
  fi
  echo simular > $D/modo.txt
fi
rm .trava_unity/dono.txt; rmdir .trava_unity
echo FIM $(date +%H:%M)
