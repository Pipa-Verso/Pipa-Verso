#!/bin/bash
cd "D:/Pipa Verse/Pipa-Verse/tools"
B=agentes_21-10/T25_rampa/antes_29-10/unity; O=agentes_21-10/T25_rampa
for k in $(seq 1 300); do
  until mkdir .trava_unity 2>/dev/null; do python -c "import time;time.sleep(2)"; done
  echo "cenário T25 (agente 29/10) aplicar R1 + NavMesh LajeNova $(date +%H:%M)" > .trava_unity/dono.txt
  r=$(timeout 60 bash rs.sh so_play.cs 40 | grep -o 'play=[A-Za-z]* compilando=[A-Za-z]*')
  if [[ "$r" == *play=False*compilando=False* ]]; then break; fi
  rm -f .trava_unity/dono.txt; rmdir .trava_unity; python -c "import time;time.sleep(15)"
done
cp ../PipaVerse-Unity63/Assets/PipaVerse/Cenas/ReeloCity.unity $B/ReeloCity_antes_T25_29-10.unity
bash cen29_r.sh cen29_t25_aplicar.cs 900 $O/aplicar_unity_29-10.txt | cut -c1-1500
bash cen29_r.sh r1_navmesh_ln.cs 900 $O/navmesh_29-10.txt | cut -c1-300
echo "blocos !u!115: $(grep -c -- '--- !u!115' ../PipaVerse-Unity63/Assets/PipaVerse/Cenas/ReeloCity.unity)"
grep -c "error CS" "$LOCALAPPDATA/Unity/Editor/Editor.log"
rm -f .trava_unity/dono.txt; rmdir .trava_unity; echo "trava solta $(date +%H:%M)"
