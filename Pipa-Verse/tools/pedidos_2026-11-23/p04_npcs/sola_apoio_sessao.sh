#!/bin/bash
# 26/11/2026 (P04 SOLA DO APOIO, ordem do coordenador 01:20): UMA sessão do editor, DOIS Plays com o MESMO medidor:
#   Play "<tag>antes" (Assets como está) -> play=False -> aplica o patch -> compila 0 erros -> Play "<tag>" (agora) -> fecha -> solta a trava.
# Uso: bash sola_apoio_sessao.sh <tag> <aplicar.py>.  Quem chama JÁ tem tools/.trava_unity com "SOLA" no dono.txt.
# Erro de compilação do patch: desfaz na hora (play=False), recompila, fecha, solta. Editor acima de 8 GB entre os Plays: fecha e reabre.
# Editor que não responde (Safe Mode/"Error!"): fecha sem gravar nada em Assets e solta.
set -u
TAG="${1:?tag}"; AP="${2:?aplicar.py}"
T="D:/Pipa Verse/Pipa-Verse/tools"; W="$T/pedidos_2026-11-23/p04_npcs"; M="$W/medidas"; D="D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63"
F="$D/Assets/PipaVerse/Scripts/Avatar/PesNoChaoNpc.cs"; LOGU="$LOCALAPPDATA/Unity/Editor/Editor.log"
SAVE="$(cygpath -m "$USERPROFILE")/AppData/LocalLow/Pipa Verse/Pipa Verse/save/jogador.json"
log() { echo "$(date +%H:%M:%S) [sola_sessao] $*" | tee -a "$M/rodada2.log"; }
ping() { ( cd "$T" && timeout 50 bash rs.sh p04_ping.cs 20 2>&1 ) | grep -o 'play=[A-Za-z]* compilando=[A-Za-z]*' | head -1; }
pid_projeto() { local p; p=$(tasklist //v //fo csv //nh //fi "IMAGENAME eq Unity.exe" 2>/dev/null | grep -i "PipaVerse-Unity63" | head -1 | cut -d, -f2 | tr -d '"'); [ -n "$p" ] && echo "$p"; }
mem_editor() { local p; p=$(pid_projeto); [ -z "$p" ] && { echo 0; return; }; tasklist //fo csv //nh //fi "PID eq $p" 2>/dev/null | head -1 | awk -F'","' '{gsub(/[^0-9]/,"",$5); print int($5/1024)}'; }
fechar_editor() { ( cd "$T" && timeout 50 bash rs.sh parar_play.cs 20 >/dev/null 2>&1 ); sleep 3; ( cd "$T" && timeout 50 bash rs.sh p04_fechar.cs 20 >/dev/null 2>&1 ); for i in $(seq 1 12); do pid_projeto >/dev/null || break; sleep 5; done
  local p; p=$(pid_projeto); [ -n "$p" ] && { log "editor não fechou em 60 s: encerro só o processo do projeto (PID $p)"; taskkill //PID "$p" >/dev/null 2>&1; sleep 20; pid_projeto >/dev/null && taskkill //F //PID "$p" >/dev/null 2>&1; sleep 5; }
  for i in $(seq 1 6); do tasklist | grep -qi "^Unity.exe" || break; sleep 3; done; log "Unity fechado: $(tasklist | grep -ci '^Unity.exe') processos"; }
soltar() { ( cd "D:/Pipa Verse/Pipa-Verse" && git checkout -- PipaVerse-Unity63/ProjectSettings/QualitySettings.asset ); log "save md5 $(md5sum "$SAVE" | cut -c1-8)"; rm -f "$T/.trava_unity/dono.txt"; rmdir "$T/.trava_unity" && log "trava solta"; }
abrir() { log "abrindo o editor (livre $(tail -n 1 "$T/vigia_maquina/vigia_maquina.log" | grep -o 'livre=[0-9,]*GB'))"
  powershell -NoProfile -Command "Start-Process -FilePath 'C:\Program Files\Unity\Hub\Editor\6000.3.25f1\Editor\Unity.exe' -ArgumentList '-projectPath \"D:\Pipa Verse\Pipa-Verse\PipaVerse-Unity63\"'"
  for i in $(seq 1 60); do ping | grep -q "play=False" && break; sleep 10; done
  for i in $(seq 1 36); do ping | grep -q "compilando=False" && break; sleep 5; done
  ping | grep -q "play=False compilando=False"; }
grep -q "SOLA" "$T/.trava_unity/dono.txt" 2>/dev/null || { log "a trava não é minha"; exit 2; }
[ -e "$T/.PARAR_MEMORIA" ] && { log ".PARAR_MEMORIA: paro"; soltar; exit 5; }
tasklist | grep -qi "^Unity.exe" && { log "há Unity aberto de outro — não abro um segundo"; soltar; exit 3; }
abrir || { log "editor não respondeu ($(ping)) — Safe Mode/Error? nada gravado em Assets"; tail -n 400 "$LOGU" | grep -a "error CS\|Safe Mode\|UnityLockfile" | sort -u | head -5 | cut -c1-300; fechar_editor; soltar; exit 6; }
erros=$(grep -a "error CS" "$LOGU" | sort -u | head -5)
[ -n "$erros" ] && { log "error CS na abertura (não é meu; sem Play): ${erros:0:400}"; fechar_editor; soltar; exit 21; }
log "editor de pé, 0 error CS ($(ping); editor $(mem_editor) MB)"
bash "$W/sola_apoio_play.sh" "${TAG}antes"; rc=$?; log "Play ${TAG}antes terminou (rc $rc)"
[ $rc -ne 0 ] && { fechar_editor; soltar; exit $rc; }
for i in $(seq 1 12); do ping | grep -q "play=False compilando=False" && break; sleep 5; done
ping | grep -q "play=False compilando=False" || { log "editor não voltou a play=False — NADA gravado em Assets"; fechar_editor; soltar; exit 7; }
ME=$(mem_editor); L0=$(grep -c "" "$LOGU"); log "entre os Plays: editor $ME MB, play=False conferido — aplico o patch"
python -I "$AP" > "$M/sola_apoio_aplicar_$TAG.txt" 2>&1 || { log "patch não encaixou: $(head -c 200 "$M/sola_apoio_aplicar_$TAG.txt") — nada gravado"; fechar_editor; soltar; exit 4; }
log "$(head -c 120 "$M/sola_apoio_aplicar_$TAG.txt")"
if [ "${ME:-0}" -gt 8000 ]; then log "editor acima de 8 GB: fecho e reabro antes do Play (regra de máquina)"; fechar_editor; L0=0; abrir || { log "editor não reabriu — desfaço o patch"; python -I "$AP" --desfazer | head -c 80; fechar_editor; soltar; exit 6; }
else ( cd "$T" && timeout 100 bash rs.sh compilar_agora.cs 60 >/dev/null 2>&1 ); fi
for i in $(seq 1 36); do [ "$D/Library/ScriptAssemblies/Assembly-CSharp.dll" -nt "$F" ] && ping | grep -q "compilando=False" && break; sleep 5; done
erros=$(tail -n +"$((L0+1))" "$LOGU" | grep -a "error CS" | sort -u | head -5); NOVA=$([ "$D/Library/ScriptAssemblies/Assembly-CSharp.dll" -nt "$F" ] && echo sim || echo NAO)
log "compilação do patch: dll mais nova que PesNoChaoNpc.cs: $NOVA | error CS: ${erros:-0}"
if [ -n "$erros" ] || [ "$NOVA" = NAO ]; then echo "$erros" > "$M/sola_apoio_${TAG}_erros_cs.txt"
  ping | grep -q "play=False" && { python -I "$AP" --desfazer | head -c 80; ( cd "$T" && timeout 100 bash rs.sh compilar_agora.cs 60 >/dev/null 2>&1 ); sleep 20; log "patch DESFEITO (Assets = HEAD)"; }
  fechar_editor; soltar; exit 20; fi
bash "$W/sola_apoio_play.sh" "$TAG"; rc=$?; log "Play $TAG terminou (rc $rc)"
fechar_editor; soltar; exit $rc
