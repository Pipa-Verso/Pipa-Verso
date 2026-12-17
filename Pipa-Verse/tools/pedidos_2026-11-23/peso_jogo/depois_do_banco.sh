#!/bin/bash
# 26/11/2026: depois do Play do banco: volta a trava de memória do sentar para 20 GB e roda o Play 12 dos animais (com o peso medido junto).
T="D:/Pipa Verse/Pipa-Verse/tools"; cd "$T" || exit 1
while powershell -NoProfile -Command "exit [int]((Get-CimInstance Win32_Process | Where-Object { \$_.Name -eq 'bash.exe' -and \$_.CommandLine -match 'vaga_clipes.sh sentarh9' -and \$_.CommandLine -notmatch 'Get-Cim' } | Measure-Object).Count -gt 0)"; [ $? = 1 ]; do sleep 5; done
sed -i '58s/l >= 18/l >= 20/; 58s/GB < 18/GB < 20/' pedidos_2026-11-23/p04_npcs/sentar/vaga_clipes.sh
sed -n '58p' pedidos_2026-11-23/p04_npcs/sentar/vaga_clipes.sh | cut -c1-120
echo "== $(date +%H:%M) banco:"
grep -a "sentarh9" pedidos_2026-11-23/p04_npcs/medidas/sentar.log | tail -n 30 | cut -c1-230
grep -a "\[Sentar\].*pernas\|\[Assento\].*conferência" pedidos_2026-11-23/p04_npcs/medidas/editor_v5g_sentarh9.log 2>/dev/null | tail -n 8 | cut -c1-320
# memória: libera o que sobra até 20 GB (sem afrouxar a regra)
for i in 1 2 3 4 5 6; do
  powershell -NoProfile -Command "Get-CimInstance Win32_Process | Where-Object { (\$_.Name -eq 'dotnet.exe' -and \$_.CommandLine -match 'VBCSCompiler') -or \$_.Name -eq 'Unity.ILPP.Runner.exe' -or (\$_.Name -eq 'Unity.exe' -and \$_.CommandLine -match 'AssetImportWorker') } | ForEach-Object { Stop-Process -Id \$_.ProcessId -Force }" > /dev/null 2>&1
  L=$(powershell -NoProfile -Command "[int]((Get-CimInstance Win32_OperatingSystem).FreePhysicalMemory/1MB)"); L=${L//[^0-9]/}
  [ "$L" -ge 20 ] && break; sleep 15
done
echo "livre $L GB antes do Play 12"
bash "$T/pedidos_2026-11-23/peso_jogo/play12_com_peso.sh"
