#!/bin/bash
# espera e pega tools/.trava_unity (T25)
cd "D:/Pipa Verse/Pipa-Verse/tools"
while true; do
  if mkdir .trava_unity 2>/dev/null; then echo "T25 altura/corte da pipa (agente T25) — aplicar .cs, compilar, Play por setores — $(date '+%d/%m %H:%M')" > .trava_unity/dono.txt; echo PEGUEI $(date); exit 0; fi
  sleep 2
done
