#!/bin/bash
# BUG1C: regra de memória — OK só com livre >= 6,5 GB e sem .PARAR_MEMORIA; senão sai do Play e registra no PROVA
cd "D:/Pipa Verse/Pipa-Verse/tools"; D=pedidos_2026-11-28/bug1c_digo_unity
l=$(tail -1 vigia_maquina/vigia_maquina.log | grep -o 'livre=[0-9,]*' | cut -d= -f2 | tr , .)
if [ -e .PARAR_MEMORIA ] || [ -z "$l" ] || python -c "import sys;sys.exit(0 if float('$l')<6.5 else 1)"; then
  bash $D/r.sh parar_play.cs >/dev/null; echo "  SAÍDA POR MEMÓRIA ($(date +%H:%M:%S)): livre=${l} GB, PARAR_MEMORIA=$([ -e .PARAR_MEMORIA ] && echo sim || echo não) -> Play desligado" | tee -a $D/PROVA.txt; exit 1; fi
echo "  memória ok: livre=$l GB"
