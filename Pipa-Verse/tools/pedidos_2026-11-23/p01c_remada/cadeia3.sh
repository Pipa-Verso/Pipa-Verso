#!/bin/sh
# P01c: cadeia retomável. Cada passo concluído fica em cadeia3.feito e o estado numa cópia de trabalho; para se existir .PARAR_MEMORIA.
cd "$(dirname "$0")"; touch cadeia3.feito
for s in "$@"; do
  if grep -qx "$s" cadeia3.feito; then echo "== $s já feito"; continue; fi
  if [ -e ../../.PARAR_MEMORIA ]; then echo "PARAR_MEMORIA: parei antes de $s"; exit 3; fi
  echo "== $s $(date +%H:%M:%S)"; python mcp_send.py "$s" 6000 > "cadeia_$s.txt" 2>&1 || { echo "FALHOU $s"; exit 4; }
  if grep -q "^ERRO" "cadeia_$s.txt"; then echo "ERRO em $s"; tail -5 "cadeia_$s.txt" | cut -c1-300; exit 5; fi
  grep "braço\|GERADO\|ainda sem" "cadeia_$s.txt" | cut -c1-200 | tail -4
  case "$s" in medir*|emendas_medir*) ;; *) python mcp_send.py salvar_trabalho.py 600 > /dev/null 2>&1 ;; esac
  echo "$s" >> cadeia3.feito
done
echo "== fim $(date +%H:%M:%S)"
