#!/bin/bash
# Vigia RAM/CPU/GPU a cada 20 s; sai (avisando o coordenador) se RAM livre < 6 GB, GPU > 85 °C ou CPU > 90% por 5 leituras seguidas (~2 min).
LOG="/d/Pipa Verse/Pipa-Verse/tools/pedidos_2026-11-23/vigia_memoria.log"
alta=0
while true; do
  read r c < <(powershell -NoProfile -c "\$o=Get-CimInstance Win32_OperatingSystem; \$c=(Get-CimInstance Win32_Processor | Measure-Object LoadPercentage -Average).Average; '{0} {1}' -f [math]::Round(\$o.FreePhysicalMemory/1MB,1).ToString([cultureinfo]::InvariantCulture),[int]\$c" | tr -d '\r')
  g=$(nvidia-smi --query-gpu=memory.used,temperature.gpu,utilization.gpu --format=csv,noheader,nounits | tr -d ' ')
  t=$(echo "$g" | cut -d, -f2)
  if [ "${c:-0}" -gt 90 ]; then alta=$((alta+1)); else alta=0; fi
  echo "$(date +%H:%M:%S) ram_livre=${r}GB cpu=${c}% gpu(mem,temp,uso)=$g" >> "$LOG"
  if awk "BEGIN{exit !($r < 6)}" || [ "${t:-0}" -gt 85 ] || [ $alta -ge 5 ]; then echo "ALERTA $(date +%H:%M:%S): RAM livre ${r} GB, CPU ${c}% (alta ${alta}x), GPU $g"; exit 1; fi
  sleep 20
done
