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
# ============ P04 SOLA DO APOIO (26/11, Play 14): CAMPAO com as mesmas partes x a base, e a RAMPA DA ARENA com a v6c ligada x desligada.
# Sem aplicador (mede o que estiver no jogo depois do Play 13). Soma dos 'esperar', pior caso: 12 (Campao) + 18 (custo) + 4 x 10 (base, A,
# B, todas) + 10 (Arena: Entrada_Rampa_O, centro 308,4; 1,62; -48,9, sobe 3,05 m em 43,2 m) + 14 (v6c ligada) + 14 (v6c desligada:
# SOLA_RAMPA_FORA = 0) + 10 (parar) = 118 s; entrada + carga 107-111 s; ~36 chamadas a ~1,4 s = ~50 s. Total ~279 s.
T0P=$SECONDS
censo "tp 752 1.2 38" 30; esperar 12
log "mandei andar: $(arg jb_correr "0.9 14 Empinador" 30 | cut -c1-200)"
log "$(arg p04_custo_proprio "${FASE}" 30 | cut -c1-200)"; esperar 18
log "custo proprio (Campao): $(tr '\n' | ' ' < "$M/custo_proprio_${FASE}.txt" 2>/dev/null | cut -c1-800 || echo "o arquivo nao saiu (jogo sem o cronometro?)")"
log "$(arg p04_chave_parte base 30 | cut -c1-360)"; log "apoio, parte base: $(arg p04_sola_apoio "${FASE}_base 8 60" 30 | cut -c1-260)"; esperar 10
log "$(arg p04_chave_parte A 30 | cut -c1-360)"; log "apoio, parte A: $(arg p04_sola_apoio "${FASE}_A 8 60" 30 | cut -c1-260)"; esperar 10
log "$(arg p04_chave_parte B 30 | cut -c1-360)"; log "apoio, parte B: $(arg p04_sola_apoio "${FASE}_B 8 60" 30 | cut -c1-260)"; esperar 10
log "$(arg p04_chave_parte todas 30 | cut -c1-360)"; log "apoio, parte todas: $(arg p04_sola_apoio "${FASE}_todas 8 60" 30 | cut -c1-260)"; esperar 10
log "$(arg p04_chave_parte base 30 | cut -c1-200)"
censo "tp 308.4 2.6 -46.5" 30; esperar 10
log "rampa da cena: $(arg p04_caixa "Entrada_Rampa_O" 30 | cut -c1-300)"
log "$(arg p04_chave_rampa 1 30 | cut -c1-160)"; log "$(arg p04_acha_rampa "50 1.2" 30 | cut -c1-420)"
log "apoio rampa, v6c LIGADA: $(arg p04_sola_apoio "${FASE}_rampacomv6c 12 50" 30 | cut -c1-300)"; esperar 14
log "$(arg p04_chave_rampa 0 30 | cut -c1-160)"; log "$(arg p04_acha_rampa "50 1.2" 30 | cut -c1-420)"
log "apoio rampa, v6c DESLIGADA: $(arg p04_sola_apoio "${FASE}_rampasemv6c 12 50" 30 | cut -c1-300)"; esperar 14
log "$(arg p04_chave_rampa 1 30 | cut -c1-160)"
log "trecho medido em $((SECONDS-T0P)) s"
tail -n +"$((L0+1))" "$LOCALAPPDATA/Unity/Editor/Editor.log" > "$M/editor_sola_apoio_$FASE.log"; grep -E "^[A-Za-z.]*Exception:" "$M/editor_sola_apoio_$FASE.log" > "$M/excecoes_sola_apoio_$FASE.txt"; log "exceções: $(grep -c "" "$M/excecoes_sola_apoio_$FASE.txt")"
rs parar_play.cs 30; esperar 10
cmp -s "$SAVE" "$SAVE_OK" && log "save idêntico" || { cp "$SAVE_OK" "$SAVE"; log "save DEVOLVIDO"; }
log "sola_apoio $FASE terminada"
