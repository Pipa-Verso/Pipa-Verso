#!/bin/bash
# P09: um setor do censo — uso: bash setor.sh <tag> <hora> <x> <y> <z> [seg]
cd "$(dirname "$0")"; T="D:/Pipa Verse/Pipa-Verse/tools"
[ -e "$T/.PARAR_MEMORIA" ] && { echo "PARAR_MEMORIA presente — nada feito"; exit 1; }
powershell -NoProfile -Command "'livre ' + [math]::Round((Get-CimInstance Win32_OperatingSystem).FreePhysicalMemory/1MB,1) + ' GB, unity ' + [math]::Round((Get-Process Unity | Where-Object MainWindowTitle -like "PipaVerse-Unity63*" | Select-Object -First 1).WorkingSet64/1GB,1) + ' GB'"
(cd "$T"; timeout 60 bash rs.sh fechar_dialogo.cs 40 >/dev/null 2>&1)
bash rodada.sh arg "tp $3 $4 $5" 40 >/dev/null; ping -n 25 127.0.0.1 >/dev/null
bash rodada.sh arg "hora $2" 30 >/dev/null; ping -n 6 127.0.0.1 >/dev/null
bash rodada.sh censo "$1" "${6:-30}" 90 2>&1 | sed 's/\r\n/\n/g' | tail -n +2 | grep -v "^  .* | -0,0[01][0-9]/\|^  .* | 0,00[0-8]/"
