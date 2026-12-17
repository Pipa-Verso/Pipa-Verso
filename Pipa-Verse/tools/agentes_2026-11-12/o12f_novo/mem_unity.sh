#!/bin/bash
# memória do Unity.exe do editor (o de maior uso): working set e commit privado
powershell -NoProfile -Command "Get-CimInstance Win32_Process -Filter \"name='Unity.exe'\" | Sort-Object WorkingSetSize -Descending | Select-Object -First 1 | ForEach-Object { 'Unity.exe pid ' + \$_.ProcessId + ': ws ' + [int](\$_.WorkingSetSize/1MB) + ' MB, privado ' + [int](\$_.PrivatePageCount/1MB) + ' MB' }"
