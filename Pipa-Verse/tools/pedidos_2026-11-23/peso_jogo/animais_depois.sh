#!/bin/bash
# 26/11/2026: depois de peso, corrida, banco e andar: Play 12 dos animais de novo (agora com a chave do cachorro achada pelo medidor)
# e, no fim, devolve as configurações que o editor regravou (ProjectSettings/VersionControlSettings) com o Unity fechado.
T="D:/Pipa Verse/Pipa-Verse/tools"; R="D:/Pipa Verse/Pipa-Verse"; cd "$T" || exit 1
ocupado() {
  [ -d .trava_unity ] && return 0
  [ -n "$(tasklist | grep -i '^Unity.exe')" ] && return 0
  n=$(powershell -NoProfile -Command "(Get-CimInstance Win32_Process | Where-Object { \$_.Name -eq 'bash.exe' -and (\$_.CommandLine -match 'peso_play.sh|corrida_depois|banco_e_andar_depois|vaga_clipes|jbw2_tudo|jbs_tudo') -and \$_.CommandLine -notmatch 'animais_depois' } | Measure-Object).Count")
  [ "${n//[^0-9]/}" != "0" ]
}
sleep 180
while ocupado; do [ -e .PARAR_MEMORIA ] && { echo PARAR_MEMORIA; exit 0; }; sleep 15; done
cd "$R"; git checkout -- PipaVerse-Unity63/ProjectSettings/ProjectSettings.asset PipaVerse-Unity63/ProjectSettings/VersionControlSettings.asset PipaVerse-Unity63/ProjectSettings/NavMeshAreas.asset PipaVerse-Unity63/ProjectSettings/TimelineSettings.asset 2>/dev/null
echo "$(date +%H:%M) ProjectSettings devolvidas: $(git status --short PipaVerse-Unity63/ProjectSettings | wc -l) modificados"
cd "$T"; bash "$T/pedidos_2026-11-23/peso_jogo/play12_com_peso.sh"
cd "$R"; git checkout -- PipaVerse-Unity63/ProjectSettings/ProjectSettings.asset PipaVerse-Unity63/ProjectSettings/VersionControlSettings.asset PipaVerse-Unity63/ProjectSettings/NavMeshAreas.asset PipaVerse-Unity63/ProjectSettings/TimelineSettings.asset 2>/dev/null
echo "$(date +%H:%M) ProjectSettings devolvidas no fim: $(git status --short PipaVerse-Unity63/ProjectSettings | wc -l) modificados"
