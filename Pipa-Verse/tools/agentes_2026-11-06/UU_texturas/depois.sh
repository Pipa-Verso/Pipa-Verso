#!/usr/bin/env bash
# Agente UU (06/11/2026): depois da build conjunta UU+QQ — copia a build, mede a cidade no PC fraco (percurso curto, como a b3 do QQ)
# e tira as fotos fixas do -conferir (roteiro do W). Save real nunca muda: copiado antes, conferido com cmp no fim.
set -u
REPO="/d/Pipa Verse/Pipa-Verse"; WEB="/d/Pipa Verse/PipaVerse-Web"; UU="$REPO/tools/agentes_2026-11-06/UU_texturas"
DEST="/d/Pipa Verse/UU_medir/Windows_uu"; REAL="/c/Users/Usuário/AppData/LocalLow/Pipa Verse/Pipa Verse/save"
log() { echo "$(date +%H:%M:%S) $*" | tee -a "$UU/depois_log.txt"; }
espera_livre() { while tasklist //FI "IMAGENAME eq PipaVerse.exe" | grep -qi PipaVerse; do sleep 20; done; }
# 06/11 (coordenador): 1) build conjunta UU+QQ (pid 23160) terminada com Succeeded; 2) fim da medição do QQ (.qq_medicao_fim, NÃO apagar);
# 3) nenhum PipaVerse.exe aberto
log "esperando a build conjunta (pid 23160)"
while tasklist //FI "PID eq 23160" | grep -qi unity; do sleep 30; done
grep -q "resultado Succeeded" "$REPO/tools/web/relatorio_build_windows.txt" || { log "BUILD NÃO SUCCEEDED: $(head -c 300 "$REPO/tools/web/relatorio_build_windows.txt") — sem medição"; exit 1; }
[ "$REPO/tools/web/relatorio_build_windows.txt" -nt "$UU/PRONTO_UU_para_QQ.txt" ] || { log "relatorio_build_windows.txt é anterior à build conjunta — sem medição"; exit 1; }
log "build Succeeded; esperando $REPO/tools/.qq_medicao_fim"
until [ -e "$REPO/tools/.qq_medicao_fim" ]; do sleep 30; done
espera_livre
log "copiando Build/Windows -> $DEST"; mkdir -p "$(dirname "$DEST")"
rm -rf "$DEST.novo"; cp -r "$WEB/Build/Windows" "$DEST.novo" && rm -rf "$DEST" && mv "$DEST.novo" "$DEST"; rm -f "$DEST"/*.txt
SAVE_T="$UU/save_teste"; mkdir -p "$SAVE_T"; cp -p "$UU/save_original/jogador.json" "$UU/save_original/jogador.json.bak" "$SAVE_T/"
SAVE_W="$(cygpath -w "$SAVE_T")"
espera_livre; log "medindo depois_pcfraco_curto"
bash "$UU/medir.sh" depois_pcfraco_curto "$DEST" 900 -percurso-curto -memoria -pc-fraco -save-pasta "$SAVE_W" >> "$UU/depois_log.txt" 2>&1
espera_livre; log "medindo depois_minimo_curto"
bash "$UU/medir.sh" depois_minimo_curto "$DEST" 900 -percurso-curto -memoria -vram 512 -ram 4096 -save-pasta "$SAVE_W" >> "$UU/depois_log.txt" 2>&1
espera_livre; log "fotos -conferir"
rm -rf "$DEST/conferir"
bash "$UU/medir.sh" depois_conferir "$DEST" 900 -conferir "$(cygpath -w "$REPO/tools/agentes_2026-11-05/W_conferir/roteiro_conferir.txt")" >> "$UU/depois_log.txt" 2>&1
E="$REPO/production/qa/evidence/texturas-gpu-2026-11-06/depois"; mkdir -p "$E"; cp "$DEST"/conferir/* "$E/" 2>/dev/null
for f in jogador.json jogador.json.bak; do cmp "$REAL/$f" "$UU/save_original/$f" && log "save $f igual" || log "SAVE $f MUDOU"; done
python "$UU/lado_a_lado.py" "$REPO/production/qa/evidence/texturas-gpu-2026-11-06" >> "$UU/depois_log.txt" 2>&1
log "FIM depois"
