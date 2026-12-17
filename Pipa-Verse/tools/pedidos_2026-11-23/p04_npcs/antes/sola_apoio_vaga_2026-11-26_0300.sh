#!/bin/bash
# 25/11/2026 (P04 SOLA DO APOIO). Uso: bash sola_apoio_vaga.sh <tag> [arquivo_de_referencia_da_compilacao]
# Quem chama JÁ tem tools/.trava_unity com "SOLA" no dono.txt. Abre o editor (um só), confere a compilação (se pedido), roda UM Play
# (sola_apoio_play.sh), fecha o editor, devolve QualitySettings e SOLTA a trava na hora.
set -u
TAG="${1:?tag}"; REF="${2:-}"
T="D:/Pipa Verse/Pipa-Verse/tools"; W="$T/pedidos_2026-11-23/p04_npcs"; M="$W/medidas"; D="D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63"
SAVE="C:/Users/Usuário/AppData/LocalLow/Pipa Verse/Pipa Verse/save/jogador.json"
log() { echo "$(date +%H:%M:%S) [sola_vaga] $*" | tee -a "$M/rodada2.log"; }
ping() { ( cd "$T" && timeout 50 bash rs.sh p04_ping.cs 20 2>&1 ) | grep -o 'play=[A-Za-z]* compilando=[A-Za-z]*' | head -1; }
pid_projeto() { local p; p=$(tasklist //v //fo csv //nh //fi "IMAGENAME eq Unity.exe" 2>/dev/null | grep -i "PipaVerse-Unity63" | head -1 | cut -d, -f2 | tr -d '"'); [ -n "$p" ] && echo "$p"; }
fechar() { ( cd "$T" && timeout 50 bash rs.sh parar_play.cs 20 >/dev/null 2>&1 ); sleep 3; ( cd "$T" && timeout 50 bash rs.sh p04_fechar.cs 20 >/dev/null 2>&1 ); for i in $(seq 1 12); do pid_projeto >/dev/null || break; sleep 5; done
  local p; p=$(pid_projeto); [ -n "$p" ] && { log "editor não fechou em 60 s: encerro só o processo do projeto (PID $p)"; taskkill //PID "$p" >/dev/null 2>&1; sleep 20; pid_projeto >/dev/null && taskkill //F //PID "$p" >/dev/null 2>&1; sleep 5; }
  log "Unity fechado: $(tasklist | grep -ci '^Unity.exe') processos"
  ( cd "D:/Pipa Verse/Pipa-Verse" && git checkout -- PipaVerse-Unity63/ProjectSettings/QualitySettings.asset )
  log "save md5 $(md5sum "$SAVE" | cut -c1-8)"
  rm -f "$T/.trava_unity/dono.txt"; rmdir "$T/.trava_unity" && log "trava solta"; }
grep -q "SOLA" "$T/.trava_unity/dono.txt" 2>/dev/null || { log "a trava não é minha"; exit 2; }
[ -e "$T/.PARAR_MEMORIA" ] && { log ".PARAR_MEMORIA: paro"; rm -f "$T/.trava_unity/dono.txt"; rmdir "$T/.trava_unity"; exit 5; }
if tasklist | grep -qi "^Unity.exe"; then log "já há Unity aberto ($(pid_projeto)) — fecho e reabro limpo"; ( cd "$T" && timeout 50 bash rs.sh p04_fechar.cs 20 >/dev/null 2>&1 ); for i in $(seq 1 12); do tasklist | grep -qi "^Unity.exe" || break; sleep 5; done
  tasklist | grep -qi "^Unity.exe" && { log "Unity de outro continua aberto — não abro um segundo; solto a trava"; rm -f "$T/.trava_unity/dono.txt"; rmdir "$T/.trava_unity"; exit 3; }; fi
log "abrindo o editor ($TAG; livre $(tail -n 1 "$T/vigia_maquina/vigia_maquina.log" | grep -o 'livre=[0-9,]*GB'))"
powershell -NoProfile -Command "Start-Process -FilePath 'C:\Program Files\Unity\Hub\Editor\6000.3.25f1\Editor\Unity.exe' -ArgumentList '-projectPath \"D:\Pipa Verse\Pipa-Verse\PipaVerse-Unity63\"'"
for i in $(seq 1 60); do ping | grep -q "play=False" && break; sleep 10; done
for i in $(seq 1 36); do ping | grep -q "compilando=False" && { [ -z "$REF" ] || [ "$D/Library/ScriptAssemblies/Assembly-CSharp.dll" -nt "$REF" ]; } && break; sleep 5; done
ping | grep -q "play=False compilando=False" || { log "editor não respondeu ($(ping))"; fechar; exit 6; }
erros=$(grep -a "error CS" "$LOCALAPPDATA/Unity/Editor/Editor.log" | sort -u | head -5)
if [ -n "$REF" ]; then NOVA=$([ "$D/Library/ScriptAssemblies/Assembly-CSharp.dll" -nt "$REF" ] && echo sim || echo NAO); log "compilação: dll mais nova que $(basename "$REF"): $NOVA | error CS: ${erros:-0}"
  { [ -n "$erros" ] || [ "$NOVA" = NAO ]; } && { echo "$erros" > "$M/sola_apoio_${TAG}_erros_cs.txt"; fechar; exit 20; }
else [ -n "$erros" ] && { log "error CS na abertura (não é meu; sem Play): ${erros:0:300}"; fechar; exit 21; }; fi
log "editor de pé ($(ping))"
bash "${PLAY_SH:-$W/sola_apoio_play.sh}" "$TAG"; rc=$?; log "Play $TAG terminou (rc $rc)"
fechar; exit $rc
