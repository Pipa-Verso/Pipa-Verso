#!/bin/bash
# agente LL: abre o editor da cópia (trava web), lê os perfis C:/pvperf/perfil_<nome>.raw (LL_perfil + LL_arvore) e fecha sem salvar
T="/d/Pipa Verse/Pipa-Verse/tools"; L="$T/agentes_2026-11-06/LL_render"
cd "$T"; until mkdir .trava_unity_web 2>/dev/null; do sleep 20; done; echo "LL ler perfis ($*)" > .trava_unity_web/dono.txt; date
pid=$(powershell -NoProfile -Command "Start-Process -FilePath 'C:\Program Files\Unity\Hub\Editor\6000.3.25f1\Editor\Unity.exe' -ArgumentList '-projectPath \"D:\Pipa Verse\PipaVerse-Web\"' -PassThru | % Id" | tr -d '\r'); echo "editor web pid $pid"
sleep 90; for i in $(seq 1 40); do o=$(bash "$L/rs_web.sh" "$T/ue/rs/so_play.cs" 30 2>&1 | tail -1); echo "$o" | grep -q '"success":true' && break; sleep 10; done; echo "$o" | grep -o '"result":"[^"]*"'
for n in "$@"; do
  sed "s/@ARG@/arquivo_$n/" "$L/LL_perfil.cs" > "$L/_run_perfil_$n.cs"; sed "s/@ARG@/$n/" "$L/LL_arvore.cs" > "$L/_run_arvore_$n.cs"
  bash "$L/rs_web.sh" "$L/_run_perfil_$n.cs" 1200 2>&1 | tail -1 | cut -c1-300
  bash "$L/rs_web.sh" "$L/_run_arvore_$n.cs" 1200 2>&1 | tail -1 | cut -c1-300
done
powershell -NoProfile -Command "(Get-Process -Id $pid).CloseMainWindow()" ; sleep 40
tasklist //FI "PID eq $pid" | grep -q "$pid" && { echo "editor web ainda aberto: diálogo? forçando"; taskkill //F //PID $pid; sleep 5; }
cd "/d/Pipa Verse/PipaVerse-Web"; git status --short ProjectSettings 2>/dev/null | head
cd "$T"; rm -f .trava_unity_web/dono.txt; rmdir .trava_unity_web; echo "trava web solta"; date
