#!/bin/sh
# espera até haver > 5 GB de RAM livre (não gerar com o Blender indo para o disco)
while :; do
  L=$(powershell -NoProfile -c "[int]((Get-CimInstance Win32_OperatingSystem).FreePhysicalMemory/1MB*10)")
  L=$(echo "$L" | tr -dc '0-9'); [ -z "$L" ] && L=0
  if [ "$L" -gt 50 ]; then echo "RAM livre: $(echo "$L" | sed 's/.$/,&/;s/,\(.\)$/,\1/') GB"; break; fi
  echo "RAM livre baixa ($L/10 GB) — esperando 60 s"; sleep 60
done
