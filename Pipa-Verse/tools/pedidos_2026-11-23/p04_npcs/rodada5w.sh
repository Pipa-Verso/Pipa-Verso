set -u
FASE="${1:?fase: antes | depois}"
T="D:/Pipa Verse/Pipa-Verse/tools"; RS="$T/ue/rs"; W="$T/pedidos_2026-11-23/p04_npcs"; M="$W/medidas"
SAVE="$(cygpath -m "$USERPROFILE")/AppData/LocalLow/Pipa Verse/Pipa Verse/save/jogador.json"; SAVE_OK="$W/save/jogador_ORIGINAL_2126.json"
cd "$T"
log() { echo "$(date +%H:%M:%S) [v5] $*" | tee -a "$M/rodada2.log"; }
rs() { timeout $(( ${2:-60} + 40 )) bash rs.sh "$1" "${2:-60}" 2>&1 | grep -o '"result":"[^"]*"\|"error":"[^"]*"\|error CS[^"]*' | head -3; }
censo() { sed "s#@ARG@#$1#g" "$RS/p04_censo.cs" > "$RS/p04tmp.cs"; rs p04tmp.cs "${2:-60}"; }
arg() { sed "s#@ARG@#$2#g" "$RS/$1.cs" > "$RS/p04tmp_$1.cs"; rs "p04tmp_$1.cs" "${3:-60}"; }
livre() { powershell -c "[math]::Round((Get-CimInstance Win32_OperatingSystem).FreePhysicalMemory/1MB,2)" | tr -d '\r' | tr ',' '.'; }
esperar() { local s=$1; while [ $s -gt 0 ]; do awk -v l="$(livre)" 'BEGIN{exit !(l >= 6.5)}' || { log "GUARDA: livre $(livre) GB"; rs parar_play.cs 30; exit 3; }; sleep 5; s=$((s-5)); done; }
L0=$(grep -c "" "$LOCALAPPDATA/Unity/Editor/Editor.log")
log "entrar no Play (livre $(livre) GB)"
rs sem_gravar.cs 30; rs play_on.cs 30; esperar 25
for i in $(seq 1 20); do rs so_play.cs 20 | grep -q "play=True" && break; esperar 5; done
rs fundo_on.cs 30; esperar 3
for i in $(seq 1 30); do rs db_entrar_cidade.cs 40 | grep -q "jogo=True" && break; esperar 8; done
esperar 15; rs continuar_sem_gravar.cs 40; esperar 20; rs fundo_on.cs 30; rs db_modo_livre.cs 40; esperar 8; rs db_modo_livre.cs 40
rs p04_dlg.cs 30; rs p04_leve.cs 30
CID=$(tail -n +"$((L0+1))" "$LOCALAPPDATA/Unity/Editor/Editor.log" | grep -o "\[Cidade\][^]*" | tail -1); log "carga: $CID"
if tail -n +"$((L0+1))" "$LOCALAPPDATA/Unity/Editor/Editor.log" | grep -q "derivados desatualizados\|cidade inteira"; then log "CIDADE INTEIRA — saio do Play"; rs parar_play.cs 30; exit 7; fi
# 25/11 P04_V5c (só o SENTAR), fase $FASE: os 6 assentos, um por vez — rastro por quadro desde o comando de sentar (20 s), despejo de SÓ o banco do
# lugar em 3 quadros (1 s), fotos de perto (0°/±45°, diálogo fechado antes) e como o jogador vê. Arquivos com a fase no nome (nada sobrescreve).
fotos() { local TAG=$1 NOME=$2 n=0
  for gr in 0 45 -45; do rs p04_dlg.cs 30 > /dev/null; arg p04_foto_sentado "giro$gr $NOME" 30 > /dev/null; esperar 3; v=$(arg p04_foto_sentado "ver $NOME" 30)
    if echo "$v" | grep -q "NO_QUADRO=True"; then censo "foto v5c_${FASE}_${TAG}_perto_giro$gr" 30; log "$TAG: foto giro $gr ($v)"; n=$((n+1)); [ $n -ge 2 ] && break; else log "$TAG: giro $gr fora ($v)"; fi; done
  arg p04_foto_sentado solta 30 > /dev/null; rs p04_dlg.cs 30 > /dev/null; esperar 2; censo "foto v5c_${FASE}_${TAG}_como_jogador_ve" 30; }
despejo() { local TAG=$1 BN=$2; for k in 1 2 3; do log "$TAG: despejo $k $(rs_arg p04_dump_sentado "${FASE}_${TAG}_q$k $BN")"; esperar 1; done; }
rs_arg() { sed "s#@ARG@#$2#g" "$RS/$1.cs" > "$RS/p04tmp_$1.cs"; rs "p04tmp_$1.cs" 60; }
CASOS=("Banco_027|ir Banco|680 0.6 76" "Banco_passeio|ir Banco_passeio|680 0.6 76" "Banco_alameda|ir Banco_alameda|-" "Banco_bosque|ir_rejeitado Banco_bosque|-" "Banco_palco|ir_rejeitado Banco_palco|-")
for c in "${CASOS[@]}"; do
  IFS='|' read -r TAG IR TP <<< "$c"
  [ "$TP" != "-" ] && { censo "tp $TP" 30; esperar 12; }
  r=$(arg p04_sentar_um "$IR" 30); log "$TAG: $r"; BN=$(echo "$r" | grep -o "diante de Banco_[a-z_]*[0-9]*\|montado: Banco_[a-z_]*[0-9]*" | sed 's/.* //'); esperar 8
  r=$(arg p04_sentar_um "mandar *" 30); log "$TAG: $r"; NOME=$(echo "$r" | sed 's/"result":"//; s/ mandado sentar.*//')
  log "$TAG: $(arg p04_rastro_sentar "$NOME 20 ${FASE}_$TAG" 30)"
  ok=0; for i in $(seq 1 10); do esperar 3; r=$(arg p04_sentar_um conferir 30); echo "$r" | grep -q "SENTADO=True" && { ok=1; break; }; done
  log "$TAG: $r"; [ $ok = 1 ] || { log "$TAG: NÃO SENTOU"; continue; }
  esperar 15; despejo "$TAG" "$BN"; censo "trava" 30; fotos "$TAG" "$NOME"
done
censo "tp -8 6.5 -20" 30; esperar 15
for i in $(seq 1 14); do d=$(rs_arg p04_dump_sentado "${FASE}_cadeira_q1"); echo "$d" | grep -q "Morador sentado" && break; esperar 5; done
log "cadeira: $d"; if echo "$d" | grep -q "Morador sentado"; then esperar 1; despejo cadeira ""; censo "trava" 30; fotos cadeira "Morador sentado"; fi
tail -n +"$((L0+1))" "$LOCALAPPDATA/Unity/Editor/Editor.log" > "$M/editor_v5c_$FASE.log"; grep -E "^[A-Za-z.]*Exception:" "$M/editor_v5c_$FASE.log" > "$M/excecoes_v5c_$FASE.txt"; log "exceções: $(grep -c "" "$M/excecoes_v5c_$FASE.txt") (pilhas em editor_v5c_$FASE.log)"
rs parar_play.cs 30; esperar 10
cmp -s "$SAVE" "$SAVE_OK" && log "save idêntico" || { cp "$SAVE_OK" "$SAVE"; log "save DEVOLVIDO"; }
(cd "D:/Pipa Verse/Pipa-Verse" && git checkout -- PipaVerse-Unity63/ProjectSettings/QualitySettings.asset)
log "V5c $FASE terminada"
