#!/bin/bash
# 26/11/2026: espera banco, animais e peso terminarem (trava livre, Unity fechado, nenhum desses roteiros vivo) e roda a corrida longa dos NPCs.
T="D:/Pipa Verse/Pipa-Verse/tools"; W="$T/pedidos_2026-11-23/p04_npcs"; cd "$T" || exit 1
ocupado() {
  [ -d .trava_unity ] && return 0
  [ -n "$(tasklist | grep -i '^Unity.exe')" ] && return 0
  n=$(powershell -NoProfile -Command "(Get-CimInstance Win32_Process | Where-Object { \$_.Name -eq 'bash.exe' -and (\$_.CommandLine -match 'peso_play.sh|play12_com_peso|depois_do_banco|vaga_clipes') -and \$_.CommandLine -notmatch 'corrida_depois' } | Measure-Object).Count")
  [ "${n//[^0-9]/}" != "0" ]
}
sleep 60
while ocupado; do [ -e .PARAR_MEMORIA ] && { echo PARAR_MEMORIA; exit 0; }; sleep 15; done
for i in 1 2 3 4 5 6 7 8; do
  powershell -NoProfile -Command "Get-CimInstance Win32_Process | Where-Object { (\$_.Name -eq 'dotnet.exe' -and \$_.CommandLine -match 'VBCSCompiler') -or \$_.Name -eq 'Unity.ILPP.Runner.exe' -or (\$_.Name -eq 'Unity.exe' -and \$_.CommandLine -match 'AssetImportWorker') } | ForEach-Object { Stop-Process -Id \$_.ProcessId -Force }" > /dev/null 2>&1
  L=$(powershell -NoProfile -Command "[int]((Get-CimInstance Win32_OperatingSystem).FreePhysicalMemory/1MB)"); L=${L//[^0-9]/}
  [ "$L" -ge 20 ] && break; sleep 20
done
echo "$(date +%H:%M) livre $L GB"
[ "$L" -lt 20 ] && { echo "menos de 20 GB — não rodo a corrida"; exit 0; }
bash "$W/jbw2_tudo.sh" > "$W/medidas/jbw2_saida.txt" 2>&1; echo "CORRIDA NPC LONGA saida=$? $(date +%H:%M)"
grep -a "\[jbw\]" "$W/medidas/jb.log" | tail -n 16 | cut -c1-560
git -C .. status --short PipaVerse-Unity63/ProjectSettings | head -3
