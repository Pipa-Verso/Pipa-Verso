set -u
FASE="${1:?fase: antes | cadeira_depois | deslizar_depois | banco_depois}"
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
if tail -n +"$((L0+1))" "$LOCALAPPDATA/Unity/Editor/Editor.log" | grep -q "derivados desatualizados\|cidade inteira"; then log "CIDADE INTEIRA — saio do Play"; rs parar_play.cs 30; exit 7; fi
fotos() { local TAG=$1 NOME=$2 n=0
  for gr in 0 45 -45; do rs p04_dlg.cs 30 > /dev/null; arg p04_foto_sentado "giro$gr $NOME" 30 > /dev/null; esperar 3; v=$(arg p04_foto_sentado "ver $NOME" 30)
    if echo "$v" | grep -q "NO_QUADRO=True"; then censo "foto v5c_${FASE}_${TAG}_perto_giro$gr" 30; log "$TAG: foto giro $gr ($v)"; n=$((n+1)); [ $n -ge 2 ] && break; else log "$TAG: giro $gr fora ($v)"; fi; done
  arg p04_foto_sentado solta 30 > /dev/null; rs p04_dlg.cs 30 > /dev/null; esperar 2; censo "foto v5c_${FASE}_${TAG}_como_jogador_ve" 30; }
despejo() { local TAG=$1 BN=$2; for k in 1 2 3; do log "$TAG: despejo $k $(rs_arg p04_dump_sentado "${FASE}_${TAG}_q$k $BN")"; esperar 1; done; }
rs_arg() { sed "s#@ARG@#$2#g" "$RS/$1.cs" > "$RS/p04tmp_$1.cs"; rs "p04tmp_$1.cs" 60; }
# ============ P04_V5d (25/11, roteiro do coordenador): 3 itens INDEPENDENTES, cada um fica ou desfaz sozinho, nesta ordem: cadeira (13), deslizar (14), banco (12).
# Fases (cada uma é um Play; entre elas, FORA do Play: aplicar/desfazer + compilar + decidir pelos números):
#   antes           -> cadeira (2 corpos: Morador sentado na Vila + Mãe/Pai do piquenique no Campão), deslizar (pe_quadro 2 empinadores + 2 moradores, 12 s, e censo
#                      curto com Biomecanica), banco (despejo da PELE no 027/passeio/alameda para o skin_coxa.py)
#   cadeira_depois  -> (patch 13 aplicado) cadeira de novo, 3 quadros por corpo, fotos 0°/±45° e como o jogador vê
#   deslizar_depois -> (patch 14 aplicado) pe_quadro + censo com Biomecanica (tornozelo não pode piorar em relação ao "antes"; virar/parar sem pé preso)
#   banco_depois    -> (patch 12 aplicado, ângulo da coxa escolhido no skin_coxa.py) 027/passeio/alameda com 2 corpos, 3 quadros, fotos; e 3 min de censo no
#                      setor: ninguém afundado em nenhum banco (lugar recusado = o NPC levanta e não senta)
# Decisão (fora do Play): cadeira fica se 0 vértices dentro (assento E braços), pelve 0–8 mm, quadril no assento; deslizar fica se ≤ 2 cm por pisada nos 4 NPCs
# e tornozelo ≤ "antes"; banco fica se 0 dentro e pelve 0–8 mm nos bancos aceitos (ou recusa provada). Senão: copiar patchNN/antes/* de volta e compilar.
cadeira() { local corpo=$1 tp=$2; censo "tp $tp" 30; esperar 15; local d=""
  for i in $(seq 1 14); do d=$(rs_arg p04_dump_sentado "${FASE}_cadeira_${corpo}_q1"); echo "$d" | grep -q "cadeira" && break; esperar 5; done; log "cadeira $corpo: $d"
  for k in 2 3; do esperar 1; log "cadeira $corpo q$k: $(rs_arg p04_dump_sentado "${FASE}_cadeira_${corpo}_q$k")"; done
  local N=$(echo "$d" | grep -o "gravados: [^(]*" | sed 's/gravados: //; s/ *$//'); [ -n "$N" ] && { censo "trava" 30; fotos "cadeira_$corpo" "$N"; }; }
case "$FASE" in
  antes|cadeira_depois) cadeira vila "-8 6.5 -20"; cadeira piquenique "767 0.6 44" ;;
esac
case "$FASE" in
  antes|deslizar_depois) censo "tp 752 1.2 38" 30; esperar 15
    log "deslizar: $(arg p04_pe_quadro 12 30)"; esperar 16; cp "$M/pe_quadro.csv" "$M/pe_quadro_${FASE}.csv"
    censo "medir v5d_${FASE}_campao 30 40" 30; esperar 36; cp "$M/v5d_${FASE}_campao.txt" "$M/censo_v5d_${FASE}_campao.txt" 2>/dev/null
    log "deslizar biomecânica: $(grep -o 'BIOMECÂNICA[^|]*|[^|]*' "$M/v5d_${FASE}_campao.txt" | head -1)";;
esac
case "$FASE" in
  antes) for c in "ir Banco|Banco_027|680 0.6 76" "ir Banco_passeio|Banco_passeio_012|680 0.6 76" "ir Banco_alameda|Banco_alameda_18|-"; do
           IFS='|' read -r IR BN TP <<< "$c"; [ "$TP" != "-" ] && { censo "tp $TP" 30; esperar 12; }
           log "pele: $(arg p04_sentar_um "$IR" 30)"; esperar 6; log "pele: $(arg p04_sentar_um "mandar *" 30)"
           for i in $(seq 1 10); do esperar 3; r=$(arg p04_sentar_um conferir 30); echo "$r" | grep -q "SENTADO=True" && break; done; esperar 12
           log "pele $BN: $(rs_arg p04_dump_pele "antes_$BN $BN")"; done;;
  banco_depois) for c in "ir Banco|Banco_027|680 0.6 76" "ir Banco_passeio|Banco_passeio_012|680 0.6 76" "ir Banco_alameda|Banco_alameda_18|-"; do
           IFS='|' read -r IR BN TP <<< "$c"; [ "$TP" != "-" ] && { censo "tp $TP" 30; esperar 12; }
           for corpo in 1 2; do r=$(arg p04_sentar_um "$IR" 30); log "banco $BN corpo $corpo: $r"; esperar 6; r=$(arg p04_sentar_um "mandar *" 30); log "banco: $r"; NOME=$(echo "$r" | sed 's/"result":"//; s/ mandado sentar.*//')
             log "banco: $(arg p04_rastro_sentar "$NOME 30 v5d_${BN}_$corpo" 30)"; esperar 30   # medida + coxa alta (até 4 tentativas de 1,2 s+)
             for k in 1 2 3; do log "banco $BN $corpo q$k: $(rs_arg p04_dump_sentado "v5d_${BN}_c${corpo}_q$k $BN")"; esperar 1; done; censo "trava" 30; fotos "${BN}_c$corpo" "$NOME"; done; done
         censo "tp 680 0.6 76" 30; esperar 10; censo "medir v5d_banco_3min 180 60" 30; esperar 185; cp "$M/v5d_banco_3min.txt" "$M/censo_v5d_banco_3min.txt" 2>/dev/null
         log "3 min no setor: $(grep -o 'sentados medidos [0-9]*, DENTRO do assento [0-9]*' "$M/v5d_banco_3min.txt" | head -1); recusados: $(grep -c 'recusado (sem solução' "$LOCALAPPDATA/Unity/Editor/Editor.log")";;
esac
tail -n +"$((L0+1))" "$LOCALAPPDATA/Unity/Editor/Editor.log" > "$M/editor_v5d_$FASE.log"; grep -E "^[A-Za-z.]*Exception:" "$M/editor_v5d_$FASE.log" > "$M/excecoes_v5d_$FASE.txt"; log "exceções: $(grep -c "" "$M/excecoes_v5d_$FASE.txt")"
rs parar_play.cs 30; esperar 10
cmp -s "$SAVE" "$SAVE_OK" && log "save idêntico" || { cp "$SAVE_OK" "$SAVE"; log "save DEVOLVIDO"; }
(cd "D:/Pipa Verse/Pipa-Verse" && git checkout -- PipaVerse-Unity63/ProjectSettings/QualitySettings.asset)
log "V5d $FASE terminada"
