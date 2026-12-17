#!/bin/bash
# 25/11/2026 (P04_V5, SÓ O SENTAR). Uso: bash rodada5.sh   (travas na mão; editor aberto fora do Play, reverter_v5 já aplicado e compilado)
# Para cada caso, UM por vez: vai ao banco do tipo, manda o morador sentar, espera e CONFERE sentado (clipe sentado* e quadril < 0,25 m do ponto);
# só então: despejo das malhas reais (p04_dump_sentado → medidas/sentado_*.json), censo curto nas duas direções e fotos de frente e de lado a 2,5 m
# salvas SÓ se o alvo estiver no quadro (p04_foto_sentado ver). Guarda de memória 6,5 GB; save e QualitySettings devolvidos ao sair.
set -u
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
# tipo | morador ("*" = o mais perto do banco) | teleporte antes ("-" = nenhum)
CASOS=("Banco|Morador da cidade 11|680 0.6 76" "Banco_passeio|Morador da cidade 01|680 0.6 76" "Banco|Malandro da praça|680 0.6 76"
       "Banco_alameda|*|-" "Banco_bosque|*|-" "Banco_palco|*|-" "cadeira|Morador sentado|-8 6.5 -20")
for c in "${CASOS[@]}"; do
  IFS='|' read -r TIPO MOR TP <<< "$c"; TAG="$(echo "${TIPO}_${MOR}" | tr ' *' '_x')"
  [ "$TP" != "-" ] && { censo "tp $TP" 30; esperar 10; }
  if [ "$TIPO" = cadeira ]; then NOME="$MOR"; log "$TAG: cadeira (sentado pela rotina dele)"; esperar 10
  else
    log "$TAG: $(arg p04_sentar_um "ir $TIPO" 30)"; esperar 10
    r=$(arg p04_sentar_um "mandar $MOR" 30); log "$TAG: $r"; NOME=$(echo "$r" | sed 's/"result":"//; s/ mandado sentar.*//')
    ok=0; for i in $(seq 1 10); do esperar 5; r=$(arg p04_sentar_um conferir 30); echo "$r" | grep -q "SENTADO=True" && { ok=1; break; }; done
    log "$TAG: $r"; [ $ok = 1 ] || { log "$TAG: NÃO SENTOU em 50 s — sem medida"; continue; }
    esperar 5   # a transição sentar -> sentado acaba
  fi
  log "$TAG: despejo $(rs p04_dump_sentado.cs 60)"
  censo "medir v5_$TAG 12 6" 30; esperar 16; cp "$M/v5_$TAG.txt" "$M/censo_v5_$TAG.txt" 2>/dev/null
  log "$TAG: censo $(grep -o 'SENTADO morador [^|]*|[^|]*' "$M/v5_$TAG.txt" 2>/dev/null | head -2 | tr '\n' ' ' | cut -c1-260) | $(grep -o 'MALHA ABERTA[^|]*\|assento dentro do corpo: [-0-9]* vért' "$M/v5_$TAG.txt" 2>/dev/null | head -2 | tr '\n' ' ')"
  censo "trava" 30
  for lado in frente lado; do
    arg p04_foto_sentado "$lado $NOME" 30 > /dev/null; esperar 3; v=$(arg p04_foto_sentado "ver $NOME" 30)
    if echo "$v" | grep -q "NO_QUADRO=True"; then censo "foto v5_${TAG}_$lado" 30; log "$TAG: foto $lado salva ($v)"; else log "$TAG: foto $lado NÃO salva: alvo fora do quadro ($v)"; fi
  done
  arg p04_foto_sentado solta 30 > /dev/null
done
tail -n +"$((L0+1))" "$LOCALAPPDATA/Unity/Editor/Editor.log" | grep -E "^[A-Za-z.]*Exception:" > "$M/excecoes_v5.txt"; log "exceções no Console durante o Play: $(grep -c "" "$M/excecoes_v5.txt")"
rs parar_play.cs 30; esperar 10
cmp -s "$SAVE" "$SAVE_OK" && log "save idêntico" || { cp "$SAVE_OK" "$SAVE"; log "save DEVOLVIDO"; }
(cd "D:/Pipa Verse/Pipa-Verse" && git checkout -- PipaVerse-Unity63/ProjectSettings/QualitySettings.asset)
log "V5 terminada"
