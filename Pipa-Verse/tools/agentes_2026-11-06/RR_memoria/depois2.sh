#!/usr/bin/env bash
# RR (06/11 noite): 2ª rodada "depois" na build conjunta QQ+UU (já leva os scripts do RR até e600eca1c: sem build só-scripts).
set -u
REPO="/d/Pipa Verse/Pipa-Verse"; WEB="/d/Pipa Verse/PipaVerse-Web"; RR="$REPO/tools/agentes_2026-11-06/RR_memoria"
DEST="/d/Pipa Verse/RR_medir/Windows_rr"; FIMQQ="$REPO/tools/.qq_medicao_fim"
log() { echo "$(date +%H:%M:%S) $*" | tee -a "$RR/depois2_log.txt"; }
while tasklist //FI "IMAGENAME eq PipaVerse.exe" | grep -qi PipaVerse; do sleep 20; done
log "copiando a build conjunta → Windows_rr"
rm -rf "$DEST.novo"; cp -r "$WEB/Build/Windows" "$DEST.novo" && rm -rf "$DEST" && mv "$DEST.novo" "$DEST"; rm -f "$DEST"/*.txt
SAVE_T="$RR/save_teste"; mkdir -p "$SAVE_T"; cp -p "$RR/save_original/jogador.json" "$RR/save_original/jogador.json.bak" "$SAVE_T/"
SAVE_W="$(cygpath -w "$SAVE_T")"; REAL="/c/Users/Usuário/AppData/LocalLow/Pipa Verse/Pipa Verse/save"
medir() { while tasklist //FI "IMAGENAME eq PipaVerse.exe" | grep -qi PipaVerse; do sleep 20; done; log "medindo $1"; bash "$RR/medir.sh" "$@" >> "$RR/depois2_log.txt" 2>&1; md5sum "$REAL"/* | tee -a "$RR/depois2_log.txt"; }
medir depois2_alta_novo "$DEST" 2400 -percurso-novo -save-pasta "$SAVE_W" -qualidade 2
medir depois2_pcfraco_novo "$DEST" 2400 -percurso-novo -save-pasta "$SAVE_W" -pc-fraco -qualidade auto
medir depois2_eduardo_novo "$DEST" 2400 -percurso-novo -save-pasta "$SAVE_W" -pc-fraco -qualidade auto -vram 2048 -ram 14336
medir depois2_minimo_novo "$DEST" 2400 -percurso-novo -save-pasta "$SAVE_W" -qualidade auto -vram 512 -ram 4096
rm -f "$FIMQQ" && log "apagado $FIMQQ"
log "FIM depois2"
