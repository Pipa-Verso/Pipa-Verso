#!/bin/bash
# 26/11/2026: roda o Play 12 dos animais (travas no nome P09) e, durante ele, mede o peso do jogo (só leitura).
T="D:/Pipa Verse/Pipa-Verse/tools"; cd "$T" || exit 1
P9=pedidos_2026-11-23/p09_animais_flutuando; export PYTHONIOENCODING=utf-8
O="$T/pedidos_2026-11-23/peso_jogo"
while [ -d .trava_unity ] || [ -n "$(tasklist | grep -i '^Unity.exe')" ]; do [ -e .PARAR_MEMORIA ] && { echo PARAR_MEMORIA; exit 0; }; sleep 3; done
mkdir .trava_unity || { echo "trava pega por outro"; exit 0; }
mkdir .trava_codigo 2>/dev/null
echo "P09 — Play 12 — $(date +%H:%M) (coordenador)" > .trava_unity/dono.txt; cp .trava_unity/dono.txt .trava_codigo/dono.txt
powershell -NoProfile -Command "Get-CimInstance Win32_Process | Where-Object { (\$_.Name -eq 'dotnet.exe' -and \$_.CommandLine -match 'VBCSCompiler') -or \$_.Name -eq 'Unity.ILPP.Runner.exe' } | ForEach-Object { Stop-Process -Id \$_.ProcessId -Force }" > /dev/null 2>&1
sleep 10
bash $P9/play12.sh > $P9/medidas/play12_saida.txt 2>&1 & PJ=$!
k=0
while kill -0 $PJ 2>/dev/null; do
  sleep 15
  r=$(timeout 60 bash rs.sh peso_jogo_play.cs 40 2>&1 | tail -n 1)
  if echo "$r" | grep -q "alocado"; then
    k=$((k+1)); echo "$r" | grep -o '"result":"[^"]*' | cut -c11-700 | sed "s/^/$(date +%H:%M:%S) PESO /"
    if [ $k -eq 2 ]; then
      timeout 120 bash rs.sh peso_setores_texturas.cs 90 2>&1 | tail -n 1 > "$O/pst_depois.txt"
      python -I -c "
import json,sys
l=open(sys.argv[1],encoding='utf-8',errors='replace').read(); i=l.find('{')
try:
  d,_=json.JSONDecoder().raw_decode(l[i:]); print(d.get('result') or d.get('diagnostics'))
except Exception as e: print('sem leitura', l[:200])" "$O/pst_depois.txt" | head -45 | cut -c1-200
    fi
    if [ $k -eq 3 ]; then timeout 120 bash rs.sh chao_visual_colisor.cs 90 2>&1 | tail -n 1 > "$O/chao.txt"; python -I -X utf8 -c "
import json,sys
l=open(sys.argv[1],encoding='utf-8',errors='replace').read(); i=l.find('{')
try:
  d,_=json.JSONDecoder().raw_decode(l[i:]); print(d.get('result') or d.get('diagnostics'))
except Exception as e: print('sem leitura', l[:200])" "$O/chao.txt" | sed "s/^/CHAO /" | head -40; fi
    [ $k -ge 4 ] && break
  fi
done
wait $PJ; echo "ANIMAIS 12 saida=$? $(date +%H:%M)"
tail -n 40 $P9/medidas/play12_saida.txt | cut -c1-320
md5sum "../PipaVerse-Unity63/Assets/PipaVerse/Scripts/Demo/Cachorro.cs" | cut -c1-8
git -C .. log --oneline -4 | cut -c1-140
git -C .. status --short PipaVerse-Unity63/ProjectSettings | head -3
if grep -q "^P09" .trava_unity/dono.txt 2>/dev/null && [ -z "$(tasklist | grep -i '^Unity.exe')" ]; then
  rm -f .trava_unity/dono.txt .trava_codigo/dono.txt; rmdir .trava_unity .trava_codigo 2>/dev/null; echo "travas soltas"
fi
tail -n 1 vigia_maquina/vigia_maquina.log | cut -c1-90
