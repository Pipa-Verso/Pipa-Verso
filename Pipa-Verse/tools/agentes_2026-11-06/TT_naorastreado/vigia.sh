#!/bin/bash
# Vigia (agente TT): quando aparece PipaVerse.exe com WS > 3 GB (cidade), captura SO LEITURA:
# contadores de GPU do processo, mapa de memoria e perfil de conteudo. Ate 3 capturas por PID.
cd "/d/Pipa Verse/Pipa-Verse/tools/agentes_2026-11-06/TT_naorastreado"
mkdir -p medidas
declare -A feitas
fim=$(( $(date +%s) + ${1:-5400} ))
while [ $(date +%s) -lt $fim ]; do
  linha=$(tasklist //FI "IMAGENAME eq PipaVerse.exe" //FO CSV //NH 2>/dev/null | grep -i pipaverse | head -1)
  if [ -n "$linha" ]; then
    pid=$(echo "$linha" | cut -d'"' -f4)
    ws=$(echo "$linha" | cut -d'"' -f10 | tr -dc '0-9')
    n=${feitas[$pid]:-0}
    if [ "${ws:-0}" -gt 3000000 ] && [ $n -lt 3 ]; then
      T=$(date +%H%M%S)_$pid
      echo "$(date +%T) captura pid=$pid ws=${ws}K" >> medidas/vigia.log
      powershell -ExecutionPolicy Bypass -NoProfile -Command "\$p=Get-Process -Id $pid; 'WS_MB={0:N0} Private_MB={1:N0}' -f (\$p.WorkingSet64/1MB),(\$p.PrivateMemorySize64/1MB); (Get-Counter -Counter '\GPU Process Memory(pid_${pid}*)\*' -ErrorAction SilentlyContinue).CounterSamples | ? {\$_.CookedValue -gt 0} | % { '{0} = {1:N0} MB' -f \$_.Path.Split('\\')[-1], (\$_.CookedValue/1MB) }; (Get-Counter -Counter '\GPU Adapter Memory(*)\*' -ErrorAction SilentlyContinue).CounterSamples | ? {\$_.CookedValue -gt 0} | % { 'ADAPTER {0} = {1:N0} MB' -f \$_.Path.Split('\\')[-1], (\$_.CookedValue/1MB) }" > medidas/gpu_$T.txt 2>&1
      python -I mapa_memoria.py $pid medidas/mapa_$T.json > medidas/mapa_$T.txt 2>&1
      python -I conteudo.py $pid medidas/mapa_$T.json > medidas/conteudo_$T.txt 2>&1
      powershell -ExecutionPolicy Bypass -NoProfile -Command "\$p=Get-Process -Id $pid -EA 0; if(\$p){'DEPOIS WS_MB={0:N0} Private_MB={1:N0}' -f (\$p.WorkingSet64/1MB),(\$p.PrivateMemorySize64/1MB)}" >> medidas/gpu_$T.txt 2>&1
      feitas[$pid]=$((n+1))
      echo "$(date +%T) fim captura $T" >> medidas/vigia.log
      sleep 60
    fi
  fi
  sleep 5
done
