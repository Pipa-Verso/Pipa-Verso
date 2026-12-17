#!/bin/sh
# P01c: cadeia no arquivo leve; grava a cópia de trabalho depois de cada passo que não é medida; para em erro, com
# tools/.PARAR_MEMORIA ou com menos de 7 GB de RAM livre (guarda pedida pelo coordenador em 24/11).
cd "$(dirname "$0")"
for s in "$@"; do
  if [ -e ../../.PARAR_MEMORIA ]; then echo "PARAR_MEMORIA: parei antes de $s"; exit 3; fi
  L=$(powershell -c "[int]((Get-CimInstance Win32_OperatingSystem).FreePhysicalMemory/1MB*10)" | tr -d '\r\n ')
  if [ "$L" -lt 70 ]; then echo "RAM livre ${L} (x0,1 GB) < 7 GB: parei antes de $s"; exit 6; fi
  echo "== $s $(date +%H:%M:%S) livre=${L}"; python mcp_send.py "$s" 6000 > "cadeia_$s.txt" 2>&1 || { echo "FALHOU $s"; exit 4; }
  if grep -q "^ERRO" "cadeia_$s.txt"; then echo "ERRO em $s"; tail -5 "cadeia_$s.txt" | cut -c1-300; exit 5; fi
  case "$s" in medir*|emendas_medir*|diag*|deslize*) ;; *) python mcp_send.py salvar_trabalho.py 600 > /dev/null 2>&1 ;; esac
done
echo "== fim $(date +%H:%M:%S)"
