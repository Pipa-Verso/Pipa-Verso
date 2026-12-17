#!/bin/bash
# conta "error CS" no Editor.log depois da última compilação
L="$LOCALAPPDATA/Unity/Editor/Editor.log"
n=$(grep -n "Reloading assemblies\|Starting compile\|CompileScripts\|Compilation\b" "$L" | tail -1 | cut -d: -f1)
echo "linha_base=$n"; tail -n +${n:-1} "$L" | grep "error CS" | sort -u | head -20; echo "total_error_CS_desde_base=$(tail -n +${n:-1} "$L" | grep -c 'error CS')"
