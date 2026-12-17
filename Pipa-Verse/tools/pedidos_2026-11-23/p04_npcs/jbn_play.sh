#!/bin/bash
# 25/11/2026 (JOGADOR-BIO / NPCs): UM Play (teto 6 min) — NPCs que andam, antes × agora (LimitePernasNpc.LigadoNpc), em dois lugares, com a sola na malha.
# Quem chama já tem a trava tools/.trava_unity e o editor aberto (jb_play.sh abrir). Uso: bash jbn_play.sh
set -u
T="D:/Pipa Verse/Pipa-Verse/tools"; RS="$T/ue/rs"; W="$T/pedidos_2026-11-23/p04_npcs"; M="$W/medidas"
SAVE="$(cygpath -m "$USERPROFILE")/AppData/LocalLow/Pipa Verse/Pipa Verse/save/jogador.json"; LOGF="$M/jb.log"; ELOG="$LOCALAPPDATA/Unity/Editor/Editor.log"
SEG="${JBN_SEG:-22}"
cd "$T"
log() { echo "$(date +%H:%M:%S) [jbn] $*" | tee -a "$LOGF"; }
rs() { timeout $(( ${2:-60} + 40 )) bash rs.sh "$1" "${2:-60}" 2>&1 | grep -o '"result":"[^"]*"\|"error":"[^"]*"\|error CS[^"]*' | head -3; }
arg() { sed "s#@ARG@#$2#g" "$RS/$1.cs" > "$RS/jbtmp_$1.cs"; rs "jbtmp_$1.cs" "${3:-60}"; }
livre() { powershell -c "[math]::Round((Get-CimInstance Win32_OperatingSystem).FreePhysicalMemory/1MB,2)" | tr -d '\r' | tr ',' '.'; }
editor_gb() { powershell -c "[math]::Round(((Get-Process Unity -ErrorAction SilentlyContinue | Measure-Object WorkingSet64 -Maximum).Maximum)/1GB,2)" | tr -d '\r' | tr ',' '.'; }
ping() { rs p04_ping.cs 20 | grep -o 'play=[A-Za-z]*' | head -1; }
compilando() { rs p04_ping.cs 20 | grep -o 'compilando=[A-Za-z]*' | head -1; }
esperar() { local s=$1; while [ $s -gt 0 ]; do awk -v l="$(livre)" 'BEGIN{exit !(l >= 6.5)}' || { log "GUARDA: livre $(livre) GB — saio do Play"; rs parar_play.cs 30; exit 3; }; [ -e "$T/.PARAR_MEMORIA" ] && { log ".PARAR_MEMORIA — saio do Play"; rs parar_play.cs 30; exit 4; }; sleep 5; s=$((s-5)); done; }
T0=$SECONDS; [ -e "$T/.PARAR_MEMORIA" ] && { log ".PARAR_MEMORIA existe — paro"; exit 4; }
LMIN="${JBN_LIVRE_MIN:-9}"; [ "$(awk -v l="$(livre)" -v m="$LMIN" 'BEGIN{print (l >= m) ? 1 : 0}')" = 1 ] || { log "ABORTA antes do Play: livre $(livre) GB < $LMIN"; exit 8; }
[ "$(awk -v e="$(editor_gb)" 'BEGIN{print (e <= 8) ? 1 : 0}')" = 1 ] || { log "ABORTA antes do Play: editor com $(editor_gb) GB > 8"; exit 8; }
MD5A=$(md5sum "$SAVE" | cut -c1-32); cp "$SAVE" "$W/save/jogador_jbn_$(date +%H%M%S).json"; L0=$(grep -c "" "$ELOG")
for i in $(seq 1 24); do [ "$(compilando)" = "compilando=False" ] && break; sleep 5; done
log "entrar no Play NPCs (livre $(livre) GB; editor $(editor_gb) GB; save $MD5A)"
# 26/11: os Unity auxiliares ociosos (AssetImportWorker, ~1,7 GB cada) saem DEPOIS da compilação e ANTES do play_on (JBN_MATAR_AUX=1)
[ "${JBN_MATAR_AUX:-0}" = 1 ] && log "auxiliares encerrados: $(powershell -c "\$p = Get-CimInstance Win32_Process -Filter \"Name='Unity.exe'\" | Where-Object { \$_.CommandLine -match 'AssetImportWorker' }; \$p | ForEach-Object { Stop-Process -Id \$_.ProcessId -Force -ErrorAction SilentlyContinue }; @(\$p).Count" | tr -d '
'); livre $(livre) GB"
rs sem_gravar.cs 30 > /dev/null; log "play_on: $(rs play_on.cs 30 | cut -c1-60)"; esperar 25
emplay=0; for i in $(seq 1 13); do [ "$(ping)" = "play=True" ] && { emplay=1; break; }; esperar 5; done
[ $emplay = 1 ] || { log "PLAY NÃO ABRIU em 90 s: $(tail -n +"$((L0+1))" "$ELOG" | grep -a "error CS\|All compiler errors" | tail -2 | cut -c1-300)"; exit 10; }
rs fundo_on.cs 30 > /dev/null; esperar 3
ok=0; for i in $(seq 1 10); do rs db_entrar_cidade.cs 40 | grep -q "jogo=True" && { ok=1; break; }; esperar 8; done
[ $ok = 1 ] || { log "CIDADE NÃO CARREGOU — saio do Play"; rs parar_play.cs 30; exit 11; }
esperar 15; rs continuar_sem_gravar.cs 40 > /dev/null; esperar 20; rs fundo_on.cs 30 > /dev/null; rs db_modo_livre.cs 40 > /dev/null; esperar 8; rs db_modo_livre.cs 40 > /dev/null
rs p04_dlg.cs 30 > /dev/null; rs p04_leve.cs 30 > /dev/null
# local A = Campão/Praça do Vento (donos de cachorro, piquenique, empinadores); local B = loja/praça (moradores com outros estilos de andar)
# o jogador primeiro (o medidor dele leva o jogador ao Campão e so grava no fim)
if [ -n "${JBN_JOGADOR:-}" ]; then TAG="$JBN_JOGADOR"; rm -f "$M/jb_$TAG.fim" "$M/jb_$TAG.csv"
  log "jogador: $(arg jb_medir "$TAG 752 1.2 38 proto" 60 | cut -c1-400)"
  TETO=$(( 300 - (SECONDS - T0) )); while [ ! -e "$M/jb_$TAG.fim" ] && [ $TETO -gt 0 ]; do esperar 5; TETO=$((TETO-5)); done
  [ -e "$M/jb_$TAG.fim" ] && log "jogador terminou: $(cat "$M/jb_$TAG.fim")" || log "jogador NÃO terminou no teto de 6 min"
fi
# JBN_LUGARES: um lugar por linha "NOME|x y z ou -|nomes para a sola"; padrão = onde o jogador nasce (praça das lojas), sem teleporte
LUGARES="${JBN_LUGARES:-P|-|Moço com o cachorro|Senhor com o cachorro|Seu Zé|Morador da cidade 02|Morador da cidade 40}"
while IFS= read -r lugar; do [ -z "$lugar" ] && continue
  # 26/11: @PIOR1@…@PIOR3@ = os piores do censo deste Play (medidas/jbp_piores.txt, "razão;nome"); sem pior, o lugar é pulado
  piores() { local t="$1" k pn; for k in 1 2 3; do pn=$(sed -n "${k}p" "$M/jbp_piores.txt" 2>/dev/null | cut -d';' -f2-); t="${t//@PIOR$k@/$pn}"; done; echo "$t"; }
  case "$lugar" in *@PIOR*) lugar=$(piores "$lugar"); case "$lugar" in *'|') log "local ${lugar%%|*}: sem pior do censo para fotografar — pulo"; continue;; esac;; esac
  IFS='|' read -r L TP NOMES <<< "$lugar"
  [ $((SECONDS - T0)) -gt "${JBN_TETO:-318}" ] && { log "local $L: sem tempo (teto de ${JBN_TETO:-318} s para começar um lugar) — não medido"; continue; }
  [ "$TP" != "-" ] && { log "local $L: $(arg jb_tp "$TP" 30 | cut -c1-80)"; esperar 20; log "local $L, 15 s depois: $(arg jb_tp onde 30 | cut -c1-80)"; }
  PERTO=$(echo "${JBN_PERTOS:-}" | tr ';' '\n' | grep "^$L=" | cut -d= -f2-); [ -z "$PERTO" ] && PERTO="${JBN_PERTO:-}"; PERTO=$(piores "$PERTO")
  ESTADOS="antes|0 agora|1"; [ "${JBN_SO_AGORA:-0}" = 1 ] && [ "$L" != "${JBN_ANTES_EM:-}" ] && ESTADOS="agora|1"
  CHAVE="${JBN_LIM:+ lim}"; [ "$L" = "${JBN_LOD_EM:-}" ] && CHAVE=" lod"
  SEGL=$(echo "${JBN_SEGS:-}" | tr ';' '\n' | grep "^$L=" | cut -d= -f2-); [ -z "$SEGL" ] && SEGL=$SEG
  EXTRA=$(echo "${JBN_EXTRAS:-}" | tr ';' '\n' | grep "^$L=" | cut -d= -f2-); [ -n "$EXTRA" ] && CHAVE="$CHAVE $EXTRA"
  nome_de() { echo "$1" | sed -n 's/.*"result":"indo: \([^|]*\) |.*/\1/p' | sed 's/ *$//'; }
  CHAVE0="$CHAVE"
  for est in $ESTADOS; do IFS='|' read -r E V <<< "$est"; CHAVE="$CHAVE0"
    OLHA=$(echo "${JBN_OLHAR:-}" | tr ';' '\n' | grep "^$L=" | cut -d= -f2-); OLHA=$(piores "$OLHA")
    [ -n "$PERTO" ] && { case "$PERTO" in longe:*) r=$(arg jb_tp "longe ${PERTO#longe:}" 30); log "$L $E longe: $(echo "$r" | cut -c1-160)"; x=$(echo "$r" | sed -n 's/.* m de \(.*\)"$/\1/p'); [ -n "$x" ] && OLHA="$x";; *) log "$L $E perto: $(arg jb_tp "perto $PERTO" 30 | cut -c1-140)";; esac; }
    PRE=$(echo "${JBN_PRE:-}" | tr ';' '
' | grep "^$L=" | cut -d= -f2-); [ -n "$PRE" ] && log "$L $E antes: $(arg "${PRE%% *}" "${PRE#* }" 30 | cut -c1-160)"
    MANDAR=$(echo "${JBN_MANDAR:-}" | tr ';' '\n' | grep "^$L=" | cut -d= -f2-)
    if [ -n "$MANDAR" ]; then r=$(arg "${JBN_MANDAR_SCRIPT:-jb_correr}" "$MANDAR" 30); x=$(nome_de "$r"); log "$L $E mandei: $(echo "$r" | cut -c1-200)"; [ -n "$x" ] && OLHA="$x"; fi
    # 26/11: JBN_POS="L=<script> <arg>": prova direta (fotos com marcador) DEPOIS da ordem de andar/correr e antes da janela; @ALVO@ = quem foi mandado/olhado
    POS=$(echo "${JBN_POS:-}" | tr ';' '\n' | grep "^$L=" | cut -d= -f2-)
    if [ -n "$POS" ]; then arg p04_hud esconder 20 > /dev/null; POS=$(piores "${POS//@ALVO@/${OLHA:-Empinador}}")   # vários scripts separados por " && "
      while IFS= read -r PP; do [ -n "$PP" ] && log "$L $E prova: $(arg "${PP%% *}" "${PP#* }" 30 | cut -c1-200)"; done <<< "${POS// && /$'\n'}"; fi
    [ -n "$OLHA" ] && CHAVE="$CHAVE olha=$(echo "$OLHA" | tr ' ' '~')"
    CRU=""; [ "${JBN_CRU:-0}" = 1 ] && [ "$E" = antes ] && CRU=" cru"
    if [ -n "${JBN_CORRER:-}" ] && [ "$L" = "${JBN_CORRER_EM:-$L}" ]; then for kc in $(seq 1 "${JBN_CORRER_N:-1}"); do r=$(arg jb_correr "5 25 $JBN_CORRER #$kc" 30); log "$L correr $kc (antes da medida): $(echo "$r" | cut -c1-200)"; done; fi
    log "$L $E: $(arg jb_npcs "${L}_${E} $SEGL $V$CRU$CHAVE" 30 | cut -c1-160)"; sleep 2
    { [ "${JBN_SEM_SOLA:-0}" = 1 ] && [ "$L" != "${JBN_SOLA_EM:-}" ]; } || log "$L $E sola: $(arg p04_sola "jbn_${L}_${E} $((SEG - 10)) $NOMES" 30 | cut -c1-160)"
    for i in $(seq 1 $((SEGL / 3 + 6))); do [ -e "$M/jbn_${L}_${E}.fim" ] && break; sleep 3; done
    [ -n "$POS" ] && arg p04_hud mostrar 20 > /dev/null
    [ -e "$M/jbh_correr_${L}.txt" ] && log "$L $E correu? $(cut -c1-260 "$M/jbh_correr_${L}.txt")"
    [ -e "$M/jbn_${L}_${E}.fim" ] && log "$L $E terminou: $(cut -c1-500 "$M/jbn_${L}_${E}.fim") … $(grep -a -o "apoios medidos pela sola.*" "$M/jbn_${L}_${E}.fim" | cut -c1-420)" || log "$L $E NÃO terminou"
    if [ "${JBN_FOTOS:-0}" = 1 ] && [ "$E" = agora ] && { [ -z "${JBN_FOTOS_EM:-}" ] || [ "$L" = "$JBN_FOTOS_EM" ]; }; then   # 8 fotos de câmera PARADA no mundo, de lado, sem HUD: um NPC andando e um correndo
      arg p04_hud esconder 20 > /dev/null
      for g in andar correr; do QUEM="${JBN_FOTOS_NOME:-}"
        if [ -n "${JBN_CORRER:-}" ]; then   # põe um NPC para andar (0,9 m/s) ou correr (5 m/s) e fotografa ESSE NPC
          r=$(arg "$([ $g = correr ] && echo "${JBN_MANDAR_SCRIPT:-jb_correr}" || echo jb_correr)" "$([ $g = correr ] && echo "${JBN_FOTOS_CORRER:-5 25}" || echo '0.9 10') $JBN_CORRER" 30); x=$(nome_de "$r"); log "$L fotos $g: mandei $(echo "$r" | cut -c1-180)"; [ -n "$x" ] && QUEM="$x"; sleep 2; fi
        rm -f "$M/jb_seq_${L}_$g.txt"; log "$L fotos $g: $(arg "${JBN_FOTOS_SCRIPT:-jb_fotos}" "${L}_$g $g${QUEM:+ $QUEM}" 30 | cut -c1-200)"; for i in 1 2 3 4 5 6 7 8; do sleep 2; [ -e "$M/jb_seq_${L}_$g.txt" ] && break; done
        if [ -e "$M/jb_seq_${L}_$g.txt" ]; then log "$L fotos $g: $(grep -a RESULTADO "$M/jb_seq_${L}_$g.txt" | cut -c1-200)"; else log "$L fotos $g: SEM SEQUÊNCIA (ninguém $g a até 40 m)"; fi
      done; arg p04_hud mostrar 20 > /dev/null
    fi
    if [ -n "${JBN_FOTO:-}" ] && [ "$E" = agora ]; then   # foto de lado, sem HUD, com o jogo no padrão (chave ligada); até 3 tentativas com o NPC no quadro
      arg jb_chave 1 20 > /dev/null; sleep 3; arg p04_hud esconder 20 > /dev/null
      for k in 1 2 3; do arg p04_foto_sentado "lado $JBN_FOTO" 30 > /dev/null; sleep 3; v=$(arg p04_foto_sentado "ver $JBN_FOTO" 30)
        log "$L $E foto $k: $(echo "$v" | cut -c1-130) $(arg p04_censo "foto jb_npc_andar_lado_$k" 30 | cut -c1-150)"; echo "$v" | grep -q "NO_QUADRO=True" && break; sleep 4; done
      arg p04_foto_sentado solta 20 > /dev/null; arg p04_hud mostrar 20 > /dev/null
    fi
  done
done <<< "$LUGARES"
if [ -n "${JBN_TERRENO:-}" ] && [ $((SECONDS - T0)) -lt 300 ]; then TG="$JBN_TERRENO"; rm -f "$M/jb_$TG.fim" "$M/jb_$TG.csv"
  log "terreno (jogador em rampa e escada): $(arg jb_terreno "$TG" 60 | cut -c1-300)"
  TETO=$(( 352 - (SECONDS - T0) )); while [ ! -e "$M/jb_$TG.fim" ] && [ $TETO -gt 0 ]; do esperar 5; TETO=$((TETO-5)); done
  [ -e "$M/jb_$TG.fim" ] && log "terreno terminou: $(cut -c1-600 "$M/jb_$TG.fim")" || log "terreno NÃO terminou no teto de 6 min"
fi
log "chave ao sair: $(arg jb_chave 1 20 | cut -c1-80)"
tail -n +"$((L0+1))" "$ELOG" | grep -a -E "^[A-Za-z.]*Exception:" | sort | uniq -c | sort -rn | head -8 > "$M/jbn_excecoes.txt"; log "exceções distintas no Play: $(grep -c "" "$M/jbn_excecoes.txt")"
rs parar_play.cs 30 > /dev/null; sleep 10; log "depois do Play: $(ping); Play durou $((SECONDS - T0)) s"
MD5D=$(md5sum "$SAVE" | cut -c1-32); [ "$MD5A" = "$MD5D" ] && log "save idêntico ($MD5D)" || log "SAVE MUDOU: $MD5A -> $MD5D"
