#!/bin/bash
cd "D:/Pipa Verse/Pipa-Verse/tools"; L=agentes_12-11/faseB/faseB.log
p(){ # nome arg espera
  for k in $(seq 1 30); do x=$(timeout 80 bash rs.sh so_play.cs 50 | grep -o 'play=[A-Za-z]*'); [ -n "$x" ] && break; sleep 20; done
  [[ "$x" == "play=True" ]] || { echo "$(date +%T) PLAY CAIU antes de $1 ($x)" >> $L; exit 1; }
  f=$1; if [ -n "$2" ]; then sed "s#@ARG@#$2#g" ue/rs/$1.cs > ue/rs/${1}_fb.cs; f=${1}_fb; fi
  echo "=== $(date +%T) $1 $2 (livre $(powershell -NoProfile -Command '[math]::Round((Get-CimInstance Win32_OperatingSystem).FreePhysicalMemory/1MB,1)') GB)" >> $L
  bash rs.sh $f.cs 120 2>&1 | grep -o '"result":"[^"]*"\|"message":"[^"]*error[^"]*"' | cut -c1-600 >> $L
  sleep ${3:-5}
  bash rs.sh so_play.cs 50 >/dev/null 2>&1
}
p t25_prova antes 130
p t02_prova "" 20
p t03_prova "" 60
p t04_prova "" 120
p t07_prova_depois "" 50
p t11_prova "" 60
p t13_prova "" 60
p t29_prova "" 45
p t30_prova "" 30
p t21_prova "" 30
p t20_prova "" 40
p t01_prova "" 45
p t05_prova "" 55
p t24_prova "" 50
p t35_prova "" 50
p t34_prova "" 60
p t18_prova "" 55
p t18_prova "" 5
p t23_prova "" 95
p t23_prova "" 5
p t12_prova "" 100
p t06_prova "" 130
p t27_prova "" 70
p t10_prova "" 190
p t16_prova_compila "" 2
p t16_prova "" 310
p t08_prova "" 190
p t26_prova "" 160
p t31_prova_todas "" 220
p t31_prova_ler "" 2
p t17_prova "" 60
p t17_prova_ler "" 2
p t19_prova "" 60
p t15_prova "" 120
p t32_prova "" 120
p t36_prova "" 210
p t36_prova "ler depois" 2
p t33_prova "" 250
echo "=== FIM FASE B $(date +%T)" >> $L
