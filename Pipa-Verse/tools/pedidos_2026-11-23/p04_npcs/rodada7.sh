set -u
FASE="${1:?fase: cadeira | banco | deslize_antes | deslize_depois}"
T="D:/Pipa Verse/Pipa-Verse/tools"; RS="$T/ue/rs"; W="$T/pedidos_2026-11-23/p04_npcs"; M="$W/medidas"
SAVE="$(cygpath -m "$USERPROFILE")/AppData/LocalLow/Pipa Verse/Pipa Verse/save/jogador.json"; SAVE_OK="$W/save/jogador_ORIGINAL_2126.json"
cd "$T"
log() { echo "$(date +%H:%M:%S) [v5e] $*" | tee -a "$([ "${P04_ENSAIO_MEM:-0}" = 1 ] && echo "$W/ensaio_v5e_tmp/memoria.log" || echo "$M/rodada2.log")"; }
rs() { [ "${P04_ENSAIO_MEM:-0}" = 1 ] && { echo "\"result\":\"ensaio: $1\""; return; }; timeout $(( ${2:-60} + 40 )) bash rs.sh "$1" "${2:-60}" 2>&1 | grep -o '"result":"[^"]*"\|"error":"[^"]*"\|error CS[^"]*' | head -3; }
censo() { sed "s#@ARG@#$1#g" "$RS/p04_censo.cs" > "$RS/p04tmp.cs"; rs p04tmp.cs "${2:-60}"; }
arg() { sed "s#@ARG@#$2#g" "$RS/$1.cs" > "$RS/p04tmp_$1.cs"; rs "p04tmp_$1.cs" "${3:-60}"; }
livre() { [ -n "${P04_LIVRE_FAKE:-}" ] && { echo "$P04_LIVRE_FAKE"; return; }; powershell -c "[math]::Round((Get-CimInstance Win32_OperatingSystem).FreePhysicalMemory/1MB,2)" | tr -d '\r' | tr ',' '.'; }
esperar() { local s=$1; while [ $s -gt 0 ]; do awk -v l="$(livre)" -v g="${LIVRE_GUARDA:-6.5}" 'BEGIN{exit !(l >= g)}' || { log "GUARDA: livre $(livre) GB"; rs parar_play.cs 30; exit 3; }; sleep 5; s=$((s-5)); done; }
# 25/11 (coordenador, corrigido): entra no Play só com ≥ 9 GB (coordenador 12:32) livres medidos com o editor RECÉM-ABERTO (editor ≈ 7 GB; sobram ~11,4 numa
# máquina sã); dentro do Play a guarda (esperar) corta aos 6,5 GB livres, conferida a cada 5 s.
LIVRE_ENTRADA=9; LIVRE_GUARDA=6.5
[ "$(awk -v l="$(livre)" -v m=$LIVRE_ENTRADA 'BEGIN{print (l >= m) ? 1 : 0}')" = 1 ] || { log "ABORTA antes do Play: livre $(livre) GB < $LIVRE_ENTRADA"; exit 8; }
if [ "${P04_ENSAIO_MEM:-0}" = 1 ]; then log "ensaio de memória: entrada ok com $(livre) GB"; [ -n "${P04_LIVRE_DEPOIS:-}" ] && P04_LIVRE_FAKE=$P04_LIVRE_DEPOIS; esperar 5; log "ensaio de memória: guarda não cortou"; exit 0; fi
L0=$(grep -c "" "$LOCALAPPDATA/Unity/Editor/Editor.log")
log "entrar no Play (livre $(livre) GB)"
rs sem_gravar.cs 30; rs play_on.cs 30; esperar 25
for i in $(seq 1 20); do rs so_play.cs 20 | grep -q "play=True" && break; esperar 5; done
rs fundo_on.cs 30; esperar 3
for i in $(seq 1 30); do rs db_entrar_cidade.cs 40 | grep -q "jogo=True" && break; esperar 8; done
esperar 15; rs continuar_sem_gravar.cs 40; esperar 20; rs fundo_on.cs 30; rs db_modo_livre.cs 40; esperar 8; rs db_modo_livre.cs 40
rs p04_dlg.cs 30; rs p04_leve.cs 30
if tail -n +"$((L0+1))" "$LOCALAPPDATA/Unity/Editor/Editor.log" | grep -q "derivados desatualizados\|cidade inteira"; then log "CIDADE INTEIRA — saio do Play"; rs parar_play.cs 30; exit 7; fi
log "carga: $(tail -n +"$((L0+1))" "$LOCALAPPDATA/Unity/Editor/Editor.log" | grep -o "derivados em dia[^\"]*" | head -1 | cut -c1-90)"
fotos() { local TAG=$1 NOME=$2 n=0
  for gr in 0 45 -45; do rs p04_dlg.cs 30 > /dev/null; arg p04_foto_sentado "giro$gr $NOME" 30 > /dev/null; esperar 3; v=$(arg p04_foto_sentado "ver $NOME" 30)
    if echo "$v" | grep -q "NO_QUADRO=True"; then censo "foto v5e_${FASE}_${TAG}_perto_giro$gr" 30; log "$TAG: foto giro $gr ($v)"; n=$((n+1)); [ $n -ge 2 ] && break; else log "$TAG: giro $gr fora ($v)"; fi; done
  arg p04_foto_sentado solta 30 > /dev/null; rs p04_dlg.cs 30 > /dev/null; esperar 2; censo "foto v5e_${FASE}_${TAG}_como_jogador_ve" 30; }
despejo() { local TAG=$1 BN=$2; for k in 1 2 3; do log "$TAG: despejo $k $(rs_arg p04_dump_sentado "${FASE}_${TAG}_q$k $BN")"; esperar 1; done; }
rs_arg() { sed "s#@ARG@#$2#g" "$RS/$1.cs" > "$RS/p04tmp_$1.cs"; rs "p04tmp_$1.cs" 60; }

# ============ P04_V5e (25/11, ordem do coordenador): cadeira -> banco (passeio, 027, alameda) -> deslize; cada item fica/desfaz sozinho (vaga_v5e.sh).
# CONFERÊNCIA nos primeiros 60 s de Play na cidade: aborta com MOTIVO (NPC não achado, não sentou, clipe_real ≠ sentado, despejo sem a malha, 0 quadros).
T0=$SECONDS
aborta() { log "CONFERÊNCIA ABORTOU ($FASE, $((SECONDS-T0)) s): $*"; rs parar_play.cs 30; esperar 10; cmp -s "$SAVE" "$SAVE_OK" || cp "$SAVE_OK" "$SAVE"; (cd "D:/Pipa Verse/Pipa-Verse" && git checkout -- PipaVerse-Unity63/ProjectSettings/QualitySettings.asset); exit 9; }
B="$W/bancos"
case "$FASE" in
  cadeira)
    censo "tp -8 6.5 -20" 30; esperar 15; d=""
    for i in $(seq 1 6); do d=$(rs_arg p04_dump_sentado "v5e_conf_cadeira_vila_q1"); echo "$d" | grep -q "cadeira" && break; esperar 4; done
    echo "$d" | grep -q "cadeira" || aborta "Morador sentado da Vila não achado sentado na cadeira ($d)"
    c=$(python -I "$B/julga_cadeira.py" v5e_conf 2>&1); echo "$c" | grep -q "ABORTA" && aborta "$(echo "$c" | grep -m1 ABORTA)"
    log "conferência ok em $((SECONDS-T0)) s: $(echo "$c" | grep MEDIU)"
    for corpo in "vila|-8 6.5 -20" "piquenique|767 0.6 44"; do IFS='|' read -r C TP <<< "$corpo"; censo "tp $TP" 30; esperar 12
      for k in 1 2 3; do log "cadeira $C q$k: $(rs_arg p04_dump_sentado "v5e_cadeira_${C}_q$k")"; esperar 1; done
      N=$(rs_arg p04_dump_sentado "v5e_nome_${C}_q0" | grep -o "gravados: [^(]*" | sed 's/gravados: //; s/ *$//'); [ -n "$N" ] && { censo "trava" 30; fotos "cadeira_$C" "$N"; }; done
    rm -f "$M"/sentado_v5e_nome_*.json;;
  banco)
    primeiro=1
    for c in "ir Banco_passeio|Banco_passeio_012|680 0.6 76" "ir Banco|Banco_027|680 0.6 76" "ir Banco_alameda|Banco_alameda_18|-"; do
      IFS='|' read -r IR BN TP <<< "$c"; [ "$TP" != "-" ] && { censo "tp $TP" 30; esperar 10; }
      for corpo in 1 2; do
        r=$(arg p04_sentar_um "$IR" 30); echo "$r" | grep -q "diante de" || { [ $primeiro = 1 ] && aborta "$BN não achado ($r)"; log "banco $BN: não achado ($r)"; continue; }
        r=$(arg p04_sentar_um "mandar *" 30); echo "$r" | grep -q "mandado sentar" || { [ $primeiro = 1 ] && aborta "ninguém mandado sentar em $BN ($r)"; log "banco $BN: ninguém mandado ($r)"; continue; }
        NOME=$(echo "$r" | sed 's/"result":"//; s/ mandado sentar.*//'); s=0
        for i in $(seq 1 10); do esperar 3; arg p04_sentar_um conferir 30 | grep -q "SENTADO=True" && { s=1; break; }; done
        [ $s = 1 ] || { [ $primeiro = 1 ] && aborta "$NOME não sentou em $BN em 30 s"; log "banco $BN: $NOME não sentou"; continue; }
        esperar 20   # medida + mão (até 4 re-medidas)
        for k in 1 2 3; do log "banco $BN c$corpo q$k: $(rs_arg p04_dump_sentado "v5e_banco_${BN}_c${corpo}_q$k $BN")"; esperar 1; done
        if [ $primeiro = 1 ]; then j=$(python -I "$B/julga_banco.py" v5e_banco "$BN" 2>&1); echo "$j" | grep -q "ABORTA: 0 quadros\|SEM a malha" && aborta "$(echo "$j" | grep -m1 ABORTA)"; log "conferência ok em $((SECONDS-T0)) s: $(echo "$j" | grep MEDIU)"; primeiro=0; fi
        censo "trava" 30; fotos "${BN}_c$corpo" "$NOME"
      done
      [ "$BN" = "Banco_alameda_18" ] && log "pele alameda: $(rs_arg p04_dump_pele "v5e_$BN $BN")"
    done
    censo "tp 680 0.6 76" 30; esperar 10; censo "medir v5e_banco_3min 180 60" 30; esperar 185; cp "$M/v5e_banco_3min.txt" "$M/censo_v5e_banco_3min.txt" 2>/dev/null
    log "3 min no setor: $(grep -o 'sentados medidos [0-9]*, DENTRO do assento [0-9]*' "$M/v5e_banco_3min.txt" | head -1); recusados: $(tail -n +"$((L0+1))" "$LOCALAPPDATA/Unity/Editor/Editor.log" | grep -c 'recusado (sem solução')";;
  deslize_antes|deslize_depois)
    censo "tp 752 1.2 38" 30; esperar 12
    log "deslize conferência: $(arg p04_pe_quadro 5 30)"; esperar 7
    h=$(head -1 "$M/pe_quadro.csv"); nn=$(tail -n +2 "$M/pe_quadro.csv" | cut -d';' -f2 | sort -u | wc -l)
    echo "$h" | grep -q humanScale || aborta "pe_quadro sem humanScale (ferramenta antiga)"; [ "$nn" -ge 4 ] || aborta "pe_quadro achou $nn NPCs (< 4)"
    log "conferência ok em $((SECONDS-T0)) s: $nn NPCs"
    log "deslize: $(arg p04_pe_quadro 14 30)"; esperar 18; cp "$M/pe_quadro.csv" "$M/pe_quadro_v5e_${FASE}.csv"
    censo "medir v5e_${FASE}_campao 30 40" 30; esperar 36; cp "$M/v5e_${FASE}_campao.txt" "$M/censo_v5e_${FASE}_campao.txt" 2>/dev/null
    log "deslize biomecânica: $(grep -o 'BIOMECÂNICA[^|]*|[^|]*' "$M/v5e_${FASE}_campao.txt" | head -1)";;
esac
tail -n +"$((L0+1))" "$LOCALAPPDATA/Unity/Editor/Editor.log" > "$M/editor_v5e_$FASE.log"; grep -E "^[A-Za-z.]*Exception:" "$M/editor_v5e_$FASE.log" > "$M/excecoes_v5e_$FASE.txt"; log "exceções: $(grep -c "" "$M/excecoes_v5e_$FASE.txt")"
rs parar_play.cs 30; esperar 10
cmp -s "$SAVE" "$SAVE_OK" && log "save idêntico" || { cp "$SAVE_OK" "$SAVE"; log "save DEVOLVIDO"; }
(cd "D:/Pipa Verse/Pipa-Verse" && git checkout -- PipaVerse-Unity63/ProjectSettings/QualitySettings.asset)
log "V5e $FASE terminada"
