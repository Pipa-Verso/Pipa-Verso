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
LIVRE_ENTRADA=9; LIVRE_GUARDA=6.5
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
# ============ P04 SOLA DO APOIO (25/11): UM Play — loja/praça 30 s (todos os humanos a até 60 m) + Vila 15 s (controle dos empinadores)
censo "tp 15.5 0.5 56.9" 30; esperar 15
log "apoio loja: $(arg p04_sola_apoio "${FASE}_loja 30 60" 30 | cut -c1-260)"; esperar 35
censo "tp -8 6.5 -20" 30; esperar 12
# 26/11 01:25 (coordenador): no MESMO lugar, a sola SEM e COM o limitador de juntas dos NPCs (LimitePernasNpc, ordem 20600, depois do PesNoChaoNpc)
log "limitador: $(arg p04_chave_limite 1 30 | cut -c1-120)"; esperar 3
log "apoio vila: $(arg p04_sola_apoio "${FASE}_vila 15 60" 30 | cut -c1-260)"; esperar 20
# 26/11 01:20 (coordenador): foto em ZOOM dos pes do Digo (de lado e de frente), sem HUD, pela camera do jogo
arg p04_hud esconder 30 > /dev/null; log "foto pes: $(arg p04_foto_pes "lado Digo" 30 | cut -c1-200)"; esperar 3; log "  $(arg p04_foto_pes ver 30 | cut -c1-160)"; censo "foto sola_${FASE}_digo_pes_lado" 30 > /dev/null; esperar 2
log "foto pes: $(arg p04_foto_pes "frente Digo" 30 | cut -c1-200)"; esperar 3; log "  $(arg p04_foto_pes ver 30 | cut -c1-160)"; censo "foto sola_${FASE}_digo_pes_frente" 30 > /dev/null; esperar 2
# 26/11 02:00 (coordenador): pelada de fato JOGANDO — espera a partida ate 60 s; mede os 6 (raio 90 m); foto dos pes de quem joga, SEGUINDO o jogador
arg p04_foto_pes solta 30 > /dev/null; arg p04_hud mostrar 30 > /dev/null
jog=0; r=""; for i in $(seq 1 12); do r=$(arg p04_pelada_estado x 30); jog=$(echo "$r" | sed -n 's/.*JOGANDO=\([0-9]*\).*/\1/p'); [ "${jog:-0}" -ge 4 ] && break; esperar 5; done
log "pelada depois de $((i*5)) s: $(echo "$r" | cut -c1-330)"
log "apoio pelada: $(arg p04_sola_apoio "${FASE}_pelada 20 90" 30 | cut -c1-200)"; esperar 25
r=$(arg p04_pelada_estado x 30); nomeJ=$(echo "$r" | sed -n 's/.*PRIMEIRO=\([^;]*\);.*/\1/p'); [ -z "$nomeJ" ] && nomeJ="Moradora alegre"; log "pelada na foto: $(echo "$r" | cut -c1-120)"
arg p04_hud esconder 30 > /dev/null
for v in lado frente; do log "foto pes: $(arg p04_foto_pes "$v $nomeJ" 30 | cut -c1-200)"; esperar 3; log "  $(arg p04_foto_pes ver 30 | cut -c1-160)"; censo "foto sola_${FASE}_pelada_pes_$v" 30 > /dev/null; esperar 2; done
arg p04_foto_pes solta 30 > /dev/null; arg p04_hud mostrar 30 > /dev/null
log "bio pelada: $(arg p04_biomec "npcs sola${FASE} 15 Adolescente do campinho|Jovem descolado|Passeante da praça|Pedestre apressado|Malandro da praça|Moradora alegre" 30 | cut -c1-260)"; esperar 18
# 25/11 23:20 (coordenador): Centro (lojas Reelo Bikes/Skate Centro e calçada), jogador em 371 0.2 368
censo "tp 371 0.2 368" 30; esperar 15
log "apoio centro: $(arg p04_sola_apoio "${FASE}_centro 20 60" 30 | cut -c1-260)"; esperar 25
tail -n +"$((L0+1))" "$LOCALAPPDATA/Unity/Editor/Editor.log" > "$M/editor_sola_apoio_$FASE.log"; grep -E "^[A-Za-z.]*Exception:" "$M/editor_sola_apoio_$FASE.log" > "$M/excecoes_sola_apoio_$FASE.txt"; log "exceções: $(grep -c "" "$M/excecoes_sola_apoio_$FASE.txt")"
rs parar_play.cs 30; esperar 10
cmp -s "$SAVE" "$SAVE_OK" && log "save idêntico" || { cp "$SAVE_OK" "$SAVE"; log "save DEVOLVIDO"; }
log "sola_apoio $FASE terminada"
