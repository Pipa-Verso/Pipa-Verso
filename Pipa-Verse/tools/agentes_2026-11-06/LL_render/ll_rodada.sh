#!/bin/bash
# agente LL 06/11/2026 — uma rodada na cópia PipaVerse-Web (trava tools/.trava_unity_web):
#   copia LL_render/novo/* para PipaVerse-Web/Assets/PipaVerse/Scripts (cópia do original da Web em LL_render/antes_web/ na 1ª vez),
#   build dev (BuildWindows.GerarDev), perfil (-percurso-curto -qualidade 2, marcadores 30 s + 75 s, Profiler em C:/pvperf/perfil.raw),
#   [CENSO=1] rodada com -censo 30, [FOTOS=1] fotos -conferir do roteiro W. Save: cópia antes e cmp depois de cada execução.
# Uso: NOME=antes CENSO=1 FOTOS=1 [SEMBUILD=1] bash ll_rodada.sh
NOME="${NOME:?NOME}"
S=/c/Users/USURIO~2/AppData/Local/Temp/claude/9755f735e9a4ba49/0dc3cc47-62cc-461a-a86b-bb97af942136/scratchpad
T="/d/Pipa Verse/Pipa-Verse/tools"; L="$T/agentes_2026-11-06/LL_render"; W="/d/Pipa Verse/PipaVerse-Web/Assets/PipaVerse/Scripts"
E="/d/Pipa Verse/Pipa-Verse/production/qa/evidence/render-2026-11-06"; mkdir -p "$E"
SV="/c/Users/Usuário/AppData/LocalLow/Pipa Verse/Pipa Verse/save"
D="/d/Pipa Verse/PipaVerse-Web/Build/WindowsDev"
cd "$T"; until mkdir .trava_unity_web 2>/dev/null; do sleep 20; done; echo "LL render ($NOME)" > .trava_unity_web/dono.txt; date
solta() { cd "$T"; rm -f .trava_unity_web/dono.txt; rmdir .trava_unity_web; echo "trava web solta"; }
if [ -z "$SEMBUILD" ]; then
  SRC="${SRC:-novo}"; cd "$L/$SRC"
  for f in $(find . -name "*.cs" -o -name "*.cs.meta" | sed 's#^\./##'); do
    mkdir -p "$L/antes_web/$(dirname "$f")"
    [ -f "$W/$f" ] && [ ! -f "$L/antes_web/$f" ] && cp -p "$W/$f" "$L/antes_web/$f"
    mkdir -p "$W/$(dirname "$f")"; cmp -s "$f" "$W/$f" || { cp -p "$f" "$W/$f"; echo "copiado $f"; }
  done
  cd "$T"
  pid=$(powershell -NoProfile -ExecutionPolicy Bypass -File web/lancar_WindowsDev.ps1 | grep -o '[0-9]\+' | tail -1); echo "build dev pid $pid"
  until ! tasklist //FI "PID eq $pid" | grep -q "$pid"; do sleep 30; done; date
  grep -E "Build Windows:" web/unity_WindowsDev.log | tail -1; grep "error CS" web/unity_WindowsDev.log | head -5
  grep -q "Build Windows: Succeeded" web/unity_WindowsDev.log || { echo BUILD_FALHOU; solta; exit 1; }
  # .meta gerado pelo build para arquivo novo volta para novo/ (o mesmo GUID vai para o projeto principal)
  [ "$SRC" = novo ] && cd "$L/novo" && for f in $(find . -name "*.cs" | sed 's#^\./##'); do [ -f "$f.meta" ] || cp -p "$W/$f.meta" "$f.meta" 2>/dev/null; done
fi
# 1) perfil
if [ -z "$SEMPERFIL" ]; then

cp -p "$SV/jogador.json" "$S/ll_save_$NOME.json"
mkdir -p /c/pvperf; rm -f /c/pvperf/perfil.raw "$D/desempenho_marcadores.txt"
cd "$D"; ./PipaVerse.exe -percurso-curto -qualidade 2 -screen-fullscreen 0 -screen-width 1600 -screen-height 900 -profiler-enable -profiler-log-file C:/pvperf/perfil.raw -profiler-maxusedmemory 268435456 -marcadores-em 30 -marcadores-por 75 -logFile "$S/ll_player_$NOME.log" &
for i in $(seq 1 120); do sleep 10; [ -f desempenho_marcadores.txt ] && break; done
sleep 3; taskkill //IM PipaVerse.exe >/dev/null 2>&1; sleep 10; taskkill //F //IM PipaVerse.exe >/dev/null 2>&1; wait
ls -la /c/pvperf/perfil.raw; cp desempenho_marcadores.txt "$E/marcadores_$NOME.txt"; tail -8 desempenho.txt > "$E/desempenho_$NOME.txt"; head -20 "$E/marcadores_$NOME.txt"
cmp "$SV/jogador.json" "$S/ll_save_$NOME.json" && echo "save_igual_perfil_$NOME"
cp -p /c/pvperf/perfil.raw "/c/pvperf/perfil_$NOME.raw" 2>/dev/null
fi
cd "$D"
# 2) censo
if [ -n "$CENSO" ]; then
  cp -p "$SV/jogador.json" "$S/ll_save_${NOME}_c.json"; rm -f "$D/censo_render.txt"
  ./PipaVerse.exe -percurso-curto -qualidade 2 -screen-fullscreen 0 -screen-width 1600 -screen-height 900 -censo 30 -logFile "$S/ll_censo_$NOME.log" &
  for i in $(seq 1 120); do sleep 10; [ -f censo_render.txt ] && [ $(grep -c "^=== censo" censo_render.txt) -ge 3 ] && break; done
  sleep 5; taskkill //IM PipaVerse.exe >/dev/null 2>&1; sleep 10; taskkill //F //IM PipaVerse.exe >/dev/null 2>&1; wait
  cp censo_render.txt "$E/censo_$NOME.txt"; wc -l "$E/censo_$NOME.txt"
  cmp "$SV/jogador.json" "$S/ll_save_${NOME}_c.json" && echo "save_igual_censo_$NOME"
fi
# 3b) fotos da floresta (roteiro do LL)
if [ -n "$FLORESTA" ]; then
  cp -p "$SV/jogador.json" "$S/ll_save_${NOME}_fl.json"
  rm -rf conferir; ./PipaVerse.exe -conferir "D:/Pipa Verse/Pipa-Verse/tools/agentes_2026-11-06/LL_render/roteiro_floresta_LL.txt" -screen-fullscreen 0 -screen-width 1600 -screen-height 900 -logFile "$S/ll_floresta_$NOME.log"
  mkdir -p "$E/floresta_$NOME"; cp conferir/* "$E/floresta_$NOME/" 2>/dev/null; ls "$E/floresta_$NOME" | wc -l
  cmp "$SV/jogador.json" "$S/ll_save_${NOME}_fl.json" && echo "save_igual_floresta_$NOME"
fi
# 3) fotos
if [ -n "$FOTOS" ]; then
  cp -p "$SV/jogador.json" "$S/ll_save_${NOME}_f.json"
  rm -rf conferir; ./PipaVerse.exe -conferir "D:\Pipa Verse\Pipa-Verse\tools\agentes_2026-11-05\W_conferir\roteiro_conferir.txt" -screen-fullscreen 0 -screen-width 1600 -screen-height 900 -logFile "$S/ll_conferir_$NOME.log"
  mkdir -p "$E/conferir_$NOME"; cp conferir/* "$E/conferir_$NOME/" 2>/dev/null; ls "$E/conferir_$NOME" | wc -l
  cmp "$SV/jogador.json" "$S/ll_save_${NOME}_f.json" && echo "save_igual_fotos_$NOME"
fi
solta; echo FIM; date
