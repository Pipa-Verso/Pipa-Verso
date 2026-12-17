#!/bin/bash
# Guarda do Play (REGRAS 24/11): a cada 5 s mede a memória LIVRE; ≤ 6,5 GB (ou .PARAR_MEMORIA) = sai do Play e registra.
# Para sozinho quando o arquivo guarda_fim existir (o roteiro cria ao terminar).
T="D:/Pipa Verse/Pipa-Verse/tools"; P="$T/pedidos_2026-11-23/p07_pipas_fio"; rm -f "$P/guarda_fim"
while [ ! -e "$P/guarda_fim" ]; do
  L=$(powershell -NoProfile -Command "[math]::Round((Get-CimInstance Win32_OperatingSystem).FreePhysicalMemory/1MB,2)" | tr "," ".")
  echo "$(date +%H:%M:%S) livre=$L" >> "$P/medidas/guarda_livre.log"
  if awk "BEGIN{exit !($L <= 6.5)}" || [ -e "$T/.PARAR_MEMORIA" ]; then
    echo "$(date +%H:%M:%S) GUARDA: livre $L GB — saindo do Play" >> "$P/medidas/guarda_livre.log"
    bash "$T/rs.sh" parar_play.cs 30 >/dev/null 2>&1; exit 1
  fi
  sleep 5
done
