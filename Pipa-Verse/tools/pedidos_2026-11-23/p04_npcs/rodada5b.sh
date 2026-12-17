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
# 25/11 V5b: tipos cujos lugares o jogo REJEITA (bosque, palco: assento fora de 0,40–0,52 m) — lugar montado do bancos_cidade.json e sentado à força
for TIPO in Banco_bosque Banco_palco; do
  TAG="${TIPO}_rejeitado"
  log "$TAG: $(arg p04_sentar_um "ir_rejeitado $TIPO" 30)"; esperar 10
  r=$(arg p04_sentar_um "mandar *" 30); log "$TAG: $r"; NOME=$(echo "$r" | sed 's/"result":"//; s/ mandado sentar.*//')
  ok=0; for i in $(seq 1 10); do esperar 5; r=$(arg p04_sentar_um conferir 30); echo "$r" | grep -q "SENTADO=True" && { ok=1; break; }; done
  log "$TAG: $r"; [ $ok = 1 ] || { log "$TAG: NÃO SENTOU em 50 s — sem medida"; continue; }
  esperar 5; log "$TAG: despejo $(rs p04_dump_sentado.cs 60)"
  censo "trava" 30
  for lado in frente lado; do
    arg p04_foto_sentado "$lado $NOME" 30 > /dev/null; esperar 3; v=$(arg p04_foto_sentado "ver $NOME" 30)
    if echo "$v" | grep -q "NO_QUADRO=True"; then censo "foto v5_${TAG}_$lado" 30; log "$TAG: foto $lado salva ($v)"; else log "$TAG: foto $lado NÃO salva: alvo fora do quadro ($v)"; fi
  done
  arg p04_foto_sentado solta 30 > /dev/null
done
# cadeira de plástico (Vila): o "Morador sentado" senta pela rotina dele
censo "tp -8 6.5 -20" 30; esperar 15; NOME="Morador sentado"; TAG="cadeira_Morador_sentado"
log "$TAG: despejo $(rs p04_dump_sentado.cs 60)"; censo "trava" 30
for lado in frente lado; do arg p04_foto_sentado "$lado $NOME" 30 > /dev/null; esperar 3; v=$(arg p04_foto_sentado "ver $NOME" 30)
  if echo "$v" | grep -q "NO_QUADRO=True"; then censo "foto v5_${TAG}_$lado" 30; log "$TAG: foto $lado salva ($v)"; else log "$TAG: foto $lado NÃO salva: alvo fora do quadro ($v)"; fi; done
arg p04_foto_sentado solta 30 > /dev/null
tail -n +"$((L0+1))" "$LOCALAPPDATA/Unity/Editor/Editor.log" | grep -E "^[A-Za-z.]*Exception:" > "$M/excecoes_v5.txt"; log "exceções no Console (desde o início da V5b): $(grep -c "" "$M/excecoes_v5.txt")"
rs parar_play.cs 30; esperar 10
cmp -s "$SAVE" "$SAVE_OK" && log "save idêntico" || { cp "$SAVE_OK" "$SAVE"; log "save DEVOLVIDO"; }
(cd "D:/Pipa Verse/Pipa-Verse" && git checkout -- PipaVerse-Unity63/ProjectSettings/QualitySettings.asset)
log "V5b terminada"
