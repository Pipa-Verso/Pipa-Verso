set -u
FASE="${1:?fase: cadeira | banco | deslize_antes | deslize_depois}"
T="D:/Pipa Verse/Pipa-Verse/tools"; RS="$T/ue/rs"; W="$T/pedidos_2026-11-23/p04_npcs"; M="$W/medidas"
SAVE="$(cygpath -m "$USERPROFILE")/AppData/LocalLow/Pipa Verse/Pipa Verse/save/jogador.json"; SAVE_OK="$W/save/jogador_ORIGINAL_2126.json"
cd "$T"
log() { echo "$(date +%H:%M:%S) [sola_apoio] $*" | tee -a "$([ "${P04_ENSAIO_MEM:-0}" = 1 ] && echo "$W/ensaio_v5g_tmp/memoria.log" || echo "$M/rodada2.log")"; }
rs() { [ "${P04_ENSAIO_MEM:-0}" = 1 ] && { echo "\"result\":\"ensaio: $1\""; return; }; timeout $(( ${2:-60} + 40 )) bash rs.sh "$1" "${2:-60}" 2>&1 | grep -o '"result":"[^"]*"\|"error":"[^"]*"\|error CS[^"]*' | head -3; }
censo() { sed "s#@ARG@#$1#g" "$RS/p04_censo.cs" > "$RS/p04tmp.cs"; rs p04tmp.cs "${2:-60}"; }
arg() { sed "s#@ARG@#$2#g" "$RS/$1.cs" > "$RS/p04tmp_$1.cs"; rs "p04tmp_$1.cs" "${3:-60}"; }
livre() { [ -n "${P04_LIVRE_FAKE:-}" ] && { echo "$P04_LIVRE_FAKE"; return; }; powershell -c "[math]::Round((Get-CimInstance Win32_OperatingSystem).FreePhysicalMemory/1MB,2)" | tr -d '\r' | tr ',' '.'; }
esperar() { local s=$1; while [ $s -gt 0 ]; do awk -v l="$(livre)" -v g="${LIVRE_GUARDA:-6.5}" 'BEGIN{exit !(l >= g)}' || { log "GUARDA: livre $(livre) GB"; rs parar_play.cs 30; exit 3; }; sleep 5; s=$((s-5)); done; }
# 25/11 (coordenador, corrigido): entra no Play só com ≥ 9 GB (coordenador 12:32) livres medidos com o editor RECÉM-ABERTO (editor ≈ 7 GB; sobram ~11,4 numa
# máquina sã); dentro do Play a guarda (esperar) corta aos 6,5 GB livres, conferida a cada 5 s.
LIVRE_ENTRADA=${LIVRE_ENTRADA:-10};   # 26/11 05:50 (coordenador): so entra com >= 20 GB livres, medidos com o editor aberto, logo antes do play_on
 LIVRE_GUARDA=${LIVRE_GUARDA:-6.5}   # 26/11: o limite de entrada (medido com o editor ja aberto, logo antes do play_on) vem de quem chama
[ "$(awk -v l="$(livre)" -v m=$LIVRE_ENTRADA 'BEGIN{print (l >= m) ? 1 : 0}')" = 1 ] || { log "ABORTA antes do Play: livre $(livre) GB < $LIVRE_ENTRADA"; exit 8; }
if [ "${P04_ENSAIO_MEM:-0}" = 1 ]; then log "ensaio de memória: entrada ok com $(livre) GB"; [ -n "${P04_LIVRE_DEPOIS:-}" ] && P04_LIVRE_FAKE=$P04_LIVRE_DEPOIS; esperar 5; log "ensaio de memória: guarda não cortou"; exit 0; fi
L0=$(grep -c "" "$LOCALAPPDATA/Unity/Editor/Editor.log")
log "entrar no Play (livre $(livre) GB)"
# 25/11 (V5f 14:15: o Play não abriu e a rodada seguiu 6 min no laço do db_entrar_cidade): só pede o Play com o editor parado
# (compilando=False duas vezes seguidas) e, se em 90 s não estiver em Play, ABORTA com o estado do editor — nunca segue sem Play
for i in $(seq 1 24); do e=$(rs so_play.cs 20); echo "$e" | grep -q "compilando=False" && { sleep 3; rs so_play.cs 20 | grep -q "compilando=False" && break; }; sleep 5; done
log "antes do Play: $(rs so_play.cs 20 | paste -sd' ' - | cut -c1-80)"
rs sem_gravar.cs 30; log "play_on: $(rs play_on.cs 30 | paste -sd' ' - | cut -c1-80)"; esperar 25
emplay=0; for i in $(seq 1 13); do rs so_play.cs 20 | grep -q "play=True" && { emplay=1; break; }; esperar 5; done
if [ $emplay = 0 ]; then e=$(rs so_play.cs 20); log "PLAY NÃO ABRIU em 90 s ($e) | Editor.log: $(tail -n +"$((L0+1))" "$LOCALAPPDATA/Unity/Editor/Editor.log" | grep -a "All compiler errors\|error CS\|Exception\|playmode" | tail -2 | paste -sd' ' - | cut -c1-240)"; cp "$LOCALAPPDATA/Unity/Editor/Editor.log" "$M/editor_v5g_${FASE}_sem_play.log" 2>/dev/null; exit 10; fi
rs fundo_on.cs 30; esperar 3
ok=0; for i in $(seq 1 10); do rs db_entrar_cidade.cs 40 | grep -q "jogo=True" && { ok=1; break; }; esperar 8; done
[ $ok = 1 ] || { log "CIDADE NÃO CARREGOU (10 tentativas) — saio do Play"; rs parar_play.cs 30; exit 11; }
esperar 15; rs continuar_sem_gravar.cs 40; esperar 20; rs fundo_on.cs 30; rs db_modo_livre.cs 40; esperar 8; rs db_modo_livre.cs 40
rs p04_dlg.cs 30; rs p04_leve.cs 30
if tail -n +"$((L0+1))" "$LOCALAPPDATA/Unity/Editor/Editor.log" | grep -q "derivados desatualizados\|cidade inteira"; then log "CIDADE INTEIRA — saio do Play"; rs parar_play.cs 30; exit 7; fi
log "carga: $(tail -n +"$((L0+1))" "$LOCALAPPDATA/Unity/Editor/Editor.log" | grep -o "derivados em dia[^\"]*" | head -1 | cut -c1-90)"
# ============ P04 SOLA DO APOIO (26/11, Play 13 da v6e + [F]): cada PARTE ligada sozinha x a base, no MESMO Play (p04_chave_parte.cs).
# So a Vila (escada, pelada, Malandro, Digo). Soma dos 'esperar' deste trecho, pior caso: 12 (Vila) + 18 (custo pelo cronometro proprio,
# 8 configuracoes) + 6 x 10 (base com Biomecanica, A, B, C, D, G: 8 s cada) + 2 x 9 (Ebase e E na MESMA subida da Escada_1462) + 12 (todas,
# com [F] e Biomecanica) + 10 (parar) = 130 s; entrada + carga 107-111 s medidos; ~42 chamadas a ~1,4 s = ~59 s. Total ~299 s.
T0P=$SECONDS
censo "tp -8 6.5 -20" 30; esperar 12
log "mandei descer: $(arg p04_ir "1.2 -3.8 12.8 Empinador_Biel" 30 | cut -c1-260)"
log "$(arg p04_custo_proprio "${FASE}" 30 | cut -c1-200)"; esperar 18
log "custo proprio: $(tr '\n' | ' ' < "$M/custo_proprio_${FASE}.txt" 2>/dev/null | cut -c1-800 || echo "o arquivo nao saiu")"
log "bio base: $(arg p04_biomec "npcs ${FASE}_base 8 Empinador_Biel|Empinador_Bento|Morador da cidade 06|Malandro da praça|Adolescente do campinho|Jovem descolado|Passeante da praça|Pedestre apressado|Moradora alegre|Morador da cidade 04|Digo" 30 | cut -c1-160)"
log "$(arg p04_chave_parte base 30 | cut -c1-360)"; log "apoio, parte base: $(arg p04_sola_apoio "${FASE}_base 8 60" 30 | cut -c1-260)"; esperar 10
log "$(arg p04_chave_parte A 30 | cut -c1-360)"; log "apoio, parte A: $(arg p04_sola_apoio "${FASE}_A 8 60" 30 | cut -c1-260)"; esperar 10
log "$(arg p04_chave_parte B 30 | cut -c1-360)"; log "apoio, parte B: $(arg p04_sola_apoio "${FASE}_B 8 60" 30 | cut -c1-260)"; esperar 10
log "$(arg p04_chave_parte C 30 | cut -c1-360)"; log "apoio, parte C: $(arg p04_sola_apoio "${FASE}_C 8 60" 30 | cut -c1-260)"; esperar 10
log "$(arg p04_chave_parte D 30 | cut -c1-360)"; log "apoio, parte D: $(arg p04_sola_apoio "${FASE}_D 8 60" 30 | cut -c1-260)"; esperar 10
log "$(arg p04_chave_parte G 30 | cut -c1-360)"; log "apoio, parte G: $(arg p04_sola_apoio "${FASE}_G 8 60" 30 | cut -c1-260)"; esperar 10
log "mandei subir: $(arg p04_ir "1.2 -8 -18 Empinador_Biel" 30 | cut -c1-260)"
log "$(arg p04_chave_parte base 30 | cut -c1-360)"; log "apoio, parte Ebase: $(arg p04_sola_apoio "${FASE}_Ebase 7 60" 30 | cut -c1-260)"; esperar 9
log "$(arg p04_chave_parte E 30 | cut -c1-360)"; log "apoio, parte E: $(arg p04_sola_apoio "${FASE}_E 7 60" 30 | cut -c1-260)"; esperar 9
log "$(arg p04_chave_parte todas 30 | cut -c1-420)"; log "bio todas: $(arg p04_biomec "npcs ${FASE}_todas 10 Empinador_Biel|Empinador_Bento|Morador da cidade 06|Malandro da praça|Adolescente do campinho|Jovem descolado|Passeante da praça|Pedestre apressado|Moradora alegre|Morador da cidade 04|Digo" 30 | cut -c1-160)"
log "apoio, todas: $(arg p04_sola_apoio "${FASE}_todas 10 60" 30 | cut -c1-260)"; esperar 12
log "biomecanica base: $(head -c 400 "$M/biomecanica_${FASE}_base.txt" 2>/dev/null | tr '\n' ' ' || echo "sem arquivo")"
log "biomecanica todas: $(head -c 400 "$M/biomecanica_${FASE}_todas.txt" 2>/dev/null | tr '\n' ' ' || echo "sem arquivo")"
log "$(arg p04_chave_parte base 30 | cut -c1-420)"
log "trecho medido em $((SECONDS-T0P)) s"
tail -n +"$((L0+1))" "$LOCALAPPDATA/Unity/Editor/Editor.log" > "$M/editor_sola_apoio_$FASE.log"; grep -E "^[A-Za-z.]*Exception:" "$M/editor_sola_apoio_$FASE.log" > "$M/excecoes_sola_apoio_$FASE.txt"; log "exceções: $(grep -c "" "$M/excecoes_sola_apoio_$FASE.txt")"
rs parar_play.cs 30; esperar 10
cmp -s "$SAVE" "$SAVE_OK" && log "save idêntico" || { cp "$SAVE_OK" "$SAVE"; log "save DEVOLVIDO"; }
log "sola_apoio $FASE terminada"
