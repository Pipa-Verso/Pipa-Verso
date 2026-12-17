#!/bin/bash
# 26/11/2026 (JOGADOR-BIO): mede DE NOVO a Biomecanica SÓ do jogador com o código de hoje (depois do piso do ritmo do andar, Jogador.cs:771,
# commit 7d4f12aa4). UM Play (teto 6 min) com o jb_medir.cs: andar sem pipa, correr, empinar parado, puxar a linha, andar com pipa (8 s cada),
# duas passadas (LimiteTornozeloJogador.Ligado = false × true). Não grava nada em Assets. Espera a trava até 12 min (mkdir a cada 20 s).
#   bash tools/pedidos_2026-11-23/p04_npcs/jbo_jogador_de_novo.sh        -> medidas/jb_p5.csv e medidas/biomecanica_jogador_2026-11-26.txt
set -u
T="D:/Pipa Verse/Pipa-Verse/tools"; W="$T/pedidos_2026-11-23/p04_npcs"; M="$W/medidas"; D="D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63"
ELOG="$LOCALAPPDATA/Unity/Editor/Editor.log"; SAVE="$(cygpath -m "$USERPROFILE")/AppData/LocalLow/Pipa Verse/Pipa Verse/save/jogador.json"; cd "$T"
log() { echo "$(date +%H:%M:%S) [jbo] $*" | tee -a "$M/jb.log"; }
soltar() { rm -f "$T/.trava_unity/dono.txt"; rmdir "$T/.trava_unity" && log "TRAVA SOLTA"; }
unity() { tasklist | grep -i '^Unity.exe'; }
livre() { powershell -c "[math]::Round((Get-CimInstance Win32_OperatingSystem).FreePhysicalMemory/1MB,2)" | tr -d '\r' | tr ',' '.'; }
ok=0; for i in $(seq 1 36); do mkdir .trava_unity 2>/dev/null && { ok=1; break; }; sleep 20; done
[ $ok = 1 ] || { log "trava ocupada por 12 min ($(cat .trava_unity/dono.txt 2>/dev/null)) — não medi"; exit 2; }
echo "JOGADOR-BIO — $(date '+%d/%m %H:%M') (Biomecanica só do jogador com o código atual; 1 Play)" > .trava_unity/dono.txt; log "TRAVA MINHA"
[ -e "$T/.PARAR_MEMORIA" ] && { log ".PARAR_MEMORIA — nada feito"; soltar; exit 4; }
[ -n "$(unity)" ] && { log "há um Unity aberto com a trava livre — nada feito"; soltar; exit 5; }
[ -e "$D/Temp/UnityLockfile" ] && { log "Temp/UnityLockfile VELHO sem editor aberto — PARO (não apaguei o arquivo)"; soltar; exit 13; }
MD5A=$(md5sum "$SAVE" | cut -c1-8)
sair() { bash "$W/jb_play.sh" fechar > /dev/null 2>&1; [ -z "$(unity)" ] && soltar || log "EDITOR AINDA ABERTO — trava mantida"; log "save $(md5sum "$SAVE" | cut -c1-8) (era $MD5A)"; exit "$1"; }
bash "$W/jb_play.sh" abrir > /dev/null 2>&1
bash rs.sh p04_ping.cs 20 2>&1 | grep -q "play=False" || { log "editor não respondeu — fecho e PARO"; sair 14; }
ERR=$(grep -a "error CS" "$ELOG" | sort -u | head -2); [ -n "$ERR" ] && { log "error CS no editor (${ERR:0:300}) — fecho e PARO"; sair 9; }
powershell -c "Get-CimInstance Win32_Process -Filter \"Name='Unity.exe'\" | Where-Object { \$_.CommandLine -match 'AssetImportWorker' } | ForEach-Object { Stop-Process -Id \$_.ProcessId -Force -ErrorAction SilentlyContinue }" > /dev/null 2>&1
L=$(livre); [ "$(awk -v l="$L" 'BEGIN{print (l >= 9) ? 1 : 0}')" = 1 ] || { log "só $L GB livres (< 9) — não entro em Play"; sair 8; }
log "entrar no Play do jogador (livre $L GB)"; rm -f "$M/jb_p5.csv" "$M/jb_p5.fim" "$M/jb_p5_npcs.csv"
bash "$W/jb_play.sh" play p5 proto > "$M/jbo_play.txt" 2>&1; log "jb_play play: saída $?; $(tail -2 "$M/jbo_play.txt" | tr '\n' ' ' | cut -c1-300)"
bash "$W/jb_play.sh" fechar > /dev/null 2>&1; [ -z "$(unity)" ] && soltar || log "EDITOR AINDA ABERTO — trava mantida"
[ -e "$M/jb_p5.csv" ] || { log "SEM o csv do jogador (jb_p5.csv) — nada medido"; log "save $(md5sum "$SAVE" | cut -c1-8) (era $MD5A)"; exit 10; }
PYTHONIOENCODING=utf-8 python -I -X utf8 "$W/jb_resumo.py" "$M/jb_p5.csv" "$M/jb_p5_npcs.csv" "$M/biomecanica_jogador_2026-11-26.txt" > "$M/jbo_resumo.txt" 2>&1; log "jb_resumo: saída $?; $(grep -a -m2 '^ANTES\|^AGORA' "$M/biomecanica_jogador_2026-11-26.txt" 2>/dev/null | tr '\n' ' ' | cut -c1-240)"
log "save $(md5sum "$SAVE" | cut -c1-8) (era $MD5A); QualitySettings: $(cd "D:/Pipa Verse/Pipa-Verse" && git status --short -- PipaVerse-Unity63/ProjectSettings/QualitySettings.asset | wc -l) alteração pendente"
