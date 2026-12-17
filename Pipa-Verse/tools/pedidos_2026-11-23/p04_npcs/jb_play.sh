#!/bin/bash
# 25/11/2026 (JOGADOR-BIO): biomecânica do JOGADOR ao vivo. Quem chama já tem a trava tools/.trava_unity.
#   bash jb_play.sh abrir            -> abre o editor (se não houver) e espera compilando=False
#   bash jb_play.sh play <tag> [proto] -> UM Play (teto 6 min): cidade, modo livre, jb_medir.cs, sai do Play, confere o save
#   bash jb_play.sh compilar <arquivo.cs de referência> -> pede a compilação e prova 0 erros (dll mais nova que o arquivo)
#   bash jb_play.sh fechar           -> fecha o editor sem salvar cena e devolve o QualitySettings.asset
set -u
T="D:/Pipa Verse/Pipa-Verse/tools"; RS="$T/ue/rs"; W="$T/pedidos_2026-11-23/p04_npcs"; M="$W/medidas"; D="D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63"
SAVE="$(cygpath -m "$USERPROFILE")/AppData/LocalLow/Pipa Verse/Pipa Verse/save/jogador.json"; LOGF="$M/jb.log"; ELOG="$LOCALAPPDATA/Unity/Editor/Editor.log"
cd "$T"
log() { echo "$(date +%H:%M:%S) [jb] $*" | tee -a "$LOGF"; }
rs() { timeout $(( ${2:-60} + 40 )) bash rs.sh "$1" "${2:-60}" 2>&1 | grep -o '"result":"[^"]*"\|"error":"[^"]*"\|error CS[^"]*' | head -3; }
livre() { powershell -c "[math]::Round((Get-CimInstance Win32_OperatingSystem).FreePhysicalMemory/1MB,2)" | tr -d '\r' | tr ',' '.'; }
editor_gb() { powershell -c "[math]::Round(((Get-Process Unity -ErrorAction SilentlyContinue | Measure-Object WorkingSet64 -Maximum).Maximum)/1GB,2)" | tr -d '\r' | tr ',' '.'; }
pid_projeto() { tasklist //fo csv //nh //fi "IMAGENAME eq Unity.exe" 2>/dev/null | grep -i "Unity.exe" | head -1 | cut -d, -f2 | tr -d '"'; }
ping() { rs p04_ping.cs 20 | grep -o 'play=[A-Za-z]*' | head -1; }
compilando() { rs p04_ping.cs 20 | grep -o 'compilando=[A-Za-z]*' | head -1; }
parado() { [ -e "$T/.PARAR_MEMORIA" ] && { log "tools/.PARAR_MEMORIA existe — paro"; return 0; }; return 1; }
esperar() { local s=$1; while [ $s -gt 0 ]; do awk -v l="$(livre)" 'BEGIN{exit !(l >= 6.5)}' || { log "GUARDA: livre $(livre) GB — saio do Play"; rs parar_play.cs 30; exit 3; }; parado && { rs parar_play.cs 30; exit 4; }; sleep 5; s=$((s-5)); done; }
case "${1:?abrir|play|compilar|fechar}" in
  abrir)
    parado && exit 4
    if [ -z "$(pid_projeto)" ]; then log "abrindo o editor (livre $(livre) GB)"
      powershell -NoProfile -Command "Start-Process -FilePath 'C:\Program Files\Unity\Hub\Editor\6000.3.25f1\Editor\Unity.exe' -ArgumentList '-projectPath \"D:\Pipa Verse\Pipa-Verse\PipaVerse-Unity63\"'"; fi
    for i in $(seq 1 60); do [ "$(ping)" = "play=False" ] && break; sleep 10; done
    [ "$(ping)" = "play=False" ] || { log "editor não respondeu"; exit 6; }
    for i in $(seq 1 36); do [ "$(compilando)" = "compilando=False" ] && { sleep 3; [ "$(compilando)" = "compilando=False" ] && break; }; sleep 5; done
    log "editor de pé ($(compilando); editor $(editor_gb) GB; livre $(livre) GB); erros CS no log: $(grep -a -c 'error CS' "$ELOG")";;
  compilar)
    REF="${2:?arquivo de referência}"; [ "$(ping)" = "play=False" ] || { log "compilar: editor fechado ou em Play"; exit 1; }
    L0=$(grep -c "" "$ELOG"); rs compilar_agora.cs 60 > /dev/null
    for i in $(seq 1 36); do [ "$D/Library/ScriptAssemblies/Assembly-CSharp.dll" -nt "$REF" ] && [ "$(compilando)" = "compilando=False" ] && break; sleep 5; done
    E=$(tail -n +"$((L0+1))" "$ELOG" | grep -a "error CS" | sort -u | head -5); [ -n "$E" ] && { log "compilar: ERRO CS: ${E:0:600}"; exit 1; }
    [ "$D/Library/ScriptAssemblies/Assembly-CSharp.dll" -nt "$REF" ] || { log "compilar: a dll não ficou mais nova que $(basename "$REF") em 180 s"; exit 1; }
    log "compilou 0 erros (dll mais nova que $(basename "$REF"))";;
  play)
    TAG="${2:?tag}"; PROTO="${3:-}"; T0=$SECONDS; parado && exit 4
    [ "$(awk -v l="$(livre)" 'BEGIN{print (l >= 9) ? 1 : 0}')" = 1 ] || { log "ABORTA antes do Play: livre $(livre) GB < 9"; exit 8; }
    [ "$(awk -v e="$(editor_gb)" 'BEGIN{print (e <= 8) ? 1 : 0}')" = 1 ] || { log "ABORTA antes do Play: editor com $(editor_gb) GB > 8 — fechar e reabrir"; exit 8; }
    MD5A=$(md5sum "$SAVE" | cut -c1-32); cp "$SAVE" "$W/save/jogador_jb_$(date +%H%M%S).json"; L0=$(grep -c "" "$ELOG")
    for i in $(seq 1 24); do [ "$(compilando)" = "compilando=False" ] && break; sleep 5; done
    log "entrar no Play $TAG (livre $(livre) GB; editor $(editor_gb) GB; save $MD5A)"
    rs sem_gravar.cs 30 > /dev/null; log "play_on: $(rs play_on.cs 30 | cut -c1-60)"; esperar 25
    emplay=0; for i in $(seq 1 13); do [ "$(ping)" = "play=True" ] && { emplay=1; break; }; esperar 5; done
    [ $emplay = 1 ] || { log "PLAY NÃO ABRIU em 90 s: $(tail -n +"$((L0+1))" "$ELOG" | grep -a "error CS\|All compiler errors" | tail -2 | cut -c1-300)"; exit 10; }
    rs fundo_on.cs 30 > /dev/null; esperar 3
    ok=0; for i in $(seq 1 10); do rs db_entrar_cidade.cs 40 | grep -q "jogo=True" && { ok=1; break; }; esperar 8; done
    [ $ok = 1 ] || { log "CIDADE NÃO CARREGOU — saio do Play"; rs parar_play.cs 30; exit 11; }
    esperar 15; rs continuar_sem_gravar.cs 40 > /dev/null; esperar 20; rs fundo_on.cs 30 > /dev/null; rs db_modo_livre.cs 40 > /dev/null; esperar 8; log "modo livre: $(rs db_modo_livre.cs 40 | cut -c1-200)"
    rs p04_dlg.cs 30 > /dev/null; rs p04_leve.cs 30 > /dev/null
    sed "s#@ARG@#$TAG 752 1.2 38 $PROTO#g" "$RS/jb_medir.cs" > "$RS/jbtmp_medir.cs"; rm -f "$M/jb_$TAG.fim" "$M/jb_$TAG.csv"
    log "medidor: $(rs jbtmp_medir.cs 60 | cut -c1-400)"
    TETO=$(( 350 - (SECONDS - T0) )); while [ ! -e "$M/jb_$TAG.fim" ] && [ $TETO -gt 0 ]; do esperar 5; TETO=$((TETO-5)); done
    [ -e "$M/jb_$TAG.fim" ] && log "medidor terminou: $(cat "$M/jb_$TAG.fim")" || log "medidor NÃO terminou no teto de 6 min"
    tail -n +"$((L0+1))" "$ELOG" | grep -a -E "^[A-Za-z.]*Exception:" | sort | uniq -c | sort -rn | head -8 > "$M/jb_excecoes_$TAG.txt"; log "exceções distintas no Play: $(grep -c "" "$M/jb_excecoes_$TAG.txt")"
    rs parar_play.cs 30 > /dev/null; sleep 10; log "depois do Play: $(ping); Play durou $((SECONDS - T0)) s"
    MD5D=$(md5sum "$SAVE" | cut -c1-32); [ "$MD5A" = "$MD5D" ] && log "save idêntico ($MD5D)" || log "SAVE MUDOU: $MD5A -> $MD5D";;
  fechar)
    [ "$(ping)" = "play=True" ] && { rs parar_play.cs 30 > /dev/null; sleep 8; }
    rs p04_fechar.cs 20 > /dev/null; for i in $(seq 1 12); do [ -z "$(pid_projeto)" ] && break; sleep 5; done
    p=$(pid_projeto); [ -n "$p" ] && { log "editor não fechou em 60 s: encerro o PID $p"; taskkill //PID "$p" > /dev/null 2>&1; sleep 15; p=$(pid_projeto); [ -n "$p" ] && { taskkill //F //PID "$p" > /dev/null 2>&1; sleep 10; }; }
    [ -z "$(pid_projeto)" ] && log "editor fechado" || { log "EDITOR AINDA DE PÉ"; exit 6; }
    (cd "D:/Pipa Verse/Pipa-Verse" && git checkout -- PipaVerse-Unity63/ProjectSettings/QualitySettings.asset) && log "QualitySettings.asset devolvido";;
esac
