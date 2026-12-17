set -u
FASE="${1:?fase: cadeira | banco | deslize_antes | deslize_depois}"
T="D:/Pipa Verse/Pipa-Verse/tools"; RS="$T/ue/rs"; W="$T/pedidos_2026-11-23/p04_npcs"; M="$W/medidas"
SAVE="C:/Users/Usuário/AppData/LocalLow/Pipa Verse/Pipa Verse/save/jogador.json"; SAVE_OK="$W/save/jogador_ORIGINAL_2126.json"
cd "$T"
log() { echo "$(date +%H:%M:%S) [v5g] $*" | tee -a "$([ "${P04_ENSAIO_MEM:-0}" = 1 ] && echo "$W/ensaio_v5g_tmp/memoria.log" || echo "$M/rodada2.log")"; }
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
fotos() { local TAG=$1 NOME=$2 n=0
  for gr in 90 0 45 -45; do rs p04_dlg.cs 30 > /dev/null; arg p04_foto_sentado "giro$gr $NOME" 30 > /dev/null; esperar 3; v=$(arg p04_foto_sentado "ver $NOME" 30)
    if echo "$v" | grep -q "NO_QUADRO=True"; then censo "foto v5g_${FASE}_${TAG}_perto_giro$gr" 30; log "$TAG: foto giro $gr ($v)"; n=$((n+1)); [ $n -ge 3 ] && break; else log "$TAG: giro $gr fora ($v)"; fi; done
  arg p04_foto_sentado solta 30 > /dev/null; rs p04_dlg.cs 30 > /dev/null; esperar 2; censo "foto v5g_${FASE}_${TAG}_como_jogador_ve" 30; }
despejo() { local TAG=$1 BN=$2; for k in 1 2 3; do log "$TAG: despejo $k $(rs_arg p04_dump_sentado "${FASE}_${TAG}_q$k $BN")"; esperar 1; done; }
rs_arg() { sed "s#@ARG@#$2#g" "$RS/$1.cs" > "$RS/p04tmp_$1.cs"; rs "p04tmp_$1.cs" 60; }

# ============ P04_V5g (25/11, ordem do coordenador): cadeira -> banco (passeio, 027, alameda) -> deslize; cada item fica/desfaz sozinho (vaga_v5g.sh).
# CONFERÊNCIA nos primeiros 60 s de Play na cidade: aborta com MOTIVO (NPC não achado, não sentou, clipe_real ≠ sentado, despejo sem a malha, 0 quadros).
T0=$SECONDS
aborta() { log "CONFERÊNCIA ABORTOU ($FASE, $((SECONDS-T0)) s): $*"; rs parar_play.cs 30; esperar 10; cmp -s "$SAVE" "$SAVE_OK" || cp "$SAVE_OK" "$SAVE"; (cd "D:/Pipa Verse/Pipa-Verse" && git checkout -- PipaVerse-Unity63/ProjectSettings/QualitySettings.asset); exit 9; }
B="$W/bancos"
case "$FASE" in
  biomec)   # 25/11 19:30: Biomecanica completa no jogador (clipes) e ao vivo em NPCs andando
    censo "tp -8 6.5 -20" 30; esperar 12; log "bio jogador: $(arg p04_biomec "jogador jogador" 120 | head -c 400)"
    log "bio npcs: $(arg p04_biomec "npcs npcs 15 Empinador_Helena|Empinador_Luna|Empinador_Clara|Malandro da praça|Empinador_Valentina" 30 | cut -c1-200)"; esperar 17;;
  regbanco)   # 25/11 19:03: registro do NPC que de fato senta no banco (pelo nome devolvido pelo mandar)
    censo "tp 680 0.6 76" 30; esperar 10; arg p04_sentar_um "ir Banco_passeio" 30 > /dev/null; esperar 4; r=$(arg p04_sentar_um "mandar *" 30); log "banco: $r"
    nb=$(echo "$r" | sed 's/"result":"//; s/ mandado sentar.*//; s/ (.*//'); log "reg banco: $(arg p04_registro "banco2 25 $nb" 30 | cut -c1-200)"; esperar 27;;
  regmor)   # 25/11 18:50: registro da sola dos moradores na loja/praca
    censo "tp 15.5 0.5 56.9" 30; esperar 15; log "reg mor: $(arg p04_registro "moradores 12 Morador da cidade 10|Morador da cidade 04|Morador da cidade 41|Morador da cidade 11|Morador da cidade 39" 30 | cut -c1-260)"; esperar 14;;
  fix15)   # 25/11 18:40: medida do FIX14 (vendedores) + sola loja/praça + Vila
    censo "tp 15.5 0.5 56.9" 30; esperar 15; log "sola loja: $(arg p04_sola "fix15_loja 15 Vendedor|Vendedora|Malandro|Jovem descolado|Adolescente|Passeante|Pedestre apressado|Morador da cidade|Criança" 30)"; esperar 18
    censo "tp -8 6.5 -20" 30; esperar 12; log "sola vila: $(arg p04_sola "fix15_vila 15 Empinador" 30)"; esperar 18;;
  fix14)   # 25/11 18:40: medida do FIX14 (vendedores) + sola loja/praça + Vila
    censo "tp 15.5 0.5 56.9" 30; esperar 15; log "sola loja: $(arg p04_sola "fix14_loja 15 Vendedor|Vendedora|Malandro|Jovem descolado|Adolescente|Passeante|Pedestre apressado|Morador da cidade|Criança" 30)"; esperar 18
    censo "tp -8 6.5 -20" 30; esperar 12; log "sola vila: $(arg p04_sola "fix14_vila 15 Empinador" 30)"; esperar 18;;
  registro)   # 25/11 18:30: SO registro quadro a quadro (sem correcao)
    censo "tp 767 0.6 44" 30; esperar 15; log "reg cadeira: $(arg p04_registro "cadeira 10 piquenique" 30 | cut -c1-200)"; esperar 12
    censo "tp -8 6.5 -20" 30; esperar 12; log "reg vila: $(arg p04_registro "vila 10 Morador sentado|Empinador_Helena|Malandro da praça|Empinador_Luna" 30 | cut -c1-200)"; esperar 12
    censo "tp 680 0.6 76" 30; esperar 10; arg p04_sentar_um "ir Banco_passeio" 30 > /dev/null; esperar 4; log "banco: $(arg p04_sentar_um "mandar *" 30)"
    log "reg banco: $(arg p04_registro "banco 20 Moço com o cachorro" 30 | cut -c1-200)"; esperar 22
    censo "tp 15.5 0.5 56.9" 30; esperar 15; log "reg loja: $(arg p04_registro "loja 8 Vendedor da Reelo|Vendedor da loja de pipas|Jovem descolado|Adolescente do campinho|Morador da cidade 02" 30 | cut -c1-260)"; esperar 10;;
  final9b)   # 25/11 18:20: sola na area da loja/praca (vendedores e moradores na grama), pelo nome
    censo "tp 15.5 0.5 56.9" 30; esperar 15
    log "sola loja: $(arg p04_sola "final9b_loja 15 Vendedor|Vendedora|Malandro|Jovem descolado|Adolescente|Passeante|Pedestre apressado|Morador da cidade|Criança" 30)"; esperar 18;;
  final5s)   # 25/11 17:30: sonda de quem senta (por que a elevacao nao move a pelve)
    censo "tp 767 0.6 44" 30; esperar 20
    for q in "Mãe no piquenique 2" "Pai no piquenique 3" "Pai no piquenique 2"; do log "sonda $q: $(arg p04_sonda "$q" 30 | cut -c1-900)"; esperar 2; done
    esperar 3; log "sonda Mãe 2 (2a): $(arg p04_sonda "Mãe no piquenique 2" 30 | cut -c1-600)"
    censo "tp -8 6.5 -20" 30; esperar 12; log "sonda Morador sentado: $(arg p04_sonda "Morador sentado" 30 | cut -c1-900)";;
  final4b)   # 25/11 17:00 (coordenador): censo Vila, sola pelo nome (Digo, Vendedora dentro da loja, empinadores), jogador andar_jogador, banco, cadeira (foto de cada)
    censo "tp -8 6.5 -20" 30; esperar 12
    log "censo Vila: $(censo "medir final4b_vila 40 60" 30)"; esperar 44; cp "$M/final4b_vila.txt" "$M/censo_final4b_vila.txt" 2>/dev/null
    log "sola Vila: $(arg p04_sola "final4b_vila 15 Empinador" 30)"; esperar 18
    for quem in "Digo" "Vendedora da loja de roupas"; do
      pos=$(arg p04_onde "$quem" 30 | sed -n 's/.*POS \([-0-9. ]*\).*/\1/p'); log "$quem em: $pos"
      [ -n "$pos" ] && { censo "tp $pos" 30; esperar 12; t=$(echo "$quem" | cut -c1-6 | tr -d ' '); log "sola $quem: $(arg p04_sola "final4b_$t 10 $quem" 30)"; esperar 14; }
    done
    log "jogador: $(arg p04_tz_jogador "medir final4b" 90)"
    censo "tp 680 0.6 76" 30; esperar 10; log "banco: $(arg p04_sentar_um "ir Banco_passeio" 30)"; esperar 4; r=$(arg p04_sentar_um "mandar *" 30); log "banco: $r"
    nb=$(echo "$r" | sed 's/"result":"//; s/ mandado sentar.*//'); s=0; for i in $(seq 1 20); do esperar 3; arg p04_sentar_um conferir 30 | grep -q "SENTADO=True" && { s=1; break; }; done
    log "banco: sentou=$s depois de $((i*3)) s"; esperar 10
    log "banco despejo: $(rs_arg p04_dump_sentado "final4b_banco_q1 Banco_passeio_012" | cut -c1-200)"
    [ $s = 1 ] && { rs_arg p04_hud esconder > /dev/null; arg p04_foto_sentado "giro90 $nb" 30 > /dev/null; esperar 3; censo "foto final4b_banco_lado" 30; arg p04_foto_sentado solta 30 > /dev/null; rs_arg p04_hud mostrar > /dev/null; }
    censo "tp 767 0.6 44" 30; esperar 20; log "cadeira despejo: $(rs_arg p04_dump_sentado "final4b_cadeira_q1" | cut -c1-200)"
    grep -a "\[Cadeira\]" "$LOCALAPPDATA/Unity/Editor/Editor.log" | tail -8 > "$M/final4b_cadeira_log.txt"
    for nc in $(python -I -c "import json,glob,sys; [print(json.load(open(f,encoding='utf-8'))['nome'].replace(' ','_')) for f in sorted(glob.glob(sys.argv[1]+'/sentado_final4b_cadeira_q1_*.json'))]" "$M"); do
      n="${nc//_/ }"; t=$(echo "$nc" | tr -cd 'A-Za-z0-9'); rs_arg p04_hud esconder > /dev/null; arg p04_foto_sentado "giro90 $n" 30 > /dev/null; esperar 3; censo "foto final4b_cadeira_$t" 30; arg p04_foto_sentado solta 30 > /dev/null; rs_arg p04_hud mostrar > /dev/null
    done;;
  final5c)   # 25/11 17:00 (coordenador): censo Vila, sola pelo nome (Digo, Vendedora dentro da loja, empinadores), jogador andar_jogador, banco, cadeira (foto de cada)
    censo "tp -8 6.5 -20" 30; esperar 12
    log "censo Vila: $(censo "medir final5c_vila 40 60" 30)"; esperar 44; cp "$M/final5c_vila.txt" "$M/censo_final5c_vila.txt" 2>/dev/null
    log "sola Vila: $(arg p04_sola "final5c_vila 15 Empinador" 30)"; esperar 18
    censo "tp 680 0.6 76" 30; esperar 10; log "banco: $(arg p04_sentar_um "ir Banco_passeio" 30)"; esperar 4; r=$(arg p04_sentar_um "mandar *" 30); log "banco: $r"
    nb=$(echo "$r" | sed 's/"result":"//; s/ mandado sentar.*//'); s=0; for i in $(seq 1 20); do esperar 3; arg p04_sentar_um conferir 30 | grep -q "SENTADO=True" && { s=1; break; }; done
    log "banco: sentou=$s depois de $((i*3)) s"; esperar 10
    log "banco despejo: $(rs_arg p04_dump_sentado "final5c_banco_q1 Banco_passeio_012" | cut -c1-200)"
    [ $s = 1 ] && { rs_arg p04_hud esconder > /dev/null; arg p04_foto_sentado "giro90 $nb" 30 > /dev/null; esperar 3; censo "foto final5c_banco_lado" 30; arg p04_foto_sentado solta 30 > /dev/null; rs_arg p04_hud mostrar > /dev/null; }
    censo "tp 767 0.6 44" 30; esperar 20; log "cadeira despejo: $(rs_arg p04_dump_sentado "final5c_cadeira_q1" | cut -c1-200)"
    grep -a "\[Cadeira\]" "$LOCALAPPDATA/Unity/Editor/Editor.log" | tail -8 > "$M/final5c_cadeira_log.txt"
    for nc in $(python -I -c "import json,glob,sys; [print(json.load(open(f,encoding='utf-8'))['nome'].replace(' ','_')) for f in sorted(glob.glob(sys.argv[1]+'/sentado_final5c_cadeira_q1_*.json'))]" "$M"); do
      n="${nc//_/ }"; t=$(echo "$nc" | tr -cd 'A-Za-z0-9'); rs_arg p04_hud esconder > /dev/null; arg p04_foto_sentado "giro90 $n" 30 > /dev/null; esperar 3; censo "foto final5c_cadeira_$t" 30; arg p04_foto_sentado solta 30 > /dev/null; rs_arg p04_hud mostrar > /dev/null
    done;;
  final8)   # 25/11 17:00 (coordenador): censo Vila, sola pelo nome (Digo, Vendedora dentro da loja, empinadores), jogador andar_jogador, banco, cadeira (foto de cada)
    censo "tp -8 6.5 -20" 30; esperar 12
    log "censo Vila: $(censo "medir final8_vila 40 60" 30)"; esperar 44; cp "$M/final8_vila.txt" "$M/censo_final8_vila.txt" 2>/dev/null
    log "sola Vila: $(arg p04_sola "final8_vila 15 Empinador" 30)"; esperar 18
    censo "tp 680 0.6 76" 30; esperar 10; log "banco: $(arg p04_sentar_um "ir Banco_passeio" 30)"; esperar 4; r=$(arg p04_sentar_um "mandar *" 30); log "banco: $r"
    nb=$(echo "$r" | sed 's/"result":"//; s/ mandado sentar.*//'); s=0; for i in $(seq 1 20); do esperar 3; arg p04_sentar_um conferir 30 | grep -q "SENTADO=True" && { s=1; break; }; done
    log "banco: sentou=$s depois de $((i*3)) s"; esperar 10
    log "banco despejo: $(rs_arg p04_dump_sentado "final8_banco_q1 Banco_passeio_012" | cut -c1-200)"
    log "sonda banco: $(arg p04_sonda "Moço com o cachorro" 30 | cut -c1-200)"
    [ $s = 1 ] && { rs_arg p04_hud esconder > /dev/null; arg p04_foto_sentado "giro90 $nb" 30 > /dev/null; esperar 3; censo "foto final8_banco_lado" 30; arg p04_foto_sentado solta 30 > /dev/null; rs_arg p04_hud mostrar > /dev/null; }
    censo "tp 767 0.6 44" 30; esperar 20; log "cadeira despejo: $(rs_arg p04_dump_sentado "final8_cadeira_q1" | cut -c1-200)"
    grep -a "\[Cadeira\]" "$LOCALAPPDATA/Unity/Editor/Editor.log" | tail -8 > "$M/final8_cadeira_log.txt"
    for nc in $(python -I -c "import json,glob,sys; [print(json.load(open(f,encoding='utf-8'))['nome'].replace(' ','_')) for f in sorted(glob.glob(sys.argv[1]+'/sentado_final8_cadeira_q1_*.json'))]" "$M"); do
      n="${nc//_/ }"; t=$(echo "$nc" | tr -cd 'A-Za-z0-9'); rs_arg p04_hud esconder > /dev/null; arg p04_foto_sentado "giro90 $n" 30 > /dev/null; esperar 3; censo "foto final8_cadeira_$t" 30; arg p04_foto_sentado solta 30 > /dev/null; rs_arg p04_hud mostrar > /dev/null
    done;;
  sentar*)   # 25/11 20:00 (P04 SENTAR, fonte única): cadeira do piquenique (5 despejos), Morador sentado da Vila (3), banco do passeio (sonda quadro a quadro + 2 despejos), foto de lado de cada, registro [Sentar]
    # foto de lado sem nada na frente: tenta os dois lados e as diagonais até o "ver" dizer NO_QUADRO=True sem "NA FRENTE"
    fotolado() { local TAG=$1 NOME=$2 gr v; rs_arg p04_hud esconder > /dev/null
      for gr in ${3:-90 -90 60 -60 120 -120}; do arg p04_foto_sentado "giro$gr $NOME" 30 > /dev/null; esperar 3; v=$(arg p04_foto_sentado "ver $NOME" 30 | cut -c1-160)
        if echo "$v" | grep -q "NO_QUADRO=True" && ! echo "$v" | grep -q "NA FRENTE"; then censo "foto ${FASE}_${TAG}_lado" 30 > /dev/null; esperar 2; log "foto $TAG: giro $gr ($v)"; break; else log "foto $TAG: giro $gr não serve ($v)"; fi; done
      arg p04_foto_sentado solta 30 > /dev/null; rs_arg p04_hud mostrar > /dev/null; }
    censo "tp 760 0.6 38" 30; esperar 30; log "grafos: $(arg p04_sentar_levantar "grafos ${FASE}_campao" 30 | cut -c1-120)"; esperar 3
    log "levantar: $(arg p04_sentar_levantar "reg ${FASE}_cad 75 Pai no piquenique|e no piquenique" 30 | cut -c1-200)"
    log "transicao: $(arg p04_sentar_transicao "${FASE}_cad 75 Pai no piquenique|e no piquenique" 30 | cut -c1-200)"
    log "registro (sola dos pés, Pai 2 quadro a quadro): $(arg p04_registro "${FASE}_cad 75 Pai no piquenique|e no piquenique" 30 | cut -c1-160)"
    log "biomec: $(arg p04_biomec "npcs ${FASE}_cadeira 40 Pai no piquenique|e no piquenique" 30 | cut -c1-200)"   # jogador a ~12 m (na foto do Play 2 o corpo dele tapava o quadro)
    for k in 1 2 3 4 5; do log "cadeira despejo $k: $(rs_arg p04_dump_sentado "${FASE}_cad_q$k" | cut -c1-260)"; esperar 5; done
    # foto com o pai SENTADO: fotografa quem está no despejo e confere com outro despejo logo depois (se levantou, tenta de novo)
    for k in 6 7 8; do rs_arg p04_dump_sentado "${FASE}_cad_q$k" > /dev/null; n=""; for c in "Pai no piquenique 2" "Pai no piquenique 3"; do ls "$M"/sentado_${FASE}_cad_q${k}_"${c// /_}"_*.json > /dev/null 2>&1 && { n="$c"; break; }; done
      [ -n "$n" ] || { esperar 5; continue; }; fotolado cadeira "$n"; rs_arg p04_dump_sentado "${FASE}_cad_f$k" > /dev/null
      ls "$M"/sentado_${FASE}_cad_f${k}_"${n// /_}"_*.json > /dev/null 2>&1 && { log "foto cadeira: $n continuava sentado depois da foto"; break; } || log "foto cadeira: $n levantou durante a foto — de novo"; done
    censo "tp -8 6.5 -20" 30; esperar 20; log "biomec vila: $(arg p04_biomec "npcs ${FASE}_vila 20 Morador sentado" 30 | cut -c1-160)"; esperar 5
    for k in 1 2 3; do log "vila despejo $k: $(rs_arg p04_dump_sentado "${FASE}_vila_q$k" | cut -c1-200)"; esperar 5; done
    censo "tp 680 0.6 76" 30; esperar 10; log "grafos: $(arg p04_sentar_levantar "grafos ${FASE}_praca" 30 | cut -c1-120)"; esperar 2; log "banco: $(arg p04_sentar_um "ir Banco_passeio" 30 | cut -c1-160)"; esperar 4; r=$(arg p04_sentar_um "mandar *" 30); log "banco: $r"
    nb=$(echo "$r" | sed 's/"result":"//; s/ mandado sentar.*//'); log "sonda: $(arg p04_sentar_sonda "${FASE}_banco 30 $nb" 30 | cut -c1-160)"
    s=0; for i in $(seq 1 12); do esperar 3; arg p04_sentar_um conferir 30 | grep -q "SENTADO=True" && { s=1; break; }; done
    log "banco: sentou=$s depois de $((i*3)) s"; esperar 12; [ $s = 1 ] && fotolado banco "$nb" "90 -90 60 -60 45 -45"; esperar 15   # foto logo depois de sentar (26/11: mais tarde o NPC já tinha saído do quadro)
    log "registro banco: $(arg p04_registro "${FASE}_banco 20 $nb" 30 | cut -c1-120)"; for k in 1 2 3; do log "banco despejo $k: $(rs_arg p04_dump_sentado "${FASE}_banco_q$k Banco_passeio_012" | cut -c1-200)"; esperar 4; done
    grep -a "\[Sentar\]\|\[Assento\]" "$LOCALAPPDATA/Unity/Editor/Editor.log" | tail -n 80 > "$M/${FASE}_sentar_log.txt";;
  fix1718)   # 25/11 17:00 (coordenador): censo Vila, sola pelo nome (Digo, Vendedora dentro da loja, empinadores), jogador andar_jogador, banco, cadeira (foto de cada)
    censo "tp -8 6.5 -20" 30; esperar 12
    log "censo Vila: $(censo "medir fix1718_vila 40 60" 30)"; esperar 44; cp "$M/fix1718_vila.txt" "$M/censo_fix1718_vila.txt" 2>/dev/null
    log "sola Vila: $(arg p04_sola "fix1718_vila 15 Empinador" 30)"; esperar 18
    censo "tp 680 0.6 76" 30; esperar 10; log "banco: $(arg p04_sentar_um "ir Banco_passeio" 30)"; esperar 4; r=$(arg p04_sentar_um "mandar *" 30); log "banco: $r"
    nb=$(echo "$r" | sed 's/"result":"//; s/ mandado sentar.*//'); s=0; for i in $(seq 1 20); do esperar 3; arg p04_sentar_um conferir 30 | grep -q "SENTADO=True" && { s=1; break; }; done
    log "banco: sentou=$s depois de $((i*3)) s"; esperar 2
    log "banco despejo: $(rs_arg p04_dump_sentado "fix1718_banco_q1 Banco_passeio_012" | cut -c1-200)"
    log "sonda banco: $(arg p04_sonda "Moço com o cachorro" 30 | cut -c1-200)"
    [ $s = 1 ] && { rs_arg p04_hud esconder > /dev/null; arg p04_foto_sentado "giro90 $nb" 30 > /dev/null; esperar 3; censo "foto fix1718_banco_lado" 30; arg p04_foto_sentado solta 30 > /dev/null; rs_arg p04_hud mostrar > /dev/null; }
    censo "tp 767 0.6 44" 30; esperar 20; log "cadeira despejo: $(rs_arg p04_dump_sentado "fix1718_cadeira_q1" | cut -c1-200)"
    grep -a "\[Cadeira\]" "$LOCALAPPDATA/Unity/Editor/Editor.log" | tail -8 > "$M/fix1718_cadeira_log.txt"
    for nc in $(python -I -c "import json,glob,sys; [print(json.load(open(f,encoding='utf-8'))['nome'].replace(' ','_')) for f in sorted(glob.glob(sys.argv[1]+'/sentado_fix1718_cadeira_q1_*.json'))]" "$M"); do
      n="${nc//_/ }"; t=$(echo "$nc" | tr -cd 'A-Za-z0-9'); rs_arg p04_hud esconder > /dev/null; arg p04_foto_sentado "giro90 $n" 30 > /dev/null; esperar 3; censo "foto fix1718_cadeira_$t" 30; arg p04_foto_sentado solta 30 > /dev/null; rs_arg p04_hud mostrar > /dev/null
    done
    censo "tp 15.5 0.5 56.9" 30; esperar 15; log "sola loja: $(arg p04_sola "fix1718_loja 15 Vendedor|Vendedora|Malandro|Jovem descolado|Adolescente|Passeante|Pedestre apressado|Morador da cidade|Criança" 30)"; esperar 18;;
  fix16)   # 25/11 17:00 (coordenador): censo Vila, sola pelo nome (Digo, Vendedora dentro da loja, empinadores), jogador andar_jogador, banco, cadeira (foto de cada)
    censo "tp -8 6.5 -20" 30; esperar 12
    log "censo Vila: $(censo "medir fix16_vila 40 60" 30)"; esperar 44; cp "$M/fix16_vila.txt" "$M/censo_fix16_vila.txt" 2>/dev/null
    log "sola Vila: $(arg p04_sola "fix16_vila 15 Empinador" 30)"; esperar 18
    censo "tp 680 0.6 76" 30; esperar 10; log "banco: $(arg p04_sentar_um "ir Banco_passeio" 30)"; esperar 4; r=$(arg p04_sentar_um "mandar *" 30); log "banco: $r"
    nb=$(echo "$r" | sed 's/"result":"//; s/ mandado sentar.*//'); s=0; for i in $(seq 1 20); do esperar 3; arg p04_sentar_um conferir 30 | grep -q "SENTADO=True" && { s=1; break; }; done
    log "banco: sentou=$s depois de $((i*3)) s"; esperar 2
    log "banco despejo: $(rs_arg p04_dump_sentado "fix16_banco_q1 Banco_passeio_012" | cut -c1-200)"
    log "sonda banco: $(arg p04_sonda "Moço com o cachorro" 30 | cut -c1-200)"
    [ $s = 1 ] && { rs_arg p04_hud esconder > /dev/null; arg p04_foto_sentado "giro90 $nb" 30 > /dev/null; esperar 3; censo "foto fix16_banco_lado" 30; arg p04_foto_sentado solta 30 > /dev/null; rs_arg p04_hud mostrar > /dev/null; }
    censo "tp 767 0.6 44" 30; esperar 20; log "cadeira despejo: $(rs_arg p04_dump_sentado "fix16_cadeira_q1" | cut -c1-200)"
    grep -a "\[Cadeira\]" "$LOCALAPPDATA/Unity/Editor/Editor.log" | tail -8 > "$M/fix16_cadeira_log.txt"
    for nc in $(python -I -c "import json,glob,sys; [print(json.load(open(f,encoding='utf-8'))['nome'].replace(' ','_')) for f in sorted(glob.glob(sys.argv[1]+'/sentado_fix16_cadeira_q1_*.json'))]" "$M"); do
      n="${nc//_/ }"; t=$(echo "$nc" | tr -cd 'A-Za-z0-9'); rs_arg p04_hud esconder > /dev/null; arg p04_foto_sentado "giro90 $n" 30 > /dev/null; esperar 3; censo "foto fix16_cadeira_$t" 30; arg p04_foto_sentado solta 30 > /dev/null; rs_arg p04_hud mostrar > /dev/null
    done;;
  final9)   # 25/11 17:00 (coordenador): censo Vila, sola pelo nome (Digo, Vendedora dentro da loja, empinadores), jogador andar_jogador, banco, cadeira (foto de cada)
    censo "tp -8 6.5 -20" 30; esperar 12
    log "censo Vila: $(censo "medir final9_vila 40 60" 30)"; esperar 44; cp "$M/final9_vila.txt" "$M/censo_final9_vila.txt" 2>/dev/null
    log "sola Vila: $(arg p04_sola "final9_vila 15 Empinador" 30)"; esperar 18
    censo "tp 680 0.6 76" 30; esperar 10; log "banco: $(arg p04_sentar_um "ir Banco_passeio" 30)"; esperar 4; r=$(arg p04_sentar_um "mandar *" 30); log "banco: $r"
    nb=$(echo "$r" | sed 's/"result":"//; s/ mandado sentar.*//'); s=0; for i in $(seq 1 20); do esperar 3; arg p04_sentar_um conferir 30 | grep -q "SENTADO=True" && { s=1; break; }; done
    log "banco: sentou=$s depois de $((i*3)) s"; esperar 2
    log "banco despejo: $(rs_arg p04_dump_sentado "final9_banco_q1 Banco_passeio_012" | cut -c1-200)"
    log "sonda banco: $(arg p04_sonda "Moço com o cachorro" 30 | cut -c1-200)"
    [ $s = 1 ] && { rs_arg p04_hud esconder > /dev/null; arg p04_foto_sentado "giro90 $nb" 30 > /dev/null; esperar 3; censo "foto final9_banco_lado" 30; arg p04_foto_sentado solta 30 > /dev/null; rs_arg p04_hud mostrar > /dev/null; }
    censo "tp 767 0.6 44" 30; esperar 20; log "cadeira despejo: $(rs_arg p04_dump_sentado "final9_cadeira_q1" | cut -c1-200)"
    grep -a "\[Cadeira\]" "$LOCALAPPDATA/Unity/Editor/Editor.log" | tail -8 > "$M/final9_cadeira_log.txt"
    for nc in $(python -I -c "import json,glob,sys; [print(json.load(open(f,encoding='utf-8'))['nome'].replace(' ','_')) for f in sorted(glob.glob(sys.argv[1]+'/sentado_final9_cadeira_q1_*.json'))]" "$M"); do
      n="${nc//_/ }"; t=$(echo "$nc" | tr -cd 'A-Za-z0-9'); rs_arg p04_hud esconder > /dev/null; arg p04_foto_sentado "giro90 $n" 30 > /dev/null; esperar 3; censo "foto final9_cadeira_$t" 30; arg p04_foto_sentado solta 30 > /dev/null; rs_arg p04_hud mostrar > /dev/null
    done;;
  final7)   # 25/11 17:00 (coordenador): censo Vila, sola pelo nome (Digo, Vendedora dentro da loja, empinadores), jogador andar_jogador, banco, cadeira (foto de cada)
    censo "tp -8 6.5 -20" 30; esperar 12
    log "censo Vila: $(censo "medir final7_vila 40 60" 30)"; esperar 44; cp "$M/final7_vila.txt" "$M/censo_final7_vila.txt" 2>/dev/null
    log "sola Vila: $(arg p04_sola "final7_vila 15 Empinador" 30)"; esperar 18
    censo "tp 680 0.6 76" 30; esperar 10; log "banco: $(arg p04_sentar_um "ir Banco_passeio" 30)"; esperar 4; r=$(arg p04_sentar_um "mandar *" 30); log "banco: $r"
    nb=$(echo "$r" | sed 's/"result":"//; s/ mandado sentar.*//'); s=0; for i in $(seq 1 20); do esperar 3; arg p04_sentar_um conferir 30 | grep -q "SENTADO=True" && { s=1; break; }; done
    log "banco: sentou=$s depois de $((i*3)) s"; esperar 10
    log "banco despejo: $(rs_arg p04_dump_sentado "final7_banco_q1 Banco_passeio_012" | cut -c1-200)"
    log "sonda banco: $(arg p04_sonda "Moço com o cachorro" 30 | cut -c1-200)"
    [ $s = 1 ] && { rs_arg p04_hud esconder > /dev/null; arg p04_foto_sentado "giro90 $nb" 30 > /dev/null; esperar 3; censo "foto final7_banco_lado" 30; arg p04_foto_sentado solta 30 > /dev/null; rs_arg p04_hud mostrar > /dev/null; }
    censo "tp 767 0.6 44" 30; esperar 20; log "cadeira despejo: $(rs_arg p04_dump_sentado "final7_cadeira_q1" | cut -c1-200)"
    grep -a "\[Cadeira\]" "$LOCALAPPDATA/Unity/Editor/Editor.log" | tail -8 > "$M/final7_cadeira_log.txt"
    for nc in $(python -I -c "import json,glob,sys; [print(json.load(open(f,encoding='utf-8'))['nome'].replace(' ','_')) for f in sorted(glob.glob(sys.argv[1]+'/sentado_final7_cadeira_q1_*.json'))]" "$M"); do
      n="${nc//_/ }"; t=$(echo "$nc" | tr -cd 'A-Za-z0-9'); rs_arg p04_hud esconder > /dev/null; arg p04_foto_sentado "giro90 $n" 30 > /dev/null; esperar 3; censo "foto final7_cadeira_$t" 30; arg p04_foto_sentado solta 30 > /dev/null; rs_arg p04_hud mostrar > /dev/null
    done;;
  final5)   # 25/11 17:00 (coordenador): censo Vila, sola pelo nome (Digo, Vendedora dentro da loja, empinadores), jogador andar_jogador, banco, cadeira (foto de cada)
    censo "tp -8 6.5 -20" 30; esperar 12
    log "censo Vila: $(censo "medir final5_vila 40 60" 30)"; esperar 44; cp "$M/final5_vila.txt" "$M/censo_final5_vila.txt" 2>/dev/null
    log "sola Vila: $(arg p04_sola "final5_vila 15 Empinador" 30)"; esperar 18
    censo "tp 680 0.6 76" 30; esperar 10; log "banco: $(arg p04_sentar_um "ir Banco_passeio" 30)"; esperar 4; r=$(arg p04_sentar_um "mandar *" 30); log "banco: $r"
    nb=$(echo "$r" | sed 's/"result":"//; s/ mandado sentar.*//'); s=0; for i in $(seq 1 20); do esperar 3; arg p04_sentar_um conferir 30 | grep -q "SENTADO=True" && { s=1; break; }; done
    log "banco: sentou=$s depois de $((i*3)) s"; esperar 10
    log "banco despejo: $(rs_arg p04_dump_sentado "final5_banco_q1 Banco_passeio_012" | cut -c1-200)"
    [ $s = 1 ] && { rs_arg p04_hud esconder > /dev/null; arg p04_foto_sentado "giro90 $nb" 30 > /dev/null; esperar 3; censo "foto final5_banco_lado" 30; arg p04_foto_sentado solta 30 > /dev/null; rs_arg p04_hud mostrar > /dev/null; }
    censo "tp 767 0.6 44" 30; esperar 20; log "cadeira despejo: $(rs_arg p04_dump_sentado "final5_cadeira_q1" | cut -c1-200)"
    grep -a "\[Cadeira\]" "$LOCALAPPDATA/Unity/Editor/Editor.log" | tail -8 > "$M/final5_cadeira_log.txt"
    for nc in $(python -I -c "import json,glob,sys; [print(json.load(open(f,encoding='utf-8'))['nome'].replace(' ','_')) for f in sorted(glob.glob(sys.argv[1]+'/sentado_final5_cadeira_q1_*.json'))]" "$M"); do
      n="${nc//_/ }"; t=$(echo "$nc" | tr -cd 'A-Za-z0-9'); rs_arg p04_hud esconder > /dev/null; arg p04_foto_sentado "giro90 $n" 30 > /dev/null; esperar 3; censo "foto final5_cadeira_$t" 30; arg p04_foto_sentado solta 30 > /dev/null; rs_arg p04_hud mostrar > /dev/null
    done;;
  final6)   # 25/11 17:00 (coordenador): censo Vila, sola pelo nome (Digo, Vendedora dentro da loja, empinadores), jogador andar_jogador, banco, cadeira (foto de cada)
    censo "tp -8 6.5 -20" 30; esperar 12
    log "censo Vila: $(censo "medir final6_vila 40 60" 30)"; esperar 44; cp "$M/final6_vila.txt" "$M/censo_final6_vila.txt" 2>/dev/null
    log "sola Vila: $(arg p04_sola "final6_vila 15 Empinador" 30)"; esperar 18
    for quem in "Digo" "Vendedora da loja de roupas"; do
      pos=$(arg p04_onde "$quem" 30 | sed -n 's/.*POS \([-0-9. ]*\).*/\1/p'); log "$quem em: $pos"
      [ -n "$pos" ] && { censo "tp $pos" 30; esperar 12; t=$(echo "$quem" | cut -c1-6 | tr -d ' '); log "sola $quem: $(arg p04_sola "final6_$t 10 $quem" 30)"; esperar 14; }
    done
    censo "tp 680 0.6 76" 30; esperar 10; log "banco: $(arg p04_sentar_um "ir Banco_passeio" 30)"; esperar 4; r=$(arg p04_sentar_um "mandar *" 30); log "banco: $r"
    nb=$(echo "$r" | sed 's/"result":"//; s/ mandado sentar.*//'); s=0; for i in $(seq 1 20); do esperar 3; arg p04_sentar_um conferir 30 | grep -q "SENTADO=True" && { s=1; break; }; done
    log "banco: sentou=$s depois de $((i*3)) s"; esperar 10
    log "banco despejo: $(rs_arg p04_dump_sentado "final6_banco_q1 Banco_passeio_012" | cut -c1-200)"
    [ $s = 1 ] && { rs_arg p04_hud esconder > /dev/null; arg p04_foto_sentado "giro90 $nb" 30 > /dev/null; esperar 3; censo "foto final6_banco_lado" 30; arg p04_foto_sentado solta 30 > /dev/null; rs_arg p04_hud mostrar > /dev/null; }
    censo "tp 767 0.6 44" 30; esperar 20; log "cadeira despejo: $(rs_arg p04_dump_sentado "final6_cadeira_q1" | cut -c1-200)"
    grep -a "\[Cadeira\]" "$LOCALAPPDATA/Unity/Editor/Editor.log" | tail -8 > "$M/final6_cadeira_log.txt"
    for nc in $(python -I -c "import json,glob,sys; [print(json.load(open(f,encoding='utf-8'))['nome'].replace(' ','_')) for f in sorted(glob.glob(sys.argv[1]+'/sentado_final6_cadeira_q1_*.json'))]" "$M"); do
      n="${nc//_/ }"; t=$(echo "$nc" | tr -cd 'A-Za-z0-9'); rs_arg p04_hud esconder > /dev/null; arg p04_foto_sentado "giro90 $n" 30 > /dev/null; esperar 3; censo "foto final6_cadeira_$t" 30; arg p04_foto_sentado solta 30 > /dev/null; rs_arg p04_hud mostrar > /dev/null
    done;;
  final4)   # 25/11 17:00 (coordenador): censo Vila, sola pelo nome (Digo, Vendedora dentro da loja, empinadores), jogador andar_jogador, banco, cadeira (foto de cada)
    censo "tp -8 6.5 -20" 30; esperar 12
    log "censo Vila: $(censo "medir final4_vila 40 60" 30)"; esperar 44; cp "$M/final4_vila.txt" "$M/censo_final4_vila.txt" 2>/dev/null
    log "sola Vila: $(arg p04_sola "final4_vila 15 Empinador" 30)"; esperar 18
    for quem in "Digo" "Vendedora da loja de roupas"; do
      pos=$(arg p04_onde "$quem" 30 | sed -n 's/.*POS \([-0-9. ]*\).*/\1/p'); log "$quem em: $pos"
      [ -n "$pos" ] && { censo "tp $pos" 30; esperar 12; t=$(echo "$quem" | cut -c1-6 | tr -d ' '); log "sola $quem: $(arg p04_sola "final4_$t 10 $quem" 30)"; esperar 14; }
    done
    log "jogador: $(arg p04_tz_jogador "medir final4" 90)"
    censo "tp 680 0.6 76" 30; esperar 10; log "banco: $(arg p04_sentar_um "ir Banco_passeio" 30)"; esperar 4; r=$(arg p04_sentar_um "mandar *" 30); log "banco: $r"
    nb=$(echo "$r" | sed 's/"result":"//; s/ mandado sentar.*//'); s=0; for i in $(seq 1 20); do esperar 3; arg p04_sentar_um conferir 30 | grep -q "SENTADO=True" && { s=1; break; }; done
    log "banco: sentou=$s depois de $((i*3)) s"; esperar 10
    log "banco despejo: $(rs_arg p04_dump_sentado "final4_banco_q1 Banco_passeio_012" | cut -c1-200)"
    [ $s = 1 ] && { rs_arg p04_hud esconder > /dev/null; arg p04_foto_sentado "giro90 $nb" 30 > /dev/null; esperar 3; censo "foto final4_banco_lado" 30; arg p04_foto_sentado solta 30 > /dev/null; rs_arg p04_hud mostrar > /dev/null; }
    censo "tp 767 0.6 44" 30; esperar 20; log "cadeira despejo: $(rs_arg p04_dump_sentado "final4_cadeira_q1" | cut -c1-200)"
    grep -a "\[Cadeira\]" "$LOCALAPPDATA/Unity/Editor/Editor.log" | tail -8 > "$M/final4_cadeira_log.txt"
    for nc in $(python -I -c "import json,glob,sys; [print(json.load(open(f,encoding='utf-8'))['nome'].replace(' ','_')) for f in sorted(glob.glob(sys.argv[1]+'/sentado_final4_cadeira_q1_*.json'))]" "$M"); do
      n="${nc//_/ }"; t=$(echo "$nc" | tr -cd 'A-Za-z0-9'); rs_arg p04_hud esconder > /dev/null; arg p04_foto_sentado "giro90 $n" 30 > /dev/null; esperar 3; censo "foto final4_cadeira_$t" 30; arg p04_foto_sentado solta 30 > /dev/null; rs_arg p04_hud mostrar > /dev/null
    done;;
  final3)   # 25/11 ordem do coordenador (3ª): UM Play — censo Vila, sola pelo nome (Digo, Vendedora), jogador, banco (60 s) e cadeira
    censo "tp -8 6.5 -20" 30; esperar 12
    log "censo Vila: $(censo "medir final3_vila 40 60" 30)"; esperar 44; cp "$M/final3_vila.txt" "$M/censo_final3_vila.txt" 2>/dev/null
    log "sola: $(arg p04_sola "final3_vila 15 Digo|Vendedora da loja de roupas" 30)"; esperar 18
    log "jogador: $(arg p04_tz_jogador "medir final3" 90)"
    censo "tp 680 0.6 76" 30; esperar 10; log "banco: $(arg p04_sentar_um "ir Banco_passeio" 30)"; esperar 4; r=$(arg p04_sentar_um "mandar *" 30); log "banco: $r"
    nb=$(echo "$r" | sed 's/"result":"//; s/ mandado sentar.*//'); s=0; for i in $(seq 1 20); do esperar 3; arg p04_sentar_um conferir 30 | grep -q "SENTADO=True" && { s=1; break; }; done
    log "banco: sentou=$s depois de $((i*3)) s"; esperar 10
    log "banco despejo: $(rs_arg p04_dump_sentado "final3_banco_q1 Banco_passeio_012" | cut -c1-200)"
    [ $s = 1 ] && { rs_arg p04_hud esconder > /dev/null; arg p04_foto_sentado "giro90 $nb" 30 > /dev/null; esperar 3; censo "foto final3_banco_lado" 30; arg p04_foto_sentado solta 30 > /dev/null; rs_arg p04_hud mostrar > /dev/null; }
    censo "tp 767 0.6 44" 30; esperar 15; log "cadeira despejo: $(rs_arg p04_dump_sentado "final3_cadeira_q1" | cut -c1-200)"
    nc=$(python -I -c "import json,glob,sys; f=sorted(glob.glob(sys.argv[1]+'/sentado_final3_cadeira_q1_*.json')); print(json.load(open(f[0],encoding='utf-8'))['nome'] if f else '')" "$M")
    [ -n "$nc" ] && { rs_arg p04_hud esconder > /dev/null; arg p04_foto_sentado "giro90 $nc" 30 > /dev/null; esperar 3; censo "foto final3_cadeira_lado" 30; arg p04_foto_sentado solta 30 > /dev/null; rs_arg p04_hud mostrar > /dev/null; };;
  final2)   # 25/11 ordem do coordenador: UM Play, nesta ordem, sem repetir o que falhar
    censo "tp -8 6.5 -20" 30; esperar 12
    log "(a) censo Vila: $(censo "medir final2_vila 40 60" 30)"; esperar 44; cp "$M/final2_vila.txt" "$M/censo_final2_vila.txt" 2>/dev/null
    log "(a) sola Vila: $(arg p04_sola "final2_vila 15" 30)"; esperar 18
    pd=$(arg p04_onde Digo 30 | grep -o "POS [-0-9. ]*" | sed 's/POS //'); log "(b) Digo em: $pd"
    [ -n "$pd" ] && { censo "tp $pd" 30; esperar 10; log "(b) sola Digo: $(arg p04_sola "final2_digo 10" 30)"; esperar 13; }
    log "(c) jogador: $(arg p04_tz_jogador "medir final2" 90)"
    censo "tp 680 0.6 76" 30; esperar 10; log "(d) banco: $(arg p04_sentar_um "ir Banco_passeio" 30)"; esperar 4; r=$(arg p04_sentar_um "mandar *" 30); log "(d) banco: $r"
    nb=$(echo "$r" | sed 's/"result":"//; s/ mandado sentar.*//'); for i in 1 2 3 4 5 6 7 8; do esperar 3; arg p04_sentar_um conferir 30 | grep -q "SENTADO=True" && break; done; esperar 12
    log "(d) banco despejo: $(rs_arg p04_dump_sentado "final2_banco_q1 Banco_passeio_012" | cut -c1-200)"
    rs_arg p04_hud esconder > /dev/null; arg p04_foto_sentado "giro90 $nb" 30 > /dev/null; esperar 3; censo "foto final2_banco_lado" 30; arg p04_foto_sentado solta 30 > /dev/null; rs_arg p04_hud mostrar > /dev/null
    censo "tp 767 0.6 44" 30; esperar 12; log "(d) cadeira despejo: $(rs_arg p04_dump_sentado "final2_cadeira_q1" | cut -c1-200)"
    nc=$(python -I -c "import json,glob,sys; f=sorted(glob.glob(sys.argv[1]+'/sentado_final2_cadeira_q1_*.json')); print(json.load(open(f[0],encoding='utf-8'))['nome'] if f else '')" "$M")
    [ -n "$nc" ] && { rs_arg p04_hud esconder > /dev/null; arg p04_foto_sentado "giro90 $nc" 30 > /dev/null; esperar 3; censo "foto final2_cadeira_lado" 30; arg p04_foto_sentado solta 30 > /dev/null; rs_arg p04_hud mostrar > /dev/null; log "(d) foto cadeira: $nc"; }
    rm -f "$T/.play_p05_fim"; touch "$T/.play_p05_pode"; log "(e) P05: .play_p05_pode criado"
    for i in $(seq 1 36); do [ -e "$T/.play_p05_fim" ] && break; sleep 5; done
    log "(e) P05: $([ -e "$T/.play_p05_fim" ] && echo 'fim recebido' || echo '3 min passaram')"; rm -f "$T/.play_p05_pode" "$T/.play_p05_fim";;
  final)   # 25/11 ORDEM DO EDUARDO: UM Play, Campão/praça: censo 40 s + 3 fotos de lado sem HUD + passagem ao P05 (postes)
    censo "tp 752 1.2 38" 30; esperar 15
    log "censo final: $(censo "medir final_campao 40 60" 30)"; esperar 44; cp "$M/final_campao.txt" "$M/censo_final_campao.txt" 2>/dev/null
    log "sentados: $(rs_arg p04_dump_sentado "final_q1" | cut -c1-300)"
    banco=$(grep -l '"tipo":"banco"' "$M"/sentado_final_q1_*.json 2>/dev/null | head -1); nb=$(python -I -c "import json,sys; print(json.load(open(sys.argv[1],encoding='utf-8'))['nome'])" "$banco" 2>/dev/null)
    rs_arg p04_hud esconder > /dev/null
    [ -n "$nb" ] && { arg p04_foto_sentado "giro90 $nb" 30 > /dev/null; esperar 3; censo "foto final_banco_lado" 30; log "foto banco: $nb"; }
    censo "tp 767 0.6 44" 30; esperar 10; arg p04_foto_sentado "giro90 Pai no piquenique 3" 30 > /dev/null; esperar 3; censo "foto final_cadeira_lado" 30; log "foto cadeira: Pai no piquenique 3"
    censo "tp 752 1.2 38" 30; esperar 6; arg p04_foto_sentado "giro90 Empinador_Caio" 30 > /dev/null; esperar 3; censo "foto final_empinador_pes" 30; log "foto empinador: Empinador_Caio"
    arg p04_foto_sentado solta 30 > /dev/null; rs_arg p04_hud mostrar > /dev/null
    # passagem ao P05 (postes): eles usam a fila rs; nada meu enquanto isso
    rm -f "$T/.play_p05_fim"; touch "$T/.play_p05_pode"; log "P05: .play_p05_pode criado — espero .play_p05_fim até 3 min"
    for i in $(seq 1 36); do [ -e "$T/.play_p05_fim" ] && break; sleep 5; done
    log "P05: $([ -e "$T/.play_p05_fim" ] && echo 'fim recebido' || echo '3 min passaram')"; rm -f "$T/.play_p05_pode" "$T/.play_p05_fim";;
  tzj_antes|tzj_depois)   # P04 TORNOZELO_JOGADOR: amostra os clipes de empinar no avatar do jogador, mede, foto de lado dos pés no pior quadro
    log "tornozelo do jogador: $(arg p04_tz_jogador "medir $FASE" 90)"
    pior=$(python -I "$B/julga_tzj.py" pior "$FASE" 2>/dev/null); [ -n "$pior" ] && { set -- $pior
      for q in antes depois; do [ "$FASE" = tzj_antes ] && [ $q = depois ] && continue; log "foto: $(arg p04_tz_jogador "foto $FASE $1 $2 $q" 30)"; esperar 3; done
      log "foto: $(arg p04_tz_jogador limpar 30)"; };;
  sola_antes|sola_depois)   # P04 SOLA: humanos EM PÉ, Campão e Vila, 15 s cada; Biomecânica do Campão (tornozelo não pode mudar)
    for lugar in "campao|752 1.2 38" "vila|-8 6.5 -20"; do IFS='|' read -r L TP <<< "$lugar"; censo "tp $TP" 30; esperar 15
      log "sola $L: $(arg p04_sola "${FASE}_$L 15" 30)"; esperar 18; done
    censo "tp 752 1.2 38" 30; esperar 10; censo "medir v5g_${FASE}_campao 30 40" 30; esperar 36; cp "$M/v5g_${FASE}_campao.txt" "$M/censo_v5g_${FASE}_campao.txt" 2>/dev/null
    log "sola biomecânica: $(grep -o 'BIOMECÂNICA[^|]*|[^|]*' "$M/v5g_${FASE}_campao.txt" | head -1)";;
  cadeira)
    censo "tp -8 6.5 -20" 30; esperar 15; d=""
    for i in $(seq 1 6); do d=$(rs_arg p04_dump_sentado "v5g_conf_cadeira_vila_q1"); echo "$d" | grep -q "cadeira" && break; esperar 4; done
    echo "$d" | grep -q "cadeira" || aborta "Morador sentado da Vila não achado sentado na cadeira ($d)"
    c=$(python -I "$B/julga_cadeira.py" v5g_conf 2>&1); echo "$c" | grep -q "ABORTA" && aborta "$(echo "$c" | grep -m1 ABORTA)"
    log "conferência ok em $((SECONDS-T0)) s: $(echo "$c" | grep MEDIU)"
    for corpo in "vila|-8 6.5 -20" "piquenique|767 0.6 44"; do IFS='|' read -r C TP <<< "$corpo"; censo "tp $TP" 30; esperar 12
      for k in 1 2 3; do log "cadeira $C q$k: $(rs_arg p04_dump_sentado "v5g_cadeira_${C}_q$k")"; esperar 1; done
      N=$(rs_arg p04_dump_sentado "v5g_nome_${C}_q0" | grep -o "gravados: [^(]*" | sed 's/gravados: //; s/ *$//'); [ -n "$N" ] && { censo "trava" 30; fotos "cadeira_$C" "$N"; }; done
    rm -f "$M"/sentado_v5g_nome_*.json;;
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
        for k in 1 2 3; do log "banco $BN c$corpo q$k: $(rs_arg p04_dump_sentado "v5g_banco_${BN}_c${corpo}_q$k $BN")"; esperar 1; done
        if [ $primeiro = 1 ]; then j=$(python -I "$B/julga_banco.py" v5g_banco "$BN" 2>&1); echo "$j" | grep -q "ABORTA: 0 quadros\|SEM a malha" && aborta "$(echo "$j" | grep -m1 ABORTA)"; log "conferência ok em $((SECONDS-T0)) s: $(echo "$j" | grep MEDIU)"; primeiro=0; fi
        censo "trava" 30; fotos "${BN}_c$corpo" "$NOME"
      done
      [ "$BN" = "Banco_alameda_18" ] && log "pele alameda: $(rs_arg p04_dump_pele "v5g_$BN $BN")"
    done
    censo "tp 680 0.6 76" 30; esperar 10; censo "medir v5g_banco_3min 180 60" 30; esperar 185; cp "$M/v5g_banco_3min.txt" "$M/censo_v5g_banco_3min.txt" 2>/dev/null
    log "3 min no setor: $(grep -o 'sentados medidos [0-9]*, DENTRO do assento [0-9]*' "$M/v5g_banco_3min.txt" | head -1); recusados: $(tail -n +"$((L0+1))" "$LOCALAPPDATA/Unity/Editor/Editor.log" | grep -c 'recusado (sem solução')";;
  deslize_antes|deslize_depois)
    censo "tp 752 1.2 38" 30; esperar 12
    log "deslize conferência: $(arg p04_pe_quadro 5 30)"; esperar 7
    h=$(head -1 "$M/pe_quadro.csv"); nn=$(tail -n +2 "$M/pe_quadro.csv" | cut -d';' -f2 | sort -u | wc -l)
    echo "$h" | grep -q humanScale || aborta "pe_quadro sem humanScale (ferramenta antiga)"; [ "$nn" -ge 4 ] || aborta "pe_quadro achou $nn NPCs (< 4)"
    log "conferência ok em $((SECONDS-T0)) s: $nn NPCs"
    log "deslize: $(arg p04_pe_quadro 14 30)"; esperar 18; cp "$M/pe_quadro.csv" "$M/pe_quadro_v5g_${FASE}.csv"
    censo "medir v5g_${FASE}_campao 30 40" 30; esperar 36; cp "$M/v5g_${FASE}_campao.txt" "$M/censo_v5g_${FASE}_campao.txt" 2>/dev/null
    log "deslize biomecânica: $(grep -o 'BIOMECÂNICA[^|]*|[^|]*' "$M/v5g_${FASE}_campao.txt" | head -1)";;
esac
tail -n +"$((L0+1))" "$LOCALAPPDATA/Unity/Editor/Editor.log" > "$M/editor_v5g_$FASE.log"; grep -E "^[A-Za-z.]*Exception:" "$M/editor_v5g_$FASE.log" > "$M/excecoes_v5g_$FASE.txt"; log "exceções: $(grep -c "" "$M/excecoes_v5g_$FASE.txt")"
rs parar_play.cs 30; esperar 10
cmp -s "$SAVE" "$SAVE_OK" && log "save idêntico" || { cp "$SAVE_OK" "$SAVE"; log "save DEVOLVIDO"; }
(cd "D:/Pipa Verse/Pipa-Verse" && git checkout -- PipaVerse-Unity63/ProjectSettings/QualitySettings.asset)
log "V5g $FASE terminada"
