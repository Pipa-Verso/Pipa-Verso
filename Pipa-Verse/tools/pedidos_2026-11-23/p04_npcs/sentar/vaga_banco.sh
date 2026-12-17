#!/bin/bash
# 25/11/2026 (P04 SENTAR). Uso: bash vaga_sentar.sh <tag do Play> [aplicar]
# Pega tools/.trava_unity (espera conferindo a cada 20 s, até 40 min), com "aplicar" copia os .cs da cópia (sentar/) para Assets com o editor
# FORA do Play, reabre o editor (compila na abertura; 0 "error CS" e dll mais nova que o arquivo), roda UM Play (rodada9.sh <tag>), fecha o editor,
# devolve o QualitySettings, confere o save e solta a trava NA HORA. Qualquer saída solta a trava.
set -u
TAG="${1:?tag}"; APLICAR="${2:-}"
W="D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-11-23/p04_npcs"; M="$W/medidas"; T="D:/Pipa Verse/Pipa-Verse/tools"
D="D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63"; S="$D/Assets/PipaVerse/Scripts"; cd "$W"
SAVE="$(cygpath -m "$USERPROFILE")/AppData/LocalLow/Pipa Verse/Pipa Verse/save/jogador.json"
LOGF="$M/sentar.log"; log() { echo "$(date +%H:%M:%S) [sentar $TAG] $*" | tee -a "$LOGF"; }
ping() { ( cd "$T" && timeout 50 bash rs.sh p04_ping.cs 20 2>&1 ) | grep -o 'play=[A-Za-z]*' | head -1; }
compilando() { ( cd "$T" && timeout 50 bash rs.sh p04_ping.cs 20 2>&1 ) | grep -o 'compilando=[A-Za-z]*' | head -1; }
pid_projeto() { local p; p=$(tasklist //v //fo csv //nh //fi "IMAGENAME eq Unity.exe" 2>/dev/null | grep -i "PipaVerse-Unity63" | head -1 | cut -d, -f2 | tr -d '"'); [ -n "$p" ] && echo "$p"; }
livre() { tail -n 1 "$T/vigia_maquina/vigia_maquina.log" | grep -o 'livre=[0-9,]*' | cut -d= -f2 | tr ',' '.'; }
fechar() {
  pid_projeto >/dev/null || return 0
  [ "$(ping)" = "play=True" ] && { ( cd "$T" && timeout 70 bash rs.sh parar_play.cs 30 >/dev/null 2>&1 ); sleep 8; }
  ( cd "$T" && timeout 50 bash rs.sh p04_fechar.cs 20 >/dev/null 2>&1 )
  for i in $(seq 1 12); do pid_projeto >/dev/null || break; sleep 5; done
  local pid; pid=$(pid_projeto)
  if [ -n "$pid" ]; then log "editor não fechou em 60 s: encerro só o processo do projeto (PID $pid)"; taskkill //PID "$pid" >/dev/null 2>&1
    for i in $(seq 1 6); do pid_projeto >/dev/null || break; sleep 5; done
    pid_projeto >/dev/null && { taskkill //F //PID "$pid" >/dev/null 2>&1; sleep 10; }; fi
  pid_projeto >/dev/null && { log "editor do projeto ainda de pé"; return 6; }; return 0; }
abrir() {
  powershell -NoProfile -Command "Start-Process -FilePath 'C:\Program Files\Unity\Hub\Editor\6000.3.25f1\Editor\Unity.exe' -ArgumentList '-projectPath \"D:\Pipa Verse\Pipa-Verse\PipaVerse-Unity63\"'"
  for i in $(seq 1 60); do [ "$(ping)" = "play=False" ] && break; sleep 10; done
  [ "$(ping)" = "play=False" ] || { log "editor não respondeu"; return 6; }
  for i in $(seq 1 24); do [ "$(compilando)" = "compilando=False" ] && break; sleep 5; done
  log "editor de pé ($(compilando))"; }
soltar() { fechar; ( cd "D:/Pipa Verse/Pipa-Verse" && git checkout -- PipaVerse-Unity63/ProjectSettings/QualitySettings.asset )
  log "save md5 $(md5sum "$SAVE" | cut -c1-8) | editor $(pid_projeto >/dev/null && echo ABERTO || echo fechado)"
  rm -f "$T/.trava_unity/dono.txt"; rmdir "$T/.trava_unity" 2>/dev/null && log "trava solta" || log "TRAVA NÃO SOLTA"; }

[ -e "$T/.PARAR_MEMORIA" ] && { log "existe .PARAR_MEMORIA — paro"; exit 4; }
ok=0; for i in $(seq 1 120); do mkdir "$T/.trava_unity" 2>/dev/null && { ok=1; break; }; sleep 20; done
[ $ok = 1 ] || { log "trava ocupada por 40 min ($(cat "$T/.trava_unity/dono.txt" 2>/dev/null)) — desisto sem tocar em nada"; exit 5; }
echo "SENTAR — $(date '+%d/%m %H:%M')" > "$T/.trava_unity/dono.txt"; log "trava minha (esperei $((i*20-20)) s)"
trap soltar EXIT

fechar || exit 6
if [ "$APLICAR" = aplicar ]; then
  pid_projeto >/dev/null && { log "editor de pé: não gravo em Assets"; exit 6; }
  cp "$S/Personagem.cs" antes/Personagem_antes_sentar_2026-11-25_2135.cs; python -I sentar/aplicar_personagem.py "$S/Personagem.cs" && log "Personagem.cs: ramo do NPC aplicado (editor fechado)" || { log "Personagem.cs: troca NÃO aplicada"; exit 1; }
fi
[ "$(awk -v l="$(livre)" 'BEGIN{print (l >= 9) ? 1 : 0}')" = 1 ] || { log "livre $(livre) GB < 9 — não abro"; exit 8; }
L0=$(grep -c "" "$LOCALAPPDATA/Unity/Editor/Editor.log" 2>/dev/null || echo 0)
abrir || exit 6
# o Editor.log é recriado na abertura: os erros de compilação são procurados no arquivo inteiro
erros=$(grep -a "error CS" "$LOCALAPPDATA/Unity/Editor/Editor.log" | sort -u | head -4)
[ -n "$erros" ] && { log "ERRO CS: ${erros:0:700}"; exit 1; }
[ "$D/Library/ScriptAssemblies/Assembly-CSharp.dll" -nt "$S/Personagem.cs" ] || { log "a dll não é mais nova que CadeiraConferida.cs"; exit 1; }
log "compilou 0 error CS (dll $(date -r "$D/Library/ScriptAssemblies/Assembly-CSharp.dll" +%H:%M:%S))"
[ "$(ping)" = "play=False" ] || { log "editor não está parado"; exit 6; }
T0=$SECONDS; bash rodada9.sh "$TAG"; rc=$?; log "Play terminou (rodada9 saiu $rc) em $((SECONDS-T0)) s"
python -I sentar/juiz.py "$M" "${TAG}_" 2>&1 | tee -a "$LOGF" | cut -c1-320
exit 0
